using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class WeatherSimulator
    {
        private readonly ConfigTables _tables;
        private readonly IReadOnlyDifficultyProvider _difficulty;

        public WeatherSnapshot Current { get; private set; }

        public WeatherSimulator(ConfigTables tables, IReadOnlyDifficultyProvider difficulty)
        {
            _tables = tables ?? throw new ArgumentNullException(nameof(tables));
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            Current = Evaluate(new GameTime(1, 390, 0, TimePeriod.Dawn));
        }

        public WeatherSnapshot Step(GameTime time)
        {
            Current = Evaluate(time);
            return Current;
        }

        public WeatherSnapshot Evaluate(GameTime time)
        {
            var stage = _tables.GetWeatherStageForDay(time.Day);

            // Diurnal temperature curve: coldest at 04:30 (270 min), warmest at 14:30 (870 min).
            double phaseRad = ((time.MinuteOfDay - 270.0) / 1440.0) * Math.PI * 2.0;
            float warmthFactor = (float)(0.5 - 0.5 * Math.Cos(phaseRad)); // 0 at 04:30, 1 at 16:30

            float baseTemp = stage.NightMinTempC + (stage.DayMeanTempC - stage.NightMinTempC) * warmthFactor;
            int windLevel = stage.BaseWindLevel;
            float wetnessRate = stage.BaseWetnessRatePerMin;
            float snowAmount = stage.BaseSnowLevel;
            float visibility = stage.VisibilityMeters;

            // Endless sandbox (Day 46+): cyclical 15-day cold-snap blizzard every 15 days.
            if (stage.StageId == WeatherStageId.EndlessColdSnap)
            {
                int cycleDay = (time.Day - 46) % 15;
                if (cycleDay >= 11)
                {
                    baseTemp -= 7.0f;
                    windLevel = Math.Min(8, windLevel + 2);
                    snowAmount = 0.95f;
                    visibility = 8.0f;
                }
            }

            baseTemp += _difficulty.Current.AmbientTempOffsetCelsius;

            float groundWetness = stage.StageId switch
            {
                WeatherStageId.FreezingRain => 0.85f,
                WeatherStageId.SpringThaw => 0.72f,
                WeatherStageId.EarlySnow => 0.25f,
                _ => 0.12f
            };

            bool isDaylight = time.MinuteOfDay >= stage.SunriseMinutes && time.MinuteOfDay <= stage.SunsetMinutes;

            return new WeatherSnapshot(
                stage.StageId,
                baseTemp,
                windLevel,
                wetnessRate,
                snowAmount,
                groundWetness,
                visibility,
                isDaylight);
        }
    }
}
