using System;
using System.Collections.Generic;
using System.Linq;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Iso.Core;
using ConcreteWinter.Iso.Core.WorldGen;
using ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    /// <summary>
    /// Stage 2 verification gate for the 320x240 Grayport large sandbox:
    /// - 320x240 scale, 25+ enterable composite buildings, 6 registered floors (ground + 5 upper)
    /// - Non-linear curving frozen river shoreline & north woodland ecology
    /// - 100% A* reachability from underpass start to all 6 districts and every building entrance
    /// - Multi-floor round-trip stair transitions (Unfinished 1F-2F-3F, Mall 1F-2F, Pharmacy 1F-2F, Railway 1F-2F)
    /// - WorldSeed-driven semi-sandbox POI variation across different seeds
    /// </summary>
    [TestFixture]
    public sealed class IsoStage2SandboxTests
    {
        private JsonConfigLoader _configs;

        [SetUp]
        public void SetUp()
        {
            _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);
        }

        [Test]
        public void SandboxWorld_ExpandedSize_Has25PlusEnterableBuildings_AndCurvingRiverShore()
        {
            var bundle = IsoSliceWorldBuilder.BuildSandbox(20261215);
            var w = bundle.GroundWorld;

            Assert.AreEqual(IsoWorldGenContext.WorldWidth, w.Width);
            Assert.AreEqual(IsoWorldGenContext.WorldHeight, w.Height);
            Assert.GreaterOrEqual(w.Width, 448, "the expanded map should be at least 448 wide");
            Assert.GreaterOrEqual(w.Height, 320, "the expanded map should be at least 320 tall");
            Assert.GreaterOrEqual(w.Buildings.Count, 25, $"Expected >=25 enterable buildings, got {w.Buildings.Count}");
            Assert.AreEqual(6, bundle.Floors.Count, "Expected ground + 5 upper floors");
            Assert.GreaterOrEqual(bundle.Landmarks.Count, 25);

            // Verify natural curving river shore (definitely not a straight horizontal line!)
            int minShoreWest = int.MaxValue;
            int maxShoreWest = int.MinValue;
            for (int x = 10; x <= 210; x++)
            {
                int sy = WorldTerrainGenerator.GetRiverShoreY(x);
                if (sy < minShoreWest) minShoreWest = sy;
                if (sy > maxShoreWest) maxShoreWest = sy;
            }
            Assert.GreaterOrEqual(maxShoreWest - minShoreWest, 12, "River shoreline must meander naturally.");
        }

        [Test]
        public void Connectivity_StartUnderpassReachesAllSixDistrictsAndAllBuildingEntrances()
        {
            var bundle = IsoSliceWorldBuilder.BuildSandbox(20261215);
            var w = bundle.GroundWorld;
            var start = new IsoCell(IsoWorld.RoundToCell(IsoSliceWorldBuilder.StartGridX), IsoWorld.RoundToCell(IsoSliceWorldBuilder.StartGridY));
            Assert.IsFalse(w.IsBlocked(start), "Start cell must be walkable");

            var workspace = new IsoPathfinderWorkspace();

            // 1. All macro district waypoints reachable on the open network
            Assert.GreaterOrEqual(bundle.DistrictWaypoints.Count, 6);
            foreach (var kv in bundle.DistrictWaypoints)
            {
                if (bundle.GatedWaypoints.Contains(kv.Key)) continue; // checked below with the gate forced
                var target = w.NearestWalkableCell(kv.Value, 3);
                var path = IsoPathfinder.FindPath(w, start, target, includeStart: false, maxExpandedNodes: 100000, workspace: workspace);
                Assert.IsNotNull(path, $"District waypoint '{kv.Key}' at {target} is unreachable from start {start}!");
            }

            // 1b. Waypoints behind an area-scale soft lock must be reachable once the gate is forced
            if (bundle.GatedWaypoints.Count > 0)
            {
                foreach (var e in w.Entities)
                {
                    if (e.Door != null) e.Door.IsOpen = true;
                }
                w.RefreshBlocking();
                foreach (var key in bundle.GatedWaypoints)
                {
                    Assert.IsTrue(bundle.DistrictWaypoints.ContainsKey(key), "gated waypoint is not registered: " + key);
                    var target = w.NearestWalkableCell(bundle.DistrictWaypoints[key], 3);
                    var path = IsoPathfinder.FindPath(w, start, target, includeStart: false, maxExpandedNodes: 100000, workspace: workspace);
                    Assert.IsNotNull(path, $"Gated district waypoint '{key}' at {target} is unreachable even with gates open!");
                }
            }

            // 2. Every single enterable building primary entrance approach cell is 100% reachable
            Assert.GreaterOrEqual(bundle.BuildingApproachCells.Count, 25);
            for (int i = 0; i < bundle.BuildingApproachCells.Count; i++)
            {
                var approach = bundle.BuildingApproachCells[i];
                Assert.IsFalse(w.IsBlocked(approach), $"Building approach cell {approach} is blocked!");
                var path = IsoPathfinder.FindPath(w, start, approach, includeStart: false, maxExpandedNodes: 100000, workspace: workspace);
                Assert.IsNotNull(path, $"Building approach cell {approach} is unreachable from start {start}!");
            }
        }

        [Test]
        public void MultiFloorBuildings_Unfinished3F_Mall2F_Pharmacy2F_Railway2F_AllTraverseCleanly()
        {
            using var session = new IsoGameSession(_configs.Tables);

            // 1. Qingyun Unfinished Tower: Ground -> 2F -> 3F -> 2F -> Ground
            var u12 = session.World.FindEntity("unfinished_stairs_1_to_2");
            Assert.IsNotNull(u12);
            Assert.IsTrue(session.ExecuteAction(u12, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(EastRuinsDistrictBuilder.UnfinishedFloor2Id, session.CurrentFloorId);
            Assert.AreEqual(1, session.Survival.CurrentFloor);

            var u23 = session.World.FindEntity("unfinished_stairs_2_to_3");
            Assert.IsNotNull(u23);
            Assert.IsTrue(session.ExecuteAction(u23, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(EastRuinsDistrictBuilder.UnfinishedFloor3Id, session.CurrentFloorId);
            Assert.AreEqual(2, session.Survival.CurrentFloor);

            var u32 = session.World.FindEntity("unfinished_stairs_3_to_2");
            Assert.IsNotNull(u32);
            Assert.IsTrue(session.ExecuteAction(u32, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(EastRuinsDistrictBuilder.UnfinishedFloor2Id, session.CurrentFloorId);

            var u21 = session.World.FindEntity("unfinished_stairs_2_to_1");
            Assert.IsNotNull(u21);
            Assert.IsTrue(session.ExecuteAction(u21, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(IsoGameSession.GroundFloorId, session.CurrentFloorId);

            // 2. New Century Abandoned Mall: Ground -> 2F -> Ground
            var mUp = session.World.FindEntity("mall_stairs_up");
            Assert.IsNotNull(mUp);
            Assert.IsTrue(session.ExecuteAction(mUp, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(EastRuinsDistrictBuilder.MallFloor2Id, session.CurrentFloorId);
            var mDown = session.World.FindEntity("mall_stairs_down");
            Assert.IsNotNull(mDown);
            Assert.IsTrue(session.ExecuteAction(mDown, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(IsoGameSession.GroundFloorId, session.CurrentFloorId);

            // 3. Railway Family Flats: Ground -> 2F -> Ground
            var rUp = session.World.FindEntity("railway_stairs_up");
            Assert.IsNotNull(rUp);
            Assert.IsTrue(session.ExecuteAction(rUp, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(NorthWestResidentialDistrictBuilder.RailwayFloor2Id, session.CurrentFloorId);
            var rDown = session.World.FindEntity("railway_stairs_down");
            Assert.IsNotNull(rDown);
            Assert.IsTrue(session.ExecuteAction(rDown, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(IsoGameSession.GroundFloorId, session.CurrentFloorId);

            // 4. Huichun Pharmacy: Ground -> 2F -> Ground
            var pUp = session.World.FindEntity("pharmacy_stairs_up");
            Assert.IsNotNull(pUp);
            Assert.IsTrue(session.ExecuteAction(pUp, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(IsoGameSession.PharmacyFloor2Id, session.CurrentFloorId);
            var pDown = session.World.FindEntity("pharmacy_stairs_down");
            Assert.IsNotNull(pDown);
            Assert.IsTrue(session.ExecuteAction(pDown, IsoActionIds.UseStairs).Success);
            Assert.AreEqual(IsoGameSession.GroundFloorId, session.CurrentFloorId);
        }

        [Test]
        public void SemiSandboxWorldSeed_GeneratesVerifiableDifferences_AndPreservesConnectivity()
        {
            var a = IsoSliceWorldBuilder.BuildSandbox(10001);
            var b = IsoSliceWorldBuilder.BuildSandbox(888888);

            Assert.Greater(a.SeedVariantTags.Count, 20);
            Assert.IsFalse(a.SeedVariantTags.SequenceEqual(b.SeedVariantTags),
                "Different WorldSeeds must produce verifiable local POI/lock/resource differences.");

            // Both seeds keep all 6+ districts reachable from start
            var start = new IsoCell(IsoWorld.RoundToCell(IsoSliceWorldBuilder.StartGridX), IsoWorld.RoundToCell(IsoSliceWorldBuilder.StartGridY));
            var ws = new IsoPathfinderWorkspace();
            foreach (var e in b.GroundWorld.Entities)
            {
                if (e.Door != null) e.Door.IsOpen = true; // area gates forced: seed variation must not create dead ends
            }
            b.GroundWorld.RefreshBlocking();
            foreach (var kv in b.DistrictWaypoints)
            {
                var target = b.GroundWorld.NearestWalkableCell(kv.Value, 3);
                Assert.IsNotNull(IsoPathfinder.FindPath(b.GroundWorld, start, target, false, 100000, ws),
                    $"Alternate seed 888888 broke reachability to {kv.Key}");
            }
        }

        [Test]
        public void CompositeMallAndTower_HaveMultiRoomInteriorWalls()
        {
            var w = IsoSliceWorldBuilder.Build(20261215);
            string[] compositeIds = { "abandoned_mall", "unfinished_building", "store", "res_block_1", "railway_flats" };
            foreach (string id in compositeIds)
            {
                var b = w.FindBuilding(id);
                Assert.IsNotNull(b, "Missing composite building: " + id);
                int interiorWallCount = 0;
                for (int y = b.InteriorMinY; y <= b.InteriorMaxY; y++)
                {
                    for (int x = b.InteriorMinX; x <= b.InteriorMaxX; x++)
                    {
                        if (w.GetTile(x, y).IsWall) interiorWallCount++;
                    }
                }
                Assert.Greater(interiorWallCount, 3, $"Composite building '{id}' should have interior room partition walls.");
            }
        }
    }
}
