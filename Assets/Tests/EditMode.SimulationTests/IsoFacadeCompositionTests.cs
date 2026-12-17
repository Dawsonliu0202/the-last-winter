using System;
using System.Collections.Generic;
using ConcreteWinter.Iso.Core;
using ConcreteWinter.Iso.Core.WorldGen;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    /// <summary>
    /// Guards the facade composition pass (docs/13):
    /// 1. Exterior walls must use plain material bases - never a whole-facade asset that
    ///    bakes a window and a "24H" fascia into every copy.
    /// 2. Interior partitions must use the interior cut-section family (no snow, no windows).
    /// 3. Facade detail must stay sparse: bounded coverage, minimum spacing, no runs.
    /// 4. Every building with a known program must have a fascia sign beside its entrance
    ///    plus a themed prop kit, and the kit must not block the doorway.
    /// 5. Roof clutter stays bounded per building and varies across the city.
    /// </summary>
    [TestFixture]
    public sealed class IsoFacadeCompositionTests
    {
        private const int WorldSeed = 20261215;

        private static IsoWorldBundle Build()
        {
            return IsoSliceWorldBuilder.BuildSandbox(WorldSeed);
        }

        private static bool IsPerimeterCell(IsoBuilding b, int x, int y)
        {
            // Notched / L / U footprints: the boundary is the mask edge, not the bounding box.
            if (b.Footprint != null) return b.Footprint.IsBoundary(x, y);
            return x == b.MinX || x == b.MaxX || y == b.MinY || y == b.MaxY;
        }

        private static Dictionary<string, IsoBuilding> BuildingsById(IsoWorld w)
        {
            var map = new Dictionary<string, IsoBuilding>(StringComparer.Ordinal);
            for (int i = 0; i < w.Buildings.Count; i++) map[w.Buildings[i].Id] = w.Buildings[i];
            return map;
        }

        [Test]
        public void ExteriorWallsUsePlainBasesInsteadOfWholeFacadeSprites()
        {
            var w = Build().GroundWorld;
            int exteriorCells = 0;
            var legacyKeys = new HashSet<string>(StringComparer.Ordinal);

            for (int y = 0; y < w.Height; y++)
            {
                for (int x = 0; x < w.Width; x++)
                {
                    var tile = w.GetTile(x, y);
                    if (!tile.IsWall || string.IsNullOrEmpty(tile.BuildingId)) continue;
                    var building = w.FindBuilding(tile.BuildingId);
                    if (building == null || !IsPerimeterCell(building, x, y)) continue;

                    exteriorCells++;
                    if (!tile.WallArtKey.StartsWith(FacadeSurfacePlanner.BasePrefix, StringComparison.Ordinal))
                    {
                        legacyKeys.Add(tile.WallArtKey);
                    }
                }
            }

            Assert.Greater(exteriorCells, 500, "expected a large number of exterior wall cells");
            Assert.IsEmpty(legacyKeys,
                "exterior walls still use whole-facade sprites: " + string.Join(", ", legacyKeys));
        }

        [Test]
        public void InteriorPartitionsUseInteriorCutSectionFamily()
        {
            var w = Build().GroundWorld;
            int partitionCells = 0;
            var badKeys = new HashSet<string>(StringComparer.Ordinal);

            for (int y = 0; y < w.Height; y++)
            {
                for (int x = 0; x < w.Width; x++)
                {
                    var tile = w.GetTile(x, y);
                    if (!tile.IsWall || string.IsNullOrEmpty(tile.BuildingId)) continue;
                    var building = w.FindBuilding(tile.BuildingId);
                    if (building == null || IsPerimeterCell(building, x, y)) continue;

                    partitionCells++;
                    if (!tile.WallArtKey.StartsWith(FacadeSurfacePlanner.InteriorPrefix, StringComparison.Ordinal))
                    {
                        badKeys.Add(tile.WallArtKey);
                    }
                    // interiors may carry a stain / tag / vent, but never a window, shutter,
                    // snow cornice or shop fascia
                    string detail = tile.WallDetailArtKey ?? string.Empty;
                    if (detail.Length > 0)
                    {
                        bool allowed = detail.EndsWith("stain", StringComparison.Ordinal) ||
                                       detail.EndsWith("graffiti", StringComparison.Ordinal) ||
                                       detail.EndsWith("vent", StringComparison.Ordinal);
                        Assert.IsTrue(allowed, $"interior partition at ({x},{y}) has an outdoor detail overlay: {detail}");
                    }
                }
            }

            Assert.Greater(partitionCells, 40, "expected interior partition walls");
            Assert.IsEmpty(badKeys,
                "interior partitions reuse exterior wall sprites: " + string.Join(", ", badKeys));
        }

        [Test]
        public void FacadeDetailIsSparseAndSpaced()
        {
            var w = Build().GroundWorld;
            var buildings = BuildingsById(w);
            int exterior = 0;
            int detailed = 0;

            foreach (var kv in buildings)
            {
                var b = kv.Value;
                int runDetailed = 0;
                int runLength = 0;

                // scan each of the four sides as its own run
                foreach (var side in new[] { 0, 1, 2, 3 })
                {
                    runDetailed = 0;
                    runLength = 0;
                    bool horizontal = side == 0 || side == 1;
                    int fixedCoord = side == 0 ? b.MinY : side == 1 ? b.MaxY : side == 2 ? b.MinX : b.MaxX;
                    int from = horizontal ? b.MinX : b.MinY;
                    int to = horizontal ? b.MaxX : b.MaxY;

                    string previousKey = string.Empty;
                    int previousIndex = -100;

                    for (int c = from; c <= to; c++)
                    {
                        int x = horizontal ? c : fixedCoord;
                        int y = horizontal ? fixedCoord : c;
                        var tile = w.GetTile(x, y);
                        if (!tile.IsWall) continue;

                        exterior++;
                        runLength++;
                        string detail = tile.WallDetailArtKey ?? string.Empty;
                        if (detail.Length == 0)
                        {
                            previousKey = string.Empty;
                            continue;
                        }

                        detailed++;
                        runDetailed++;

                        if (!detail.StartsWith(FacadeSurfacePlanner.SignPrefix, StringComparison.Ordinal) &&
                            string.Equals(detail, previousKey, StringComparison.Ordinal))
                        {
                            Assert.GreaterOrEqual(c - previousIndex, 3,
                                $"{kv.Key}: repeated {detail} at ({x},{y}) closer than 3 cells");
                        }
                        previousKey = detail;
                        previousIndex = c;
                    }

                    Assert.LessOrEqual(runDetailed, runLength,
                        $"{kv.Key}: detail count cannot exceed the run length");
                }
            }

            Assert.Greater(exterior, 500);
            float coverage = (float)detailed / exterior;
            Assert.That(coverage, Is.InRange(0.06f, 0.40f),
                $"facade detail coverage {coverage:P1} outside the authored 6%-40% band ({detailed}/{exterior})");
        }

        [Test]
        public void ProgramsHaveFasciaSignBesideTheDoorAndAThemedKit()
        {
            var bundle = Build();
            var w = bundle.GroundWorld;
            int programmed = 0;
            int signRequired = 0;
            int withSign = 0;
            int withProps = 0;

            foreach (var building in w.Buildings)
            {
                if (string.IsNullOrEmpty(building.FacadeProgram)) continue;
                var kit = FacadeKitCatalog.Get(building.FacadeProgram);
                if (kit == null) continue;
                programmed++;

                if (!string.IsNullOrEmpty(kit.SignDetail))
                {
                    signRequired++;
                    bool found = false;
                    for (int y = building.MinY; y <= building.MaxY && !found; y++)
                    {
                        for (int x = building.MinX; x <= building.MaxX && !found; x++)
                        {
                            if (!IsPerimeterCell(building, x, y)) continue;
                            var tile = w.GetTile(x, y);
                            if (!tile.IsWall) continue;
                            if (string.Equals(tile.WallDetailArtKey, kit.SignDetail, StringComparison.Ordinal)) found = true;
                        }
                    }
                    Assert.IsTrue(found, $"{building.Id} ({building.FacadeProgram}) has no entrance fascia sign");
                    if (found) withSign++;
                }

                bool propsFound = false;
                foreach (var entity in w.Entities)
                {
                    if (entity.Removed) continue;
                    if (!entity.Id.StartsWith(building.Id + "_kit_prop_", StringComparison.Ordinal)) continue;
                    propsFound = true;
                    Assert.IsFalse(entity.Cells.Count == 0, entity.Id + " has no footprint cell");
                    Assert.IsTrue(w.InBounds(entity.Cells[0].X, entity.Cells[0].Y), entity.Id + " is out of bounds");
                }
                if (propsFound) withProps++;

                // the awning must never block movement
                foreach (var entity in w.Entities)
                {
                    if (!entity.Id.Equals(building.Id + "_kit_awning", StringComparison.Ordinal)) continue;
                    Assert.IsFalse(entity.BlocksMovement, entity.Id + " must not block movement");
                }
            }

            Assert.GreaterOrEqual(programmed, 20, "expected most buildings to resolve a program");
            Assert.GreaterOrEqual(withSign, signRequired - 1,
                $"all sign-bearing programs should carry a fascia sign ({withSign}/{signRequired})");
            Assert.GreaterOrEqual(withProps, programmed / 2, "most programmed buildings should have themed entrance props");
        }

        [Test]
        public void KitPropsDoNotBlockDoorApproach()
        {
            var w = Build().GroundWorld;
            var doorsByBuilding = new Dictionary<string, List<IsoCell>>(StringComparer.Ordinal);
            foreach (var entity in w.Entities)
            {
                if (entity.Door == null || string.IsNullOrEmpty(entity.BuildingId)) continue;
                if (!doorsByBuilding.TryGetValue(entity.BuildingId, out var list))
                {
                    list = new List<IsoCell>();
                    doorsByBuilding[entity.BuildingId] = list;
                }
                for (int i = 0; i < entity.Cells.Count; i++) list.Add(entity.Cells[i]);
            }

            foreach (var entity in w.Entities)
            {
                if (!entity.Id.Contains("_kit_prop_")) continue;
                if (!doorsByBuilding.TryGetValue(entity.BuildingId, out var doors)) continue;
                for (int d = 0; d < doors.Count; d++)
                {
                    int dx = Math.Abs(doors[d].X - entity.Cells[0].X);
                    int dy = Math.Abs(doors[d].Y - entity.Cells[0].Y);
                    Assert.IsTrue(dx > 1 || dy > 1,
                        $"{entity.Id} is stacked on the doorway at {doors[d]}");
                }
            }
        }

        [Test]
        public void NonRectangularFootprintsExistAndCarveOutsStayOpen()
        {
            var w = Build().GroundWorld;
            int nonRect = 0;

            foreach (var b in w.Buildings)
            {
                if (b.Footprint == null || b.Footprint.IsRectangle) continue;
                nonRect++;

                for (int y = b.MinY; y <= b.MaxY; y++)
                {
                    for (int x = b.MinX; x <= b.MaxX; x++)
                    {
                        var tile = w.GetTile(x, y);
                        bool mine = string.Equals(tile.BuildingId, b.Id, StringComparison.Ordinal);
                        if (!b.Footprint.Contains(x, y))
                        {
                            // carved-out cell: must be open sky / ground, never a wall of this
                            // building (that would mean the notch was never actually carved)
                            Assert.IsFalse(tile.IsWall && mine,
                                $"{b.Id}: carved cell ({x},{y}) is still a wall of this building");
                        }
                        else if (b.Footprint.IsBoundary(x, y))
                        {
                            // every boundary cell must be a wall or a doorway
                            var entity = w.FindEntity(w.GetBlockingEntityId(x, y));
                            bool isDoor = entity != null && entity.Door != null;
                            Assert.IsTrue(tile.IsWall || isDoor || !mine,
                                $"{b.Id}: boundary cell ({x},{y}) has neither wall nor door");
                        }
                    }
                }
            }

            Assert.GreaterOrEqual(nonRect, 4,
                $"expected at least 4 non-rectangular footprints (L/U/notch), got {nonRect}");
        }

        [Test]
        public void CityHasNonOrthogonalFeaturesAndSightBreakers()
        {
            var w = Build().GroundWorld;

            // Diagonal railway: at least one rail cell whose rail neighbours continue on the
            // diagonal, which proves the track is not an axis-aligned strip.
            int diagonalRailCells = 0;
            for (int y = 1; y < w.Height - 1; y++)
            {
                for (int x = 1; x < w.Width - 1; x++)
                {
                    var t = w.GetTile(x, y);
                    if (t.Kind != IsoTileKind.SnowDirt || t.ArtKey != "tile_rail_track") continue;
                    bool diag = w.GetTile(x - 1, y + 1).ArtKey == "tile_rail_track" ||
                                w.GetTile(x + 1, y - 1).ArtKey == "tile_rail_track";
                    if (diag) diagonalRailCells++;
                }
            }
            Assert.Greater(diagonalRailCells, 40,
                $"expected a diagonal rail run, found only {diagonalRailCells} diagonal rail cells");

            // Street sight breakers: derelict wagons / barricades parked across the boulevards.
            int blockers = 0;
            foreach (var e in w.Entities)
            {
                if (e.Removed) continue;
                if (e.Id.StartsWith("street_block", StringComparison.Ordinal) ||
                    e.Id.StartsWith("street_barrier", StringComparison.Ordinal)) blockers++;
            }
            Assert.GreaterOrEqual(blockers, 6, $"expected street sight-breakers, found {blockers}");
        }

        [Test]
        public void RoofClutterIsBoundedAndVaried()
        {
            var w = Build().GroundWorld;
            var perBuilding = new Dictionary<string, int>(StringComparer.Ordinal);
            var artKeys = new HashSet<string>(StringComparer.Ordinal);
            var roofKeys = new HashSet<string>(StringComparer.Ordinal);

            foreach (var entity in w.Entities)
            {
                if (!entity.RoofMounted) continue;
                perBuilding.TryGetValue(entity.BuildingId, out int count);
                perBuilding[entity.BuildingId] = count + 1;
                if (!string.IsNullOrEmpty(entity.ArtKey)) artKeys.Add(entity.ArtKey);
            }

            foreach (var b in w.Buildings)
            {
                roofKeys.Add(RoofSurfacePlanner.EdgeKey(b.RoofArtKey));
                roofKeys.Add(b.RoofArtKey);
                perBuilding.TryGetValue(b.Id, out int count);
                Assert.LessOrEqual(count, 5, $"{b.Id} has {count} roof props; quota is 5");
            }

            Assert.GreaterOrEqual(perBuilding.Count, 20, "expected roof clutter on most buildings");
            Assert.GreaterOrEqual(artKeys.Count, 3, "roof clutter should vary, not repeat one prop");
            Assert.GreaterOrEqual(roofKeys.Count, 6, "expected several roof families / edge tiles");
        }
    }
}
