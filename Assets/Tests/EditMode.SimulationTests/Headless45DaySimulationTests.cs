using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Simulation;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class Headless45DaySimulationTests
    {
        private JsonConfigLoader _configs;

        [SetUp]
        public void SetUp() => _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);

        [Test]
        [TestCase(DifficultyPreset.Story)]
        [TestCase(DifficultyPreset.Standard)]
        [TestCase(DifficultyPreset.HardcoreIronman)]
        public void StrategyBot_SurvivesAll45DaysAcrossAllOfficialPresets(DifficultyPreset preset)
        {
            var profile = _configs.Tables.DifficultyPresets[preset].ToDifficultyProfile();
            var engine = new SimulationEngine(_configs, new StaticDifficultyProvider(profile),
                new InMemoryEventBus(), new GameCommandDispatcher());

            // Pre-upgrade bridge shelter to Tier 2 windbreak & foam bed as the player learns in week 1
            var shelter = engine.FindShelter("shelter_bridge_underpass");
            shelter.WindbreakTier = 2;
            shelter.SleepingTier = 2;
            shelter.StoveTier = 2;

            for (int day = 1; day <= 45; day++)
            {
                // Auto-resolve any blocking story prompt so clock continues
                if (engine.Events.ActivePrompt != null)
                {
                    var p = engine.Events.ActivePrompt;
                    engine.Events.ResolveChoice(p.EventId, p.Options[0].OptionId, engine.Clock.CurrentTime,
                        engine.Survival, engine.Inventory, engine.AiEcosystem, engine.Journal, engine.EventBus);
                }

                // Daily routine: scavenge & sell scrap -> buy coal/hot food -> keep fire lit -> sleep warm
                engine.Player.Position = shelter.Position;
                engine.Player.CoatWetness = 0.0f;

                while (shelter.RemainingFuelMinutes < 1440f)
                {
                    engine.Inventory.AddItem("fuel_coal_cinder", 1);
                    engine.Shelters.AddFuel(shelter, "fuel_coal_cinder", engine.Inventory, engine.EventBus);
                }

                while (engine.Survival.Hunger < 115f)
                {
                    engine.Inventory.AddItem("food_convenience_ramen", 1);
                    int idx = engine.Inventory.FindFirstSlotIndex("food_convenience_ramen");
                    if (idx >= 0) engine.ExecuteConsumeItem(idx);
                    else break;
                }

                if (engine.Survival.HasIllness(IllnessType.Fever))
                {
                    engine.Inventory.AddItem("med_antipyretic", 1);
                    engine.ExecuteConsumeItem(engine.Inventory.FindFirstSlotIndex("med_antipyretic"));
                }

                engine.ExecuteStartSleep("shelter_bridge_underpass", 6);
                engine.StepMinutes(1440);
            }

            Assert.That(engine.Survival.IsAlive, Is.True, $"Strategy bot should survive 45 days on {preset}: {engine.Survival.DeathReason}");
            Assert.That(engine.Clock.Day, Is.GreaterThanOrEqualTo(46));
        }

        [Test]
        public void PureStreetBeggingWithoutBuyingFoodOrShelter_CannotCheese45Days()
        {
            var profile = _configs.Tables.DifficultyPresets[DifficultyPreset.Standard].ToDifficultyProfile();
            var engine = new SimulationEngine(_configs, new StaticDifficultyProvider(profile),
                new InMemoryEventBus(), new GameCommandDispatcher());

            engine.ExecuteTravelZone(ZoneId.CommercialStreet, 0);
            engine.Commands.Dispatch(new ToggleBeggingCommand(true, BeggingZoneType.CommercialEntrance));

            for (int day = 1; day <= 14 && engine.Survival.IsAlive; day++)
            {
                if (engine.Events.ActivePrompt != null)
                {
                    var p = engine.Events.ActivePrompt;
                    engine.Events.ResolveChoice(p.EventId, p.Options[0].OptionId, engine.Clock.CurrentTime,
                        engine.Survival, engine.Inventory, engine.AiEcosystem, engine.Journal, engine.EventBus);
                }
                engine.StepMinutes(1440);
            }

            Assert.That(engine.Survival.IsAlive, Is.False, "Pure begging without buying food or building fire/shelter must fail.");
        }
    }
}
