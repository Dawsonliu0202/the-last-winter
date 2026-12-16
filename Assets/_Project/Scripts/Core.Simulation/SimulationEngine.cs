using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Data.Generated;

namespace ConcreteWinter.Core.Simulation
{
    /// <summary>
    /// Pure C# fixed-step simulation engine (1 game minute per tick, max 6 ticks per step).
    /// Zero UnityEngine dependency. Orchestrates clock, weather, thermal, metabolism, illnesses,
    /// inventory, world nodes, 3-tier shelters, economy, AI ecosystem, journal, and 45-day story director.
    /// </summary>
    public sealed class SimulationEngine
    {
        public IConfigRepository Configs { get; }
        public GameClock Clock { get; }
        public WeatherSimulator Weather { get; }
        public ThermalSimulator Thermal { get; }
        public PlayerThermalState Player { get; }
        public PlayerSurvivalState Survival { get; }
        public InventorySystem Inventory { get; }
        public IllnessResolver Illnesses { get; }
        public MetabolismAndSanitySimulator Metabolism { get; }
        public WorldState World { get; }
        public ShelterSimulator Shelters { get; }
        public EconomyService Economy { get; }
        public AiEcosystemSimulator AiEcosystem { get; }
        public JournalSystem Journal { get; }
        public EventDirector Events { get; }
        public HeatSourceRegistry HeatSources { get; }
        public IEventBus EventBus { get; }
        public IGameCommandDispatcher Commands { get; }
        public IReadOnlyDifficultyProvider Difficulty { get; }

        public int WorldSeed { get; private set; }

        public SimulationEngine(
            IConfigRepository configs,
            IReadOnlyDifficultyProvider difficulty,
            IEventBus eventBus,
            IGameCommandDispatcher commands,
            int startDay = 1,
            int startMinuteOfDay = 390,
            int worldSeed = 20261215,
            IReadOnlyList<LegacyCorpseSeed> legacyCorpses = null,
            bool startInEndlessMode = false)
        {
            Configs = configs ?? throw new ArgumentNullException(nameof(configs));
            Difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            EventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            WorldSeed = worldSeed;

            Clock = new GameClock(startDay, startMinuteOfDay);
            Weather = new WeatherSimulator(configs.Tables, difficulty);
            HeatSources = new HeatSourceRegistry();
            Thermal = new ThermalSimulator(difficulty, HeatSources);
            Player = new PlayerThermalState();
            Survival = new PlayerSurvivalState { IsEndlessMode = startInEndlessMode };
            Inventory = new InventorySystem(configs.Tables);
            Illnesses = new IllnessResolver(difficulty, worldSeed);
            Metabolism = new MetabolismAndSanitySimulator(difficulty);
            World = GrayportWorldGenerator.Generate(worldSeed, difficulty, legacyCorpses);
            Shelters = new ShelterSimulator(configs.Tables);
            Economy = new EconomyService(configs.Tables, difficulty, worldSeed);
            AiEcosystem = new AiEcosystemSimulator(difficulty, worldSeed);
            Journal = new JournalSystem();
            Events = new EventDirector();

            SeedStarterInventory();
            Shelters.SyncHeatSources(World, Survival.CurrentZone, Survival.CurrentFloor, HeatSources);

            RegisterDefaultCommands();

            var initialWeather = Weather.Evaluate(Clock.CurrentTime);
            Thermal.EvaluateSnapshotOnly(Player, initialWeather);
            PublishSnapshots();
        }

        private void SeedStarterInventory()
        {
            Inventory.AddItem("tool_fire_axe", 1);
            Inventory.AddItem("tool_lighter", 2);
            Inventory.AddItem("fuel_twig", 3);
            Inventory.AddItem("food_steamed_bun", 2);
            Inventory.AddItem("food_water", 1);
        }

