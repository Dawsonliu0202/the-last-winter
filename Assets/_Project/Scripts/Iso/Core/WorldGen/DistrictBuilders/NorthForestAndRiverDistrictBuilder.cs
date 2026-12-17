using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// Natural Ecological Belts:
    /// - North Forest & Windbreak Slope (y = 5..49): organic groves of dead/bare trees,
    ///   snow-covered shrubs, logging stumps, twig piles, abandoned Ranger Cabin & Scavenger Shed
    /// - South Curving Frozen Riverbank (y = 177..235): Ferry Watchman Shack, riverbank reeds,
    ///   frozen shoal ice patches, driftwood twigs and scenic frozen river expanse
    /// </summary>
    public static class NorthForestAndRiverDistrictBuilder
    {
        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            // ------------------------------------------------------------------ 1. North Forest Buildings
            var ranger = new CompositeBuildingSpec
            {
                Id = "forest_ranger_cabin",
                DisplayName = "北郊废弃护林小屋",
                MinX = 136, MinY = 12, MaxX = 152, MaxY = 23,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_home_a", FrontWallArt = "wall_home_b",
                RoofArtKey = "tile_roof_snow",
                LandmarkKind = IsoLandmarkKind.Shelter,
                LandmarkZoomTier = 1
            };
            ranger.ExteriorDoors.Add(new DoorSpec
            {
                Id = "forest_ranger_door", DisplayName = "护林小屋木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 144, Y = 23, Locked = false, IsPrimaryEntrance = true
            });
            ranger.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 144, StartCoord = 13, EndCoord = 20, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 17, 18 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, ranger);
            IsoWorldGenContext.AddBed(w, "ranger_bed", "护林员木板床", "prop_bed_wood", 139f, 16f, new[] { new IsoCell(139, 16), new IsoCell(140, 16) }, ranger.Id);
            IsoWorldGenContext.AddStove(w, "ranger_stove", "护林屋柴火炉", "prop_chimney_stove", 140f, 20f, ranger.Id);
            IsoWorldGenContext.AddContainer(w, "ranger_crate", "护林站储物箱", "prop_crate_a", 148f, 16f, new[] { new IsoCell(148, 16) }, ranger.Id,
                new[] { ("fuel_stump_log", 3), ("mat_whetstone", 1), ("med_gauze", 2), ("food_canned_spam", 1) }, blocks: true);

            var shed = new CompositeBuildingSpec
            {
                Id = "forest_hunter_shed",
                DisplayName = "林间拾荒者窝棚",
                MinX = 224, MinY = 14, MaxX = 236, MaxY = 24,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_home_b", FrontWallArt = "wall_home_a",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Nature,
                LandmarkZoomTier = 2
            };
            shed.ExteriorDoors.Add(new DoorSpec
            {
                Id = "forest_shed_door", DisplayName = "窝棚木板门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 230, Y = 24, Locked = false, SeedToggleable = true, IsPrimaryEntrance = true
            });
            BuildingBlueprintBuilder.Build(ctx, w, shed);
            IsoWorldGenContext.AddContainer(w, "forest_shed_crate", "林间干柴与布料箱", "prop_crate_b", 228f, 18f, new[] { new IsoCell(228, 18) }, shed.Id,
                new[] { ("fuel_twig", 5), ("mat_string", 2), ("mat_plastic_sheet", 1), ("food_steamed_bun", 1) }, blocks: true);

            // Organic North Forest woodland groves, shrubs & logging clearings
            for (int y = 6; y <= 46; y += 3)
            {
                for (int x = 8; x <= 310; x += 4)
                {
                    int forestSouth = WorldTerrainGenerator.GetForestSouthY(x);
                    if (y >= forestSouth) continue;
                    // Keep dirt trails and cabin clearings walkable!
                    if (w.GetTile(x, y).Kind == IsoTileKind.SnowDirt) continue;
                    if (x >= 132 && x <= 156 && y >= 8 && y <= 28) continue;
                    if (x >= 220 && x <= 240 && y >= 10 && y <= 28) continue;

                    int h = IsoWorldGenContext.Hash(x, y, 409);
                    int tx = x + (h % 3) - 1;
                    int ty = y + ((h / 3) % 3) - 1;
                    if (!w.InBounds(tx, ty)) continue;
                    var cell = new IsoCell(tx, ty);
                    if (ctx.ReservedClearCells.Contains(cell)) continue;
                    if (w.GetTile(tx, ty).Kind == IsoTileKind.SnowDirt) continue;
                    if (!w.IsFootprintCellFree(cell)) continue;

                    int roll = h % 100;
                    if (roll < 24)
                    {
                        string treeArt = (h % 2 == 0) ? "prop_dead_tree" : "prop_bare_tree";
                        IsoWorldGenContext.AddDecor(w, ctx.NextId("forest_tree"), "北郊枯木", treeArt, tx, ty, new[] { cell }, blocks: true);
                    }
                    else if (roll < 42)
                    {
                        IsoWorldGenContext.AddDecor(w, ctx.NextId("forest_bush"), "积雪灌木丛", "prop_bush_snow", tx, ty, new[] { cell }, blocks: true);
                    }
                    else if (roll < 48)
                    {
                        IsoWorldGenContext.AddResourceNode(w, ctx.NextId("node_forest_stump"), "伐木区硬木树桩", "prop_tree_stump",
                            WorldNodeKind.TreeStump, tx, ty, 65f, new[] { ("fuel_stump_log", 2), ("fuel_twig", 2) }, blocks: true);
                    }
                    else if (roll < 54)
                    {
                        IsoWorldGenContext.AddResourceNode(w, ctx.NextId("node_forest_twigs"), "林间枯枝堆", "prop_twigs",
                            WorldNodeKind.TreeBranchPile, tx, ty, 35f, new[] { ("fuel_twig", 4) }, blocks: false);
                    }
                }
            }

            // ------------------------------------------------------------------ 2. South Curving Riverbank
            // Old Ferry Watchman Shack overlooking the curving river & wooden pier (x = 112..126, y = 178..187)
            var watch = new CompositeBuildingSpec
            {
                Id = "river_watch_shack",
                DisplayName = "老渡口守堤小屋",
                MinX = 112, MinY = 178, MaxX = 126, MaxY = 187,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_home_a", FrontWallArt = "wall_home_b",
                RoofArtKey = "tile_roof_snow",
                LandmarkKind = IsoLandmarkKind.Nature,
                LandmarkZoomTier = 2
            };
            watch.ExteriorDoors.Add(new DoorSpec
            {
                Id = "river_watch_door", DisplayName = "守堤小屋木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 119, Y = 178, Locked = false, IsPrimaryEntrance = true
            });
            BuildingBlueprintBuilder.Build(ctx, w, watch);
            IsoWorldGenContext.AddStove(w, "river_watch_stove", "渡口炭盆炉", "prop_fire_barrel", 116f, 182f, watch.Id);
            IsoWorldGenContext.AddContainer(w, "river_watch_crate", "渡口救生与渔具箱", "prop_crate_a", 122f, 182f, new[] { new IsoCell(122, 182) }, watch.Id,
                new[] { ("mat_string", 2), ("mat_plastic_sheet", 2), ("mat_foam_pad", 1), ("food_canned_spam", 1) }, blocks: true);

            // Scatter organic reed clumps, ice patches & driftwood along the entire curving shoreline!
            for (int x = 6; x <= 220; x += 3)
            {
                // Keep bridge (60..69) and wooden pier (134..142) clear
                if ((x >= 59 && x <= 70) || (x >= 133 && x <= 143)) continue;

                int shoreY = WorldTerrainGenerator.GetRiverShoreY(x);
                int h = IsoWorldGenContext.Hash(x, shoreY, 719);
                int roll = h % 100;

                if (roll < 36)
                {
                    int ry = shoreY + (h % 3) - 1;
                    var cell = new IsoCell(x, ry);
                    if (w.InBounds(x, ry) && !ctx.ReservedClearCells.Contains(cell) && w.IsFootprintCellFree(cell))
                    {
                        IsoWorldGenContext.AddDecor(w, ctx.NextId("river_reed"), "冻河枯黄芦苇丛", "prop_reed_clump", x, ry, new[] { cell }, blocks: false);
                    }
                }
                else if (roll < 52)
                {
                    int iy = shoreY + 3 + (h % 14);
                    if (w.InBounds(x, iy))
                    {
                        IsoWorldGenContext.AddDecor(w, ctx.NextId("river_ice_patch"), "裂纹冰面", "prop_ice_patch", x, iy, Array.Empty<IsoCell>(), blocks: false);
                    }
                }
                else if (roll < 58 && x % 9 == 0)
                {
                    int dy = shoreY - 4;
                    var cell = new IsoCell(x, dy);
                    if (w.InBounds(x, dy) && !ctx.ReservedClearCells.Contains(cell) && w.IsFootprintCellFree(cell) && w.GetTile(x, dy).Kind != IsoTileKind.Road)
                    {
                        IsoWorldGenContext.AddResourceNode(w, ctx.NextId("node_river_driftwood"), "河岸枯木枝", "prop_twigs",
                            WorldNodeKind.TreeBranchPile, x, dy, 35f, new[] { ("fuel_twig", 3) }, blocks: false);
                    }
                }
            }
        }
    }
}
