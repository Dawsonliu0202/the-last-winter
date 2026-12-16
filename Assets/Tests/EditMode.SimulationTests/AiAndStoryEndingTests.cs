using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Simulation;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class AiAndStoryEndingTests
    {
        private JsonConfigLoader _configs;

        [SetUp]
        public void SetUp() => _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);

        [Test]
        public void StrayDog_ExZookeeperDualTrack_TamingRequires3Feedings()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());
            engine.ExecuteTravelZone(ZoneId.UnfinishedBuilding, 0);
            engine.Inventory.AddItem("food_bakery_bread", 3);

            var r1 = engine.AiEcosystem.FeedStrayDog("dog_building", engine.Inventory, engine.Survival, engine.EventBus);
            var r2 = engine.AiEcosystem.FeedStrayDog("dog_building", engine.Inventory, engine.Survival, engine.EventBus);
            var r3 = engine.AiEcosystem.FeedStrayDog("dog_building", engine.Inventory, engine.Survival, engine.EventBus);

            Assert.That(r1.Success && r2.Success && r3.Success, Is.True);
            Assert.That(engine.AiEcosystem.HasTrustedDog, Is.True);
        }

        [Test]
        public void Day46EndingTree_DistinguishesConcreteGhostAndWalkTheRoadAgain()
        {
            var bus1 = new InMemoryEventBus();
            var ghostEngine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                bus1, new GameCommandDispatcher(), startDay: 45, startMinuteOfDay: 1400);
            ghostEngine.Survival.CashYuan = 40f;
            ghostEngine.StepMinutes(420); // crosses Day 46 06:00
            Assert.That(ghostEngine.Survival.ReachedEnding, Is.EqualTo(EndingType.ConcreteGhost));

            var bus2 = new InMemoryEventBus();
            var goodEngine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                bus2, new GameCommandDispatcher(), startDay: 45, startMinuteOfDay: 1400);
            goodEngine.Survival.Humanity = 80f;
            goodEngine.Survival.CashYuan = 210f;
            goodEngine.Survival.CollectedMemoryIds.Add("quest_memory_bear");
            goodEngine.Survival.CollectedMemoryIds.Add("quest_memory_mask");
            goodEngine.Survival.CollectedMemoryIds.Add("quest_memory_axe");
            goodEngine.Survival.CollectedMemoryIds.Add("quest_memory_lawsuit");
            goodEngine.StepMinutes(420);
            Assert.That(goodEngine.Survival.ReachedEnding, Is.EqualTo(EndingType.WalkTheRoadAgain));
        }

        [Test]
        public void EndlessMode_Day46Plus_Triggers15DayColdSnapCycle()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher(), startDay: 46, startMinuteOfDay: 720, startInEndlessMode: true);
            var normalDay = engine.Weather.Evaluate(new GameTime(47, 720, 0, TimePeriod.Noon));
            var snapDay = engine.Weather.Evaluate(new GameTime(58, 720, 0, TimePeriod.Noon));

            Assert.That(normalDay.StageId, Is.EqualTo(WeatherStageId.EndlessColdSnap));
            Assert.That(snapDay.AmbientTempC, Is.LessThan(normalDay.AmbientTempC - 5f));
            Assert.That(snapDay.VisibilityMeters, Is.EqualTo(8.0f));
        }
    }
}
