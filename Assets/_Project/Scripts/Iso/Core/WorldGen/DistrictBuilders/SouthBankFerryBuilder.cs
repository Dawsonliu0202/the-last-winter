using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// South-bank ferry landing in the land added by the 448x320 expansion (y = 240..320).
    /// A frozen-river crossing point: timber deck over the ice, a ferryman's shack, a
    /// breakwater of packed snow and a few crates left by the last crossing.
    /// </summary>
    public static class SouthBankFerryBuilder
    {
        public const int DeckMinX = 168;
        public const int DeckMaxX = 214;
        public const int DeckMinY = 268;
        public const int DeckMaxY = 296;

        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            ctx.AddArea(w, "south_ferry", "南岸渡口", DeckMinX - 4, DeckMinY - 6, DeckMaxX + 4, w.Height - 4);

            // timber deck over the ice
            for (int y = DeckMinY; y <= DeckMaxY; y++)
            {
                for (int x = DeckMinX; x <= DeckMaxX; x++)
                {
                    if (!w.InBounds(x, y)) continue;
                    var tile = w.GetTile(x, y);
                    if (tile.IsWall) continue;
                    if (x % 6 == 0 || y % 8 == 0)
                    {
                        w.SetGround(x, y, IsoTileKind.Sidewalk, "tile_wood_deck");
                    }
                    else if ((x + y) % 7 == 0)
                    {
                        w.SetGround(x, y, IsoTileKind.SnowDirt, "tile_snow_dirt");
                    }
                }
            }

            // ferryman's shack
            var shack = new CompositeBuildingSpec
            {
                Id = "south_ferry_shack",
                DisplayName = "渡口小屋",
                MinX = 178, MinY = 274, MaxX = 192, MaxY = 284,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_home_b", FrontWallArt = "wall_home_a",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Shelter,
                LandmarkZoomTier = 1
            };
            shack.Program = "shelter";
            shack.ExteriorDoors.Add(new DoorSpec
            {
                Id = "south_ferry_shack_door", DisplayName = "渡口小屋木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 185, Y = 284, Locked = false, IsPrimaryEntrance = true
            });
            shack.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 279, StartCoord = 179, EndCoord = 191,
                WallArtKey = "wall_plaster_b", OpenArchCoords = { 184, 185 }
            });
            shack.CarveOuts.Add((188, 274, 192, 278)); // storm-damaged corner
            BuildingBlueprintBuilder.Build(ctx, w, shack);

            IsoWorldGenContext.AddStove(w, "south_ferry_stove", "渡口铁炉", "prop_chimney_stove", 181f, 277f, shack.Id, 20f, false);
            IsoWorldGenContext.AddBed(w, "south_ferry_bed", "渡口旧床铺", "prop_cot", 189f, 281f,
                new[] { new IsoCell(189, 281), new IsoCell(190, 281) }, shack.Id);
            IsoWorldGenContext.AddContainer(w, "south_ferry_crate", "渡口货物木箱", "prop_crate_a", 196f, 290f,
                new[] { new IsoCell(196, 290) }, string.Empty,
                new[] { ("mat_plastic_sheet", 1), ("mat_cotton", 1), ("food_canned_spam", 1), ("fuel_twig", 2) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "south_ferry_net", "渔网与浮标", "prop_trashbags", 172f, 288f,
                new[] { new IsoCell(172, 288) }, string.Empty,
                new[] { ("mat_string", 2), ("scrap_plastic_bottle", 2), ("mat_cloth", 1) }, blocks: true);

            // breakwater: packed snow and fog-bound ice ridges
            for (int x = DeckMinX - 3; x <= DeckMaxX + 3; x += 4)
            {
                IsoWorldGenContext.AddDecor(w, ctx.NextId("ferry_ridge"), "堆冰与雪坝",
                    (x % 8 == 0) ? "prop_snowbank_a" : "prop_snowbank_b",
                    x, DeckMaxY + 2, new[] { new IsoCell(x, DeckMaxY + 2) }, blocks: true);
            }

            // mooring posts along the deck edge
            for (int y = DeckMinY; y <= DeckMaxY; y += 6)
            {
                if (!w.IsFootprintCellFree(new IsoCell(DeckMinX + 1, y))) continue;
                IsoWorldGenContext.AddDecor(w, ctx.NextId("ferry_post"), "渡口系缆桩", "prop_tree_stump",
                    DeckMinX + 1, y, new[] { new IsoCell(DeckMinX + 1, y) }, blocks: true);
            }

            ctx.AddLandmark("lm_south_ferry", "南岸渡口", 186f, 282f, IsoLandmarkKind.District, 0);
        }
    }
}
