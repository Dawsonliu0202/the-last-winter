using System;
using System.Collections.Generic;

namespace ConcreteWinter.Iso.Core.WorldGen
{
    public sealed class DoorSpec
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = "木门";
        public string ArtKey { get; set; } = "door_wood";
        public string SoundKey { get; set; } = "door_wood";
        public int X { get; set; }
        public int Y { get; set; }
        public bool Locked { get; set; }
        /// <summary>Tool required to force this door (empty = fire axe). Regional soft lock.</summary>
        public string RequiredItemId { get; set; } = string.Empty;
        public string NoToolMessage { get; set; } = string.Empty;
        /// <summary>When true, SemiSandboxPoiVariator may toggle lock state by world seed.</summary>
        public bool SeedToggleable { get; set; }
        /// <summary>Marks this door as the primary walkable approach entrance for connectivity verification.</summary>
        public bool IsPrimaryEntrance { get; set; }
    }

    /// <summary>
    /// Internal dividing wall segment inside a composite multi-room building.
    /// Supports vertical or horizontal partition walls with one or more doorway openings
    /// (open archway or actual interior door).
    /// </summary>
    public sealed class PartitionWallSpec
    {
        public bool Vertical { get; set; }
        public int FixedCoord { get; set; }
        public int StartCoord { get; set; }
        public int EndCoord { get; set; }
        public string WallArtKey { get; set; } = "wall_plaster_b";
        public List<int> OpenArchCoords { get; } = new List<int>();
        public List<DoorSpec> InteriorDoors { get; } = new List<DoorSpec>();
    }

    public sealed class CompositeBuildingSpec
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int MinX { get; set; }
        public int MinY { get; set; }
        public int MaxX { get; set; }
        public int MaxY { get; set; }
        public int WallTiers { get; set; } = 1;
        public IsoTileKind FloorKind { get; set; } = IsoTileKind.HomeFloor;
        public string FloorArtA { get; set; } = "tile_floor_home_a";
        public string FloorArtB { get; set; } = "tile_floor_home_b";
        public string RearWallArt { get; set; } = "wall_brick_a";
        public string FrontWallArt { get; set; } = "wall_brick_b";
        /// <summary>
        /// Optional building use program (store / pharmacy / bank / mall / residence /
        /// repair / bakery / park / zoo / industrial / ruin). When empty it is inferred
        /// from the building id, so district builders only set it for unusual cases.
        /// </summary>
        public string Program { get; set; } = string.Empty;
        public string RoofArtKey { get; set; } = "tile_roof_home";
        public bool HideRoofWhenInside { get; set; } = true;
        public bool AddDefaultRoofClutter { get; set; } = true;
        public IsoLandmarkKind LandmarkKind { get; set; } = IsoLandmarkKind.Building;
        public int LandmarkZoomTier { get; set; } = 1;
        public bool RegisterLandmark { get; set; } = true;
        public List<DoorSpec> ExteriorDoors { get; } = new List<DoorSpec>();
        public List<PartitionWallSpec> Partitions { get; } = new List<PartitionWallSpec>();
        /// <summary>
        /// Rectangles removed from the bounding footprint, turning the building into an
        /// L / U / notched ruin. Carve-outs must not contain exterior doors.
        /// </summary>
        public List<(int minX, int minY, int maxX, int maxY)> CarveOuts { get; } =
            new List<(int minX, int minY, int maxX, int maxY)>();
    }

    /// <summary>
    /// Data-driven composite multi-room building builder: carves multi-room floor plans,
    /// rear/front cutaway walls, interior partitions with archways/doors, exterior entrances,
    /// roof clutter and clear doorway approach aprons.
    /// </summary>
    public static class BuildingBlueprintBuilder
    {
        public static IsoBuilding Build(IsoWorldGenContext ctx, IsoWorld w, CompositeBuildingSpec spec, string floorId = IsoGameSession.GroundFloorId)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));

            var footprint = IsoFootprint.Rect(spec.MinX, spec.MinY, spec.MaxX, spec.MaxY);
            for (int c = 0; c < spec.CarveOuts.Count; c++)
            {
                var co = spec.CarveOuts[c];
                footprint.CarveRect(co.minX, co.minY, co.maxX, co.maxY);
            }

            var building = new IsoBuilding
            {
                Id = spec.Id,
                DisplayName = spec.DisplayName,
                MinX = spec.MinX,
                MinY = spec.MinY,
                MaxX = spec.MaxX,
                MaxY = spec.MaxY,
                InteriorMinX = spec.MinX + 1,
                InteriorMinY = spec.MinY + 1,
                InteriorMaxX = spec.MaxX - 1,
                InteriorMaxY = spec.MaxY - 1,
                Footprint = footprint,
                RoofArtKey = spec.RoofArtKey,
                HideRoofWhenInside = spec.HideRoofWhenInside,
                IsEnterable = true,
                WallTiers = Math.Max(1, spec.WallTiers)
            };
            w.AddBuilding(building);

            // 1. Interior floors: every footprint cell that is not on the new boundary.
            for (int y = footprint.MinY; y <= footprint.MaxY; y++)
            {
                for (int x = footprint.MinX; x <= footprint.MaxX; x++)
                {
                    if (!footprint.Contains(x, y)) continue;
                    if (footprint.IsBoundary(x, y)) continue;
                    if (!w.InBounds(x, y)) continue;
                    int h = (x * 73) ^ (y * 137);
                    string art = ((h & 7) == 0) ? spec.FloorArtB : spec.FloorArtA;
                    w.SetInterior(x, y, spec.FloorKind, art, spec.Id);
                }
            }

            // 2. Collect exterior door coordinates
            var doorByCell = new Dictionary<IsoCell, DoorSpec>();
            for (int i = 0; i < spec.ExteriorDoors.Count; i++)
            {
                var d = spec.ExteriorDoors[i];
                doorByCell[new IsoCell(d.X, d.Y)] = d;
            }

            // 3. Walls follow the footprint boundary, not a bounding rectangle: an L / U /
            //    notched building gets walls along the carved edges too. Each cell is
            //    assigned to the face it is most "seen" from (south > east > north > west) and
            //    handed to the facade planner as a run so the detail rhythm stays per wall.
            string program = FacadeKitCatalog.ResolveProgram(spec.Program, spec.Id, spec.DisplayName);
            building.FacadeProgram = program;
            var rearMaterial = FacadeSurfacePlanner.ResolveMaterial(spec.RearWallArt);
            var frontMaterial = FacadeSurfacePlanner.ResolveMaterial(spec.FrontWallArt);

            var northRun = new List<FacadeCell>();
            var southRun = new List<FacadeCell>();
            var westRun = new List<FacadeCell>();
            var eastRun = new List<FacadeCell>();

            for (int y = footprint.MinY; y <= footprint.MaxY; y++)
            {
                for (int x = footprint.MinX; x <= footprint.MaxX; x++)
                {
                    if (!footprint.IsBoundary(x, y)) continue;
                    if (doorByCell.ContainsKey(new IsoCell(x, y))) continue;

                    bool south = footprint.IsExposed(x, y, 0, 1);
                    bool east = footprint.IsExposed(x, y, 1, 0);
                    bool north = footprint.IsExposed(x, y, 0, -1);
                    bool west = footprint.IsExposed(x, y, -1, 0);

                    if (south) southRun.Add(new FacadeCell(x, y, true));
                    else if (east) eastRun.Add(new FacadeCell(x, y, true));
                    else if (north) northRun.Add(new FacadeCell(x, y, false));
                    else if (west) westRun.Add(new FacadeCell(x, y, false));
                }
            }

            FacadeSurfacePlanner.ApplyExterior(ctx, w, building, program, rearMaterial, northRun, 11);
            FacadeSurfacePlanner.ApplyExterior(ctx, w, building, program, frontMaterial, southRun, 23);
            FacadeSurfacePlanner.ApplyExterior(ctx, w, building, program, rearMaterial, westRun, 37);
            FacadeSurfacePlanner.ApplyExterior(ctx, w, building, program, frontMaterial, eastRun, 53);

            // 4. Exterior door thresholds & entities
            for (int i = 0; i < spec.ExteriorDoors.Count; i++)
            {
                var d = spec.ExteriorDoors[i];
                if (!footprint.Contains(d.X, d.Y)) continue; // door sits in a carved-out notch
                w.SetInterior(d.X, d.Y, spec.FloorKind, spec.FloorArtA, spec.Id);
                string doorId = string.IsNullOrEmpty(d.Id) ? $"{spec.Id}_door_{i}" : d.Id;
                IsoWorldGenContext.AddDoor(w, doorId, d.DisplayName, d.ArtKey, d.X, d.Y, spec.Id, d.Locked, d.SoundKey, d.RequiredItemId, d.NoToolMessage);

                if (d.SeedToggleable)
                {
                    ctx.SeedToggleDoorIds.Add(doorId);
                }

                // Keep doorway approach clear on ground floor
                if (w == ctx.Ground)
                {
                    ctx.ReserveClearArea(d.X, d.Y, 1);
                    int outX = d.X;
                    int outY = d.Y;
                    if (d.Y == spec.MaxY) outY = d.Y + 1;
                    else if (d.Y == spec.MinY) outY = d.Y - 1;
                    else if (d.X == spec.MaxX) outX = d.X + 1;
                    else if (d.X == spec.MinX) outX = d.X - 1;

                    if (w.InBounds(outX, outY))
                    {
                        var t = w.GetTile(outX, outY);
                        if (!t.IsWall && t.Kind != IsoTileKind.Road)
                        {
                            w.SetGround(outX, outY, IsoTileKind.Sidewalk, "tile_sidewalk_a");
                        }
                        if (d.IsPrimaryEntrance || i == 0)
                        {
                            ctx.Bundle.BuildingApproachCells.Add(new IsoCell(outX, outY));
                        }
                    }
                }
            }

            // 5. Interior partition walls (multi-room composite layout!)
            for (int p = 0; p < spec.Partitions.Count; p++)
            {
                var part = spec.Partitions[p];
                var interiorDoorByCoord = new Dictionary<int, DoorSpec>();
                for (int d = 0; d < part.InteriorDoors.Count; d++)
                {
                    var idoor = part.InteriorDoors[d];
                    int coord = part.Vertical ? idoor.Y : idoor.X;
                    interiorDoorByCoord[coord] = idoor;
                }

                for (int c = part.StartCoord; c <= part.EndCoord; c++)
                {
                    int x = part.Vertical ? part.FixedCoord : c;
                    int y = part.Vertical ? c : part.FixedCoord;
                    if (!footprint.Contains(x, y)) continue; // partition crosses a carved-out notch
                    if (footprint.IsBoundary(x, y)) continue; // never overwrite an exterior wall
                    if (part.OpenArchCoords.Contains(c)) continue;

                    if (interiorDoorByCoord.TryGetValue(c, out var idoor))
                    {
                        string doorId = string.IsNullOrEmpty(idoor.Id) ? $"{spec.Id}_idoor_{p}_{c}" : idoor.Id;
                        IsoWorldGenContext.AddDoor(w, doorId, idoor.DisplayName, idoor.ArtKey, x, y, spec.Id, idoor.Locked, idoor.SoundKey, idoor.RequiredItemId, idoor.NoToolMessage);
                        if (idoor.SeedToggleable) ctx.SeedToggleDoorIds.Add(doorId);
                    }
                    else
                    {
                        // Interior partitions never reuse an exterior facade asset: they get
                        // the cut-section interior family so rooms read as enclosed space
                        // (no snow cap, no windows, wall-foot contact shadow).
                        // Interior material is chosen per partition run (never per cell):
                        // a per-cell hash would checkerboard two families across one wall.
                        int partitionSeed = IsoWorldGenContext.Hash(part.FixedCoord, part.StartCoord, 913);
                        string interiorArt = FacadeSurfacePlanner.InteriorArt(program, part.WallArtKey, partitionSeed);
                        IsoWorldGenContext.SetWall(w, x, y, spec.Id, interiorArt, hideWhenInside: false);
                        var interiorTile = w.GetTile(x, y);
                        if (interiorTile.IsWall)
                        {
                            interiorTile.WallDetailArtKey = FacadeSurfacePlanner.InteriorDetailArt(
                                program, IsoWorldGenContext.Hash(x, y, 771));
                        }
                    }
                }
            }

            // 6. Roof plane dressing: variant tiles (renderer), parapet rim on the border
            //    (renderer) and a program-weighted clutter quota on the inner roof here.
            if (spec.AddDefaultRoofClutter && spec.HideRoofWhenInside)
            {
                RoofSurfacePlanner.AddClutter(ctx, w, building, program);
            }

            // 7. Landmark registration
            if (spec.RegisterLandmark)
            {
                float cx = (spec.MinX + spec.MaxX) * 0.5f;
                float cy = (spec.MinY + spec.MaxY) * 0.5f;
                ctx.AddLandmark("lm_" + spec.Id, spec.DisplayName, cx, cy, spec.LandmarkKind, spec.LandmarkZoomTier, floorId);
            }

            // 8. Facade identity kit: entrance fascia + awning + themed props. Runs after the
            //    planner so the sign can override a detail cell beside the door.
            FacadeKitCatalog.Apply(ctx, w, building, spec);

            // 9. Any authored prop that landed inside a carved-out notch is shifted to the
            //    nearest interior cell instead of floating on the snow outside the wall.
            RelocateOutsideFootprint(w, building);

            return building;
        }

        private static void RelocateOutsideFootprint(IsoWorld w, IsoBuilding b)
        {
            if (b?.Footprint == null || b.Footprint.IsRectangle) return;
            var entities = w.Entities;
            for (int index = 0; index < entities.Count; index++)
            {
                var e = entities[index];
                if (e.Removed || e.RoofMounted) continue;
                if (!string.Equals(e.BuildingId, b.Id, StringComparison.Ordinal)) continue;

                bool outside = false;
                for (int i = 0; i < e.Cells.Count; i++)
                {
                    if (!b.Footprint.Contains(e.Cells[i])) { outside = true; break; }
                }
                if (!outside) continue;

                // Only re-seat props that were authored *inside* the building. Entrance kit
                // props and awnings deliberately sit outside the footprint (on the street) and
                // must never be dragged indoors onto a doorway.
                int anchorX = IsoWorld.RoundToCell(e.X);
                int anchorY = IsoWorld.RoundToCell(e.Y);
                bool authoredInside = anchorX >= b.MinX && anchorX <= b.MaxX &&
                                      anchorY >= b.MinY && anchorY <= b.MaxY;
                if (!authoredInside) continue;

                int cx = IsoWorld.RoundToCell(e.X);
                int cy = IsoWorld.RoundToCell(e.Y);
                if (!b.Footprint.TryFindNearest(cx, cy, out var target, 12)) continue;
                int dx = target.X - cx;
                int dy = target.Y - cy;
                e.X += dx;
                e.Y += dy;
                for (int i = 0; i < e.Cells.Count; i++)
                {
                    e.Cells[i] = new IsoCell(e.Cells[i].X + dx, e.Cells[i].Y + dy);
                }
            }
        }

        /// <summary>Helper to draw a fenced courtyard around or adjacent to a building with a 2-tile wide entry gate.</summary>
        public static void BuildCourtyardFence(IsoWorldGenContext ctx, IsoWorld w, int minX, int minY, int maxX, int maxY, int gateCenterX, int gateY)
        {
            for (int x = minX; x <= maxX; x += 2)
            {
                // North fence
                if (!(minY == gateY && Math.Abs(x - gateCenterX) <= 2))
                {
                    PlaceFence(ctx, w, x, minY);
                }
                // South fence
                if (!(maxY == gateY && Math.Abs(x - gateCenterX) <= 2))
                {
                    PlaceFence(ctx, w, x, maxY);
                }
            }
            for (int y = minY + 1; y <= maxY - 1; y += 2)
            {
                PlaceFence(ctx, w, minX, y);
                PlaceFence(ctx, w, maxX, y);
            }
        }

        private static void PlaceFence(IsoWorldGenContext ctx, IsoWorld w, int x, int y)
        {
            if (!w.InBounds(x, y)) return;
            var cell = new IsoCell(x, y);
            if (ctx.ReservedClearCells.Contains(cell)) return;
            if (!w.IsFootprintCellFree(cell)) return;
            IsoWorldGenContext.AddDecor(w, ctx.NextId("fence"), "院墙铁丝网", "prop_chain_fence", x, y, new[] { cell }, blocks: true);
        }
    }
}
