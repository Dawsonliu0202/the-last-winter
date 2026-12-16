using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    /// <summary>
    /// 24 real minutes = 1 game day (1 real second = 1 game minute).
    /// Supports 1x..6x acceleration with deterministic integer-minute tick accumulation.
    /// </summary>
    public sealed class GameClock
    {
        public const int MinutesPerDay = 1440;
        public const int MaxTicksPerStep = 6;

        private float _accumulatorSeconds;

        public int Day { get; private set; }
        public int MinuteOfDay { get; private set; }
        public long TotalMinutesElapsed { get; private set; }
        public float TimeScale { get; private set; } = 1.0f;

        public GameTime CurrentTime => new GameTime(Day, MinuteOfDay, TotalMinutesElapsed, ResolvePeriod(MinuteOfDay));

        public GameClock(int startDay = 1, int startMinuteOfDay = 390)
        {
            if (startDay < 1) throw new ArgumentOutOfRangeException(nameof(startDay));
            if (startMinuteOfDay < 0 || startMinuteOfDay >= MinutesPerDay)
                throw new ArgumentOutOfRangeException(nameof(startMinuteOfDay));

            Day = startDay;
            MinuteOfDay = startMinuteOfDay;
            TotalMinutesElapsed = 0;
        }

        public void SetTimeScale(float scale)
        {
            if (scale < 1.0f) scale = 1.0f;
            if (scale > 6.0f) scale = 6.0f;
            TimeScale = scale;
        }

        public int AccumulateRealSeconds(float deltaRealSeconds)
        {
            if (deltaRealSeconds <= 0f) return 0;

            _accumulatorSeconds += deltaRealSeconds * TimeScale;
            int ticks = (int)Math.Floor(_accumulatorSeconds);
            if (ticks <= 0) return 0;

            if (ticks > MaxTicksPerStep)
            {
                ticks = MaxTicksPerStep;
                _accumulatorSeconds = 0f;
            }
            else
            {
                _accumulatorSeconds -= ticks;
            }
            return ticks;
        }

        public GameTime AdvanceOneMinute()
        {
            MinuteOfDay++;
            TotalMinutesElapsed++;
            if (MinuteOfDay >= MinutesPerDay)
            {
                MinuteOfDay -= MinutesPerDay;
                Day++;
            }
            return CurrentTime;
        }

        public static TimePeriod ResolvePeriod(int minuteOfDay)
        {
            if (minuteOfDay >= 330 && minuteOfDay < 480) return TimePeriod.Dawn;     // 05:30 - 08:00
            if (minuteOfDay >= 480 && minuteOfDay < 690) return TimePeriod.Morning;  // 08:00 - 11:30
            if (minuteOfDay >= 690 && minuteOfDay < 930) return TimePeriod.Noon;     // 11:30 - 15:30
            if (minuteOfDay >= 930 && minuteOfDay < 1140) return TimePeriod.Dusk;    // 15:30 - 19:00
            return TimePeriod.Night;                                                 // 19:00 - 05:30
        }
    }
}