        private void RegisterDefaultCommands()
        {
            Commands.Register<ToggleMaskCommand>(cmd =>
            {
                bool next = cmd.ForceState ?? !Player.IsWearingMask;
                if (next != Player.IsWearingMask)
                {
                    Player.IsWearingMask = next;
                    EventBus.Publish(new MaskToggledEvent(next));
                    EventBus.Publish(new AudioCueEvent(AudioCueId.MaskToggle));
                    Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
                    EventBus.Publish(new ThermalStateChangedEvent(Thermal.Current));
                }
            });

            Commands.Register<SetTimeScaleCommand>(cmd => Clock.SetTimeScale(cmd.TimeScale));

            Commands.Register<SetCrouchCommand>(cmd => Survival.IsCrouching = cmd.IsCrouching);

            Commands.Register<ToggleLightCommand>(cmd =>
            {
                bool hasLightSource = Inventory.HasItem("tool_flashlight", 1)
                                      || Inventory.HasItem("tool_oil_lamp", 1)
                                      || Inventory.HasItem("tool_lighter", 1);
                bool next = cmd.ForceState ?? !Survival.LightActive;
                if (next && !hasLightSource)
                {
                    EventBus.Publish(new ToastNotificationEvent("没有打火机、油灯或手电筒！", isWarning: true));
                    return;
                }
                if (next && Survival.LightFuelMinutes <= 0f)
                {
                    Survival.LightFuelMinutes = Inventory.HasItem("tool_flashlight", 1) ? 180f : 60f;
                }
                Survival.LightActive = next;
                EventBus.Publish(new ToastNotificationEvent(next ? "开启随身照明。" : "关闭照明。"));
            });

            Commands.Register<ToggleBeggingCommand>(cmd =>
            {
                bool next = cmd.ForceState ?? !Survival.IsBegging;
                if (next && Survival.CurrentZone != ZoneId.CommercialStreet && Survival.CurrentZone != ZoneId.BridgeHub)
                {
                    EventBus.Publish(new ToastNotificationEvent("废墟深处没人路过，只能在商业街、地铁口或桥头乞讨！", isWarning: true));
                    return;
                }
                Survival.IsBegging = next;
                Survival.BeggingZone = cmd.ZoneType;
                if (!next)
                {
                    Survival.ContinuousBeggingMinutes = 0;
                    Survival.BeggingMinuteAccumulator = 0;
                }
                else
                {
                    EventBus.Publish(new ToastNotificationEvent("铺开硬纸板开始街头乞讨（久留将招致保安驱赶）…"));
                }
                PublishSnapshots();
            });

            Commands.Register<ConsumeItemCommand>(cmd => ExecuteConsumeItem(cmd.SlotIndex));
            Commands.Register<DropItemCommand>(cmd =>
            {
                if (Inventory.RemoveAtSlot(cmd.SlotIndex, cmd.Count))
                {
                    EventBus.Publish(new InventoryChangedEvent(Inventory.SlotCapacity, Inventory.GetTotalWeightKg()));
                }
            });
            Commands.Register<DisassembleItemCommand>(cmd => ExecuteDisassembleItem(cmd.SlotIndex));
            Commands.Register<CraftRecipeCommand>(cmd => ExecuteCraftRecipe(cmd.RecipeId, cmd.ShelterId));
            Commands.Register<AddFuelCommand>(cmd =>
            {
                var shelter = FindShelter(cmd.ShelterId);
                Shelters.AddFuel(shelter, cmd.FuelItemId, Inventory, EventBus);
                PublishSnapshots();
            });
            Commands.Register<LightStoveCommand>(cmd =>
            {
                var shelter = FindShelter(cmd.ShelterId);
                if (shelter != null && shelter.RemainingFuelMinutes <= 0f)
                {
                    string[] priority = { "fuel_twig", "fuel_cardboard", "fuel_furniture_wood", "fuel_stump_log", "fuel_coal_cinder" };
                    foreach (string fid in priority)
                    {
                        if (Inventory.HasItem(fid, 1))
                        {
                            Shelters.AddFuel(shelter, fid, Inventory, EventBus);
                            break;
                        }
                    }
                }
                PublishSnapshots();
            });
            Commands.Register<DryCoatCommand>(cmd => ExecuteDryCoat(cmd.ShelterId, cmd.Minutes));
            Commands.Register<StartSleepCommand>(cmd => ExecuteStartSleep(cmd.ShelterId, cmd.Hours));
            Commands.Register<StopSleepCommand>(_ =>
            {
                Survival.SleepRemainingMinutes = 0;
                Player.IsSleeping = false;
                Clock.SetTimeScale(1f);
                PublishSnapshots();
            });
            Commands.Register<InteractNodeCommand>(cmd => ExecuteInteractNode(cmd.NodeId, cmd.HeavyAction));
            Commands.Register<UpgradeShelterCommand>(cmd =>
            {
                var shelter = FindShelter(cmd.ShelterId);
                Shelters.UpgradePart(shelter, cmd.PartType, Inventory, Clock, EventBus);
                PublishSnapshots();
            });
            Commands.Register<SellScrapCommand>(cmd =>
            {
                Economy.SellScrapSlot(cmd.SlotIndex, cmd.Count, Inventory, Survival, Weather.Current, EventBus);
                PublishSnapshots();
            });
            Commands.Register<SellAllScrapCommand>(_ =>
            {
                Economy.SellAllScraps(Inventory, Survival, Weather.Current, EventBus);
                PublishSnapshots();
            });
            Commands.Register<BuyShopItemCommand>(cmd =>
            {
                Economy.BuyItem(cmd.ShopId, cmd.ItemId, cmd.Count, Inventory, Survival, Player, Weather.Current, EventBus);
                PublishSnapshots();
            });
            Commands.Register<TravelZoneCommand>(cmd => ExecuteTravelZone(cmd.TargetZone, cmd.TargetFloor));
            Commands.Register<ResolveStoryChoiceCommand>(cmd =>
            {
                Events.ResolveChoice(cmd.EventId, cmd.OptionId, Clock.CurrentTime, Survival, Inventory, AiEcosystem, Journal, EventBus);
                PublishSnapshots();
            });
            Commands.Register<FeedStrayDogCommand>(cmd =>
            {
                AiEcosystem.FeedStrayDog(cmd.NpcId, Inventory, Survival, EventBus);
                PublishSnapshots();
            });
            Commands.Register<SwingAxeCombatCommand>(cmd =>
            {
                AiEcosystem.SwingAxeCombat(Survival, Player, cmd.HeavySwing, EventBus);
                PublishSnapshots();
            });
            Commands.Register<FeedLaoLangCommand>(_ => ExecuteFeedLaoLang());
            Commands.Register<TransferStorageCommand>(cmd => ExecuteTransferStorage(cmd));
        }

