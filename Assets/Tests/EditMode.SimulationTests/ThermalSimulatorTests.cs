using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Simulation;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class ThermalSimulatorTests
    {
        private JsonConfigLoader _configs;

        [SetUp]
        public void SetUp()
        {
            _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);
        }

        [Test]
        public void WetCoatExceeding60Percent_ZeroesInsulationAndAppliesMinus9C()
        {
            var registry = new HeatSourceRegistry();
            var sim = new ThermalSimulator(StaticDifficultyProvider.CreateStandard(), registry);
            var weather = new WeatherSnapshot(WeatherStageId.FreezingRain, -2.0f, 5, 0f, 0f, 0.8f, 35f, true);

            var dryPlayer = new PlayerThermalState { CoatWetness = 0.1f, CoatWindproof = 0.45f, IsWearingMask = true };
            var soakedPlayer = new PlayerThermalState { CoatWetness = 0.75f, CoatWindproof = 0.45f, IsWearingMask = true };

            var drySnap = sim.EvaluateSnapshotOnly(dryPlayer, weather);
            var soakedSnap = sim.EvaluateSnapshotOnly(soakedPlayer, weather);

            // Wind=5 => 6.0C raw wind. Dry loses 6.0*(1-0.45)=3.3C. Soaked loses 6.0C wind + 9.0C wet penalty.
            Assert.That(drySnap.WetPenaltyC, Is.EqualTo(0f));
            Assert.That(soakedSnap.WetPenaltyC, Is.EqualTo(9.0f));
            Assert.That(drySnap.EffectiveTempC - soakedSnap.EffectiveTempC, Is.EqualTo(11.7f).Within(0.05f));
        }

        [Test]
        public void ClownMaskToggle_AffectsExposedFaceWindChill()
        {
            var sim = new ThermalSimulator(StaticDifficultyProvider.CreateStandard(), new HeatSourceRegistry());
            var weather = new WeatherSnapshot(WeatherStageId.EarlySnow, -10f, 5, 0f, 0.4f, 0.2f, 24f, true);

            var maskOn = sim.EvaluateSnapshotOnly(new PlayerThermalState { IsWearingMask = true }, weather);
            var maskOff = sim.EvaluateSnapshotOnly(new PlayerThermalState { IsWearingMask = false }, weather);

            Assert.That(maskOff.WindChillPenaltyC, Is.EqualTo(maskOn.WindChillPenaltyC * 1.20f).Within(0.01f));
            Assert.That(maskOn.EffectiveTempC, Is.GreaterThan(maskOff.EffectiveTempC));
        }

        [Test]
        public void BarrelStove_OneMeterWarmth_HeatsAndDriesAt1m_ZeroBeyond3Point2m()
        {
            var registry = new HeatSourceRegistry();
            var stove = new BarrelStoveHeatSource("stove_1", new Vector2D(0f, 0f));
            registry.Register(stove);

            var sim = new ThermalSimulator(StaticDifficultyProvider.CreateStandard(), registry);
            var weather = new WeatherSnapshot(WeatherStageId.EarlySnow, -12f, 0, 0f, 0.5f, 0.2f, 20f, false);

            var nearPlayer = new PlayerThermalState
            {
                Position = new Vector2D(1.0f, 0f),
                BodyTempC = 34.5f,
                CoatWetness = 0.50f,
                IsIndoors = true
            };
            var farPlayer = new PlayerThermalState
            {
                Position = new Vector2D(4.0f, 0f),
                BodyTempC = 34.5f,
                CoatWetness = 0.50f,
                IsIndoors = true
            };

            var nearSnap = sim.StepOneMinute(nearPlayer, weather);
            var farSnap = sim.StepOneMinute(farPlayer, weather);

            Assert.That(nearSnap.FireHeatBonusC, Is.GreaterThan(15f));
            Assert.That(farSnap.FireHeatBonusC, Is.EqualTo(0f));
            Assert.That(nearPlayer.CoatWetness, Is.LessThan(0.50f)); // Drying by fire
            Assert.That(nearPlayer.BodyTempC, Is.GreaterThan(34.5f)); // Warming up
            Assert.That(farPlayer.BodyTempC, Is.LessThan(34.5f));   // Losing heat
        }

        [Test]
        public void SleepingGroundConduction_ConcreteDrains_Tier3BedWarms()
        {
            var sim = new ThermalSimulator(StaticDifficultyProvider.CreateStandard(), new HeatSourceRegistry());
            var weather = new WeatherSnapshot(WeatherStageId.EarlySnow, -5f, 0, 0f, 0f, 0f, 20f, false);

            var concrete = sim.EvaluateSnapshotOnly(new PlayerThermalState
            {
                IsIndoors = true, IsSleeping = true, SleepingBedding = BeddingTier.BareConcrete
            }, weather);
            var tier3 = sim.EvaluateSnapshotOnly(new PlayerThermalState
            {
                IsIndoors = true, IsSleeping = true, SleepingBedding = BeddingTier.Tier3RaisedBed
            }, weather);

            Assert.That(concrete.GroundConductionC, Is.EqualTo(-12.0f));
            Assert.That(tier3.GroundConductionC, Is.EqualTo(4.5f));
            Assert.That(tier3.EffectiveTempC - concrete.EffectiveTempC, Is.EqualTo(16.5f).Within(0.01f));
        }

        [Test]
        public void SimulationEngine_PublishesEventsAndRespectsDifficultyLossMultiplier()
        {
            var busStd = new InMemoryEventBus();
            var engineStd = new SimulationEngine(
                _configs,
                new StaticDifficultyProvider(new DifficultyProfile { ThermalLossMultiplier = 1.0f }),
                busStd,
                new GameCommandDispatcher());

            var busHard = new InMemoryEventBus();
            var engineHard = new SimulationEngine(
                _configs,
                new StaticDifficultyProvider(new DifficultyProfile { ThermalLossMultiplier = 1.6f }),
                busHard,
                new GameCommandDispatcher());

            int tickEvents = 0;
            using var sub = busStd.Subscribe<TickAdvancedEvent>(_ => tickEvents++);

            engineStd.StepMinutes(60);
            engineHard.StepMinutes(60);

            Assert.That(tickEvents, Is.EqualTo(60));
            Assert.That(engineHard.Player.BodyTempC, Is.LessThan(engineStd.Player.BodyTempC));
            Assert.That(ThermalSimulator.ResolveHypothermiaStage(34.2f), Is.EqualTo(HypothermiaStage.HypothermiaI));
            Assert.That(ThermalSimulator.ResolveHypothermiaStage(31.0f), Is.EqualTo(HypothermiaStage.Freezing));
        }
    }
}
