using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Simulation;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class WeatherSimulatorTests
    {
        private JsonConfigLoader _configs;

        [SetUp]
        public void SetUp()
        {
            _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);
        }

        [Test]
        public void FourStagesAndEndlessCycle_ResolveCorrectly()
        {
            var sim = new WeatherSimulator(_configs.Tables, StaticDifficultyProvider.CreateStandard());

            var d5 = sim.Evaluate(new GameTime(5, 840, 0, TimePeriod.Noon));
            var d20 = sim.Evaluate(new GameTime(20, 840, 0, TimePeriod.Noon));
            var d33 = sim.Evaluate(new GameTime(33, 270, 0, TimePeriod.Night));
            var d43 = sim.Evaluate(new GameTime(43, 840, 0, TimePeriod.Noon));
            var d58BlizzardCycle = sim.Evaluate(new GameTime(58, 270, 0, TimePeriod.Night)); // (58-46)%15 == 12 >= 11

            Assert.That(d5.StageId, Is.EqualTo(WeatherStageId.FreezingRain));
            Assert.That(d20.StageId, Is.EqualTo(WeatherStageId.EarlySnow));
            Assert.That(d33.StageId, Is.EqualTo(WeatherStageId.ExtremeBlizzard));
            Assert.That(d33.AmbientTempC, Is.LessThan(-20f));
            Assert.That(d33.VisibilityMeters, Is.LessThanOrEqualTo(8f));
            Assert.That(d43.StageId, Is.EqualTo(WeatherStageId.SpringThaw));
            Assert.That(d58BlizzardCycle.StageId, Is.EqualTo(WeatherStageId.EndlessColdSnap));
            Assert.That(d58BlizzardCycle.AmbientTempC, Is.LessThan(-25f));
        }

        [Test]
        public void DifficultyOffset_ShiftsAmbientTemperature()
        {
            var story = new StaticDifficultyProvider(new DifficultyProfile { AmbientTempOffsetCelsius = 4.0f });
            var ironman = new StaticDifficultyProvider(new DifficultyProfile { AmbientTempOffsetCelsius = -4.0f });

            var storySim = new WeatherSimulator(_configs.Tables, story);
            var ironSim = new WeatherSimulator(_configs.Tables, ironman);

            var time = new GameTime(15, 600, 0, TimePeriod.Morning);
            Assert.That(storySim.Evaluate(time).AmbientTempC - ironSim.Evaluate(time).AmbientTempC,
                Is.EqualTo(8.0f).Within(0.01f));
        }
    }
}
