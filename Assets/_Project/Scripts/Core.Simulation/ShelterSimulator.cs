using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class ShelterSimulator
    {
        private readonly ConfigTables _tables;

        public ShelterSimulator(ConfigTables tables)
        {
            _tables = tables ?? throw new ArgumentNullException(nameof(tables));
        }

        public void SyncHeatSources(WorldState world, ZoneId currentZone, int currentFloor, HeatSourceRegistry registry)
        {
            foreach (var shelter in world.Shelters.Values)
            {
                if (shelter.Zone == currentZone && shelter.FloorIndex == currentFloor)
                    registry.Register(shelter);
                else
                    registry.Unregister(shelter);
            }
        }

        public void StepOffZoneAndActiveSheltersOneMinute(
            WorldState world,
            GameTime currentTime,
            WeatherSnapshot weather,
            IReadOnlyDifficultyProvider difficulty,
            IEventBus eventBus)
        {
            // All 7 zones simulate stove burn & container refresh continuously in Pure C# memory
            foreach (var shelter in world.Shelters.Values)
            {
                if (shelter.RemainingFuelMinutes > 0f)
                {
                    shelter.RemainingFuelMinutes = Math.Max(0f, shelter.RemainingFuelMinutes - 1f);

                    // Exposed outdoor Tier 0/1 fire risks blowing out in blizzards
                    if (!shelter.IsIndoors && shelter.WindbreakTier == 0 && shelter.StoveTier <= 1 && weather.WindLevel >= 7)
                    {
                        shelter.RemainingFuelMinutes = Math.Max(0f, shelter.RemainingFuelMinutes - 1.5f);
                    }

                    if (shelter.CurrentSmokeLevel >= 3 && shelter.StoveTier < 3)
                    {
                        eventBus?.Publish(new SmokeEmittedEvent(shelter.Zone, shelter.Position, shelter.CurrentSmokeLevel));
                    }

                    if (shelter.RemainingFuelMinutes <= 0f)
                    {
                        shelter.CurrentFireHeatBonusC = 0f;
                        shelter.CurrentSmokeLevel = 0;
                    }
                }
            }

            // 21:00 - 22:00 Golden Hour bakery trash window + endless resource respawn
            foreach (var node in world.Nodes.Values)
            {
                if (node.Kind == WorldNodeKind.BakeryBackdoor && currentTime.MinuteOfDay == 1260) // 21:00
                {
                    node.IsDepleted = false;
                    node.LootState = LootState.Unsearched;
                    node.LootItems.Clear();
                    node.LootItems.Add(new ItemStack("food_bakery_bread", 2));
                    node.LootItems.Add(new ItemStack("scrap_plastic_bottle", 2));
                }
                else if (node.IsDepleted && node.RespawnAtMinute > 0 && currentTime.TotalMinutesElapsed >= node.RespawnAtMinute)
                {
                    if (node.Kind == WorldNodeKind.TrashBin || node.Kind == WorldNodeKind.TreeBranchPile || node.Kind == WorldNodeKind.CoalPile)
                    {
                        node.IsDepleted = false;
                        node.LootState = LootState.Unsearched;
                        node.Health = node.MaxHealth;
                        node.RespawnAtMinute = -1;
                    }
                }
            }
        }

        public GameActionResult AddFuel(ShelterState shelter, string fuelItemId, InventorySystem inventory, IEventBus eventBus)
        {
            if (shelter == null) return new GameActionResult(false, "未找到庇护所点位。");
            if (!shelter.FireAllowed) return new GameActionResult(false, "此处严禁明火，无法生火！");
            if (!_tables.Items.TryGetValue(fuelItemId, out var cfg) || cfg.FuelBurnMinutes <= 0f)
                return new GameActionResult(false, "该物品不可作为燃料。");
            if (!inventory.RemoveItem(fuelItemId, 1))
                return new GameActionResult(false, $"背包内缺少 {cfg.Name}。");

            shelter.IsClaimed = true;
            if (shelter.StoveTier == 0) shelter.StoveTier = 1;
            shelter.RemainingFuelMinutes += cfg.FuelBurnMinutes;
            shelter.CurrentFireHeatBonusC = Math.Max(shelter.CurrentFireHeatBonusC, cfg.FuelHeatBonus);
            int smokeReduction = shelter.StoveTier >= 3 ? 3 : (shelter.StoveTier == 2 ? 1 : 0);
            shelter.CurrentSmokeLevel = Math.Max(0, cfg.SmokeLevel - smokeReduction);

            eventBus?.Publish(new AudioCueEvent(AudioCueId.FireIgnite));
            if (shelter.CurrentSmokeLevel >= 3)
            {
                eventBus?.Publish(new ToastNotificationEvent("浓烟滚滚升起！极易引来保安巡查扑灭火堆！", isWarning: true));
            }
            else
            {
                eventBus?.Publish(new ToastNotificationEvent($"向炉中添入 {cfg.Name}，火势维持 {shelter.RemainingFuelMinutes / 60f:F1} 小时。"));
            }
            return new GameActionResult(true, "已添柴生火。");
        }

        public GameActionResult UpgradePart(ShelterState shelter, ShelterPartType partType, InventorySystem inventory, GameClock clock, IEventBus eventBus)
        {
            if (shelter == null) return new GameActionResult(false, "附近没有可建造的庇护所点位。");

            int nextTier = partType switch
            {
                ShelterPartType.WindbreakWall => shelter.WindbreakTier + 1,
                ShelterPartType.SleepingLayer => shelter.SleepingTier + 1,
                ShelterPartType.HeatStove => shelter.StoveTier + 1,
                ShelterPartType.AlertBell => shelter.HasAlertBell ? 2 : 1,
                ShelterPartType.StorageBox => shelter.HasStorageBox ? 2 : 1,
                ShelterPartType.RepairBench => shelter.HasRepairBench ? 2 : 1,
                _ => 99
            };

            var upgrade = _tables.GetShelterUpgrade(partType, nextTier);
            if (upgrade == null)
                return new GameActionResult(false, "该部件已达最高建造等级。");

            foreach (var ing in upgrade.Ingredients)
            {
                if (!inventory.HasItem(ing.Id, ing.Count))
                {
                    string itemName = _tables.Items.TryGetValue(ing.Id, out var c) ? c.Name : ing.Id;
                    return new GameActionResult(false, $"缺少材料：{itemName} ×{ing.Count}");
                }
            }

            foreach (var ing in upgrade.Ingredients)
            {
                inventory.RemoveItem(ing.Id, ing.Count);
            }

            shelter.IsClaimed = true;
            switch (partType)
            {
                case ShelterPartType.WindbreakWall: shelter.WindbreakTier = nextTier; break;
                case ShelterPartType.SleepingLayer: shelter.SleepingTier = nextTier; break;
                case ShelterPartType.HeatStove: shelter.StoveTier = nextTier; break;
                case ShelterPartType.AlertBell: shelter.HasAlertBell = true; break;
                case ShelterPartType.StorageBox: shelter.HasStorageBox = true; break;
                case ShelterPartType.RepairBench: shelter.HasRepairBench = true; break;
            }

            eventBus?.Publish(new ToastNotificationEvent($"建造完成：{upgrade.Name}"));
            return new GameActionResult(true, upgrade.Name);
        }
    }
}