        public GameActionResult ExecuteConsumeItem(int slotIndex)
        {
            var slot = Inventory.GetSlot(slotIndex);
            if (slot == null || !Configs.Tables.Items.TryGetValue(slot.ItemId, out var cfg))
                return new GameActionResult(false, "物品不存在。");

            if (cfg.Category == ItemCategory.Med)
            {
                if (Illnesses.ApplyMedicine(Survival, cfg.Id, EventBus, out string medMsg))
                {
                    Inventory.RemoveAtSlot(slotIndex, 1);
                    PublishSnapshots();
                    return new GameActionResult(true, medMsg);
                }
                return new GameActionResult(false, medMsg);
            }

            if (cfg.Category != ItemCategory.Food)
                return new GameActionResult(false, $"{cfg.Name} 不能直接食用。");

            // Canned spam needs fire axe or knife if not already opened
            if (cfg.Id == "food_canned_spam" && Survival.HasFireAxe)
            {
                Survival.AxeDurability = Math.Max(0f, Survival.AxeDurability - 0.5f);
            }

            float absorbMult = Survival.HasIllness(IllnessType.Gastroenteritis) ? 0.5f : 1.0f;
            Survival.Hunger = Math.Min(Survival.MaxHunger, Survival.Hunger + cfg.HungerRestore * absorbMult);
            Survival.Sanity = Math.Min(Survival.MaxSanity, Survival.Sanity + cfg.SanityDelta);

            if (cfg.TempDelta > 0f)
            {
                Player.BodyTempC = Math.Min(37.2f, Player.BodyTempC + cfg.TempDelta * 0.45f);
                if (cfg.Id == "food_cheap_liquor")
                {
                    // Alcohol false warmth followed by severe drop after 15 minutes
                    Survival.PendingAlcoholDrops.Add(new AlcoholDropEntry { TriggerInMinutes = 15, BodyTempDropC = 2.0f });
                    EventBus.Publish(new ToastNotificationEvent("烈酒下肚一阵燥热（15分钟后血管扩张将加速失温！）", isWarning: true));
                }
                else if (cfg.TempDelta >= 0.8f)
                {
                    Survival.WarmFoodBuffMinutes = Math.Max(Survival.WarmFoodBuffMinutes, 15);
                }
            }
            else if (cfg.TempDelta < 0f)
            {
                Player.BodyTempC = Math.Max(26.0f, Player.BodyTempC + cfg.TempDelta);
            }

            if (cfg.Id == "food_trash_leftovers" || slot.Spoilage > 0.40f)
            {
                Survival.Decency = Math.Max(0f, Survival.Decency - 4f);
                Illnesses.TryTriggerGastroenteritis(Survival, Math.Max(0.45f, slot.Spoilage), EventBus);
            }

            Inventory.RemoveAtSlot(slotIndex, 1);
            if (cfg.Id == "food_water")
            {
                Inventory.AddItem("scrap_plastic_bottle", 1);
            }

            Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
            PublishSnapshots();
            return new GameActionResult(true, $"食用了 {cfg.Name}。");
        }

        public GameActionResult ExecuteDisassembleItem(int slotIndex)
        {
            var slot = Inventory.GetSlot(slotIndex);
            if (slot == null || !Configs.Tables.Items.TryGetValue(slot.ItemId, out var cfg))
                return new GameActionResult(false, "无效物品。");
            if (cfg.DisassembleTo == null || cfg.DisassembleTo.Count == 0)
                return new GameActionResult(false, $"{cfg.Name} 无法拆解。");

            Inventory.RemoveAtSlot(slotIndex, 1);
            foreach (var prod in cfg.DisassembleTo)
            {
                Inventory.AddItem(prod.Id, prod.Count);
            }
            PublishSnapshots();
            return new GameActionResult(true, $"拆解了 {cfg.Name}。");
        }

