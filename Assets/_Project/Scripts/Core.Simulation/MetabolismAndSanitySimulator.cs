using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class MetabolismAndSanitySimulator
    {
        private readonly IReadOnlyDifficultyProvider _difficulty;

        public MetabolismAndSanitySimulator(IReadOnlyDifficultyProvider difficulty)
        {
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
        }

        public void StepOneMinute(
            PlayerSurvivalState survival,
            PlayerThermalState thermalState,
            ThermalSnapshot thermal,
            WeatherSnapshot weather,
            InventorySystem inventory,
            bool hasLaoLangCompanion,
            bool hasTrustedDog,
            IEventBus eventBus)
        {
            if (!survival.IsAlive) return;

            float carryKg = inventory.GetTotalWeightKg();
            bool overweight = carryKg > inventory.BaseMaxCarryWeightKg;
            bool isSleeping = thermalState.IsSleeping;

            // 1. Hunger & Stamina (192cm/100kg high metabolism from docs/03 Section 3.1)
            float hungerPerHour = 3.2f;
            if (!isSleeping && !survival.IsBegging)
            {
                if (overweight && survival.IsMovingThisMinute)
                    hungerPerHour = 8.5f;
                else if (survival.IsMovingThisMinute)
                    hungerPerHour = survival.IsRunning ? 6.8f : 5.0f;
            }

            if (survival.WarmFoodBuffMinutes > 0)
            {
                survival.WarmFoodBuffMinutes--;
                thermalState.BodyTempC = Math.Min(37.2f, thermalState.BodyTempC + 0.015f);
            }

            // Alcohol delayed hypothermia trap (15 min after drinking -> -2.0C sudden drop)
            for (int i = survival.PendingAlcoholDrops.Count - 1; i >= 0; i--)
            {
                var entry = survival.PendingAlcoholDrops[i];
                entry.TriggerInMinutes--;
                if (entry.TriggerInMinutes <= 0)
                {
                    thermalState.BodyTempC = Math.Max(26.0f, thermalState.BodyTempC - entry.BodyTempDropC);
                    survival.PendingAlcoholDrops.RemoveAt(i);
                    eventBus?.Publish(new ToastNotificationEvent("劣质白酒劲头退去，血管扩张导致核心体温骤降！", isWarning: true));
                }
            }

            // Newspaper coat lining dissolves if soaked > 60%
            if (survival.CoatLiningIsNewspaper && thermalState.CoatWetness > 0.60f)
            {
                survival.CoatLiningIsNewspaper = false;
                survival.CoatLiningInstalled = false;
                thermalState.CoatWindproof = 0.45f;
                eventBus?.Publish(new ToastNotificationEvent("填在军大衣里的旧报纸被雨雪浸透烂掉了！", isWarning: true));
            }

            float hungerDelta = (hungerPerHour / 60f) * _difficulty.Current.HungerDrainMultiplier;
            survival.Hunger = Math.Max(0f, survival.Hunger - hungerDelta);

            if (isSleeping)
            {
                float stamRegen = thermal.Stage >= HypothermiaStage.Chilled ? 12.5f / 60f : 25.0f / 60f;
                if (survival.CurrentZone == ZoneId.BridgeHub && survival.ActiveSleepShelterId.Contains("steam"))
                {
                    stamRegen *= 0.5f; // 192cm tight steam vent halves rest recovery
                }
                survival.Stamina = Math.Min(survival.MaxStamina, survival.Stamina + stamRegen);
                if (thermal.EffectiveTempC >= 3.0f && survival.Hunger > 25f && !survival.HasIllness(IllnessType.Laceration))
                {
                    survival.Health = Math.Min(survival.EffectiveMaxHealth, survival.Health + (2.0f / 60f));
                }
            }
            else if (overweight && survival.IsMovingThisMinute)
            {
                survival.Stamina = Math.Max(0f, survival.Stamina - (12.0f / 60f));
            }
            else if (survival.IsRunning && survival.IsMovingThisMinute)
            {
                survival.Stamina = Math.Max(0f, survival.Stamina - (20.0f / 60f));
            }
            else
            {
                float idleRegen = thermal.Stage >= HypothermiaStage.Chilled ? (8.0f / 60f) : (12.0f / 60f);
                survival.Stamina = Math.Min(survival.MaxStamina, survival.Stamina + idleRegen);
            }

            // Starvation health drain
            if (survival.Hunger <= 0f)
            {
                survival.Health = Math.Max(0f, survival.Health - (4.5f / 60f));
            }

            // Hypothermia health drain (docs/03 Section 2.2)
            if (thermal.Stage == HypothermiaStage.HypothermiaII)
            {
                survival.Health = Math.Max(0f, survival.Health - (1.5f / 60f));
            }
            else if (thermal.Stage == HypothermiaStage.Freezing)
            {
                survival.Health = Math.Max(0f, survival.Health - (6.0f / 60f));
            }

            // 2. Sanity / Isolation (docs/03 Section 3.3)
            float sanityPerHour = 0f;
            if (!weather.IsDaylight && thermal.FireHeatBonusC < 4f)
            {
                sanityPerHour -= 5.0f;
            }
            if (thermal.CoatWetness > 0.3f && thermal.BodyTempC < 36.0f)
            {
                sanityPerHour -= 3.0f;
            }
            if (survival.IsBegging)
            {
                sanityPerHour -= 4.0f;
            }
            if (survival.CurrentZone == ZoneId.AbandonedPark)
            {
                sanityPerHour -= weather.IsDaylight ? 7.0f : 12.0f;
            }
            if (survival.IsIndoorsDarkness && !survival.LightActive)
            {
                sanityPerHour -= 6.0f;
            }
            if (survival.EmptyNestLonelyMinutes > 0)
            {
                survival.EmptyNestLonelyMinutes--;
                sanityPerHour -= 1.5f;
            }
            if (thermalState.IsWearingMask && !weather.IsDaylight)
            {
                // Prolonged mask at night adds +15% isolation drain
                if (sanityPerHour < 0f) sanityPerHour *= 1.15f;
            }

            if (thermal.FireHeatBonusC >= 8f)
            {
                sanityPerHour += 2.0f;
                if (hasLaoLangCompanion) sanityPerHour += 2.5f;
                if (hasTrustedDog) sanityPerHour += 1.2f;
                if (survival.HasRadio) sanityPerHour += 1.5f;
            }

            float sanityDelta = (sanityPerHour / 60f) * (sanityPerHour < 0f ? _difficulty.Current.SanityDrainMultiplier : 1.0f);
            survival.Sanity = Clamp(survival.Sanity + sanityDelta, 0f, survival.MaxSanity);

            // Light fuel consumption
            if (survival.LightActive)
            {
                survival.LightFuelMinutes = Math.Max(0f, survival.LightFuelMinutes - 1f);
                if (survival.LightFuelMinutes <= 0f)
                {
                    survival.LightActive = false;
                    eventBus?.Publish(new ToastNotificationEvent("手头光源燃料耗尽，四周重新陷入漆黑！", isWarning: true));
                }
            }

            // Clamp health and check death
            if (survival.Health > survival.EffectiveMaxHealth)
            {
                survival.Health = survival.EffectiveMaxHealth;
            }
            if (survival.Health <= 0f)
            {
                survival.Health = 0f;
                survival.IsAlive = false;
                survival.DeathReason = thermal.Stage >= HypothermiaStage.HypothermiaII
                    ? "失温冻僵于灰港寒夜"
                    : (survival.Hunger <= 0f ? "饥寒交迫倒在水泥地上" : "伤病交加不治身亡");
            }
        }

        public static float ComputeMoveSpeedMultiplier(PlayerSurvivalState survival, ThermalSnapshot thermal, InventorySystem inventory, WeatherSnapshot weather)
        {
            float mult = 1.0f;
            if (inventory.GetTotalWeightKg() > inventory.BaseMaxCarryWeightKg) mult *= 0.70f;
            if (thermal.Stage == HypothermiaStage.Chilled) mult *= 0.95f;
            else if (thermal.Stage == HypothermiaStage.HypothermiaI) mult *= 0.82f;
            else if (thermal.Stage >= HypothermiaStage.HypothermiaII) mult *= 0.65f;
            if (weather.StageId == WeatherStageId.ExtremeBlizzard && !thermal.IsIndoors) mult *= 0.85f;
            if (survival.IsCrouching) mult *= 0.55f;
            else if (survival.IsRunning && survival.Stamina > 5f && thermal.Stage < HypothermiaStage.HypothermiaII && inventory.GetTotalWeightKg() <= inventory.BaseMaxCarryWeightKg)
                mult *= 1.38f;
            return mult;
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    }
}
