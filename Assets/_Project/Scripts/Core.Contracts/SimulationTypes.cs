using System;

namespace ConcreteWinter.Core.Contracts
{
    public readonly struct Vector2D : IEquatable<Vector2D>
    {
        public float X { get; }
        public float Z { get; }

        public Vector2D(float x, float z)
        {
            X = x;
            Z = z;
        }

        public static float Distance(Vector2D a, Vector2D b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public bool Equals(Vector2D other) => X.Equals(other.X) && Z.Equals(other.Z);
        public override bool Equals(object obj) => obj is Vector2D other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Z);
        public override string ToString() => $"({X:F2}, {Z:F2})";
    }

    public enum TimePeriod
    {
        Dawn = 0,
        Morning = 1,
        Noon = 2,
        Dusk = 3,
        Night = 4
    }

    public enum WeatherStageId
    {
        FreezingRain = 0,
        EarlySnow = 1,
        ExtremeBlizzard = 2,
        SpringThaw = 3,
        EndlessColdSnap = 4
    }

    public enum HypothermiaStage
    {
        Normal = 0,
        Chilled = 1,
        HypothermiaI = 2,
        HypothermiaII = 3,
        Freezing = 4
    }

    public enum BeddingTier
    {
        BareConcrete = 0,
        Tier1Cardboard = 1,
        Tier2FoamPad = 2,
        Tier3RaisedBed = 3
    }

    public readonly struct GameTime
    {
        public int Day { get; }
        public int MinuteOfDay { get; }
        public long TotalMinutesElapsed { get; }
        public TimePeriod Period { get; }

        public int Hour => MinuteOfDay / 60;
        public int Minute => MinuteOfDay % 60;

        public GameTime(int day, int minuteOfDay, long totalMinutesElapsed, TimePeriod period)
        {
            Day = day;
            MinuteOfDay = minuteOfDay;
            TotalMinutesElapsed = totalMinutesElapsed;
            Period = period;
        }

        public string FormatClock() => $"Day {Day} {Hour:00}:{Minute:00}";
    }

    public readonly struct WeatherSnapshot
    {
        public WeatherStageId StageId { get; }
        public float AmbientTempC { get; }
        public int WindLevel { get; }
        public float WetnessRatePerMin { get; }
        public float SnowAmount { get; }
        public float GroundWetness { get; }
        public float VisibilityMeters { get; }
        public bool IsDaylight { get; }

        public WeatherSnapshot(
            WeatherStageId stageId,
            float ambientTempC,
            int windLevel,
            float wetnessRatePerMin,
            float snowAmount,
            float groundWetness,
            float visibilityMeters,
            bool isDaylight)
        {
            StageId = stageId;
            AmbientTempC = ambientTempC;
            WindLevel = windLevel;
            WetnessRatePerMin = wetnessRatePerMin;
            SnowAmount = snowAmount;
            GroundWetness = groundWetness;
            VisibilityMeters = visibilityMeters;
            IsDaylight = isDaylight;
        }
    }

    public readonly struct ThermalSnapshot
    {
        public float BodyTempC { get; }
        public float EffectiveTempC { get; }
        public float AmbientTempC { get; }
        public float WindChillPenaltyC { get; }
        public float WetPenaltyC { get; }
        public float FireHeatBonusC { get; }
        public float GroundConductionC { get; }
        public float CoatWetness { get; }
        public bool IsWearingMask { get; }
        public bool IsIndoors { get; }
        public HypothermiaStage Stage { get; }

        public ThermalSnapshot(
            float bodyTempC,
            float effectiveTempC,
            float ambientTempC,
            float windChillPenaltyC,
            float wetPenaltyC,
            float fireHeatBonusC,
            float groundConductionC,
            float coatWetness,
            bool isWearingMask,
            bool isIndoors,
            HypothermiaStage stage)
        {
            BodyTempC = bodyTempC;
            EffectiveTempC = effectiveTempC;
            AmbientTempC = ambientTempC;
            WindChillPenaltyC = windChillPenaltyC;
            WetPenaltyC = wetPenaltyC;
            FireHeatBonusC = fireHeatBonusC;
            GroundConductionC = groundConductionC;
            CoatWetness = coatWetness;
            IsWearingMask = isWearingMask;
            IsIndoors = isIndoors;
            Stage = stage;
        }
    }
}