        public GameActionResult ExecuteCraftRecipe(string recipeId, string shelterId = "")
        {
            if (!Configs.Tables.Recipes.TryGetValue(recipeId, out var recipe))
                return new GameActionResult(false, "未知配方。");

            ShelterState activeShelter = string.IsNullOrEmpty(shelterId) ? FindNearestLitShelter() : FindShelter(shelterId);
            if (recipe.RequiresFire && (activeShelter == null || !activeShelter.IsFireLit))
                return new GameActionResult(false, "必须在燃烧的火堆或油桶炉旁才能烹煮！");
            if (recipe.RequiresIronPot && !Survival.HasIronPot && !Inventory.HasItem("mat_iron_pot", 1))
                return new GameActionResult(false, "缺少豁口旧铁盆，无法煮面烧水！");

            foreach (var ing in recipe.Ingredients)
            {
                if (!Inventory.HasItem(ing.Id, ing.Count))
                {
                    string n = Configs.Tables.Items.TryGetValue(ing.Id, out var c) ? c.Name : ing.Id;
                    return new GameActionResult(false, $"缺少材料：{n} ×{ing.Count}");
                }
            }

            foreach (var ing in recipe.Ingredients)
            {
                Inventory.RemoveItem(ing.Id, ing.Count);
            }

            if (!string.IsNullOrEmpty(recipe.OutputItemId) && recipe.OutputCount > 0)
            {
                Inventory.AddItem(recipe.OutputItemId, recipe.OutputCount);
            }

            switch (recipe.EffectTag)
            {
                case "UnlockWireHook":
                    Survival.HasWireHook = true;
                    break;
                case "CoatNewspaperLining":
                    Survival.CoatLiningInstalled = true;
                    Survival.CoatLiningIsNewspaper = true;
                    Player.CoatWindproof = Math.Min(0.80f, Player.CoatWindproof + 0.15f);
                    break;
                case "CoatCottonLining":
                    Survival.CoatLiningInstalled = true;
                    Survival.CoatLiningIsNewspaper = false;
                    Player.CoatWindproof = 0.80f;
                    break;
                case "ExpandBackpack16":
                    Inventory.SetCapacity(16, true);
                    break;
                case "SharpenFireAxe":
                    Survival.AxeDurability = Math.Min(100f, Survival.AxeDurability + 40f);
                    Survival.AxeSharpness = Math.Min(1.35f, Survival.AxeSharpness + 0.12f);
                    break;
                case "CookNoodles":
                    Events.HasCookedHotFoodOnce = true;
                    break;
            }

            if (recipe.RequiresFire)
            {
                EventBus.Publish(new AudioCueEvent(AudioCueId.CookBoil));
            }

            StepMinutes(recipe.MinutesCost);
            EventBus.Publish(new ToastNotificationEvent($"制作完成：{recipe.Name}"));
            PublishSnapshots();
            return new GameActionResult(true, recipe.Name);
        }

        public GameActionResult ExecuteDryCoat(string shelterId, int minutes)
        {
            var shelter = FindShelter(shelterId) ?? FindNearestLitShelter();
            if (shelter == null || !shelter.IsFireLit)
                return new GameActionResult(false, "需要靠近燃烧中的火堆才能烤干军大衣。");

            int step = Math.Max(5, Math.Min(120, minutes));
            StepMinutes(step);
            Player.CoatWetness = Math.Max(0f, Player.CoatWetness - step * 0.015f);
            Survival.Decency = Math.Min(100f, Survival.Decency + 12f);
            Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
            PublishSnapshots();
            return new GameActionResult(true, $"烤火 {step} 分钟，大衣湿度降至 {Player.CoatWetness * 100f:F0}%。");
        }

        public GameActionResult ExecuteStartSleep(string shelterId, int hours)
        {
            var shelter = FindShelter(shelterId);
            if (shelter == null)
                return new GameActionResult(false, "未找到可用的休息点。");

            Survival.ActiveSleepShelterId = shelter.ShelterId;
            Survival.SleepRemainingMinutes = Math.Max(60, hours * 60);
            Player.IsSleeping = true;
            Player.IsIndoors = shelter.IsIndoors;
            Player.ShelterWindBlock = shelter.WindBlockBonus;
            Player.SleepingBedding = shelter.GetBeddingTier();
            Player.IsBeddingWet = shelter.SleepingTier == 1 && !shelter.IsIndoors && Weather.Current.WetnessRatePerMin > 0f;
            Clock.SetTimeScale(6f);

            EventBus.Publish(new ToastNotificationEvent($"开始在【{shelter.DisplayName}】睡眠（6× 加速，低温/饥饿/警戒响起将自动惊醒）…"));
            PublishSnapshots();
            return new GameActionResult(true, "开始睡眠");
        }

