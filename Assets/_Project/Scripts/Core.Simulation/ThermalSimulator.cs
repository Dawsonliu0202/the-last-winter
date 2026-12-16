using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    /// <summary>
    /// Implements Concrete Winter's core thermodynamic equation from docs/03:
    /// T_eff = T_env - W_wind * (1 - R_windproof) - WetPenalty + H_fire + H_ground.
    /// </summary>
    public sealed class ThermalSimulator
    {
        private readonly IReadOnlyDifficultyProvider _difficulty;
        private readonly HeatSourceRegistry _heatSources;

        public ThermalSnapshot Current { get; private set; }

        public ThermalSimulator(IReadOnlyDifficultyProvider difficulty, HeatSourceRegistry heatSources)
        {
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            _heatSources = heatSources ?? throw new ArgumentNullException(nameof(heatSources));
        }

        public ThermalSnapshot EvaluateSnapshotOnly(PlayerThermalState player, WeatherSnapshot weather)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            return ComputeSnapshot(player, weather);
        }

        public ThermalSnapshot StepOneMinute(PlayerThermalState player, WeatherSnapshot weather)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));

            float fireHeat = _heatSources.SampleHeatBonusAt(player.Position);

            // Moisture update: dry near fire, wet outdoors during precipitation.
            if (fireHeat >= 5.0f)
            {
                player.CoatWetness = Math.Max(0f, player.CoatWetness - 0.015f);
            }
            else if (!player.IsIndoors && weather.WetnessRatePerMin > 0f)
            {
                player.CoatWetness = Math.Min(1.0f, player.CoatWetness + weather.WetnessRatePerMin);
            }

            var snapshot = ComputeSnapshot(player, weather);

            // Core body temperature convergence per game minute (winter coat neutral equilibrium at T_eff = +5.0C).
            const float neutralEquilibriumC = 5.0f;
            if (snapshot.EffectiveTempC >= neutralEquilibriumC)
            {
                float warmRate = 0.015f + (snapshot.EffectiveTempC - neutralEquilibriumC) * 0.0025f;
                player.BodyTempC = Math.Min(37.2f, player.BodyTempC + warmRate);
            }
            else
            {
                float deficit = neutralEquilibriumC - snapshot.EffectiveTempC;
                float coolRate = deficit * 0.00075f * _difficulty.Current.ThermalLossMultiplier;
                player.BodyTempC = Math.Max(26.0f, player.BodyTempC - coolRate);
            }

            Current = new ThermalSnapshot(
                player.BodyTempC,
                snapshot.EffectiveTempC,
                snapshot.AmbientTempC,
                snapshot.WindChillPenaltyC,
                snapshot.WetPenaltyC,
                snapshot.FireHeatBonusC,
                snapshot.GroundConductionC,
                player.CoatWetness,
                player.IsWearingMask,
                player.IsIndoors,
                ResolveHypothermiaStage(player.BodyTempC));

            return Current;
        }

        private ThermalSnapshot ComputeSnapshot(PlayerThermalState player, WeatherSnapshot weather)
        {
            float fireHeat = _heatSources.SampleHeatBonusAt(player.Position);

            // Wetness tiers (docs/03 Section 2.1).
            float wetPenalty;
            float effectiveWindproof;
            if (player.CoatWetness <= 0.30f)
            {
                wetPenalty = 0f;
                effectiveWindproof = player.CoatWindproof;
            }
            else if (player.CoatWetness <= 0.60f)
            {
                wetPenalty = 3.5f;
                effectiveWindproof = player.CoatWindproof * 0.5f;
            }
            else
            {
                wetPenalty = 9.0f;
                effectiveWindproof = 0f;
            }

            // Wind chill (0 indoors; 1.2C per wind level outdoors, scaled by shelter & mask).
            float rawWindChill = player.IsIndoors
                ? 0f
                : weather.WindLevel * 1.2f * Clamp01(1.0f - player.ShelterWindBlock);

            float windChillAfterCoat = rawWindChill * (1.0f - Clamp(effectiveWindproof, 0f, 0.95f));
            if (!player.IsWearingMask && windChillAfterCoat > 0f)
            {
                // Exposed face suffers +20% wind chill penalty without the clown mask.
                windChillAfterCoat *= 1.20f;
            }

            float groundConduction = ComputeGroundConduction(player);
            float tEnv = player.IsIndoors ? weather.AmbientTempC + 3.0f : weather.AmbientTempC;
            float tEff = tEnv - windChillAfterCoat - wetPenalty + fireHeat + groundConduction;

            Current = new ThermalSnapshot(
                player.BodyTempC,
                tEff,
                tEnv,
                windChillAfterCoat,
                wetPenalty,
                fireHeat,
                groundConduction,
                player.CoatWetness,
                player.IsWearingMask,
                player.IsIndoors,
                ResolveHypothermiaStage(player.BodyTempC));

            return Current;
        }

        private static float Clamp01(float value) => Clamp(value, 0f, 1f);

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static float ComputeGroundConduction(PlayerThermalState player)
        {
            if (!player.IsSleeping) return 0f;

            return player.SleepingBedding switch
            {
                BeddingTier.BareConcrete => -12.0f,
                BeddingTier.Tier1Cardboard => player.IsBeddingWet ? -10.0f : -3.0f,
                BeddingTier.Tier2FoamPad => 0.0f,
                BeddingTier.Tier3RaisedBed => 4.5f,
                _ => -12.0f
            };
        }

        public static HypothermiaStage ResolveHypothermiaStage(float bodyTempC)
        {
            if (bodyTempC >= 36.3f) return HypothermiaStage.Normal;
            if (bodyTempC >= 35.0f) return HypothermiaStage.Chilled;
            if (bodyTempC >= 33.5f) return HypothermiaStage.HypothermiaI;
            if (bodyTempC >= 31.5f) return HypothermiaStage.HypothermiaII;
            return HypothermiaStage.Freezing;
        }
    }
}
