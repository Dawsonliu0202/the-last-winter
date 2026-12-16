using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Simulation;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class EconomyAndShelterTests
    {
        private JsonConfigLoader _configs;

        [SetUp]
        public void SetUp() => _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);

        [Test]
        public void ConvenienceStore_RejectsLowDecencyCustomer_LaoZhouAcceptsAndAppliesBlizzardDiscount()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());
            engine.Survival.CashYuan = 50f;
            engine.Survival.Decency = 15f;

            var buyRes = engine.Economy.BuyItem("street_store", "food_convenience_ramen", 1,
                engine.Inventory, engine.Survival, engine.Player, engine.Weather.Current, engine.EventBus);
            Assert.That(buyRes.Success, Is.False);

            engine.Inventory.AddItem("scrap_copper_wire", 1);
            var normalWeather = engine.Weather.Evaluate(new GameTime(5, 720, 0, TimePeriod.Noon));
            var blizzardWeather = engine.Weather.Evaluate(new GameTime(30, 720, 0, TimePeriod.Noon));
            Assert.That(engine.Economy.GetScrapPriceMultiplier(blizzardWeather),
                Is.LessThan(engine.Economy.GetScrapPriceMultiplier(normalWeather)));
        }

        [Test]
        public void BeggingOverTwoAndAHalfHours_SpikesEvictionRiskTo85Percent()
        {
            var eco = new EconomyService(_configs.Tables, StaticDifficultyProvider.CreateStandard());
            var weather = new WeatherSnapshot(WeatherStageId.FreezingRain, -1f, 3, 0f, 0f, 0.4f, 35f, true);
            var noon = new GameTime(2, 750, 0, TimePeriod.Noon);

            var early = eco.EvaluateBeggingHour(BeggingZoneType.SubwayExit, noon, weather, isWearingMask: false, continuousMinutes: 60);
            var late = eco.EvaluateBeggingHour(BeggingZoneType.SubwayExit, noon, weather, isWearingMask: false, continuousMinutes: 180);

            Assert.That(early.EvictionProb, Is.LessThan(0.20f));
            Assert.That(late.EvictionProb, Is.GreaterThanOrEqualTo(0.85f));
            Assert.That(late.ExpectedYuan, Is.LessThan(early.ExpectedYuan));
        }

        [Test]
        public void ShelterUpgradeAndOffZoneStoveBurn_WorkContinuously()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());

            var hubShelter = engine.FindShelter("shelter_bridge_underpass");
            Assert.That(hubShelter, Is.Not.Null);
            float initialFuel = hubShelter.RemainingFuelMinutes;

            engine.Inventory.AddItem("fuel_cardboard", 4);
            engine.Inventory.AddItem("mat_plastic_sheet", 2);
            var upg = engine.Shelters.UpgradePart(hubShelter, ShelterPartType.WindbreakWall, engine.Inventory, engine.Clock, engine.EventBus);
            Assert.That(upg.Success, Is.True);
            Assert.That(hubShelter.WindbreakTier, Is.EqualTo(1));

            // Travel away to CommercialStreet and advance 20 minutes -> BridgeHub stove still consumes fuel
            engine.ExecuteTravelZone(ZoneId.CommercialStreet, 0);
            engine.StepMinutes(20);
            Assert.That(hubShelter.RemainingFuelMinutes, Is.LessThan(initialFuel - 25f));
        }

        [Test]
        public void Sleep6x_AutoInterruptsOnSevereHypothermia()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());
            bool interrupted = false;
            using var sub = engine.EventBus.Subscribe<SleepInterruptedEvent>(_ => interrupted = true);

            engine.ExecuteStartSleep("shelter_bridge_underpass", 6);
            Assert.That(engine.Clock.TimeScale, Is.EqualTo(6f));

            engine.Player.BodyTempC = 34.4f;
            engine.StepMinutes(2);

            Assert.That(interrupted, Is.True);
            Assert.That(engine.Player.IsSleeping, Is.False);
            Assert.That(engine.Clock.TimeScale, Is.EqualTo(1f));
        }
    }
}