        public GameActionResult ExecuteInteractNode(string nodeId, bool heavyAction)
        {
            if (!World.Nodes.TryGetValue(nodeId, out var node))
                return new GameActionResult(false, "目标不存在。");

            if (node.Kind == WorldNodeKind.ZonePortal)
            {
                ExecuteTravelZone(node.PortalTargetZone, node.PortalTargetFloor);
                return new GameActionResult(true, $"前往 {node.DisplayName}");
            }

            if (node.Kind == WorldNodeKind.TreeBranchPile || node.Kind == WorldNodeKind.TreeStump || node.Kind == WorldNodeKind.WoodFurniture)
            {
                if (node.Kind != WorldNodeKind.TreeBranchPile && (!Survival.HasFireAxe || Survival.AxeDurability <= 0f))
                    return new GameActionResult(false, "需要可用的消防斧才能劈砍树桩或拆解家具！");
                if (Survival.Stamina < 18f)
                    return new GameActionResult(false, "体力不足，无法挥斧！");

                float power = heavyAction ? 1.5f : 1.0f;
                var chop = node.ApplyChop(Survival.AxeSharpness, power);
                Survival.Stamina = Math.Max(0f, Survival.Stamina - chop.StaminaCost);
                Survival.Hunger = Math.Max(0f, Survival.Hunger - 3.5f);
                if (node.Kind != WorldNodeKind.TreeBranchPile)
                {
                    Survival.AxeDurability = Math.Max(0f, Survival.AxeDurability - 1.2f);
                }

                EventBus.Publish(new AudioCueEvent(AudioCueId.AxeChopWood));
                StepMinutes(8);

                if (chop.Completed)
                {
                    GiveLoot(chop.DroppedItems, $"采集完成：{node.DisplayName}");
                    if (Survival.IsEndlessMode && node.Kind == WorldNodeKind.TreeBranchPile)
                        node.RespawnAtMinute = Clock.CurrentTime.TotalMinutesElapsed + 2880;
                }
                else
                {
                    EventBus.Publish(new ToastNotificationEvent($"劈砍 {node.DisplayName}（剩余耐久 {node.Health:F0}%）"));
                }
                PublishSnapshots();
                return new GameActionResult(true, "采集交互完成");
            }

            if ((node.Kind == WorldNodeKind.RollingShutter || node.Kind == WorldNodeKind.ZooIronGate) && node.IsLocked)
            {
                if (!Survival.HasFireAxe || Survival.AxeDurability <= 0f)
                    return new GameActionResult(false, "需要消防斧强行破拆！");
                if (Survival.Stamina < 30f)
                    return new GameActionResult(false, "体力不足 30，无法强拆铁门！");

                float power = heavyAction ? 65f : 38f;
                var progress = node.ApplyBreach(power * Survival.AxeSharpness);
                Survival.Stamina = Math.Max(0f, Survival.Stamina - 35f);
                Survival.Hunger = Math.Max(0f, Survival.Hunger - 6.0f);
                Survival.AxeDurability = Math.Max(0f, Survival.AxeDurability - 4.0f);

                EventBus.Publish(new AudioCueEvent(AudioCueId.AxeBreachMetal));
                var noiseEvt = new NoiseEmittedEvent(node.Zone, node.Position, progress.NoiseEmittedMeters, node.NodeId);
                EventBus.Publish(noiseEvt);
                AiEcosystem.OnNoiseEmitted(noiseEvt, EventBus);
                StepMinutes(12);

                if (progress.Breached)
                {
                    GiveLoot(node.LootItems, $"破拆成功：{node.DisplayName}");
                    if (!string.IsNullOrEmpty(node.MemoryItemId))
                    {
                        Survival.CollectedMemoryIds.Add(node.MemoryItemId);
                    }
                }
                else
                {
                    EventBus.Publish(new ToastNotificationEvent($"破拆声响彻 28 米！进度 {progress.ProgressNormalized * 100f:F0}%", isWarning: true));
                }
                PublishSnapshots();
                return new GameActionResult(true, "破拆操作完成");
            }

            if (node.Kind == WorldNodeKind.GlassShards)
            {
                if (!Survival.LightActive)
                {
                    Illnesses.TriggerLaceration(Survival, "黑暗中踩碎玻璃", EventBus);
                    EventBus.Publish(new AudioCueEvent(AudioCueId.GlassStep));
                }
                else
                {
                    EventBus.Publish(new ToastNotificationEvent("借着灯光小心绕过了地上的碎玻璃。"));
                }
                var noise = new NoiseEmittedEvent(node.Zone, node.Position, 16f, "GlassShards");
                EventBus.Publish(noise);
                AiEcosystem.OnNoiseEmitted(noise, EventBus);
                PublishSnapshots();
                return new GameActionResult(true, "经过碎玻璃");
            }

            if (node.Kind == WorldNodeKind.RadioProp)
            {
                Survival.HasRadio = true;
                node.IsDepleted = true;
                Inventory.AddItem("tool_radio", 1);
                EventBus.Publish(new AudioCueEvent(AudioCueId.RadioStatic));
                EventBus.Publish(new ToastNotificationEvent("拾取了二手半导体收音机！每晚20:00自动接收灰港广播并安抚孤寂。"));
                PublishSnapshots();
                return new GameActionResult(true, "拾取收音机");
            }

            // Lootable containers, clues, legacy corpses
            bool hasHook = Survival.HasWireHook || Inventory.HasItem("tool_wire_hook", 1);
            var loot = node.Open(hasHook);
            if (loot.Count == 0)
            {
                return new GameActionResult(false, "这里面已经被翻空了。");
            }

            if (node.Kind == WorldNodeKind.TrashBin && !hasHook)
            {
                Survival.Decency = Math.Max(0f, Survival.Decency - 3f);
            }
            if (!string.IsNullOrEmpty(node.MemoryItemId))
            {
                Survival.CollectedMemoryIds.Add(node.MemoryItemId);
                Journal.TryAddEntry($"mem_{node.MemoryItemId}", Clock.CurrentTime, $"记忆拼图：{node.DisplayName}",
                    "旧物件上的灰尘抹掉后，过去那些不愿回想的片段又清晰了一点。", Survival.Sanity, EventBus);
            }
            if (node.Kind == WorldNodeKind.TrashBin || node.Kind == WorldNodeKind.CoalPile)
            {
                node.RespawnAtMinute = Clock.CurrentTime.TotalMinutesElapsed + (Survival.IsEndlessMode ? 2880 : 1440);
            }

            GiveLoot(loot, $"搜刮 {node.DisplayName}");
            StepMinutes(hasHook ? 4 : 6);
            PublishSnapshots();
            return new GameActionResult(true, "搜刮完成");
        }

