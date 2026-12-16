using System;
using System.IO;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Core.Simulation;
using Newtonsoft.Json;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class MultiSlotPersistenceTests
    {
        private string _tempDir;
        private JsonConfigLoader _configs;

        [SetUp]
        public void SetUp()
        {
            _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);
            _tempDir = Path.Combine(Path.GetTempPath(), "cw_saves_test_" + Path.GetRandomFileName());
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
        }

        [Test]
        public void AtomicSave_PowerLossFaultMidWrite_PreservesOriginalWorldAndRollingBackups()
        {
            var repo = new FileSaveRepository(_tempDir);
            var engine = new SimulationEngine(_configs, StaticDifficultyProvider.CreateStandard(),
                new InMemoryEventBus(), new GameCommandDispatcher());
            engine.Survival.CashYuan = 88.5f;
            engine.Player.CoatWetness = 0.28f;

            var meta = new SaveSlotMeta
            {
                SlotId = "slot_alpha",
                SlotName = "抗断电测试",
                Difficulty = engine.Difficulty.Current
            };
            WorldStateSnapshotMapper.UpdateMetaFromEngine(meta, engine);
            repo.SaveAtomic(meta, WorldStateSnapshotMapper.CaptureWorldData(engine, GameMode.Story45Days), createMorningBackup: false);

            // Create 4 morning backups -> verifies max 3 rolling cap
            for (int d = 2; d <= 5; d++)
            {
                engine.FindShelter("shelter_bridge_underpass").RemainingFuelMinutes = 2000f;
                engine.Player.Position = new Vector2D(0.5f, 1.5f);
                engine.Player.CoatWetness = 0f;
                engine.Player.BodyTempC = 37.0f;
                engine.Survival.Hunger = 150f;
                engine.Survival.Health = 150f;
                engine.Survival.Illnesses.Clear();
                engine.StepMinutes(1440);
                Assert.That(engine.Survival.IsAlive, Is.True);
                WorldStateSnapshotMapper.UpdateMetaFromEngine(meta, engine);
                repo.SaveAtomic(meta, WorldStateSnapshotMapper.CaptureWorldData(engine, GameMode.Story45Days), createMorningBackup: true);
            }
            Assert.That(repo.ListBackups("slot_alpha").Count, Is.EqualTo(3));

            // Inject IOException right before File.Replace
            var faultyRepo = new FileSaveRepository(_tempDir, _ => throw new IOException("Simulated power loss!"));
            engine.Survival.CashYuan = 999f;
            Assert.Throws<IOException>(() =>
                faultyRepo.SaveAtomic(meta, WorldStateSnapshotMapper.CaptureWorldData(engine, GameMode.Story45Days), false));

            // Original world.sav must still be intact and not 999f
            var reloaded = repo.LoadWorld("slot_alpha");
            Assert.That(reloaded.CashYuan, Is.Not.EqualTo(999f));
        }

        [Test]
        public void IronmanTombstone_SealsSlotAndWritesLegacyCorpseToGlobalMeta()
        {
            var repo = new FileSaveRepository(_tempDir);
            var diff = new StaticDifficultyProvider(new DifficultyProfile
            {
                Preset = DifficultyPreset.HardcoreIronman,
                SavePolicy = SavePolicy.IronmanPermadeath
            });
            var engine = new SimulationEngine(_configs, diff, new InMemoryEventBus(), new GameCommandDispatcher());
            engine.Survival.IsAlive = false;
            engine.Survival.DeathReason = "冻死于烂尾楼";

            var meta = new SaveSlotMeta { SlotId = "slot_iron", SlotName = "铁人老兵", Difficulty = diff.Current };
            WorldStateSnapshotMapper.UpdateMetaFromEngine(meta, engine);
            var data = WorldStateSnapshotMapper.CaptureWorldData(engine, GameMode.Story45Days);

            repo.SealIronmanTombstone(meta, data, new[] { "tool_fire_axe", "fuel_coal_cinder" });

            var slots = repo.ListSlots();
            Assert.That(slots[0].IsDeadTombstone, Is.True);
            var global = repo.LoadGlobalMeta();
            Assert.That(global.LegacyCorpseSites.Count, Is.EqualTo(1));
            Assert.That(global.LegacyCorpseSites[0].RelicItemIds, Contains.Item("tool_fire_axe"));
        }

        [Test]
        public void SaveMigrator_UpgradesLegacyV1JsonToV2WithoutDataLoss()
        {
            var repo = new FileSaveRepository(_tempDir);
            var v1 = new WorldSaveData
            {
                SaveVersion = 1,
                WorldSeed = 42,
                DayCount = 12,
                ClockMinutes = 600,
                BodyTempC = 36.1f,
                CoatWetness = 0.4f
            };
            string slotDir = repo.GetSlotDir("slot_v1");
            Directory.CreateDirectory(slotDir);
            File.WriteAllText(Path.Combine(slotDir, "world.sav"), JsonConvert.SerializeObject(v1));

            var upgraded = repo.LoadWorld("slot_v1");
            Assert.That(upgraded.SaveVersion, Is.EqualTo(WorldSaveData.CurrentSchemaVersion));
            Assert.That(upgraded.DayCount, Is.EqualTo(12));
            Assert.That(upgraded.BodyTempC, Is.EqualTo(36.1f).Within(0.01f));
        }
    }
}
