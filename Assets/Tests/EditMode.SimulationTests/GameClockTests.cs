using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class GameClockTests
    {
        [Test]
        public void RealSecondsToGameMinutes_Matches1To1ScaleAndDayRollover()
        {
            var clock = new GameClock(startDay: 1, startMinuteOfDay: 1435); // 23:55
            Assert.That(clock.CurrentTime.Hour, Is.EqualTo(23));
            Assert.That(clock.CurrentTime.Minute, Is.EqualTo(55));
            Assert.That(clock.CurrentTime.Period, Is.EqualTo(TimePeriod.Night));

            int ticks = clock.AccumulateRealSeconds(5.0f);
            Assert.That(ticks, Is.EqualTo(5));
            for (int i = 0; i < ticks; i++) clock.AdvanceOneMinute();

            Assert.That(clock.Day, Is.EqualTo(2));
            Assert.That(clock.MinuteOfDay, Is.EqualTo(0));
            Assert.That(clock.TotalMinutesElapsed, Is.EqualTo(5));
        }

        [Test]
        public void Acceleration6x_IsClampedAndDriftFree()
        {
            var clock = new GameClock();
            clock.SetTimeScale(12.0f); // Should clamp to 6x
            Assert.That(clock.TimeScale, Is.EqualTo(6.0f));

            int totalTicks = 0;
            // 10 real seconds at 6x = 60 game minutes (1 game hour)
            for (int i = 0; i < 40; i++)
            {
                int stepTicks = clock.AccumulateRealSeconds(0.25f);
                totalTicks += stepTicks;
                for (int t = 0; t < stepTicks; t++) clock.AdvanceOneMinute();
            }

            Assert.That(totalTicks, Is.EqualTo(60));
            Assert.That(clock.CurrentTime.Hour, Is.EqualTo(7));
            Assert.That(clock.CurrentTime.Minute, Is.EqualTo(30));
        }
    }
}