        private void GiveLoot(IReadOnlyList<ItemStack> stacks, string prefix)
        {
            var names = new List<string>();
            for (int i = 0; i < stacks.Count; i++)
            {
                var s = stacks[i];
                int added = Inventory.AddItem(s.ItemId, s.Count);
                if (added > 0 && Configs.Tables.Items.TryGetValue(s.ItemId, out var cfg))
                {
                    names.Add($"{cfg.Name}×{added}");
                }
            }
            string summary = names.Count > 0 ? string.Join("、", names) : "背包已满未能拾取";
            EventBus.Publish(new ToastNotificationEvent($"{prefix}：{summary}"));
        }

        public void ExecuteTravelZone(ZoneId targetZone, int targetFloor = 0)
        {
            var prev = Survival.CurrentZone;
            Survival.CurrentZone = targetZone;
            Survival.CurrentFloor = targetFloor;
            Survival.IsBegging = false;
            Survival.SleepRemainingMinutes = 0;
            Player.IsSleeping = false;
            Player.Position = new Vector2D(0f, 0f);

            // Zone environment rules (docs/04 Section 2.1)
            Player.IsIndoors = targetZone == ZoneId.AbandonedMall;
            Survival.IsIndoorsDarkness = targetZone == ZoneId.AbandonedMall;
            Player.ShelterWindBlock = targetZone == ZoneId.AbandonedMall ? 1.0f : 0f;

            Shelters.SyncHeatSources(World, targetZone, targetFloor, HeatSources);
            StepMinutes(10); // realistic walking transit time
            EventBus.Publish(new ZoneChangedEvent(prev, targetZone, targetFloor));

            if (targetZone == ZoneId.AbandonedMall)
            {
                EventBus.Publish(new ToastNotificationEvent("踏入【废弃商场】：伸手不见五指，请按 [F] 打开随身照明并提防碎玻璃！", isWarning: true));
            }
            else if (targetZone == ZoneId.AbandonedPark)
            {
                EventBus.Publish(new ToastNotificationEvent("踏入【废弃游乐场】：寒风吹过摩天轮铁架，意志值持续受压…", isWarning: true));
            }
            PublishSnapshots();
        }

        public GameActionResult ExecuteFeedLaoLang()
        {
            if (AiEcosystem.LaoLangStatus != LaoLangState.Dependent && AiEcosystem.LaoLangStatus != LaoLangState.Mutual)
                return new GameActionResult(false, "老狼目前不在身边。");
            if (AiEcosystem.LaoLangFedToday)
                return new GameActionResult(false, "今天已经分过吃食给老狼了。");

            string[] foods = { "food_noodles_vinegar", "food_steamed_bun", "food_bakery_bread", "food_canned_spam", "food_convenience_ramen" };
            string chosen = null;
            foreach (string id in foods)
            {
                if (Inventory.HasItem(id, 1))
                {
                    chosen = id;
                    break;
                }
            }
            if (chosen == null)
                return new GameActionResult(false, "身上没有可分给老狼的食物。");

            Inventory.RemoveItem(chosen, 1);
            AiEcosystem.LaoLangFedToday = true;
            AiEcosystem.LaoLangTrust = Math.Min(100, AiEcosystem.LaoLangTrust + 15);
            AiEcosystem.LaoLangStatus = LaoLangState.Mutual;
            Survival.Humanity = Math.Min(100f, Survival.Humanity + 4f);
            Survival.Sanity = Math.Min(100f, Survival.Sanity + 6f);
            EventBus.Publish(new ToastNotificationEvent("你和老狼分吃了食物，破屋里难得有了点人气。"));
            PublishSnapshots();
            return new GameActionResult(true, "已分食给老狼。");
        }

