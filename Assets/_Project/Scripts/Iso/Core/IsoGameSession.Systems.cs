using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Simulation;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Gameplay systems that used to live only in the retired 3D simulation engine.
    /// Illness, spoilage, light, mask, crafting, trade, begging and the event director
    /// are orchestrated here so there is one simulation truth for the isometric slice.
    /// </summary>
    public sealed partial class IsoGameSession
    {
        public const float InteractionRange = 4.5f;

        public string ActiveLightSourceId { get; private set; } = string.Empty;

        internal void SetActiveLightSourceId(string id) => ActiveLightSourceId = id ?? string.Empty;
        internal void RefreshCoatStateForRestore() => RefreshCoatWindproof();
        internal void SyncToolsForRestore() => SyncToolFlags();

        public bool CanManualSaveNow(out string reason)
        {
            reason = string.Empty;
            if (IsTitlePreview)
            {
                reason = "标题界面无法存档。";
                return false;
            }
            if (IsDead)
            {
                reason = "角色已殒命，无法手动存档。";
                return false;
            }
            if (Difficulty.Current.SavePolicy == SavePolicy.ShelterManualAndAuto)
            {
                bool nearSafePoint = false;
                if (CurrentFloorId == GroundFloorId)
                {
                    for (int i = 0; i < _shelters.Count; i++)
                    {
                        var st = _shelters[i].State;
                        float dx = st.Position.X - PlayerGridX;
                        float dy = st.Position.Z - PlayerGridY;
                        if (dx * dx + dy * dy <= 7.5f * 7.5f)
                        {
                            nearSafePoint = true;
                            break;
                        }
                    }
                }
                if (!nearSafePoint)
                {
                    for (int i = 0; i < World.Entities.Count; i++)
                    {
                        var e = World.Entities[i];
                        if (e.Removed || e.Bed == null) continue;
                        if (e.DistanceTo(PlayerGridX, PlayerGridY) <= 6.5f)
                        {
                            nearSafePoint = true;
                            break;
                        }
                    }
                }
                if (!nearSafePoint)
                {
                    reason = "标准难度仅可在庇护所或床铺附近手动存档（每日 06:00 会自动备份）。";
                    return false;
                }
            }
            return true;
        }

        private int _coatWearMinutes;
        private bool _coatBrokenNotified;

        private void RefreshCoatWindproof()
        {
            float windproof = Survival.CoatLiningInstalled
                ? (Survival.CoatLiningIsNewspaper ? 0.60f : 0.80f)
                : 0.45f;
            if (Survival.CoatDurability < 40f) windproof *= 0.70f;
            if (Survival.CoatDurability < 15f) windproof *= 0.60f;
            Player.CoatWindproof = Math.Max(0.15f, Math.Min(0.80f, windproof));
        }

        private void StepCoatOneMinute(WeatherSnapshot weather)
        {
            RefreshCoatWindproof();
            if (Player.IsIndoors || weather.WetnessRatePerMin <= 0f) return;
            if (Player.CoatWetness <= 0.55f) return;
            _coatWearMinutes++;
            if (_coatWearMinutes < 30) return;
            _coatWearMinutes = 0;
            if (Survival.CoatDurability <= 0f) return;
            Survival.CoatDurability = Math.Max(0f, Survival.CoatDurability - 1.2f);
            if (Survival.CoatDurability < 15f && !_coatBrokenNotified)
            {
                _coatBrokenNotified = true;
                Notify("军大衣的旧棉絮已经板结破洞，挡风能力大不如前。需要针线包在火边缝补。", warning: true);
            }
        }

        public IsoActionResult DryCoatAtStove(IsoEntity stoveEntity, int minutes)
        {
            if (stoveEntity?.Stove == null || !stoveEntity.Stove.IsLit) return IsoActionResult.Fail("需要靠近燃烧中的火堆。");
            if (Player.CoatWetness <= 0.01f) return IsoActionResult.Fail("大衣已经是干的。");
            int step = Math.Max(5, Math.Min(120, minutes));
            AdvanceMinutesNoNotify(step);
            Player.CoatWetness = Math.Max(0f, Player.CoatWetness - step * 0.015f);
            Survival.Decency = Math.Min(100f, Survival.Decency + Math.Min(12f, step * 0.4f));
            Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
            Notify($"烤火 {step} 分钟，大衣湿度降到 {Player.CoatWetness * 100f:F0}%。");
            NotifyChanged();
            return IsoActionResult.Ok("军大衣烤干了一些。", "cloth");
        }

        public IsoActionResult RepairCoatAtStove(IsoEntity stoveEntity)
        {
            if (stoveEntity?.Stove == null || !stoveEntity.Stove.IsLit) return IsoActionResult.Fail("需要就着火边缝补。");
            if (Survival.CoatDurability >= 99f) return IsoActionResult.Fail("大衣还算完整。");
            if (!Inventory.HasItem("mat_sewing_kit", 1)) return IsoActionResult.Fail("缺少粗针线包。");
            Inventory.RemoveItem("mat_sewing_kit", 1);
            Survival.CoatDurability = Math.Min(100f, Survival.CoatDurability + 35f);
            _coatBrokenNotified = false;
            AdvanceMinutesNoNotify(25);
            RefreshCoatWindproof();
            Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
            Notify($"针脚密密地走了一圈，军大衣耐久回到 {Survival.CoatDurability:F0}。");
            NotifyChanged();
            return IsoActionResult.Ok("军大衣缝补完成。", "cloth");
        }

        // ------------------------------------------------------------------ mask / posture / movement

        public IsoActionResult ToggleMask()
        {
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");
            if (IsTitlePreview) return IsoActionResult.Fail("标题画面里没有这个动作。");
            bool next = !Player.IsWearingMask;
            Player.IsWearingMask = next;
            EventBus.Publish(new MaskToggledEvent(next));
            EventBus.Publish(new AudioCueEvent(AudioCueId.MaskToggle));
            Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
            string message = next
                ? "你戴上了裂口的小丑面具：挡风、遮脸，也让人不敢靠近。"
                : "你摘下了小丑面具：冷风割在脸上，但看起来没那么吓人。";
            Notify(message);
            NotifyChanged();
            return IsoActionResult.Ok(message, "cloth");
        }

        public IsoActionResult ToggleCrouch()
        {
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");
            Survival.IsCrouching = !Survival.IsCrouching;
            string message = Survival.IsCrouching ? "你压低身子慢慢走，脚步声轻了。" : "你直起了腰。";
            Notify(message);
            NotifyChanged();
            return IsoActionResult.Ok(message);
        }

        public bool IsOverweight => Inventory.GetTotalWeightKg() > Inventory.MaxCarryWeightKg;

        public bool CanRun
        {
            get
            {
                if (IsDead || IsOverweight || Survival.IsCrouching) return false;
                if (Thermal.Current.Stage >= HypothermiaStage.HypothermiaII) return false;
                return Survival.Stamina > 5f;
            }
        }

        public float GetMoveSpeedMultiplier()
        {
            return MetabolismAndSanitySimulator.ComputeMoveSpeedMultiplier(Survival, Thermal.Current, Inventory, Weather.Current);
        }

        // ------------------------------------------------------------------ light

        public string ChooseLightSource()
        {
            if (Inventory.HasItem("tool_flashlight", 1)) return "tool_flashlight";
            if (Inventory.HasItem("tool_oil_lamp", 1)) return "tool_oil_lamp";
            if (Inventory.HasItem("tool_lighter", 1)) return "tool_lighter";
            return string.Empty;
        }

        public static float LightCapacityFor(string itemId)
        {
            switch (itemId)
            {
                case "tool_flashlight": return 180f;
                case "tool_oil_lamp": return 120f;
                case "tool_lighter": return 60f;
                default: return 0f;
            }
        }

        public string GetLightSourceName()
        {
            switch (ActiveLightSourceId)
            {
                case "tool_flashlight": return "旧强光手电";
                case "tool_oil_lamp": return "易拉罐油灯";
                case "tool_lighter": return "防风打火机";
                default: return "随身光源";
            }
        }

        public IsoActionResult ToggleLight()
        {
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");
            if (Survival.LightActive)
            {
                Survival.LightActive = false;
                Notify("你熄了灯，四周重新暗下来。");
                NotifyChanged();
                return IsoActionResult.Ok("关闭照明。");
            }

            string source = ChooseLightSource();
            if (string.IsNullOrEmpty(source))
            {
                Notify("身上没有能照明的东西。", warning: true);
                return IsoActionResult.Fail("身上没有能照明的东西。");
            }

            if (!string.Equals(source, ActiveLightSourceId, StringComparison.Ordinal))
            {
                ActiveLightSourceId = source;
                Survival.LightFuelMinutes = LightCapacityFor(source);
            }
            else if (Survival.LightFuelMinutes <= 0f)
            {
                Survival.LightFuelMinutes = LightCapacityFor(source);
            }

            Survival.LightActive = true;
            Notify($"点亮了{GetLightSourceName()}（约 {Survival.LightFuelMinutes:F0} 分钟）。");
            NotifyChanged();
            return IsoActionResult.Ok("开启照明。");
        }

        private void SyncToolFlags()
        {
            Survival.HasFlashlight = Inventory.HasItem("tool_flashlight", 1);
            Survival.HasRadio = Inventory.HasItem("tool_radio", 1);
            Survival.HasWireHook = Inventory.HasItem("tool_wire_hook", 1);
            Survival.HasIronPot = Survival.HasIronPot || Inventory.HasItem("mat_iron_pot", 1) || Inventory.HasItem("tool_fire_axe", 1);
            if (string.IsNullOrEmpty(ActiveLightSourceId) || !Inventory.HasItem(ActiveLightSourceId, 1))
            {
                ActiveLightSourceId = ChooseLightSource();
                if (string.IsNullOrEmpty(ActiveLightSourceId))
                {
                    Survival.LightActive = false;
                    Survival.LightFuelMinutes = 0f;
                }
            }
        }

        // ------------------------------------------------------------------ trade

        public string GetShopId(IsoEntity entity)
        {
            if (entity == null) return string.Empty;
            if (entity.Shop != null) return entity.Shop.ShopId;
            if (entity.Npc != null && entity.Npc.CanTrade) return "hub_laozhou";
            return string.Empty;
        }

        public IReadOnlyList<string> GetShopStock(string shopId) => IsoShopCatalog.GetStock(shopId);

        public float GetBuyPrice(string itemId)
        {
            var cfg = GetItemConfig(itemId);
            return cfg == null ? -1f : Economy.GetBuyPrice(cfg, Weather.Current);
        }

        public float GetSellPrice(string itemId)
        {
            var cfg = GetItemConfig(itemId);
            if (cfg == null) return 0f;
            return cfg.SellPrice * Economy.GetScrapPriceMultiplier(Weather.Current);
        }

        public IsoActionResult BuyFromShop(string shopId, string itemId, int count = 1)
        {
            if (string.IsNullOrEmpty(shopId)) return IsoActionResult.Fail("这里没有商店。");
            if (count <= 0) return IsoActionResult.Fail("数量无效。");

            bool inStock = false;
            var stock = IsoShopCatalog.GetStock(shopId);
            for (int i = 0; i < stock.Count; i++)
            {
                if (string.Equals(stock[i], itemId, StringComparison.Ordinal)) { inStock = true; break; }
            }
            if (!inStock) return IsoActionResult.Fail("这家店不卖这个。");

            var result = Economy.BuyItem(shopId, itemId, count, Inventory, Survival, Player, Weather.Current, EventBus);
            if (!result.Success)
            {
                Notify(result.Message, warning: true);
                return IsoActionResult.Fail(result.Message);
            }

            SyncToolFlags();
            NotifyChanged();
            return IsoActionResult.Ok(result.Message, "coin_drop");
        }

        public IsoActionResult SellScrapSlot(int slotIndex, int count)
        {
            var result = Economy.SellScrapSlot(slotIndex, count, Inventory, Survival, Weather.Current, EventBus);
            if (!result.Success)
            {
                return IsoActionResult.Fail(result.Message);
            }
            SyncToolFlags();
            NotifyChanged();
            return IsoActionResult.Ok(result.Message, "coin_drop");
        }

        public IsoActionResult SellAllScrap()
        {
            var result = Economy.SellAllScraps(Inventory, Survival, Weather.Current, EventBus);
            if (!result.Success) return IsoActionResult.Fail(result.Message);
            SyncToolFlags();
            NotifyChanged();
            return IsoActionResult.Ok(result.Message, "coin_drop");
        }

        public List<int> GetScrapSlots()
        {
            var result = new List<int>();
            var entries = Inventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (Configs.Items.TryGetValue(entries[i].ItemId, out var cfg) &&
                    cfg.Category == ItemCategory.Scrap && cfg.SellPrice > 0f)
                {
                    result.Add(i);
                }
            }
            return result;
        }

        // ------------------------------------------------------------------ crafting

        public IReadOnlyList<CraftRecipeConfig> GetRecipes() => Configs.RecipeList;

        public IsoEntity FindNearbyLitStove()
        {
            IsoEntity best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < World.Entities.Count; i++)
            {
                var e = World.Entities[i];
                if (e.Removed || e.Stove == null || !e.Stove.IsLit) continue;
                float d = e.DistanceTo(PlayerGridX, PlayerGridY);
                if (d <= InteractionRange && d < bestDistance)
                {
                    bestDistance = d;
                    best = e;
                }
            }
            return best;
        }

        public bool CanCraft(CraftRecipeConfig recipe, out string reason)
        {
            reason = string.Empty;
            if (recipe == null) { reason = "未知配方。"; return false; }
            if (recipe.RequiresFire && FindNearbyLitStove() == null)
            {
                reason = "需要靠近燃烧中的火堆。";
                return false;
            }
            if (recipe.RequiresIronPot && !Survival.HasIronPot && !Inventory.HasItem("mat_iron_pot", 1))
            {
                reason = "缺少豁口旧铁盆。";
                return false;
            }
            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                var ing = recipe.Ingredients[i];
                if (!Inventory.HasItem(ing.Id, ing.Count))
                {
                    string name = GetItemName(ing.Id);
                    reason = $"缺少材料：{name} ×{ing.Count}";
                    return false;
                }
            }
            if (!string.IsNullOrEmpty(recipe.OutputItemId) && recipe.OutputCount > 0)
            {
                if (!Inventory.CanAddItem(recipe.OutputItemId, recipe.OutputCount))
                {
                    reason = "背包空间不足。";
                    return false;
                }
            }
            return true;
        }

        public IsoActionResult CraftRecipe(string recipeId)
        {
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");
            if (!Configs.Recipes.TryGetValue(recipeId, out var recipe)) return IsoActionResult.Fail("未知配方。");
            if (!CanCraft(recipe, out string reason)) return IsoActionResult.Fail(reason);

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                Inventory.RemoveItem(recipe.Ingredients[i].Id, recipe.Ingredients[i].Count);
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
                    Inventory.SetCapacity(16, true, 5f);
                    break;
                case "SharpenFireAxe":
                    Survival.AxeDurability = Math.Min(100f, Survival.AxeDurability + 40f);
                    Survival.AxeSharpness = Math.Min(1.35f, Survival.AxeSharpness + 0.12f);
                    break;
                case "CookNoodles":
                    Events.HasCookedHotFoodOnce = true;
                    break;
                case "BoilSnowWater":
                    Events.HasCookedHotFoodOnce = true;
                    break;
                case "HeatSpam":
                case "ToastBread":
                    Events.HasCookedHotFoodOnce = true;
                    break;
            }

            if (recipe.RequiresFire)
            {
                EventBus.Publish(new AudioCueEvent(AudioCueId.CookBoil));
            }

            AdvanceMinutesNoNotify(recipe.MinutesCost);
            SyncToolFlags();
            Notify($"制作完成：{recipe.Name}");
            NotifyChanged();
            return IsoActionResult.Ok($"制作完成：{recipe.Name}", "cook");
        }

        public IsoActionResult DisassembleItem(int slotIndex)
        {
            var slot = Inventory.GetSlot(slotIndex);
            if (slot == null) return IsoActionResult.Fail("没有选中物品。");
            if (!Configs.Items.TryGetValue(slot.ItemId, out var cfg)) return IsoActionResult.Fail("物品数据不存在。");
            if (cfg.DisassembleTo == null || cfg.DisassembleTo.Count == 0)
            {
                return IsoActionResult.Fail($"{cfg.Name} 无法拆解。");
            }

            for (int i = 0; i < cfg.DisassembleTo.Count; i++)
            {
                if (!Inventory.CanAddItem(cfg.DisassembleTo[i].Id, cfg.DisassembleTo[i].Count))
                {
                    return IsoActionResult.Fail("背包空间不足，无法拆解。");
                }
            }

            Inventory.RemoveAtSlot(slotIndex, 1);
            for (int i = 0; i < cfg.DisassembleTo.Count; i++)
            {
                var product = cfg.DisassembleTo[i];
                Inventory.AddItem(product.Id, product.Count);
            }
            AdvanceMinutesNoNotify(3);
            SyncToolFlags();
            Notify($"拆解了 {cfg.Name}。");
            NotifyChanged();
            return IsoActionResult.Ok($"拆解了 {cfg.Name}。", "item_drop");
        }

        // ------------------------------------------------------------------ begging

        public BeggingZoneType ResolveBeggingZone()
        {
            int cx = IsoWorld.RoundToCell(PlayerGridX);
            int cy = IsoWorld.RoundToCell(PlayerGridY);
            var area = World.GetAreaAt(cx, cy);
            if (area != null && (area.Id == "east_north" || area.Id == "east_south")) return BeggingZoneType.CommercialEntrance;
            if (area != null && area.Id == "underpass") return BeggingZoneType.SubwayExit;
            if (Survival.CurrentZone == ZoneId.CommercialStreet) return BeggingZoneType.CommercialEntrance;
            return BeggingZoneType.SubwayExit;
        }

        public IsoActionResult ToggleBegging()
        {
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");
            if (Survival.IsBegging)
            {
                Survival.IsBegging = false;
                Survival.ContinuousBeggingMinutes = 0;
                Survival.BeggingMinuteAccumulator = 0;
                Notify("你收起纸板，不再乞讨。");
                NotifyChanged();
                return IsoActionResult.Ok("停止乞讨。");
            }

            if (Survival.CurrentZone != ZoneId.BridgeHub && Survival.CurrentZone != ZoneId.CommercialStreet)
            {
                Notify("这种废墟里没人路过，只能在桥洞、地铁口或商业街乞讨。", warning: true);
                return IsoActionResult.Fail("这里不适合乞讨。");
            }

            Survival.IsBegging = true;
            Survival.BeggingZone = ResolveBeggingZone();
            Survival.ContinuousBeggingMinutes = 0;
            Survival.BeggingMinuteAccumulator = 0;
            string where = Survival.BeggingZone == BeggingZoneType.CommercialEntrance ? "商业街入口" : "地铁口/桥洞";
            Notify($"你在{where}铺开硬纸板，开始乞讨。戴面具更遮脸，也更容易招来保安。");
            NotifyChanged();
            return IsoActionResult.Ok("开始乞讨。");
        }

        // ------------------------------------------------------------------ story / journal / ending

        public IsoActionResult ResolveStoryChoice(string eventId, string optionId)
        {
            if (Events.ActivePrompt == null) return IsoActionResult.Fail("当前没有待决的剧情事件。");
            var result = Events.ResolveChoice(eventId, optionId, Clock.CurrentTime, Survival, Inventory, AiEcosystem, Journal, EventBus);
            if (!result.Success) return IsoActionResult.Fail(result.Message);
            SyncToolFlags();
            Thermal.EvaluateSnapshotOnly(Player, Weather.Current);
            Notify("你的选择已经被记进了手记。");
            NotifyChanged();
            return IsoActionResult.Ok(result.Message, "ui_confirm");
        }

        public void EnterEndlessSandbox()
        {
            if (Survival.ReachedEnding == EndingType.None) return;
            Survival.ReachedEnding = EndingType.None;
            Survival.IsEndlessMode = true;
            RunConfig.EndlessMode = true;
            RunConfig.ModeId = "endless";
            Events.LoadState(Events.TriggeredEventIds, Events.HasCookedHotFoodOnce, Events.LastDynamicEventDay);
            Notify("已进入【无尽寒冬沙盒】：每 15 天循环暴雪寒潮，废墟资源逐步再生。");
            NotifyChanged();
        }

        public bool IsNight => !Weather.Current.IsDaylight;
    }
}
