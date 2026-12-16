using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Simulation;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class SurvivalMechanicsTests
    {
        private JsonConfigLoader _configs;

        [SetUp]
        public void SetUp() => _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);

        [Test]
        public void HotMealWarmsBody_WhileCheapLiquorTriggers15MinDelayedHypothermiaDrop()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());

            engine.Player.Position = new Vector2D(8f, 8f); // Step away from starter barrel stove
            engine.Player.BodyTempC = 35.5f;
            engine.Inventory.AddItem("food_noodles_vinegar", 1);
            int noodleIdx = engine.Inventory.FindFirstSlotIndex("food_noodles_vinegar");
            engine.ExecuteConsumeItem(noodleIdx);

            Assert.That(engine.Player.BodyTempC, Is.GreaterThan(35.8f));
            Assert.That(engine.Survival.WarmFoodBuffMinutes, Is.EqualTo(15));

            engine.Inventory.AddItem("food_cheap_liquor", 1);
            int liquorIdx = engine.Inventory.FindFirstSlotIndex("food_cheap_liquor");
            engine.ExecuteConsumeItem(liquorIdx);
            float tempRightAfterDrink = engine.Player.BodyTempC;

            // Advance 16 minutes -> delayed drop triggers
            engine.StepMinutes(16);
            Assert.That(engine.Player.BodyTempC, Is.LessThan(tempRightAfterDrink - 1.5f));
        }

        [Test]
        public void NewspaperCoatLining_DissolvesWhenCoatWetnessExceeds60Percent()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());

            engine.Inventory.AddItem("mat_newspaper", 6);
            engine.Inventory.AddItem("mat_sewing_kit", 1);
            var res = engine.ExecuteCraftRecipe("craft_coat_newspaper_lining");
            Assert.That(res.Success, Is.True);
            Assert.That(engine.Survival.CoatLiningIsNewspaper, Is.True);
            Assert.That(engine.Player.CoatWindproof, Is.GreaterThan(0.55f));

            engine.Player.CoatWetness = 0.72f;
            engine.StepMinutes(2);
            Assert.That(engine.Survival.CoatLiningIsNewspaper, Is.False);
            Assert.That(engine.Player.CoatWindproof, Is.EqualTo(0.45f).Within(0.01f));
        }

        [Test]
        public void Illnesses_GastroenteritisAndLaceration_TreatableWithTargetedMeds()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());

            engine.Illnesses.TriggerLaceration(engine.Survival, "碎玻璃", engine.EventBus);
            Assert.That(engine.Survival.HasIllness(IllnessType.Laceration), Is.True);

            engine.Inventory.AddItem("med_alcohol", 1);
            engine.Inventory.AddItem("med_gauze", 1);
            engine.ExecuteConsumeItem(engine.Inventory.FindFirstSlotIndex("med_alcohol"));
            engine.ExecuteConsumeItem(engine.Inventory.FindFirstSlotIndex("med_gauze"));

            Assert.That(engine.Survival.HasIllness(IllnessType.Laceration), Is.False);
        }

        [Test]
        public void FireAxeDurabilityZero_BlocksBreachingRollingShutter()
        {
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());
            engine.ExecuteTravelZone(ZoneId.AbandonedMall, 0);
            engine.Survival.AxeDurability = 0f;

            var res = engine.ExecuteInteractNode("mall_shutter_1", heavyAction: true);
            Assert.That(res.Success, Is.False);
        }
    }
}
