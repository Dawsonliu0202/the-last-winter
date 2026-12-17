using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Iso.Core;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    /// <summary>
    /// Stage 1 verification gate:
    /// - Full IsoWorldSaveMapper + FileSaveRepository round-trip (position, doors, containers,
    ///   stoves, shelters, multi-floor, journal, memory clues, illnesses, AI/dogs, seed & difficulty)
    /// - Ironman tombstone sealing & morning backup rotation
    /// - 320x240 IsoPathfinder performance (< 50ms for 100 searches, near-zero GC)
    /// - Generic multi-floor registry isolation (heat sources, discovery fog, arbitrary floor IDs)
    /// </summary>
    [TestFixture]
    public sealed class IsoStage1VerificationTests
    {
        private JsonConfigLoader _configs;
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "cw_iso_stage1_" + Path.GetRandomFileName());
            Directory.CreateDirectory(_tempSaveDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempSaveDir))
            {
                Directory.Delete(_tempSaveDir, recursive: true);
            }
        }

        [Test]
        public void FullSaveRoundTrip_PreservesWorldPlayerMultiFloorSheltersStovesJournalAndDifficulty()
        {
            var customDiff = new DifficultyProfile
            {
                Preset = DifficultyPreset.Custom,
                AmbientTempOffsetCelsius = -2.5f,
                ThermalLossMultiplier = 1.15f,
                HungerDrainMultiplier = 1.1f,
                SanityDrainMultiplier = 0.9f,
                LootRichnessMultiplier = 1.25f,
                ShopPriceMultiplier = 1.05f,
                IllnessChanceMultiplier = 0.8f,
                EnemyAggroMultiplier = 1.2f,
                SavePolicy = SavePolicy.FreeManualAndAuto,
                AllowDeathRewindToMorning = true
            };
            var runCfg = new IsoRunConfig
            {
                StartDay = 1,
                StartMinuteOfDay = 420,
                WorldSeed = 987654,
                Difficulty = customDiff,
                EndlessMode = false,
                Ironman = false,
                ModeId = "story"
            };

            using var session = new IsoGameSession(_configs.Tables, runCfg, titlePreview: false);

            // 1. Mutate vitals, cash, mask, crouch, light, illnesses
            session.Survival.CashYuan = 134.5f;
            session.Survival.Health = 122f;
            session.Survival.Hunger = 108f;
            session.Survival.Sanity = 77f;
            session.Survival.Humanity = 64f;
            session.Survival.Decency = 58f;
            session.Survival.CoatDurability = 72f;
            session.Survival.AxeDurability = 81f;
            session.Survival.AxeSharpness = 1.18f;
            session.Player.BodyTempC = 36.1f;
            session.Player.CoatWetness = 0.31f;
            session.ToggleMask(); // off
            session.ToggleCrouch(); // on
            session.ToggleLight(); // on
            session.Illnesses.TriggerLaceration(session.Survival, "测试玻璃", session.EventBus);

            // 2. Open an unlocked door, breach a locked door, & search/take from a container
            var storeDoor = session.World.FindEntity("store_front_door");
            Assert.IsNotNull(storeDoor?.Door);
            Assert.IsTrue(session.ExecuteAction(storeDoor, IsoActionIds.Open).Success);

            var stockDoor = session.World.FindEntity("store_stock_door");
            Assert.IsNotNull(stockDoor?.Door);
            Assert.IsTrue(stockDoor.Door.IsLocked);
            Assert.IsTrue(session.ExecuteAction(stockDoor, IsoActionIds.Breach).Success);

            var homeCrate = session.World.FindEntity("home_crate");
            Assert.IsNotNull(homeCrate?.Container);
            int initialCrateStacks = homeCrate.Container.Items.Count;
            Assert.IsTrue(session.ExecuteAction(homeCrate, IsoActionIds.Search).Success);
            Assert.IsTrue(session.TakeFromContainer(homeCrate, 0, 1).Success);

            // 3. Pick up a ground pickup & drop an item
            var pickup = session.World.FindEntity("pickup_bottle");
            Assert.IsNotNull(pickup?.Pickup);
            Assert.IsTrue(session.ExecuteAction(pickup, IsoActionIds.Take).Success);
            int twigSlot = session.Inventory.FindFirstSlotIndex("fuel_twig");
            Assert.GreaterOrEqual(twigSlot, 0);
            Assert.IsTrue(session.DropInventoryItem(twigSlot, 1).Success);

            // 4. Add long-burning fuel and light home fire barrel
            var fire = session.World.FindEntity("home_fire");
            Assert.IsNotNull(fire?.Stove);
            session.Inventory.AddItem("fuel_stump_log", 1);
            int fuelSlot = session.Inventory.FindFirstSlotIndex("fuel_stump_log");
            Assert.IsTrue(session.AddFuel(fire, fuelSlot).Success);
            Assert.IsTrue(session.ExecuteAction(fire, IsoActionIds.Ignite).Success);
            float expectedFuel = fire.Stove.FuelMinutes;

            // 5. Claim and upgrade shelter (windbreak + storage box + store an item)
            var bed = session.World.FindEntity("home_bedroll");
            Assert.IsTrue(session.ClaimShelter(bed).Success);
            session.Inventory.AddItem("fuel_furniture_wood", 5);
            session.Inventory.AddItem("mat_lock", 1);
            Assert.IsTrue(session.UpgradeShelter(bed, ShelterPartType.StorageBox).Success);
            var site = session.GetShelterForBed(bed);
            var storageEntity = session.World.FindEntity(site.StorageEntityId);
            Assert.IsNotNull(storageEntity?.Container);
            session.Inventory.AddItem("scrap_copper_wire", 2);
            int wireSlot = session.Inventory.FindFirstSlotIndex("scrap_copper_wire");
            Assert.IsTrue(session.StoreToContainer(storageEntity, wireSlot, 2).Success);

            // 6. Collect a memory clue & verify journal entry
            var clue = session.World.Entities.First(e => e.Node != null && e.Node.Kind == WorldNodeKind.MemoryClue);
            Assert.IsTrue(session.ExecuteNodeAction(clue, IsoActionIds.ReadClue).Success);
            string expectedMemoryId = clue.Node.MemoryItemId;
            int expectedJournalCount = session.Journal.Entries.Count;
            Assert.Greater(expectedJournalCount, 0);

            // 7. Feed stray dog once
            var dog = session.World.FindEntity("stray_dog");
            session.Inventory.AddItem("food_steamed_bun", 1);
            Assert.IsTrue(session.FeedDog(dog, session.Inventory.FindFirstSlotIndex("food_steamed_bun")).Success);

            // 8. Climb stairs to pharmacy second floor and move inside
            var stairsUp = session.World.FindEntity("pharmacy_stairs_up");
            Assert.IsNotNull(stairsUp);
            session.UpdatePlayerPosition(stairsUp.X, stairsUp.Y);
            Assert.IsTrue(session.ExecuteAction(stairsUp, IsoActionIds.UseStairs).Success);
            session.UpdatePlayerPosition(7f, 6f);
            Assert.AreEqual(IsoGameSession.PharmacyFloor2Id, session.CurrentFloorId);
            Assert.AreEqual(1, session.Survival.CurrentFloor);

            // Advance a few minutes so clock & weather progress
            session.AdvanceMinutes(25);
            int expectedDay = session.Clock.Day;
            int expectedMinute = session.Clock.MinuteOfDay;
            float expectedFuelAfterAdvance = session.GetFloorWorld(IsoGameSession.GroundFloorId).FindEntity("home_fire").Stove.FuelMinutes;
            Assert.Less(expectedFuelAfterAdvance, expectedFuel);

            // Save atomically via FileSaveRepository
            var repo = new FileSaveRepository(_tempSaveDir);
            var meta = new SaveSlotMeta { SlotId = "slot_roundtrip", SlotName = "灰港测试档案" };
            IsoWorldSaveMapper.UpdateMetaFromSession(meta, session);
            var saveData = IsoWorldSaveMapper.CaptureWorldData(session);
            repo.SaveAtomic(meta, saveData, createMorningBackup: false);

            // Reload from disk and restore into a brand new session
            var loadedData = repo.LoadWorld("slot_roundtrip");
            using var restored = IsoWorldSaveMapper.RestoreSession(_configs.Tables, loadedData);

            // Assertions
            Assert.AreEqual(987654, restored.RunConfig.WorldSeed);
            Assert.AreEqual(DifficultyPreset.Custom, restored.Difficulty.Current.Preset);
            Assert.AreEqual(-2.5f, restored.Difficulty.Current.AmbientTempOffsetCelsius, 0.001f);
            Assert.AreEqual(expectedDay, restored.Clock.Day);
            Assert.AreEqual(expectedMinute, restored.Clock.MinuteOfDay);

            // Floor & player position
            Assert.AreEqual(IsoGameSession.PharmacyFloor2Id, restored.CurrentFloorId);
            Assert.AreEqual(1, restored.Survival.CurrentFloor);
            Assert.AreEqual(7f, restored.PlayerGridX, 0.01f);
            Assert.AreEqual(6f, restored.PlayerGridY, 0.01f);

            // Vitals, gear, posture, illnesses
            Assert.AreEqual(session.Survival.CashYuan, restored.Survival.CashYuan, 0.01f);
            Assert.AreEqual(session.Survival.Health, restored.Survival.Health, 0.01f);
            Assert.AreEqual(session.Survival.Hunger, restored.Survival.Hunger, 0.01f);
            Assert.AreEqual(session.Survival.Sanity, restored.Survival.Sanity, 0.01f);
            Assert.AreEqual(session.Survival.Humanity, restored.Survival.Humanity, 0.01f);
            Assert.AreEqual(session.Survival.CoatDurability, restored.Survival.CoatDurability, 0.01f);
            Assert.AreEqual(session.Survival.AxeDurability, restored.Survival.AxeDurability, 0.01f);
            Assert.AreEqual(session.Player.IsWearingMask, restored.Player.IsWearingMask);
            Assert.AreEqual(session.Survival.IsCrouching, restored.Survival.IsCrouching);
            Assert.AreEqual(session.Survival.LightActive, restored.Survival.LightActive);
            Assert.AreEqual(session.ActiveLightSourceId, restored.ActiveLightSourceId);
            Assert.IsTrue(restored.Survival.HasIllness(IllnessType.Laceration));

            // Ground floor world deltas
            var restoredGround = restored.GetFloorWorld(IsoGameSession.GroundFloorId);
            Assert.IsTrue(restoredGround.FindEntity("store_front_door").Door.IsOpen);
            Assert.IsFalse(restoredGround.FindEntity("store_stock_door").Door.IsLocked);
            Assert.IsTrue(restoredGround.FindEntity("store_stock_door").Door.IsOpen);
            var restoredCrate = restoredGround.FindEntity("home_crate");
            Assert.IsTrue(restoredCrate.Container.Searched);
            Assert.AreEqual(homeCrate.Container.Items.Count, restoredCrate.Container.Items.Count);
            Assert.IsTrue(restoredGround.FindEntity("pickup_bottle").Removed);
            Assert.IsTrue(restoredGround.Entities.Any(e => !e.Removed && e.Pickup != null && e.Id.StartsWith("drop_", StringComparison.Ordinal)));

            // Stove lit state & fuel
            var restoredFire = restoredGround.FindEntity("home_fire");
            Assert.IsTrue(restoredFire.Stove.IsLit);
            Assert.AreEqual(expectedFuelAfterAdvance, restoredFire.Stove.FuelMinutes, 0.01f);

            // Shelter + storage box contents
            var restoredSite = restored.GetShelterSite("iso_underpass");
            Assert.IsTrue(restoredSite.State.IsClaimed);
            Assert.IsTrue(restoredSite.State.HasStorageBox);
            var restoredStorage = restoredGround.FindEntity(restoredSite.StorageEntityId);
            Assert.IsNotNull(restoredStorage?.Container);
            Assert.AreEqual(1, restoredStorage.Container.Items.Count);
            Assert.AreEqual("scrap_copper_wire", restoredStorage.Container.Items[0].ItemId);
            Assert.AreEqual(2, restoredStorage.Container.Items[0].Count);

            // Memory clue & journal
            Assert.IsTrue(restored.Survival.CollectedMemoryIds.Contains(expectedMemoryId));
            Assert.AreEqual(expectedJournalCount, restored.Journal.Entries.Count);
            Assert.IsTrue(restoredGround.FindEntity(clue.Id).Node.IsDepleted);

            // Dog state
            Assert.AreEqual(1, restoredGround.FindEntity("stray_dog").Dog.FeedCount);

            // Discovery fog preserved on both floors
            Assert.IsTrue(restored.IsDiscovered(7, 6));
            Assert.IsTrue(restored.GetDiscoveredCells(IsoGameSession.GroundFloorId).Contains(new IsoCell(136, 95)));
        }

        [Test]
        public void IronmanDeath_SealsTombstoneAndMorningBackupsRotateAtThree()
        {
            var repo = new FileSaveRepository(_tempSaveDir);

            // 1. Standard slot creates up to 3 rolling morning backups
            using (var standard = new IsoGameSession(_configs.Tables))
            {
                var stdMeta = new SaveSlotMeta { SlotId = "slot_std", SlotName = "标准档案" };
                IsoWorldSaveMapper.UpdateMetaFromSession(stdMeta, standard);
                repo.SaveAtomic(stdMeta, IsoWorldSaveMapper.CaptureWorldData(standard), createMorningBackup: false);

                for (int i = 0; i < 4; i++)
                {
                    int targetDay = standard.Clock.Day + 1;
                    int safety = 0;
                    while (standard.Clock.Day < targetDay && safety++ < 20)
                    {
                        standard.Survival.Health = 150f;
                        standard.Survival.Hunger = 150f;
                        standard.Player.BodyTempC = 37f;
                        standard.Survival.Illnesses.Clear();
                        if (standard.HasPendingStoryEvent)
                        {
                            var prompt = standard.Events.ActivePrompt;
                            standard.ResolveStoryChoice(prompt.EventId, prompt.Options[0].OptionId);
                        }
                        standard.AdvanceMinutes(360);
                    }
                    Assert.GreaterOrEqual(standard.Clock.Day, targetDay);
                    IsoWorldSaveMapper.UpdateMetaFromSession(stdMeta, standard);
                    repo.SaveAtomic(stdMeta, IsoWorldSaveMapper.CaptureWorldData(standard), createMorningBackup: true);
                }
                Assert.AreEqual(3, repo.ListBackups("slot_std").Count);
            }

            // 2. Ironman death seals tombstone & writes legacy corpse
            var ironCfg = IsoRunConfig.Create(_configs.Tables.DifficultyPresets, DifficultyPreset.HardcoreIronman, 1337, endless: false, ironman: true);
            using (var iron = new IsoGameSession(_configs.Tables, ironCfg, titlePreview: false))
            {
                var ironMeta = new SaveSlotMeta { SlotId = "slot_iron", SlotName = "铁人档" };
                iron.ApplyDamage(999f, "死于极寒暴雪");
                Assert.IsTrue(iron.IsDead);

                IsoWorldSaveMapper.UpdateMetaFromSession(ironMeta, iron);
                var data = IsoWorldSaveMapper.CaptureWorldData(iron);
                repo.SealIronmanTombstone(ironMeta, data, IsoWorldSaveMapper.SelectRelicItemIds(iron));

                var listed = repo.ListSlots().First(s => s.SlotId == "slot_iron");
                Assert.IsTrue(listed.IsDeadTombstone);
                Assert.AreEqual("死于极寒暴雪", listed.DeathReason);
                Assert.AreEqual(0, repo.ListBackups("slot_iron").Count);
                Assert.AreEqual(1, repo.LoadGlobalMeta().LegacyCorpseSites.Count);
            }
        }

        [Test]
        public void IsoPathfinder_320x240HundredSearches_Under50msAndZeroWorkspaceRealloc()
        {
            const int w = 320;
            const int h = 240;
            var world = new IsoWorld(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    world.SetGround(x, y, IsoTileKind.Snow, "tile_snow_a");
                }
            }
            world.RefreshBlocking();

            var workspace = new IsoPathfinderWorkspace();
            // Warm up buffer allocation once
            var warm = IsoPathfinder.FindPath(world, new IsoCell(5, 5), new IsoCell(25, 25), false, IsoPathfinder.DefaultMaxExpandedNodes, workspace);
            Assert.IsNotNull(warm);

            var rng = new Random(20261215);
            var pairs = new (IsoCell start, IsoCell goal)[100];
            for (int i = 0; i < 100; i++)
            {
                int sx = rng.Next(4, w - 4);
                int sy = rng.Next(4, h - 4);
                int gx = Math.Max(4, Math.Min(w - 5, sx + rng.Next(-60, 61)));
                int gy = Math.Max(4, Math.Min(h - 5, sy + rng.Next(-45, 46)));
                if (sx == gx && sy == gy) gx = Math.Min(w - 5, gx + 10);
                pairs[i] = (new IsoCell(sx, sy), new IsoCell(gx, gy));
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long memBefore = GC.GetTotalMemory(true);

            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++)
            {
                var path = IsoPathfinder.FindPath(world, pairs[i].start, pairs[i].goal, false, IsoPathfinder.DefaultMaxExpandedNodes, workspace);
                Assert.IsNotNull(path);
                Assert.Greater(path.Count, 0);
            }
            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            long allocatedBytes = Math.Max(0L, memAfter - memBefore);

            TestContext.WriteLine($"[Perf] 320x240 100 A* paths: {sw.Elapsed.TotalMilliseconds:F2} ms, alloc ~{allocatedBytes / 1024f:F1} KB");
            Assert.Less(sw.Elapsed.TotalMilliseconds, 50.0, $"Expected 100 paths on 320x240 < 50ms, got {sw.Elapsed.TotalMilliseconds:F2}ms");
            // Old per-call allocation on 320x240 was >10MB per path (>1GB for 100 paths); workspace keeps it near zero (< 2MB including returned List<IsoCell>).
            Assert.Less(allocatedBytes, 2 * 1024 * 1024, $"Expected near-zero GC allocation, got {allocatedBytes} bytes");
        }

        [Test]
        public void IsoPathfinder_FindPathToAny_PicksNearestReachableGoalAndHonorsNodeBudget()
        {
            var world = new IsoWorld(320, 240);
            for (int y = 0; y < 240; y++)
            {
                for (int x = 0; x < 320; x++)
                {
                    world.SetGround(x, y, IsoTileKind.Snow, "tile_snow_a");
                }
            }
            world.RefreshBlocking();

            var goals = new List<IsoCell>
            {
                new IsoCell(200, 200),
                new IsoCell(40, 35),
                new IsoCell(120, 80)
            };
            var path = IsoPathfinder.FindPathToAny(world, new IsoCell(20, 20), goals, out var reached);
            Assert.IsNotNull(path);
            Assert.AreEqual(new IsoCell(40, 35), reached);
            Assert.Greater(path.Count, 0);

            // Tight budget stops cleanly and returns null without hanging or throwing
            var capped = IsoPathfinder.FindPath(world, new IsoCell(2, 2), new IsoCell(310, 230), includeStart: false, maxExpandedNodes: 10);
            Assert.IsNull(capped);
        }

        [Test]
        public void GenericFloorRegistry_SupportsArbitraryFloorsAndIsolatesHeatAndFog()
        {
            using var session = new IsoGameSession(_configs.Tables);

            // Register an extra custom floor (e.g. basement) on top of the built-in multi-floor sandbox
            int initialFloors = session.WorldCount;
            var customBasement = new IsoWorld(20, 16);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 20; x++)
                {
                    customBasement.SetGround(x, y, IsoTileKind.UnderConcrete, "tile_under_a");
                }
            }
            customBasement.RefreshBlocking();
            session.RegisterFloor("custom_basement_b1", -1, customBasement);
            Assert.AreEqual(initialFloors + 1, session.WorldCount);

            // Light fire on ground floor
            var fire = session.World.FindEntity("home_fire");
            fire.Stove.FuelMinutes = 60f;
            fire.Stove.IsLit = true;
            session.UpdatePlayerPosition(fire.X, fire.Y);
            Assert.GreaterOrEqual(session.HeatSources.Sources.Count, 2);

            // Switch to custom_basement_b1 at exact same (x,y) coordinates -> no ground stove heat!
            Assert.IsTrue(session.SwitchToFloor("custom_basement_b1", 10f, 8f, notify: false));
            Assert.AreEqual("custom_basement_b1", session.CurrentFloorId);
            Assert.AreEqual(-1, session.Survival.CurrentFloor);
            Assert.AreEqual(0, session.HeatSources.Sources.Count);
            Assert.IsTrue(session.IsDiscovered(10, 8));
            Assert.IsFalse(session.IsDiscovered(19, 15));
        }
    }
}