        private void ExecuteTransferStorage(TransferStorageCommand cmd)
        {
            var shelter = FindShelter(cmd.ShelterId);
            if (shelter == null || !shelter.HasStorageBox) return;

            if (cmd.DepositToStorage)
            {
                var slot = Inventory.GetSlot(cmd.InventorySlotIndex);
                if (slot == null) return;
                shelter.StorageItems.Add(new InventoryItemEntry
                {
                    ItemId = slot.ItemId,
                    Count = slot.Count,
                    Spoilage = slot.Spoilage,
                    RemainingShelfDays = slot.RemainingShelfDays
                });
                Inventory.RemoveAtSlot(cmd.InventorySlotIndex, slot.Count);
            }
            else if (cmd.StorageIndex >= 0 && cmd.StorageIndex < shelter.StorageItems.Count)
            {
                var stored = shelter.StorageItems[cmd.StorageIndex];
                int added = Inventory.AddItem(stored.ItemId, stored.Count, stored.Spoilage);
                if (added > 0)
                {
                    stored.Count -= added;
                    if (stored.Count <= 0) shelter.StorageItems.RemoveAt(cmd.StorageIndex);
                }
            }
            PublishSnapshots();
        }

        public ShelterState FindShelter(string shelterId)
        {
            if (string.IsNullOrEmpty(shelterId)) return null;
            World.Shelters.TryGetValue(shelterId, out var s);
            return s;
        }

        public ShelterState FindNearestShelter(float maxDistMeters = 5.0f)
        {
            ShelterState best = null;
            float bestD = maxDistMeters;
            foreach (var s in World.GetSheltersInZone(Survival.CurrentZone))
            {
                if (s.FloorIndex != Survival.CurrentFloor) continue;
                float d = Vector2D.Distance(Player.Position, s.Position);
                if (d <= bestD)
                {
                    bestD = d;
                    best = s;
                }
            }
            return best;
        }

        public ShelterState FindNearestLitShelter()
        {
            foreach (var s in World.GetSheltersInZone(Survival.CurrentZone))
            {
                if (s.FloorIndex == Survival.CurrentFloor && s.IsFireLit
                    && Vector2D.Distance(Player.Position, s.Position) <= 5.0f)
                    return s;
            }
            return null;
        }

        public int StepRealSeconds(float deltaRealSeconds)
        {
            if (!Survival.IsAlive || Survival.ReachedEnding != EndingType.None || Events.ActivePrompt != null)
                return 0;

            int ticks = Clock.AccumulateRealSeconds(deltaRealSeconds);
            if (ticks > 0)
            {
                StepMinutes(ticks);
            }
            return ticks;
        }

        public void StepMinutes(int minutes)
        {
            if (minutes <= 0 || !Survival.IsAlive) return;

            for (int i = 0; i < minutes; i++)
            {
                if (!Survival.IsAlive) break;

                // Update dynamic shelter proximity for player indoors/windblock when near claimed shelter
                UpdatePlayerShelterContext();

                var time = Clock.AdvanceOneMinute();
                var weather = Weather.Step(time);

                // Step off-zone & active shelters first so heat & smoke are current
                Shelters.StepOffZoneAndActiveSheltersOneMinute(World, time, weather, Difficulty, EventBus);

                var thermal = Thermal.StepOneMinute(Player, weather);
                Inventory.StepSpoilageOneMinute(weather.AmbientTempC);
                Illnesses.StepOneMinute(Survival, thermal, EventBus);
                Metabolism.StepOneMinute(
                    Survival, Player, thermal, weather, Inventory,
                    hasLaoLangCompanion: AiEcosystem.LaoLangStatus == LaoLangState.Dependent || AiEcosystem.LaoLangStatus == LaoLangState.Mutual,
                    hasTrustedDog: AiEcosystem.HasTrustedDog,
                    EventBus);

                Economy.StepBeggingOneMinute(Survival, Player, time, weather, EventBus);
                AiEcosystem.StepOneMinute(Survival, Player, thermal, weather, Inventory, World, time, EventBus);
                Events.EvaluateOneMinute(time, weather, Survival, Player, Inventory, AiEcosystem, Journal, EventBus);

                CheckSleepInterruptions(thermal);

                if (!Survival.IsAlive && Survival.ReachedEnding == EndingType.None)
                {
                    EventDirector.EvaluateDay46Ending(time, Survival, EventBus);
                }

                EventBus.Publish(new TickAdvancedEvent(time));
                EventBus.Publish(new WeatherChangedEvent(weather));
                EventBus.Publish(new ThermalStateChangedEvent(thermal));
                PublishSnapshots();

                Survival.IsMovingThisMinute = false;
            }
        }

