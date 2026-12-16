using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class EconomyService
    {
        private readonly ConfigTables _tables;
        private readonly IReadOnlyDifficultyProvider _difficulty;
        private readonly Random _rng;

        public float LaoZhouTrust { get; set; } = 0f; // 0..100

        public EconomyService(ConfigTables tables, IReadOnlyDifficultyProvider difficulty, int seed = 1337)
        {
            _tables = tables ?? throw new ArgumentNullException(nameof(tables));
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            _rng = new Random(seed);
        }

        public float GetScrapPriceMultiplier(WeatherSnapshot weather)
        {
            float baseMult = weather.StageId == WeatherStageId.ExtremeBlizzard ? 0.75f : 1.0f;
            float trustBonus = 1.0f + (LaoZhouTrust / 100f) * 0.15f;
            return baseMult * trustBonus;
        }

        public float GetBuyPrice(ItemConfig cfg, WeatherSnapshot weather)
        {
            if (cfg == null || cfg.BuyPrice < 0f) return -1f;
            float blizzardSurge = weather.StageId == WeatherStageId.ExtremeBlizzard ? 1.15f : 1.0f;
            return (float)Math.Round(cfg.BuyPrice * _difficulty.Current.ShopPriceMultiplier * blizzardSurge, 2);
        }

        public GameActionResult SellScrapSlot(int slotIndex, int count, InventorySystem inventory, PlayerSurvivalState survival, WeatherSnapshot weather, IEventBus bus)
        {
            var slot = inventory.GetSlot(slotIndex);
            if (slot == null || count <= 0 || slot.Count < count)
                return new GameActionResult(false, "无效的售卖数量。");
            if (!_tables.Items.TryGetValue(slot.ItemId, out var cfg) || cfg.SellPrice <= 0f)
                return new GameActionResult(false, "老周不收这件东西。");

            float unitPrice = cfg.SellPrice * GetScrapPriceMultiplier(weather);
            float earned = (float)Math.Round(unitPrice * count, 2);
            inventory.RemoveAtSlot(slotIndex, count);
            survival.CashYuan += earned;
            LaoZhouTrust = Math.Min(100f, LaoZhouTrust + count * 1.2f);

            bus?.Publish(new AudioCueEvent(AudioCueId.CoinDrop));
            bus?.Publish(new ToastNotificationEvent($"废品换现 +¥{earned:F2}（{cfg.Name} ×{count}）"));
            return new GameActionResult(true, $"获得 ¥{earned:F2}");
        }

        public GameActionResult SellAllScraps(InventorySystem inventory, PlayerSurvivalState survival, WeatherSnapshot weather, IEventBus bus)
        {
            float totalEarned = 0f;
            int totalItems = 0;
            float mult = GetScrapPriceMultiplier(weather);

            for (int i = inventory.Entries.Count - 1; i >= 0; i--)
            {
                var slot = inventory.Entries[i];
                if (_tables.Items.TryGetValue(slot.ItemId, out var cfg) && cfg.Category == ItemCategory.Scrap && cfg.SellPrice > 0f)
                {
                    totalEarned += cfg.SellPrice * mult * slot.Count;
                    totalItems += slot.Count;
                    inventory.RemoveAtSlot(i, slot.Count);
                }
            }

            if (totalItems == 0)
                return new GameActionResult(false, "背包里没有可换钱的废品。");

            totalEarned = (float)Math.Round(totalEarned, 2);
            survival.CashYuan += totalEarned;
            LaoZhouTrust = Math.Min(100f, LaoZhouTrust + Math.Min(8f, totalItems * 0.8f));
            bus?.Publish(new AudioCueEvent(AudioCueId.CoinDrop));
            bus?.Publish(new ToastNotificationEvent($"老周过秤结算：废品 {totalItems} 件，换现 ¥{totalEarned:F2}"));
            return new GameActionResult(true, $"换现 ¥{totalEarned:F2}");
        }

        public GameActionResult BuyItem(string shopId, string itemId, int count, InventorySystem inventory, PlayerSurvivalState survival, PlayerThermalState thermal, WeatherSnapshot weather, IEventBus bus)
        {
            if (count <= 0 || !_tables.Items.TryGetValue(itemId, out var cfg))
                return new GameActionResult(false, "商品不存在。");

            // Decency check for ConvenienceStore & Pharmacy (LaoZhou never refuses dirty customers)
            bool isFormalShop = !string.Equals(shopId, "hub_laozhou", StringComparison.Ordinal);
            if (isFormalShop)
            {
                float minDecency = thermal.IsWearingMask ? 40f : 25f;
                if (survival.Decency < minDecency)
                {
                    bus?.Publish(new AudioCueEvent(AudioCueId.GuardWhistle));
                    bus?.Publish(new ToastNotificationEvent("店员嫌你衣衫恶臭或面具骇人，强行将你逐出店外！（请摘面具或先烤干清理）", isWarning: true));
                    return new GameActionResult(false, "体面度不足，被便利店拒客驱离。");
                }
            }

            float unitPrice = GetBuyPrice(cfg, weather);
            if (unitPrice < 0f)
                return new GameActionResult(false, "该商店不出售此物品。");

            float totalCost = (float)Math.Round(unitPrice * count, 2);
            if (survival.CashYuan < totalCost)
                return new GameActionResult(false, $"现金不足（需 ¥{totalCost:F2}）。");
            if (!inventory.CanAddItem(itemId, count))
                return new GameActionResult(false, "背包空间不足！");

            survival.CashYuan -= totalCost;
            inventory.AddItem(itemId, count);
            if (string.Equals(shopId, "hub_laozhou", StringComparison.Ordinal))
            {
                LaoZhouTrust = Math.Min(100f, LaoZhouTrust + 1.5f);
            }

            bus?.Publish(new AudioCueEvent(AudioCueId.CoinDrop));
            bus?.Publish(new ToastNotificationEvent($"购入 {cfg.Name} ×{count}，花费 ¥{totalCost:F2}"));
            return new GameActionResult(true, $"购买成功");
        }

        /// <summary>
        /// Implements docs/03 Section 4.2:
        /// E(Beg) = B_zone * M_time * M_mask * (1 - P_evict)
        /// </summary>
        public (float ExpectedYuan, float EvictionProb) EvaluateBeggingHour(
            BeggingZoneType zoneType,
            GameTime time,
            WeatherSnapshot weather,
            bool isWearingMask,
            int continuousMinutes)
        {
            float bZone = zoneType switch
            {
                BeggingZoneType.StreetCorner => 1.5f,
                BeggingZoneType.SubwayExit => 4.0f,
                BeggingZoneType.CommercialEntrance => 6.5f,
                _ => 1.5f
            };

            float mTime;
            if (weather.StageId == WeatherStageId.ExtremeBlizzard)
                mTime = 0.1f;
            else if (time.Period == TimePeriod.Morning || time.Period == TimePeriod.Dusk)
                mTime = 1.3f;
            else if (time.Period == TimePeriod.Noon)
                mTime = 0.8f;
            else
                mTime = 0.2f;

            float mMask = isWearingMask ? 0.75f : 0.90f;

            float pEvict = zoneType == BeggingZoneType.CommercialEntrance ? 0.30f : 0.08f;
            if (isWearingMask) pEvict += 0.08f;
            if (continuousMinutes > 150) // > 2.5 hours anti-exploit lock
            {
                pEvict = Math.Max(pEvict, 0.85f);
            }
            pEvict = Math.Min(0.95f, pEvict);

            float expected = bZone * mTime * mMask * (1.0f - pEvict);
            return (expected, pEvict);
        }

        public void StepBeggingOneMinute(
            PlayerSurvivalState survival,
            PlayerThermalState thermal,
            GameTime time,
            WeatherSnapshot weather,
            IEventBus bus)
        {
            if (!survival.IsBegging) return;

            survival.ContinuousBeggingMinutes++;
            survival.BeggingMinuteAccumulator++;
            if (survival.BeggingMinuteAccumulator < 60) return;

            survival.BeggingMinuteAccumulator = 0;
            var (expected, pEvict) = EvaluateBeggingHour(
                survival.BeggingZone, time, weather, thermal.IsWearingMask, survival.ContinuousBeggingMinutes);

            if (_rng.NextDouble() < pEvict)
            {
                survival.IsBegging = false;
                survival.ContinuousBeggingMinutes = 0;
                float sanityHit = thermal.IsWearingMask ? 4.0f : 8.0f; // Mask halves humiliation hit
                survival.Sanity = Math.Max(0f, survival.Sanity - sanityHit);
                bus?.Publish(new AudioCueEvent(AudioCueId.GuardWhistle));
                bus?.Publish(new ToastNotificationEvent("保安吹哨驱赶：“别在这儿堵门，赶紧走！”乞讨被迫中断。", isWarning: true));
                return;
            }

            // High variance passerby roll: 78% (86% masked) ignore, 15% coin/water, 7% taunt
            double roll = _rng.NextDouble();
            double ignoreChance = thermal.IsWearingMask ? 0.86 : 0.78;
            if (roll < ignoreChance)
            {
                // Still earn small expected baseline from occasional coins if expected > 0.5
                float small = (float)Math.Round(expected * (0.35 + _rng.NextDouble() * 0.4), 2);
                if (small >= 0.2f)
                {
                    survival.CashYuan += small;
                    bus?.Publish(new AudioCueEvent(AudioCueId.CoinDrop));
                    bus?.Publish(new ToastNotificationEvent($"路人匆匆避开，角落硬纸板上零星多了 ¥{small:F2}。"));
                }
                else
                {
                    bus?.Publish(new ToastNotificationEvent("行人纷纷低头绕道，一小时过去分文未得。"));
                }
            }
            else if (roll < ignoreChance + 0.15)
            {
                float jackpot = (float)Math.Round(expected * (1.5 + _rng.NextDouble() * 1.4), 2);
                survival.CashYuan += jackpot;
                bus?.Publish(new AudioCueEvent(AudioCueId.CoinDrop));
                bus?.Publish(new ToastNotificationEvent($"一位心软老人停步放下一张零钱：+¥{jackpot:F2}。"));
            }
            else
            {
                float sanityLoss = thermal.IsWearingMask ? 3.5f : 7.0f;
                survival.Sanity = Math.Max(0f, survival.Sanity - sanityLoss);
                bus?.Publish(new ToastNotificationEvent("醉汉踢翻了你面前的纸板：“大高个戴破面具装什么可怜！”", isWarning: true));
            }
        }
    }
}
