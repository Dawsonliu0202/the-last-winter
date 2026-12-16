using System.IO;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Persistence;
using Newtonsoft.Json;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class ConfigPipelineTests
    {
        [Test]
        public void GeneratedConfigTables_LoadAllCoreFuelsAndDifficultyPresets()
        {
            var repo = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);

            Assert.That(repo.Tables.Items.ContainsKey("fuel_twig"), Is.True);
            Assert.That(repo.Tables.Items.ContainsKey("fuel_stump_log"), Is.True);
            Assert.That(repo.Tables.Items.ContainsKey("fuel_furniture_wood"), Is.True);
            Assert.That(repo.Tables.Items.ContainsKey("fuel_cardboard"), Is.True);
            Assert.That(repo.Tables.Items.ContainsKey("fuel_coal_cinder"), Is.True);
            Assert.That(repo.Tables.Items["fuel_cardboard"].SmokeLevel, Is.EqualTo(3));
            Assert.That(repo.Tables.Items["scrap_copper_wire"].SellPrice, Is.EqualTo(14.0f));

            Assert.That(repo.Tables.DifficultyPresets[DifficultyPreset.HardcoreIronman].SavePolicy,
                Is.EqualTo(SavePolicy.IronmanPermadeath));
        }

        [Test]
        public void DataDrivenExtensibility_NewItemInJsonLoadsWithoutCodeChanges()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "cw_config_ext_" + Path.GetRandomFileName());
            Directory.CreateDirectory(tempDir);
            try
            {
                foreach (string file in new[] { "weather_curve.json", "difficulty_presets.json" })
                {
                    File.Copy(Path.Combine(WorkspacePaths.ConfigDataDir, file), Path.Combine(tempDir, file));
                }

                string itemsJson = File.ReadAllText(Path.Combine(WorkspacePaths.ConfigDataDir, "items.json"));
                var items = JsonConvert.DeserializeObject<System.Collections.Generic.List<object>>(itemsJson)!;
                items.Add(new
                {
                    id = "food_roasted_sweet_potato",
                    name = "路边烤红薯",
                    category = "Food",
                    weightKg = 0.35f,
                    slotSize = 1,
                    maxStack = 3,
                    perishDays = 2.0f,
                    hungerRestore = 45.0f,
                    tempDelta = 1.5f,
                    sanityDelta = 4.0f,
                    fuelBurnMinutes = 0.0f,
                    fuelHeatBonus = 0.0f,
                    smokeLevel = 0,
                    sellPrice = 0.0f,
                    buyPrice = 3.5f,
                    disassembleTo = new object[0]
                });
                File.WriteAllText(Path.Combine(tempDir, "items.json"), JsonConvert.SerializeObject(items));

                var customRepo = JsonConfigLoader.LoadFromDirectory(tempDir);
                Assert.That(customRepo.Tables.Items.ContainsKey("food_roasted_sweet_potato"), Is.True);
                Assert.That(customRepo.Tables.Items["food_roasted_sweet_potato"].Category, Is.EqualTo(ItemCategory.Food));
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void PersistenceContracts_RoundTripSerializeWorldAndSlotMeta()
        {
            var meta = new SaveSlotMeta
            {
                SlotId = "slot-01",
                SlotName = "灰港测试档",
                GameMode = GameMode.Story45Days,
                DayCount = 14,
                BodyTemp = 36.4f,
                Difficulty = new DifficultyProfile { Preset = DifficultyPreset.HardcoreIronman, SavePolicy = SavePolicy.IronmanPermadeath }
            };
            string json = JsonConvert.SerializeObject(meta);
            var restored = JsonConvert.DeserializeObject<SaveSlotMeta>(json)!;

            Assert.That(restored.SlotName, Is.EqualTo("灰港测试档"));
            Assert.That(restored.Difficulty.SavePolicy, Is.EqualTo(SavePolicy.IronmanPermadeath));
        }
    }
}
