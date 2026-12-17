using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Iso.Core.WorldGen;

namespace ConcreteWinter.Iso.Core
{
    public sealed class IsoActionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string SoundKey { get; set; } = string.Empty;

        public static IsoActionResult Fail(string message)
        {
            return new IsoActionResult { Success = false, Message = message };
        }

        public static IsoActionResult Ok(string message, string soundKey = "")
        {
            return new IsoActionResult { Success = true, Message = message, SoundKey = soundKey };
        }
    }

    /// <summary>
    /// Pure-C# vertical-slice simulation. It composes the existing survival rules
    /// (weather, thermal, metabolism, inventory) around the new continuous tile world.
    /// No Unity types are used here, so the whole loop can be unit-tested headlessly.
    /// </summary>
    public sealed partial class IsoGameSession : IDisposable
    {
        public ConfigTables Configs { get; }
        public IReadOnlyDifficultyProvider Difficulty { get; }
        public IsoRunConfig RunConfig { get; }
        public IsoWorldBundle WorldBundle { get; }
        public IReadOnlyList<IsoMapLandmark> Landmarks => WorldBundle.Landmarks;
        public IReadOnlyList<IsoFloorRegistration> FloorRegistrations => WorldBundle.Floors;
        public IsoWorld World { get; private set; }
        public GameClock Clock { get; }
        public WeatherSimulator Weather { get; }
        public PlayerThermalState Player { get; }
        public PlayerSurvivalState Survival { get; }
        public InventorySystem Inventory { get; }
        public ThermalSimulator Thermal { get; }
        public HeatSourceRegistry HeatSources { get; }
        public MetabolismAndSanitySimulator Metabolism { get; }
        public IllnessResolver Illnesses { get; }
        public JournalSystem Journal { get; }
        public EventDirector Events { get; }
        public EconomyService Economy { get; }
        public AiEcosystemSimulator AiEcosystem { get; }
        public ShelterSimulator ShelterRules { get; }
        public IEventBus EventBus { get; }

        public float PlayerGridX { get; private set; }
        public float PlayerGridY { get; private set; }
        public bool HasRestedAtHome { get; private set; }
        public int NightsSurvived { get; private set; }
        public bool IsTitlePreview { get; }
        public bool IsDead => !Survival.IsAlive;

        public event Action<string, bool> Toast;
        public event Action StateChanged;
        public event Action<StoryEventPrompt> StoryEventTriggered;
        public event Action<EndingReachedEvent> EndingReached;
        public event Action<int> MorningArrived;

        public bool HasPendingStoryEvent => Events.ActivePrompt != null;
        public bool HasReachedEnding => Survival.ReachedEnding != EndingType.None;
        public bool IsInCombat => false;

        private readonly List<IsoStoveHeatSource> _stoveSources = new List<IsoStoveHeatSource>();
        public event Action<int> FloorChanged;
        private readonly Dictionary<string, IsoStoveHeatSource> _stoveByEntity = new Dictionary<string, IsoStoveHeatSource>(StringComparer.Ordinal);
        private int _lastMorningAutosaveDay = 1;
        private readonly IDisposable _toastSub;
        private readonly IDisposable _storySub;
        private readonly IDisposable _endingSub;
        private readonly IDisposable _sleepSub;
        private int _dropCounter;
        private string _sleepInterruptionReason = string.Empty;

        private static readonly Dictionary<string, string> CookMap = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "food_bakery_bread", "food_warm_bread" },
            { "food_canned_spam", "food_hot_spam" },
            { "food_water", "food_boiled_water" },
            { "food_raw_noodles", "food_convenience_ramen" }
        };

        public IsoGameSession(ConfigTables configs, bool titlePreview = false)
            : this(configs, IsoRunConfig.CreateDefault(), titlePreview)
        {
        }

        public IsoGameSession(ConfigTables configs, IsoRunConfig runConfig, bool titlePreview = false)
        {
            Configs = configs ?? throw new ArgumentNullException(nameof(configs));
            IsTitlePreview = titlePreview;
            RunConfig = runConfig ?? IsoRunConfig.CreateDefault();
            Difficulty = new StaticDifficultyProvider(RunConfig.Difficulty ?? new DifficultyProfile());

            WorldBundle = IsoSliceWorldBuilder.BuildSandbox(RunConfig.WorldSeed);
            var groundWorld = WorldBundle.GroundWorld;
            World = groundWorld;
            Clock = new GameClock(Math.Max(1, RunConfig.StartDay),
                titlePreview ? IsoSliceWorldBuilder.TitleMinuteOfDay : RunConfig.StartMinuteOfDay);
            _lastMorningAutosaveDay = Clock.Day;
            Weather = new WeatherSimulator(Configs, Difficulty);
            HeatSources = new HeatSourceRegistry();
            Thermal = new ThermalSimulator(Difficulty, HeatSources);
            Player = new PlayerThermalState
            {
                BodyTempC = 36.8f,
                IsWearingMask = true,
                CoatWindproof = 0.45f,
                CoatWetness = 0.08f
            };
            Survival = new PlayerSurvivalState
            {
                CurrentZone = ZoneId.BridgeHub,
                CurrentFloor = 0,
                HasFireAxe = true,
                HasIronPot = true,
                IsAlive = true,
                IsEndlessMode = RunConfig.EndlessMode
            };
            Inventory = new InventorySystem(Configs);
            Metabolism = new MetabolismAndSanitySimulator(Difficulty);
            Illnesses = new IllnessResolver(Difficulty, RunConfig.WorldSeed);
            Journal = new JournalSystem();
            Events = new EventDirector();
            Economy = new EconomyService(Configs, Difficulty, RunConfig.WorldSeed);
            AiEcosystem = new AiEcosystemSimulator(Difficulty, RunConfig.WorldSeed);
            ShelterRules = new ShelterSimulator(Configs);
            EventBus = new InMemoryEventBus();
            _toastSub = EventBus.Subscribe<ToastNotificationEvent>(e => Notify(e.Message, e.IsWarning));
            _storySub = EventBus.Subscribe<StoryEventTriggeredEvent>(e => StoryEventTriggered?.Invoke(e.Prompt));
            _endingSub = EventBus.Subscribe<EndingReachedEvent>(e => EndingReached?.Invoke(e));
            _sleepSub = EventBus.Subscribe<SleepInterruptedEvent>(e => _sleepInterruptionReason = e.Reason);

            SeedStarterInventory();
            for (int i = 0; i < WorldBundle.Floors.Count; i++)
            {
                var floor = WorldBundle.Floors[i];
                RegisterFloor(floor.FloorId, floor.FloorIndex, floor.World);
            }
            RebindActiveHeatSources();
            ConfigureAiForWorld();
            RegisterIsoShelters();

            PlayerGridX = IsoSliceWorldBuilder.StartGridX;
            PlayerGridY = IsoSliceWorldBuilder.StartGridY;
            Player.Position = new Vector2D(PlayerGridX, PlayerGridY);
            UpdateEnvironmentContext();

            Weather.Step(Clock.CurrentTime);
            Thermal.EvaluateSnapshotOnly(Player, Weather.Current);

            if (titlePreview)
            {
                var fire = World.FindEntity("home_fire");
                if (fire?.Stove != null)
                {
                    fire.Stove.IsLit = true;
                    fire.Stove.FuelMinutes = 80f;
                    fire.Stove.LastFuelHeatBonusC = 24f;
                }
                // The preview world is a still vignette; stand cleanly beside the stove.
                PlayerGridX = IsoSliceWorldBuilder.StartGridX;
                PlayerGridY = IsoSliceWorldBuilder.StartGridY;
                Player.Position = new Vector2D(PlayerGridX, PlayerGridY);
            }

            DiscoverAround(IsoSliceWorldBuilder.StartGridX, IsoSliceWorldBuilder.StartGridY, 5);
        }

        private void SeedStarterInventory()
        {
            Inventory.AddItem("tool_fire_axe", 1);
            Inventory.AddItem("tool_lighter", 1);
            Inventory.AddItem("fuel_twig", 4);
            Inventory.AddItem("food_steamed_bun", 2);
            Inventory.AddItem("food_water", 1);
        }

        private void RegisterHeatSourcesForFloor(string floorId, IsoWorld floorWorld)
        {
            var list = new List<IsoStoveHeatSource>();
            for (int i = 0; i < floorWorld.Entities.Count; i++)
            {
                var e = floorWorld.Entities[i];
                if (e.Stove == null) continue;
                var source = new IsoStoveHeatSource(e.Id, new Vector2D(e.X, e.Y), e.Stove);
                list.Add(source);
                _stoveSources.Add(source);
                _stoveByEntity[e.Id] = source;
            }
            _stovesByFloorId[floorId] = list;
        }

        private void RebindActiveHeatSources()
        {
            for (int i = HeatSources.Sources.Count - 1; i >= 0; i--)
            {
                HeatSources.Unregister(HeatSources.Sources[i]);
            }
            if (_stovesByFloorId.TryGetValue(CurrentFloorId, out var floorStoves))
            {
                for (int i = 0; i < floorStoves.Count; i++)
                {
                    HeatSources.Register(floorStoves[i]);
                }
            }
        }

        public void UpdatePlayerPosition(float gridX, float gridY)
        {
            PlayerGridX = gridX;
            PlayerGridY = gridY;
            Player.Position = new Vector2D(gridX, gridY);
            UpdateEnvironmentContext();
            DiscoverAround(gridX, gridY, 3);
            CheckGlassHazard();
        }

        public void UpdateEnvironmentContext()
        {
            int cx = IsoWorld.RoundToCell(PlayerGridX);
            int cy = IsoWorld.RoundToCell(PlayerGridY);
            var building = World.GetBuildingAt(cx, cy);
            var area = World.GetAreaAt(cx, cy);
            bool underpass = building == null && (World.IsUnderpassAt(cx, cy) || area?.Id == "scrapyard");
            Player.IsIndoors = building != null;
            Player.ShelterWindBlock = building != null ? 1f : (underpass ? 0.72f : 0f);
            Survival.CurrentZone = ResolveZone(building, area);

            // Ground-floor shelter windbreaks and stoves do not apply to the upstairs clinic.
            for (int i = 0; Survival.CurrentFloor == 0 && i < _shelters.Count; i++)
            {
                var site = _shelters[i];
                if (site?.State == null || !site.State.IsClaimed) continue;
                float dx = site.State.Position.X - PlayerGridX;
                float dy = site.State.Position.Z - PlayerGridY;
                if (dx * dx + dy * dy > 4.0f * 4.0f) continue;
                Player.ShelterWindBlock = Math.Max(Player.ShelterWindBlock, site.State.WindBlockBonus);
                if (site.State.WindbreakTier >= 2 && !site.State.IsIndoors)
                {
                    // A level-2/3 windbreak is enough to count as a rough indoor space.
                    Player.IsIndoors = true;
                }
            }

            bool nearFire = false;
            if (_stovesByFloorId.TryGetValue(CurrentFloorId, out var floorStoves))
            {
                for (int i = 0; i < floorStoves.Count; i++)
                {
                    var src = floorStoves[i];
                    if (src.IsActive && src.GetHeatAtDistance((float)Math.Sqrt(
                            (src.Position.X - PlayerGridX) * (src.Position.X - PlayerGridX) +
                            (src.Position.Z - PlayerGridY) * (src.Position.Z - PlayerGridY))) >= 4f)
                    {
                        nearFire = true;
                        break;
                    }
                }
            }
            bool enclosed = building != null || (area != null && area.IsUnderpass);
            Survival.IsIndoorsDarkness = enclosed && !Weather.Current.IsDaylight && !nearFire;
        }

        private static ZoneId ResolveZone(IsoBuilding building, IsoArea area)
        {
            if (building != null)
            {
                switch (building.Id)
                {
                    case "store":
                    case "atm_kiosk":
                    case "pharmacy":
                    case "pharmacy_floor2":
                    case "closed_restaurant":
                    case "pawn_clinic_annex":
                    case "subway_shelter":
                    case "repair_shop":
                    case "sundry_shop":
                    case "hardware_warehouse":
                        return ZoneId.CommercialStreet;
                    case "gatehouse":
                    case "res_block_1":
                    case "res_block_2":
                    case "res_boiler_house":
                    case "bakery":
                    case "bakery_annex":
                    case "railway_flats":
                    case "railway_flats_f2":
                    case "res_market_office":
                        return ZoneId.OldResidential;
                    case "bus_garage":
                    case "forest_ranger_cabin":
                    case "forest_hunter_shed":
                    case "river_watch_shack":
                        return ZoneId.NorthWasteland;
                    case "unfinished_building":
                    case "unfinished_tower_f2":
                    case "unfinished_tower_f3":
                    case "unfinished_dorm":
                    case "unfinished_annex":
                        return ZoneId.UnfinishedBuilding;
                    case "abandoned_mall":
                    case "abandoned_mall_f2":
                        return ZoneId.AbandonedMall;
                    case "old_zoo":
                    case "zoo_keeper_house":
                    case "park_souvenir_house":
                    case "park_snack_house":
                        return ZoneId.AbandonedPark;
                    default:
                        return ZoneId.BridgeHub;
                }
            }

            if (area != null)
            {
                switch (area.Id)
                {
                    case "underpass":
                    case "scrapyard":
                    case "west_bungalows":
                    case "west_railyard":
                        return ZoneId.BridgeHub;
                    case "commercial_north":
                    case "commercial_south":
                    case "subway_plaza":
                        return ZoneId.CommercialStreet;
                    case "nw_residential":
                    case "nw_demolition":
                    case "railway_quarter":
                    case "bakery_alley":
                        return ZoneId.OldResidential;
                    case "east_unfinished_yard":
                        return ZoneId.UnfinishedBuilding;
                    case "east_mall_plaza":
                        return ZoneId.AbandonedMall;
                    case "abandoned_park":
                    case "old_zoo_grounds":
                        return ZoneId.AbandonedPark;
                    case "north_forest":
                    case "riverbank":
                        return ZoneId.NorthWasteland;
                    default:
                        return ZoneId.CommercialStreet;
                }
            }

            return ZoneId.BridgeHub;
        }

        public void Tick(float deltaRealSeconds)
        {
            if (IsDead || IsTitlePreview || HasPendingStoryEvent || HasReachedEnding) return;
            int ticks = Clock.AccumulateRealSeconds(deltaRealSeconds);
            for (int i = 0; i < ticks; i++)
            {
                StepMinute(sleeping: false);
                if (IsDead || HasPendingStoryEvent || HasReachedEnding) break;
            }
        }

        public void AdvanceMinutes(int minutes)
        {
            for (int i = 0; i < minutes && !IsDead && !HasPendingStoryEvent && !HasReachedEnding; i++) StepMinute(sleeping: false);
            NotifyChanged();
        }

        private void StepMinute(bool sleeping)
        {
            UpdateEnvironmentContext();
            bool wasMoving = Survival.IsMovingThisMinute;
            var time = Clock.AdvanceOneMinute();
            var weather = Weather.Step(time);

            StepStovesOneMinute();
            StepSmokeOneMinute();
            if (wasMoving && IsOverweight)
            {
                EmitNoise(4f, "overweight");
            }
            StepResourceNodesOneMinute();
            StepCoatOneMinute(weather);

            var thermal = Thermal.StepOneMinute(Player, weather);
            Inventory.StepSpoilageOneMinute(weather.AmbientTempC);
            Illnesses.StepOneMinute(Survival, thermal, EventBus);
            Metabolism.StepOneMinute(
                Survival, Player, thermal, weather, Inventory,
                hasLaoLangCompanion: AiEcosystem.LaoLangStatus == LaoLangState.Dependent || AiEcosystem.LaoLangStatus == LaoLangState.Mutual,
                hasTrustedDog: IsDogTrusted(),
                eventBus: EventBus);
            Economy.StepBeggingOneMinute(Survival, Player, time, weather, EventBus);
            if (Survival.CurrentFloor == 0) StepAiOneMinute(time);
            Events.EvaluateOneMinute(time, weather, Survival, Player, Inventory, AiEcosystem, Journal, EventBus);
            if (Survival.CurrentFloor == 0) SyncLaoLangPresence();

            if (Survival.Health <= 0f)
            {
                Survival.Health = 0f;
                Survival.IsAlive = false;
                if (string.IsNullOrEmpty(Survival.DeathReason)) Survival.DeathReason = "寒风带走了最后一点体温。";
                Notify("你倒在了灰港的雪里。", warning: true);
                if (Survival.ReachedEnding == EndingType.None)
                {
                    EventDirector.EvaluateDay46Ending(time, Survival, EventBus);
                }
            }
            else if (!IsTitlePreview && time.Day > _lastMorningAutosaveDay && time.MinuteOfDay >= 360)
            {
                _lastMorningAutosaveDay = time.Day;
                MorningArrived?.Invoke(time.Day);
            }
            Survival.IsMovingThisMinute = false;
        }

        private IsoEntity FindEntityAcrossFloors(string entityId, out IsoWorld ownerWorld)
        {
            ownerWorld = null;
            if (string.IsNullOrEmpty(entityId)) return null;
            foreach (var kv in _floorWorlds)
            {
                var e = kv.Value.FindEntity(entityId);
                if (e != null)
                {
                    ownerWorld = kv.Value;
                    return e;
                }
            }
            return null;
        }

        private void StepSmokeOneMinute()
        {
            for (int i = 0; i < _stoveSources.Count; i++)
            {
                var source = _stoveSources[i];
                if (source.State == null || !source.State.IsLit || source.State.SmokeLevel < 3) continue;
                var entity = FindEntityAcrossFloors(source.SourceId, out var ownerWorld);
                if (entity == null || ownerWorld == null) continue;
                var building = ownerWorld.GetBuildingAt(entity.X, entity.Y);
                var area = ownerWorld.GetAreaAt(entity.X, entity.Y);
                var zone = ResolveZone(building, area);
                var smoke = new SmokeEmittedEvent(zone, new Vector2D(entity.X, entity.Y), source.State.SmokeLevel);
                EventBus.Publish(smoke);
                AiEcosystem.OnSmokeEmitted(smoke, _aiWorld, EventBus);
            }
        }

        private void StepStovesOneMinute()
        {
            for (int i = 0; i < _stoveSources.Count; i++)
            {
                var source = _stoveSources[i];
                var state = source.State;
                if (state == null || !state.IsLit) continue;
                state.FuelMinutes = Math.Max(0f, state.FuelMinutes - 1f);
                if (state.FuelMinutes <= 0f)
                {
                    state.IsLit = false;
                    state.SmokeLevel = 0;
                    var entity = FindEntityAcrossFloors(source.SourceId, out _);
                    Notify($"{entity?.DisplayName ?? "火桶"}里的火熄了。", warning: true);
                }
            }
        }

        private bool IsDogTrusted()
        {
            for (int i = 0; i < World.Entities.Count; i++)
            {
                if (World.Entities[i].Dog != null && World.Entities[i].Dog.IsTrusted) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ actions

        public List<IsoActionOption> GetActions(IsoEntity entity)
        {
            var actions = new List<IsoActionOption>();
            if (entity == null || entity.Removed) return actions;

            if (entity.Stairs != null)
            {
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.UseStairs,
                    Label = entity.Stairs.Label,
                    ShortVerb = entity.Stairs.Label,
                    IsDefault = true,
                    Enabled = true,
                    Type = IsoActionType.Immediate,
                    SfxKey = "door_creak"
                });
                return actions;
            }

            if (entity.Node != null)
            {
                var nodeActions = GetNodeActions(entity);
                if (nodeActions.Count > 0) return nodeActions;
            }

            if (entity.Door != null)
            {
                if (entity.Door.IsOpen)
                {
                    bool playerInDoor = IsPlayerInCell(entity.Cells[0]);
                    actions.Add(new IsoActionOption
                    {
                        Id = IsoActionIds.Close,
                        Label = "关上门",
                        ShortVerb = "关门",
                        IsDefault = true,
                        Enabled = !playerInDoor,
                        DisabledReason = "你正站在门口。",
                        Type = IsoActionType.Immediate,
                        SfxKey = "door_close"
                    });
                }
                else if (entity.Door.IsLocked)
                {
                    string requiredTool = string.IsNullOrEmpty(entity.Door.RequiredItemId)
                        ? "tool_fire_axe"
                        : entity.Door.RequiredItemId;
                    bool hasTool = Inventory.HasItem(requiredTool, 1);
                    bool hasStamina = Survival.Stamina >= 15f;
                    string toolName = requiredTool == "tool_wire_hook" ? "铁丝钩" : "消防斧";
                    string noTool = string.IsNullOrEmpty(entity.Door.NoToolMessage)
                        ? "需要" + toolName + "。"
                        : entity.Door.NoToolMessage;
                    actions.Add(new IsoActionOption
                    {
                        Id = IsoActionIds.Breach,
                        Label = "用" + toolName + "撬开",
                        ShortVerb = "撬开",
                        IsDefault = true,
                        Enabled = entity.Door.Breakable && hasTool && hasStamina,
                        DisabledReason = !entity.Door.Breakable ? "这扇门撬不开。" : (!hasTool ? noTool : "体力不足。"),
                        Type = IsoActionType.Immediate,
                        SfxKey = "chop_metal"
                    });
                }
                else
                {
                    actions.Add(new IsoActionOption
                    {
                        Id = IsoActionIds.Open,
                        Label = "推开门",
                        ShortVerb = "开门",
                        IsDefault = true,
                        Enabled = true,
                        Type = IsoActionType.Immediate,
                        SfxKey = entity.Door.SoundOpen
                    });
                }
                return actions;
            }

            if (entity.Container != null)
            {
                if (entity.Shop != null)
                {
                    actions.Add(new IsoActionOption
                    {
                        Id = IsoActionIds.Trade,
                        Label = $"在{entity.Shop.DisplayName}交易",
                        ShortVerb = "交易",
                        Enabled = true,
                        Type = IsoActionType.OpenTrade,
                        SfxKey = "ui_confirm"
                    });
                }
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Search,
                    Label = entity.Container.Searched ? "再翻一遍" : "翻找",
                    ShortVerb = "翻找",
                    IsDefault = true,
                    Enabled = true,
                    Type = IsoActionType.OpenContainer,
                    SfxKey = "search_cloth"
                });
                return actions;
            }

            if (entity.Stove != null)
            {
                bool hasFuel = HasItemOfCategory(ItemCategory.Fuel);
                bool canIgnite = !entity.Stove.IsLit && entity.Stove.FuelMinutes > 0f;
                bool isLit = entity.Stove.IsLit;
                bool hasCookable = isLit && HasCookableFood();

                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.AddFuel,
                    Label = "添柴",
                    ShortVerb = "添柴",
                    IsDefault = !isLit && !canIgnite,
                    Enabled = hasFuel,
                    DisabledReason = "身上没有可燃物。",
                    Type = IsoActionType.OpenFuelPicker,
                    SfxKey = "ui_confirm"
                });
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Ignite,
                    Label = "点燃",
                    ShortVerb = "点火",
                    IsDefault = canIgnite,
                    Enabled = canIgnite,
                    DisabledReason = isLit ? "火已经烧起来了。" : "火桶里没有燃料。",
                    Type = IsoActionType.Immediate,
                    SfxKey = "fire_ignite"
                });
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Cook,
                    Label = "热点吃的",
                    ShortVerb = "热饭",
                    Enabled = hasCookable,
                    DisabledReason = isLit ? "背包里没有能加热的食物。" : "需要先生火。",
                    Type = IsoActionType.OpenCookPicker,
                    SfxKey = "cook"
                });
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Extinguish,
                    Label = "熄火",
                    ShortVerb = "熄火",
                    Enabled = isLit,
                    DisabledReason = "火没有点着。",
                    Type = IsoActionType.Immediate,
                    SfxKey = "fire_out"
                });
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.DryCoat,
                    Label = "烤干军大衣（30 分钟）",
                    ShortVerb = "烤衣",
                    Enabled = isLit && Player.CoatWetness > 0.05f,
                    DisabledReason = isLit ? "大衣还是干的。" : "需要先将火点着。",
                    Type = IsoActionType.Immediate,
                    SfxKey = "cloth"
                });
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.RepairCoat,
                    Label = "缝补军大衣（消耗针线包）",
                    ShortVerb = "缝补",
                    Enabled = isLit && Survival.CoatDurability < 99f && Inventory.HasItem("mat_sewing_kit", 1),
                    DisabledReason = Survival.CoatDurability >= 99f ? "大衣还算完整。" : (!Inventory.HasItem("mat_sewing_kit", 1) ? "需要粗针线包。" : "需要点起火来。" ),
                    Type = IsoActionType.Immediate,
                    SfxKey = "cloth"
                });
                return actions;
            }

            if (entity.Bed != null)
            {
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Rest,
                    Label = entity.Bed.RestLabel,
                    ShortVerb = "休息",
                    IsDefault = true,
                    Enabled = true,
                    Type = IsoActionType.OpenRestPicker,
                    SfxKey = "ui_confirm"
                });
                if (GetShelterForBed(entity) != null)
                {
                    actions.Add(new IsoActionOption
                    {
                        Id = IsoActionIds.Shelter,
                        Label = "庇护所建造与升级",
                        ShortVerb = "建造",
                        Enabled = true,
                        Type = IsoActionType.OpenShelter,
                        SfxKey = "ui_open"
                    });
                }
                return actions;
            }

            if (entity.Pickup != null)
            {
                bool canTake = Inventory.CanAddItem(entity.Pickup.ItemId, entity.Pickup.Count);
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Take,
                    Label = Inventory.CanAddItem(entity.Pickup.ItemId, 1) ? "拾取" : "背包放不下",
                    ShortVerb = "拾取",
                    IsDefault = true,
                    Enabled = canTake,
                    DisabledReason = "背包已经满了。",
                    Type = IsoActionType.Immediate,
                    SfxKey = "item_take"
                });
                return actions;
            }

            if (entity.Npc != null)
            {
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Talk,
                    Label = "交谈",
                    ShortVerb = "交谈",
                    IsDefault = true,
                    Enabled = true,
                    Type = IsoActionType.Dialogue,
                    SfxKey = "ui_tab"
                });
                if (entity.Npc.CanTrade || entity.Shop != null)
                {
                    actions.Add(new IsoActionOption
                    {
                        Id = IsoActionIds.Trade,
                        Label = entity.Shop != null ? $"在{entity.Shop.DisplayName}交易" : "交易",
                        ShortVerb = "交易",
                        Enabled = true,
                        Type = IsoActionType.OpenTrade,
                        SfxKey = "ui_confirm"
                    });
                }
                return actions;
            }

            if (entity.Dog != null)
            {
                bool hasFood = HasItemOfCategory(ItemCategory.Food);
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Feed,
                    Label = "喂它点吃的",
                    ShortVerb = "喂食",
                    IsDefault = hasFood,
                    Enabled = hasFood,
                    DisabledReason = "身上没有食物。",
                    Type = IsoActionType.OpenFeedPicker,
                    SfxKey = "dog_bark"
                });
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Pet,
                    Label = entity.Dog.IsTrusted ? "摸摸它的头" : "慢慢靠近它",
                    ShortVerb = "靠近",
                    IsDefault = !hasFood,
                    Enabled = true,
                    Type = IsoActionType.Immediate,
                    SfxKey = "cloth"
                });
                return actions;
            }

            return actions;
        }

        public IsoActionOption GetDefaultAction(IsoEntity entity)
        {
            var actions = GetActions(entity);
            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i].IsDefault) return actions[i];
            }
            return actions.Count > 0 ? actions[0] : null;
        }

        public IsoActionResult ExecuteAction(IsoEntity entity, string actionId)
        {
            if (entity == null || entity.Removed) return IsoActionResult.Fail("目标已经不在了。");
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");

            if (actionId == IsoActionIds.UseStairs && entity.Stairs != null)
            {
                return TravelFloor(entity);
            }

            if (entity.Node != null && IsNodeAction(actionId))
            {
                return ExecuteNodeAction(entity, actionId);
            }

            if (actionId == IsoActionIds.Open && entity.Door != null)
            {
                if (entity.Door.IsLocked) return IsoActionResult.Fail("门锁着。");
                entity.Door.IsOpen = true;
                World.RefreshBlocking();
                AdvanceMinutesNoNotify(1);
                var r = IsoActionResult.Ok($"{entity.DisplayName}开了。", entity.Door.SoundOpen);
                NotifyChanged();
                return r;
            }

            if (actionId == IsoActionIds.Close && entity.Door != null)
            {
                if (IsPlayerInCell(entity.Cells[0])) return IsoActionResult.Fail("你正站在门口。");
                entity.Door.IsOpen = false;
                World.RefreshBlocking();
                AdvanceMinutesNoNotify(1);
                var r = IsoActionResult.Ok($"{entity.DisplayName}关上了。", entity.Door.SoundClose);
                NotifyChanged();
                return r;
            }

            if (actionId == IsoActionIds.Breach && entity.Door != null)
            {
                if (!entity.Door.IsLocked) return IsoActionResult.Fail("这扇门没有上锁。");
                string requiredTool = string.IsNullOrEmpty(entity.Door.RequiredItemId)
                    ? "tool_fire_axe"
                    : entity.Door.RequiredItemId;
                if (!Inventory.HasItem(requiredTool, 1))
                {
                    return IsoActionResult.Fail(string.IsNullOrEmpty(entity.Door.NoToolMessage)
                        ? (requiredTool == "tool_wire_hook" ? "卷帘被铁丝绞死了，需要铁丝钩。" : "需要消防斧。")
                        : entity.Door.NoToolMessage);
                }
                if (Survival.Stamina < 15f) return IsoActionResult.Fail("体力不足，抡不动斧子了。");
                Survival.Stamina -= 15f;
                Survival.AxeDurability = Math.Max(0f, Survival.AxeDurability - 3f);
                entity.Door.IsLocked = false;
                entity.Door.IsOpen = true;
                World.RefreshBlocking();
                AdvanceMinutesNoNotify(4);
                var r = IsoActionResult.Ok($"锁舌被斧背砸开，{entity.DisplayName}开了。", "chop_metal");
                Notify("门后传来一阵铁锈和灰尘的味道。");
                NotifyChanged();
                return r;
            }

            if (actionId == IsoActionIds.Search && entity.Container != null)
            {
                entity.Container.Searched = true;
                NotifyChanged();
                return IsoActionResult.Ok("开始翻找。", "search_cloth");
            }

            if (actionId == IsoActionIds.Ignite && entity.Stove != null)
            {
                if (entity.Stove.IsLit) return IsoActionResult.Fail("火已经点着了。");
                if (entity.Stove.FuelMinutes <= 0f) return IsoActionResult.Fail("火桶里没有燃料。");
                entity.Stove.IsLit = true;
                AdvanceMinutesNoNotify(2);
                NotifyChanged();
                return IsoActionResult.Ok("火星舔上干柴，火桶烧起来了。", "fire_ignite");
            }

            if (actionId == IsoActionIds.Extinguish && entity.Stove != null)
            {
                if (!entity.Stove.IsLit) return IsoActionResult.Fail("火没有点着。");
                entity.Stove.IsLit = false;
                entity.Stove.SmokeLevel = 0;
                NotifyChanged();
                return IsoActionResult.Ok("你盖灭了火桶。", "fire_out");
            }

            if (actionId == IsoActionIds.DryCoat && entity.Stove != null)
            {
                return DryCoatAtStove(entity, 30);
            }

            if (actionId == IsoActionIds.RepairCoat && entity.Stove != null)
            {
                return RepairCoatAtStove(entity);
            }

            if (actionId == IsoActionIds.Take && entity.Pickup != null)
            {
                int added = Inventory.AddItem(entity.Pickup.ItemId, entity.Pickup.Count);
                if (added <= 0) return IsoActionResult.Fail("背包放不下。");
                string name = GetItemName(entity.Pickup.ItemId);
                entity.Pickup.Count -= added;
                if (entity.Pickup.Count <= 0) World.RemoveEntity(entity.Id);
                SyncToolFlags();
                NotifyChanged();
                return IsoActionResult.Ok($"拾取了 {name}×{added}。", "item_take");
            }

            if (actionId == IsoActionIds.Pet && entity.Dog != null)
            {
                var dog = entity.Dog;
                var actor = FindActor(dog.DogId);
                if (actor != null && !actor.IsDefeated)
                {
                    actor.Zone = Survival.CurrentZone;
                    actor.FloorIndex = 0;
                    actor.Position = new Vector2D(PlayerGridX, PlayerGridY);
                    if (actor.DogState != StrayDogState.Trusted)
                    {
                        actor.DogState = StrayDogState.Calm;
                    }
                    SyncAiActorVisuals();
                }
                if (dog.IsTrusted)
                {
                    NotifyChanged();
                    return IsoActionResult.Ok("它把下巴搁在你手心里，尾巴轻轻扫了一下雪。", "cloth");
                }
                NotifyChanged();
                return IsoActionResult.Ok("它往后退了半步，但没有龇牙。没有食物，信任不会凭空长出来。", "cloth");
            }

            return IsoActionResult.Fail("现在做不了这件事。");
        }

        public IsoActionResult AddFuel(IsoEntity stoveEntity, int inventorySlot)
        {
            if (stoveEntity?.Stove == null) return IsoActionResult.Fail("这里没有火桶。");
            var slot = Inventory.GetSlot(inventorySlot);
            if (slot == null) return IsoActionResult.Fail("没有选中物品。");
            if (!Configs.Items.TryGetValue(slot.ItemId, out var cfg) || cfg.Category != ItemCategory.Fuel || cfg.FuelBurnMinutes <= 0f)
            {
                return IsoActionResult.Fail("这个烧不起来。");
            }

            if (!Inventory.RemoveAtSlot(inventorySlot, 1)) return IsoActionResult.Fail("物品不足。");
            stoveEntity.Stove.FuelMinutes += cfg.FuelBurnMinutes;
            stoveEntity.Stove.LastFuelHeatBonusC = Math.Max(stoveEntity.Stove.LastFuelHeatBonusC, cfg.FuelHeatBonus);
            stoveEntity.Stove.SmokeLevel = Math.Max(stoveEntity.Stove.SmokeLevel, cfg.SmokeLevel);
            if (stoveEntity.Stove.IsLit)
            {
                Notify($"{cfg.Name}添进火里，火苗窜高了。");
                AdvanceMinutesNoNotify(2);
            }
            else
            {
                Notify($"把{cfg.Name}放进火桶，现在可以点火了。");
            }
            NotifyChanged();
            return IsoActionResult.Ok("添柴完成。", "item_drop");
        }

        public IsoActionResult CookAtStove(IsoEntity stoveEntity, int inventorySlot)
        {
            if (stoveEntity?.Stove == null) return IsoActionResult.Fail("这里没有火。");
            if (!stoveEntity.Stove.IsLit) return IsoActionResult.Fail("需要先生火。");
            var slot = Inventory.GetSlot(inventorySlot);
            if (slot == null) return IsoActionResult.Fail("没有选中食物。");
            if (!CookMap.TryGetValue(slot.ItemId, out var resultId)) return IsoActionResult.Fail("这个没法加热。");
            if (!Configs.Items.TryGetValue(resultId, out _)) return IsoActionResult.Fail("没有对应的食物数据。");

            Inventory.RemoveAtSlot(inventorySlot, 1);
            int added = Inventory.AddItem(resultId, 1);
            if (added <= 0)
            {
                Inventory.AddItem(slot.ItemId, 1);
                return IsoActionResult.Fail("背包放不下加热后的东西。");
            }
            AdvanceMinutesNoNotify(5);
            Notify($"火边渐渐有了香味：{GetItemName(resultId)}。");
            NotifyChanged();
            return IsoActionResult.Ok("加热完成。", "cook");
        }

        public IsoActionResult FeedDog(IsoEntity dogEntity, int inventorySlot)
        {
            if (dogEntity?.Dog == null) return IsoActionResult.Fail("这里没有狗。");
            var slot = Inventory.GetSlot(inventorySlot);
            if (slot == null) return IsoActionResult.Fail("没有选中食物。");
            if (!Configs.Items.TryGetValue(slot.ItemId, out var cfg) || cfg.Category != ItemCategory.Food)
            {
                return IsoActionResult.Fail("它不吃这个。");
            }
            Inventory.RemoveAtSlot(inventorySlot, 1);
            dogEntity.Dog.FeedCount++;
            bool trusted = dogEntity.Dog.FeedCount >= 3;
            dogEntity.Dog.IsTrusted = trusted;
            var actor = FindActor(dogEntity.Dog.DogId);
            if (actor != null)
            {
                actor.Zone = Survival.CurrentZone;
                actor.FloorIndex = 0;
                actor.Position = new Vector2D(PlayerGridX, PlayerGridY);
                actor.DogFeedCount = dogEntity.Dog.FeedCount;
                actor.DogState = trusted ? StrayDogState.Trusted : StrayDogState.Calm;
            }
            if (trusted)
            {
                Notify("累计喂了三次。它小心地凑过来，把鼻子按在你手背上，今后会在夜里替你听动静。");
            }
            else
            {
                Notify($"它叼起食物退了两步，眼睛还盯着你（驯服进度 {dogEntity.Dog.FeedCount}/3）。");
            }
            AdvanceMinutesNoNotify(1);
            SyncAiActorVisuals();
            NotifyChanged();
            return IsoActionResult.Ok("喂食完成。", "dog_bark");
        }

        public IsoActionResult ConsumeInventoryItem(int slotIndex)
        {
            var slot = Inventory.GetSlot(slotIndex);
            if (slot == null) return IsoActionResult.Fail("没有选中物品。");
            if (!Configs.Items.TryGetValue(slot.ItemId, out var cfg)) return IsoActionResult.Fail("物品数据不存在。");

            if (cfg.Category == ItemCategory.Med)
            {
                if (!Illnesses.ApplyMedicine(Survival, cfg.Id, EventBus, out string medMessage))
                {
                    return IsoActionResult.Fail(medMessage);
                }
                Inventory.RemoveAtSlot(slotIndex, 1);
                AdvanceMinutesNoNotify(1);
                Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
                NotifyChanged();
                return IsoActionResult.Ok(medMessage, "cloth");
            }

            if (cfg.Category != ItemCategory.Food) return IsoActionResult.Fail($"{cfg.Name} 不能直接吃。");

            float spoilage = slot.Spoilage;
            float absorbMult = Survival.HasIllness(IllnessType.Gastroenteritis) ? 0.5f : 1.0f;
            Survival.Hunger = Math.Min(Survival.MaxHunger, Survival.Hunger + cfg.HungerRestore * absorbMult);
            Survival.Sanity = Math.Min(Survival.MaxSanity, Survival.Sanity + cfg.SanityDelta);

            if (cfg.Id == "food_canned_spam")
            {
                Survival.AxeDurability = Math.Max(0f, Survival.AxeDurability - 0.5f);
            }

            if (cfg.TempDelta > 0f)
            {
                Player.BodyTempC = Math.Min(37.2f, Player.BodyTempC + cfg.TempDelta * 0.45f);
                if (cfg.Id == "food_cheap_liquor")
                {
                    // False warmth now, vasodilation hypothermia fifteen minutes later.
                    Survival.PendingAlcoholDrops.Add(new AlcoholDropEntry { TriggerInMinutes = 15, BodyTempDropC = 2.0f });
                    Notify("烈酒下肚一阵燥热。15 分钟后血管扩张，会加速失温。", warning: true);
                }
                else if (cfg.TempDelta >= 0.6f)
                {
                    Survival.WarmFoodBuffMinutes = Math.Max(Survival.WarmFoodBuffMinutes, 20);
                }
            }
            else if (cfg.TempDelta < 0f)
            {
                Player.BodyTempC = Math.Max(26f, Player.BodyTempC + cfg.TempDelta * 0.5f);
            }

            if (cfg.Id == "food_trash_leftovers" || spoilage > 0.40f)
            {
                Survival.Decency = Math.Max(0f, Survival.Decency - 4f);
                Illnesses.TryTriggerGastroenteritis(Survival, Math.Max(0.45f, spoilage), EventBus);
                if (spoilage > 0.70f)
                {
                    Notify($"{cfg.Name}已经明显变质，这口吃下去凶多吉少。", warning: true);
                }
            }

            Inventory.RemoveAtSlot(slotIndex, 1);
            if (cfg.Id == "food_water") Inventory.AddItem("scrap_plastic_bottle", 1);
            AdvanceMinutesNoNotify(1);
            Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
            NotifyChanged();
            return IsoActionResult.Ok($"吃了 {cfg.Name}。", "item_take");
        }

        public IsoActionResult DropInventoryItem(int slotIndex, int count = 1)
        {
            var slot = Inventory.GetSlot(slotIndex);
            if (slot == null || count <= 0) return IsoActionResult.Fail("没有选中物品。");
            count = Math.Min(count, slot.Count);
            string itemId = slot.ItemId;
            if (!Inventory.RemoveAtSlot(slotIndex, count)) return IsoActionResult.Fail("物品不足。");

            IsoCell dropCell = FindDropCell();
            var e = new IsoEntity
            {
                Id = $"drop_{DateTime.UtcNow.Ticks}_{_dropCounter++}",
                DisplayName = GetItemName(itemId),
                ArtKey = "pickup",
                Kind = IsoEntityKind.Pickup,
                X = dropCell.X,
                Y = dropCell.Y,
                BlocksMovement = false,
                Pickup = new IsoPickupState { ItemId = itemId, Count = count }
            };
            e.Cells.Add(dropCell);
            World.AddEntity(e);
            Notify($"把 {GetItemName(itemId)}×{count} 放在了雪地上。");
            NotifyChanged();
            return IsoActionResult.Ok("已丢弃。", "item_drop");
        }

        private IsoCell FindDropCell()
        {
            var origin = new IsoCell(IsoWorld.RoundToCell(PlayerGridX), IsoWorld.RoundToCell(PlayerGridY));
            for (int r = 1; r <= 3; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int x = origin.X + dx;
                        int y = origin.Y + dy;
                        if (!World.InBounds(x, y) || World.IsBlocked(x, y)) continue;
                        return new IsoCell(x, y);
                    }
                }
            }
            return World.NearestWalkableCell(origin, 4);
        }

        // ------------------------------------------------------------------ containers

        public IsoActionResult TakeFromContainer(IsoEntity entity, int containerIndex, int count)
        {
            if (entity?.Container == null) return IsoActionResult.Fail("这里没有容器。");
            if (containerIndex < 0 || containerIndex >= entity.Container.Items.Count) return IsoActionResult.Fail("容器里的东西已经变了。");
            var stack = entity.Container.Items[containerIndex];
            count = Math.Max(1, Math.Min(count, stack.Count));
            int added = Inventory.AddItem(stack.ItemId, count);
            if (added <= 0) return IsoActionResult.Fail("背包已经满了。");
            stack.Count -= added;
            if (stack.Count <= 0) entity.Container.Items.RemoveAt(containerIndex);
            SyncToolFlags();
            NotifyChanged();
            return IsoActionResult.Ok($"拿取了 {GetItemName(stack.ItemId)}×{added}。", "item_take");
        }

        public IsoActionResult StoreToContainer(IsoEntity entity, int inventorySlot, int count)
        {
            if (entity?.Container == null) return IsoActionResult.Fail("这里没有容器。");
            var slot = Inventory.GetSlot(inventorySlot);
            if (slot == null) return IsoActionResult.Fail("没有选中物品。");
            count = Math.Max(1, Math.Min(count, slot.Count));
            if (!Configs.Items.TryGetValue(slot.ItemId, out var cfg)) return IsoActionResult.Fail("物品数据不存在。");

            int remaining = count;
            // Merge into existing stacks first.
            for (int i = 0; i < entity.Container.Items.Count && remaining > 0; i++)
            {
                var stack = entity.Container.Items[i];
                if (!string.Equals(stack.ItemId, slot.ItemId, StringComparison.Ordinal)) continue;
                int space = cfg.MaxStack - stack.Count;
                if (space <= 0) continue;
                int put = Math.Min(space, remaining);
                stack.Count += put;
                remaining -= put;
            }
            // New stacks if the container has room.
            while (remaining > 0 && entity.Container.Items.Count < entity.Container.Capacity)
            {
                int put = Math.Min(cfg.MaxStack, remaining);
                entity.Container.Items.Add(new IsoItemStack(slot.ItemId, put));
                remaining -= put;
            }
            int moved = count - remaining;
            if (moved <= 0) return IsoActionResult.Fail("容器已经满了。");
            Inventory.RemoveAtSlot(inventorySlot, moved);
            NotifyChanged();
            return IsoActionResult.Ok($"放入了 {GetItemName(slot.ItemId)}×{moved}。", "item_drop");
        }

        // ------------------------------------------------------------------ rest / loop

        /// <summary>
        /// Sleep for the requested hours. Cold can wake the player early, which is the
        /// mechanical reason to stock fuel and light the stove before going to bed.
        /// </summary>
        public IsoActionResult RestAtBed(IsoEntity bedEntity, int hours)
        {
            if (bedEntity?.Bed == null) return IsoActionResult.Fail("这里没有地方可以躺下。");
            if (hours <= 0 || hours > 12) return IsoActionResult.Fail("睡不了那么久。");
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");

            Player.IsSleeping = true;
            Player.SleepingBedding = ResolveBeddingTier(bedEntity);
            Player.IsBeddingWet = Player.SleepingBedding == BeddingTier.Tier1Cardboard &&
                                  !Player.IsIndoors && Weather.Current.WetnessRatePerMin > 0f;
            bool wokeEarly = false;
            string wakeReason = "你被冻醒了：火大概已经熄了，骨头缝里都是凉气。";
            int total = hours * 60;
            _sleepInterruptionReason = string.Empty;
            Survival.SleepRemainingMinutes = total;
            Survival.ActiveSleepShelterId = bedEntity.Id;
            Clock.SetTimeScale(6f);
            for (int i = 0; i < total; i++)
            {
                StepMinute(sleeping: true);
                Survival.SleepRemainingMinutes = Math.Max(0, Survival.SleepRemainingMinutes - 1);
                if (IsDead) break;
                if (CheckShelterAlertBell())
                {
                    wokeEarly = true;
                    wakeReason = "易拉罐拉线警戒器叮当作响：有人摸到了庇护所门口！";
                    break;
                }
                if (Survival.SleepRemainingMinutes <= 0 && i < total - 1)
                {
                    wokeEarly = true;
                    wakeReason = string.IsNullOrEmpty(_sleepInterruptionReason)
                        ? "你被惊醒了：外头有动静，火边也不安全了。"
                        : _sleepInterruptionReason;
                    break;
                }
                if (HasPendingStoryEvent || HasReachedEnding)
                {
                    wokeEarly = true;
                    wakeReason = "睡梦里，外头传来一阵响动……";
                    break;
                }
                if (Thermal.Current.BodyTempC < 34.6f && i < total - 1)
                {
                    wokeEarly = true;
                    wakeReason = "你被冻醒了：火大概已经熄了，骨头缝里都是凉气。";
                    break;
                }
                if (Survival.Hunger <= 12f && i < total - 1)
                {
                    wokeEarly = true;
                    wakeReason = "你被饥饿疼醒：胃里像有把钝刀在刮。";
                    break;
                }
            }
            Player.IsSleeping = false;
            Survival.SleepRemainingMinutes = 0;
            Survival.ActiveSleepShelterId = string.Empty;
            Clock.SetTimeScale(1f);

            if (IsDead)
            {
                NotifyChanged();
                return IsoActionResult.Ok("你在睡梦里被冻僵了。");
            }

            if (!wokeEarly)
            {
                HasRestedAtHome = true;
                NightsSurvived++;
            }

            string wakeText = wokeEarly
                ? wakeReason
                : $"你睡了 {hours} 小时，醒来时是 {Clock.CurrentTime.Hour:00}:{Clock.CurrentTime.Minute:00}。";
            Notify(wakeText, warning: wokeEarly);
            var result = IsoActionResult.Ok(wakeText, "ui_confirm");
            result.Message = wakeText;
            NotifyChanged();
            return result;
        }

        public int EstimateRestWakeMinute(int hours) => (Clock.MinuteOfDay + hours * 60) % 1440;
        public int EstimateRestWakeDayOffset(int hours) => (Clock.MinuteOfDay + hours * 60) / 1440;

        private void AdvanceMinutesNoNotify(int minutes)
        {
            for (int i = 0; i < minutes && !IsDead && !HasPendingStoryEvent && !HasReachedEnding; i++) StepMinute(sleeping: false);
        }

        // ------------------------------------------------------------------ helpers / events

        public bool IsPlayerInCell(IsoCell cell)
        {
            return IsoWorld.RoundToCell(PlayerGridX) == cell.X && IsoWorld.RoundToCell(PlayerGridY) == cell.Y;
        }

        public string GetItemName(string itemId)
        {
            return Configs.Items.TryGetValue(itemId, out var cfg) ? cfg.Name : itemId;
        }

        public ItemConfig GetItemConfig(string itemId)
        {
            return Configs.Items.TryGetValue(itemId, out var cfg) ? cfg : null;
        }

        public bool HasItemOfCategory(ItemCategory category)
        {
            var entries = Inventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (Configs.Items.TryGetValue(entries[i].ItemId, out var cfg) && cfg.Category == category) return true;
            }
            return false;
        }

        public bool HasCookableFood()
        {
            var entries = Inventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (CookMap.ContainsKey(entries[i].ItemId)) return true;
            }
            return false;
        }

        public List<int> GetCookableSlots()
        {
            var result = new List<int>();
            var entries = Inventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (CookMap.ContainsKey(entries[i].ItemId)) result.Add(i);
            }
            return result;
        }

        public List<int> GetFuelSlots()
        {
            var result = new List<int>();
            var entries = Inventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (Configs.Items.TryGetValue(entries[i].ItemId, out var cfg) &&
                    cfg.Category == ItemCategory.Fuel && cfg.FuelBurnMinutes > 0f)
                {
                    result.Add(i);
                }
            }
            return result;
        }

        public List<int> GetFoodSlots()
        {
            var result = new List<int>();
            var entries = Inventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (Configs.Items.TryGetValue(entries[i].ItemId, out var cfg) && cfg.Category == ItemCategory.Food) result.Add(i);
            }
            return result;
        }

        public string GetObjectiveText()
        {
            if (IsDead) return "你没能熬过这个冬天。";
            if (HasPendingStoryEvent) return "有件事需要你做出选择。";
            if (HasReachedEnding) return "第四十六天的清晨已经到来。";
            if (!HasRestedAtHome)
            {
                var fire = World.FindEntity("home_fire");
                bool homeLit = fire?.Stove != null && fire.Stove.IsLit;
                if (homeLit) return "火还烧着。吃点东西，回桥洞睡一觉，熬过第一夜。";
                return "天黑之前，回桥洞把火桶生起来。";
            }
            if (Clock.Day <= 5) return "先把废品卖给老周，换点现金和药。";
            if (Clock.Day < 13) return "攒下燃料和记忆：老狼会在初雪之后出现。";
            if (Clock.Day < 27) return "照顾好老狼，活下去。暴雪封城前备足食物。";
            if (Clock.Day < 46) return "熬到第四十六天，留意废弃游乐场的旧兽舍。";
            return "你熬过了灰港最冷的冬天。";
        }

        public void DiscoverAround(float gridX, float gridY, int radius)
        {
            var discovered = GetDiscoveredCells(CurrentFloorId);
            int cx = IsoWorld.RoundToCell(gridX);
            int cy = IsoWorld.RoundToCell(gridY);
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy > radius * radius + 1) continue;
                    int x = cx + dx;
                    int y = cy + dy;
                    if (World.InBounds(x, y)) discovered.Add(new IsoCell(x, y));
                }
            }
        }

        public bool IsDiscovered(int x, int y)
        {
            return _discoveredByFloorId.TryGetValue(CurrentFloorId, out var discovered) &&
                   discovered.Contains(new IsoCell(x, y));
        }

        internal int LastMorningAutosaveDay => _lastMorningAutosaveDay;
        internal void SetMorningAutosaveDay(int day) => _lastMorningAutosaveDay = Math.Max(1, day);
        internal void SetProgressCounters(bool hasRested, int nightsSurvived)
        {
            HasRestedAtHome = hasRested;
            NightsSurvived = Math.Max(0, nightsSurvived);
        }

        public void ApplyDamage(float amount, string reason)
        {
            if (amount <= 0f) return;
            Survival.Health = Math.Max(0f, Survival.Health - amount);
            if (Survival.Health <= 0f)
            {
                Survival.IsAlive = false;
                if (string.IsNullOrEmpty(Survival.DeathReason)) Survival.DeathReason = reason;
            }
            NotifyChanged();
        }

        public void Notify(string message, bool warning = false)
        {
            if (string.IsNullOrEmpty(message)) return;
            Toast?.Invoke(message, warning);
        }

        public void NotifyChanged()
        {
            StateChanged?.Invoke();
        }

        public void Dispose()
        {
            _toastSub?.Dispose();
            _storySub?.Dispose();
            _endingSub?.Dispose();
            _sleepSub?.Dispose();
        }
    }
}