        private void UpdatePlayerShelterContext()
        {
            var near = FindNearestShelter(3.6f);
            if (near != null)
            {
                Player.IsIndoors = near.IsIndoors || near.WindbreakTier >= 2 || Survival.CurrentZone == ZoneId.AbandonedMall;
                Player.ShelterWindBlock = near.WindBlockBonus;
                Player.SleepingBedding = near.GetBeddingTier();
            }
            else if (Survival.CurrentZone == ZoneId.AbandonedMall)
            {
                Player.IsIndoors = true;
                Player.ShelterWindBlock = 1.0f;
            }
            else
            {
                Player.IsIndoors = false;
                Player.ShelterWindBlock = Survival.CurrentZone == ZoneId.UnfinishedBuilding ? 0.25f : 0f;
            }
        }

        private void CheckSleepInterruptions(ThermalSnapshot thermal)
        {
            if (Survival.SleepRemainingMinutes <= 0) return;

            Survival.SleepRemainingMinutes--;
            if (Survival.SleepRemainingMinutes <= 0)
            {
                Player.IsSleeping = false;
                Clock.SetTimeScale(1f);
                EventBus.Publish(new ToastNotificationEvent("睡醒了，天色微动，检查一下炭火与行囊。"));
                return;
            }

            if (thermal.Stage >= HypothermiaStage.HypothermiaI)
            {
                InterruptSleep("低温刺骨惊醒：体温跌破 35℃！");
            }
            else if (Survival.Hunger <= 12f)
            {
                InterruptSleep("饥饿胃痛惊醒：必须立刻找点吃的！");
            }
            else
            {
                var shelter = FindShelter(Survival.ActiveSleepShelterId);
                if (shelter != null && shelter.HasAlertBell)
                {
                    foreach (var a in AiEcosystem.Actors)
                    {
                        if (!a.IsDefeated && a.Kind == NpcKind.Thug && a.Zone == shelter.Zone
                            && Vector2D.Distance(a.Position, shelter.Position) < 8f)
                        {
                            EventBus.Publish(new AudioCueEvent(AudioCueId.AlertBellRing));
                            InterruptSleep("易拉罐拉线警戒器叮当作响，门口有人靠近！");
                            break;
                        }
                    }
                }
            }
        }

        private void InterruptSleep(string reason)
        {
            Survival.SleepRemainingMinutes = 0;
            Player.IsSleeping = false;
            Clock.SetTimeScale(1f);
            EventBus.Publish(new SleepInterruptedEvent(reason));
            EventBus.Publish(new ToastNotificationEvent(reason, isWarning: true));
        }

        public SurvivalSnapshot BuildSurvivalSnapshot()
        {
            return new SurvivalSnapshot(
                Survival.Health,
                Survival.EffectiveMaxHealth,
                Survival.Stamina,
                Survival.MaxStamina,
                Survival.Hunger,
                Survival.MaxHunger,
                Survival.Sanity,
                Survival.MaxSanity,
                Survival.Decency,
                Survival.Humanity,
                Survival.CashYuan,
                Inventory.GetTotalWeightKg(),
                Inventory.BaseMaxCarryWeightKg,
                Survival.IsBegging,
                Player.IsSleeping,
                Survival.IsCrouching,
                Survival.IsAlive,
                Survival.CurrentZone,
                Survival.CurrentFloor,
                MetabolismAndSanitySimulator.ComputeMoveSpeedMultiplier(Survival, Thermal.Current, Inventory, Weather.Current),
                Survival.HasIllness(IllnessType.Laceration),
                Survival.Illnesses.Count > 0,
                Survival.Sanity < 25f);
        }

        public void PublishSnapshots()
        {
            EventBus.Publish(new SurvivalStateChangedEvent(BuildSurvivalSnapshot()));
            EventBus.Publish(new InventoryChangedEvent(Inventory.SlotCapacity, Inventory.GetTotalWeightKg()));
        }

        public void EnterEndlessSandboxMode()
        {
            Survival.IsEndlessMode = true;
            Survival.ReachedEnding = EndingType.None;
            PublishSnapshots();
            EventBus.Publish(new ToastNotificationEvent("已进入【无尽寒冬沙盒】：每 15 天循环暴雪寒潮，废墟资源逐步再生。"));
        }
    }
}
