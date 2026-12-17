using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// West District (x = 4..73, y = 60..169):
    /// - Long-span Overpass Hub (starting shelter camp, multi-row concrete columns)
    /// - Lao Zhou's Fenced Scrapyard Compound + Tin Office/Tool Shed
    /// - Underground Heating Pipe Well Utility Shack
    /// - 3 Abandoned Bungalows (with #1 reserved for Lao Lang & mid-game base)
    /// - Old Railway Marshalling Yard with twin tracks, enterable freight boxcar & coal cinder piles
    /// </summary>
    public static class WestHubDistrictBuilder
    {
        public const float StartGridX = 20f;
        public const float StartGridY = 102f;

        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            ctx.AddArea(w, "underpass", "高架桥洞", 6, 82, 37, 111, isUnderpass: true);
            ctx.AddArea(w, "scrapyard", "老周废品收购大院", 38, 62, 72, 111);
            ctx.AddArea(w, "west_bungalows", "西区待拆平房片区", 6, 120, 72, 143);
            ctx.AddArea(w, "west_railyard", "老铁路编组场", 6, 144, 72, 169);

            // ------------------------------------------------------------------ 1. Overpass Hub
            for (int y = 84; y <= 111; y++)
            {
                for (int x = 8; x <= 36; x++)
                {
                    w.SetGround(x, y, IsoTileKind.UnderConcrete, (x + y) % 5 == 0 ? "tile_under_b" : "tile_under_a");
                }
            }
            for (int x = 8; x <= 36; x++)
            {
                IsoWorldGenContext.SetWall(w, x, 83, string.Empty, (x % 2 == 0) ? "wall_base_concrete_a" : "wall_base_concrete_b", hideWhenInside: false);
            }

            // Multi-row concrete overpass pillars
            int[] colXs = { 10, 18, 26, 34 };
            foreach (int cx in colXs)
            {
                IsoWorldGenContext.AddDecor(w, ctx.NextId("overpass_col_n"), "高架桥墩", "prop_overpass_column", cx, 88f, new[] { new IsoCell(cx, 88) }, blocks: true);
                IsoWorldGenContext.AddDecor(w, ctx.NextId("overpass_col_s"), "高架桥墩", "prop_overpass_column", cx, 108f, new[] { new IsoCell(cx, 108) }, blocks: true);
            }

            // Player starting camp (clean spacing around StartGridX=20, StartGridY=102)
            ctx.ReserveClearArea(20, 102, 2);
            IsoWorldGenContext.AddStove(w, "home_fire", "铁皮火桶", "prop_fire_barrel", 22f, 100f, "", fuelMinutes: 0f, initiallyLit: false);
            IsoWorldGenContext.AddBed(w, "home_bedroll", "铺开的旧睡袋", "prop_bedroll", 18f, 102f, new[] { new IsoCell(18, 102) }, "");
            IsoWorldGenContext.AddContainer(w, "home_crate", "桥洞杂物箱", "prop_crate_a", 15f, 100f, new[] { new IsoCell(15, 100) }, "",
                new[] { ("fuel_twig", 5), ("fuel_cardboard", 2), ("mat_cloth", 1), ("mat_newspaper", 2) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "home_crate_food", "捡来的保温箱", "prop_crate_b", 25f, 103f, new[] { new IsoCell(25, 103) }, "",
                new[] { ("food_steamed_bun", 2), ("mat_wire", 1), ("fuel_twig", 2) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, "home_table", "折叠小桌", "prop_table", 16f, 94f, new[] { new IsoCell(16, 94) }, "", blocks: true);

            IsoWorldGenContext.AddPickup(w, "pickup_twig_1", "干树枝", "fuel_twig", 14f, 106f, 2);
            IsoWorldGenContext.AddPickup(w, "pickup_twig_2", "干树枝", "fuel_twig", 24f, 94f, 2);
            IsoWorldGenContext.AddPickup(w, "pickup_bottle", "废塑料瓶", "scrap_plastic_bottle", 16f, 107f, 1);
            IsoWorldGenContext.AddPickup(w, "pickup_can", "空易拉罐", "scrap_tin_can", 28f, 106f, 1);
            IsoWorldGenContext.AddResourceNode(w, "node_twigs_underpass", "桥墩旁枯枝堆", "prop_twigs", WorldNodeKind.TreeBranchPile,
                13f, 92f, 40f, new[] { ("fuel_twig", 4) }, blocks: false);
            IsoWorldGenContext.AddResourceNode(w, "node_trash_underpass", "桥洞外旧垃圾箱", "prop_trash_bin", WorldNodeKind.TrashBin,
                31f, 109f, 1f, new[] { ("scrap_tin_can", 2), ("fuel_cardboard", 2), ("mat_newspaper", 1) }, blocks: true);

            ctx.AddLandmark("lm_underpass_home", "高架桥洞据点", 20f, 101f, IsoLandmarkKind.Shelter, 1);

            // ------------------------------------------------------------------ 2. Underground Heating Pipe Well Utility Room
            var heatingSpec = new CompositeBuildingSpec
            {
                Id = "west_heating_shack",
                DisplayName = "地下暖气管道井",
                MinX = 10, MinY = 62, MaxX = 24, MaxY = 74,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Shelter,
                LandmarkZoomTier = 2
            };
            heatingSpec.ExteriorDoors.Add(new DoorSpec
            {
                Id = "west_heating_door", DisplayName = "暖气井铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 17, Y = 74, Locked = false, IsPrimaryEntrance = true
            });
            heatingSpec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 17, StartCoord = 63, EndCoord = 72, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 69, 70 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, heatingSpec);
            IsoWorldGenContext.AddStove(w, "heating_well_pipe", "暖气检修口余热炉", "prop_chimney_stove", 13f, 66f, heatingSpec.Id, fuelMinutes: 45f, initiallyLit: false);
            IsoWorldGenContext.AddBed(w, "heating_well_bed", "管道旁防潮纸板", "prop_bedroll", 13f, 70f, new[] { new IsoCell(13, 70) }, heatingSpec.Id);
            IsoWorldGenContext.AddContainer(w, "heating_well_crate", "热力检修工具箱", "prop_crate_a", 21f, 65f, new[] { new IsoCell(21, 65) }, heatingSpec.Id,
                new[] { ("mat_wire", 2), ("mat_string", 1), ("scrap_iron", 2), ("fuel_coal_cinder", 1) }, blocks: true);

            // ------------------------------------------------------------------ 3. Lao Zhou's Scrapyard Compound + Office
            for (int y = 64; y <= 110; y++)
            {
                for (int x = 39; x <= 71; x++)
                {
                    double patch = Math.Sin(x * 0.24 + y * 0.17) + Math.Cos(x * 0.13 - y * 0.29);
                    w.SetGround(x, y, IsoTileKind.SnowDirt, patch > 0.25 ? "tile_snow_dirt" : "tile_snow_c");
                }
            }
            var officeSpec = new CompositeBuildingSpec
            {
                Id = "scrapyard_office",
                DisplayName = "老周废品站铁皮屋",
                MinX = 52, MinY = 66, MaxX = 69, MaxY = 80,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_brick_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Trader,
                LandmarkZoomTier = 1
            };
            officeSpec.ExteriorDoors.Add(new DoorSpec
            {
                Id = "scrapyard_office_door", DisplayName = "废品站屋门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 59, Y = 80, Locked = false, IsPrimaryEntrance = true
            });
            officeSpec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 61, StartCoord = 67, EndCoord = 79, WallArtKey = "wall_concrete_a",
                OpenArchCoords = { 73, 74 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, officeSpec);
            IsoWorldGenContext.AddStove(w, "scrapyard_stove", "铁皮屋煤炉", "prop_chimney_stove", 55f, 70f, officeSpec.Id);
            IsoWorldGenContext.AddContainer(w, "scrapyard_office_desk", "老周的旧账桌", "prop_table", 56f, 74f, new[] { new IsoCell(56, 74) }, officeSpec.Id,
                new[] { ("mat_newspaper", 3), ("mat_string", 2), ("tool_lighter", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "scrapyard_tool_shelf", "工具铁架", "prop_shelf_stocked", 66f, 70f, new[] { new IsoCell(66, 70) }, officeSpec.Id,
                new[] { ("scrap_iron", 3), ("scrap_copper_wire", 2), ("mat_whetstone", 1) }, blocks: true);

            // Yard fence along south with wide gate at x = 44..54
            for (int x = 39; x <= 70; x += 2)
            {
                if (x >= 44 && x <= 54) continue;
                IsoWorldGenContext.AddDecor(w, ctx.NextId("scrap_fence"), "废铁围栏", "prop_chain_fence", x + 0.5f, 109f,
                    new[] { new IsoCell(x, 109), new IsoCell(x + 1, 109) }, blocks: true);
            }

            IsoWorldGenContext.AddNpc(w, "laozhou", "老周", "char_laozhou", 47f, 94f, new IsoCell(47, 94),
                new[]
                {
                    "“又是你啊，桥洞那点火还烧着没？”",
                    "“往东走是老商业街，再往东过大道就是青云烂尾楼和新世纪旧商场，大冷天进去记得带灯。”",
                    "“废品站后头我留了一箱干柴，急用就自己拿；捡着铜线废铁拿来过秤。”",
                    "“南边废弃平房空着好几间，真起暴雪了，桥洞未必扛得住。”"
                }, canTrade: true, portraitKey: "portrait_laozhou");
            IsoWorldGenContext.AttachShop(w, "laozhou", "hub_laozhou");
            IsoWorldGenContext.AddDecor(w, "scrap_awning", "废品站雨棚", "prop_awning", 47f, 91.5f, Array.Empty<IsoCell>(), blocks: false, sortBias: -4);

            IsoWorldGenContext.AddContainer(w, "scrap_pile_1", "废铜烂铁堆", "prop_scrap_pile", 58f, 90f, new[] { new IsoCell(58, 90) }, "",
                new[] { ("scrap_iron", 2), ("scrap_copper_wire", 1), ("mat_wire", 1), ("scrap_tin_can", 2) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "scrap_crate_1", "老周留的干柴箱", "prop_crate_a", 42f, 90f, new[] { new IsoCell(42, 90) }, "",
                new[] { ("fuel_twig", 4), ("fuel_cardboard", 3), ("mat_wood_plank", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "scrap_crate_2", "旧家电包装箱", "prop_crate_b", 64f, 96f, new[] { new IsoCell(64, 96) }, "",
                new[] { ("scrap_plastic_bottle", 2), ("scrap_tin_can", 2), ("mat_cloth", 1), ("scrap_appliance", 1) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_scrap_yard", "废品站废料堆", "prop_scrap_pile", WorldNodeKind.ScrapPile,
                63f, 88f, 1f, new[] { ("scrap_iron", 2), ("scrap_copper_wire", 1), ("mat_wire", 1) }, blocks: true);
            IsoWorldGenContext.AddPickup(w, "pickup_scrap_wire", "一截铜线", "scrap_copper_wire", 50f, 102f, 1);

            // ------------------------------------------------------------------ 4. Three Abandoned Bungalows (y = 122..136)
            BuildBungalow(ctx, w, "west_bungalow_1", "待拆废弃平房·一号院", 8, 122, 25, 136,
                withLaoLangBase: true, optionalSeed: false);
            BuildBungalow(ctx, w, "west_bungalow_2", "待拆废弃平房·二号院", 29, 122, 46, 136,
                withLaoLangBase: false, optionalSeed: true);
            BuildBungalow(ctx, w, "west_bungalow_3", "待拆废弃平房·三号院", 50, 122, 68, 136,
                withLaoLangBase: false, optionalSeed: true);

            // ------------------------------------------------------------------ 5. Old Railway Marshalling Yard (y = 144..168)
            // The tracks cut diagonally across the yard instead of running dead straight
            // east-west: a 22-degree line shears every block it touches and kills the
            // "orthogonal tofu grid" read of the district.
            PaintDiagonalTrack(w, 6, 168, 71, 146, 0);
            PaintDiagonalTrack(w, 6, 172, 71, 150, 0);
            // one short straight siding left over from the old yard, so it reads as a yard
            for (int x = 34; x <= 56; x++)
            {
                w.SetGround(x, 162, IsoTileKind.SnowDirt, "tile_rail_track");
                w.SetGround(x, 163, IsoTileKind.SnowDirt, "tile_rail_track");
            }

            // Enterable abandoned freight boxcar
            var boxcarSpec = new CompositeBuildingSpec
            {
                Id = "west_rail_boxcar",
                DisplayName = "废弃闷罐货车厢",
                MinX = 12, MinY = 151, MaxX = 30, MaxY = 158,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_b", FrontWallArt = "wall_concrete_a",
                RoofArtKey = "tile_roof_rust",
                AddDefaultRoofClutter = false,
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            boxcarSpec.ExteriorDoors.Add(new DoorSpec
            {
                Id = "west_rail_boxcar_door", DisplayName = "货车厢拉门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 21, Y = 158, Locked = false, IsPrimaryEntrance = true
            });
            BuildingBlueprintBuilder.Build(ctx, w, boxcarSpec);
            IsoWorldGenContext.AddContainer(w, "boxcar_crate_1", "铁路旧煤箱", "prop_crate_a", 15f, 154f, new[] { new IsoCell(15, 154) }, boxcarSpec.Id,
                new[] { ("fuel_coal_cinder", 3), ("mat_wood_plank", 2), ("mat_cloth", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "boxcar_crate_2", "遗落麻袋", "prop_crate_b", 26f, 154f, new[] { new IsoCell(26, 154) }, boxcarSpec.Id,
                new[] { ("food_canned_spam", 1), ("scrap_iron", 3), ("mat_plastic_sheet", 1) }, blocks: true);

            // Decorative boxcars & coal cinder piles along the tracks
            IsoWorldGenContext.AddDecor(w, "rail_car_prop_1", "废弃绿皮车厢", "prop_rail_car", 44f, 154f,
                new[] { new IsoCell(43, 154), new IsoCell(44, 154), new IsoCell(45, 154) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, "rail_car_prop_2", "生锈闷罐车厢", "prop_rail_car", 60f, 154f,
                new[] { new IsoCell(59, 154), new IsoCell(60, 154), new IsoCell(61, 154) }, blocks: true);

            IsoWorldGenContext.AddResourceNode(w, "node_rail_coal_1", "编组场煤渣堆", "prop_coal_pile", WorldNodeKind.CoalPile,
                34f, 156f, 1f, new[] { ("fuel_coal_cinder", 3) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_rail_coal_2", "铁轨旁煤渣堆", "prop_coal_pile", WorldNodeKind.CoalPile,
                52f, 164f, 1f, new[] { ("fuel_coal_cinder", 2), ("scrap_iron", 1) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_rail_scrap", "报废铁轨废料堆", "prop_scrap_pile", WorldNodeKind.ScrapPile,
                26f, 165f, 1f, new[] { ("scrap_iron", 3), ("mat_wire", 1) }, blocks: true);
            ctx.AddLandmark("lm_railyard", "老铁路编组场", 42f, 155f, IsoLandmarkKind.Building, 1);
        }

        private static void PaintDiagonalTrack(IsoWorld w, int x0, int y0, int x1, int y1, int lateralOffset)
        {
            int steps = Math.Abs(x1 - x0);
            if (steps <= 0) return;
            int dir = Math.Sign(x1 - x0);
            for (int i = 0; i <= steps; i++)
            {
                int x = x0 + dir * i;
                int y = y0 + (int)Math.Round((y1 - y0) * (double)i / steps);
                // two rails, 1 cell wide each, offset perpendicular to the line
                for (int k = 0; k < 2; k++)
                {
                    int yy = y + lateralOffset + k;
                    if (!w.InBounds(x, yy)) continue;
                    var tile = w.GetTile(x, yy);
                    if (tile.IsWall || tile.Kind == IsoTileKind.Void || tile.Kind == IsoTileKind.Ice) continue;
                    w.SetGround(x, yy, IsoTileKind.SnowDirt, "tile_rail_track");
                }
            }
        }

        private static void BuildBungalow(IsoWorldGenContext ctx, IsoWorld w, string id, string name,
            int minX, int minY, int maxX, int maxY, bool withLaoLangBase, bool optionalSeed)
        {
            int midX = (minX + maxX) / 2;
            var spec = new CompositeBuildingSpec
            {
                Id = id,
                DisplayName = name,
                MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_home_a", FrontWallArt = "wall_home_b",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = withLaoLangBase ? IsoLandmarkKind.Shelter : IsoLandmarkKind.Building,
                LandmarkZoomTier = withLaoLangBase ? 1 : 2
            };
            spec.ExteriorDoors.Add(new DoorSpec
            {
                Id = id + "_door_n", DisplayName = "平房木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = midX - 3, Y = minY, Locked = false, SeedToggleable = optionalSeed, IsPrimaryEntrance = true
            });
            spec.ExteriorDoors.Add(new DoorSpec
            {
                Id = id + "_door_s", DisplayName = "后院木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = midX + 3, Y = maxY, Locked = optionalSeed, SeedToggleable = optionalSeed
            });
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = midX, StartCoord = minY + 1, EndCoord = maxY - 1, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { (minY + maxY) / 2 }
            });

            BuildingBlueprintBuilder.Build(ctx, w, spec);

            if (withLaoLangBase)
            {
                IsoWorldGenContext.AddBed(w, "bungalow1_bed", "土炕木板床", "prop_cot", minX + 3, minY + 4,
                    new[] { new IsoCell(minX + 3, minY + 4), new IsoCell(minX + 4, minY + 4) }, id);
                IsoWorldGenContext.AddStove(w, "bungalow1_stove", "旧烟囱煤炉", "prop_chimney_stove", minX + 3, maxY - 3, id);
                IsoWorldGenContext.AddContainer(w, "bungalow1_wardrobe", "褪色旧衣柜", "prop_wardrobe", maxX - 3, minY + 3,
                    new[] { new IsoCell(maxX - 3, minY + 3) }, id,
                    new[] { ("mat_old_quilt", 1), ("mat_cloth", 2), ("food_raw_noodles", 1), ("food_vinegar", 1) }, blocks: true);
                IsoWorldGenContext.AddContainer(w, "bungalow1_crate", "灶台杂物箱", "prop_crate_a", maxX - 3, maxY - 3,
                    new[] { new IsoCell(maxX - 3, maxY - 3) }, id,
                    new[] { ("fuel_wood_plank", 1), ("fuel_cardboard", 3), ("mat_newspaper", 2) }, blocks: true);
            }
            else
            {
                var c = IsoWorldGenContext.AddContainer(w, id + "_crate", "拆迁遗留木箱", "prop_crate_b", maxX - 3, minY + 3,
                    new[] { new IsoCell(maxX - 3, minY + 3) }, id,
                    new[] { ("fuel_cardboard", 2), ("mat_wood_plank", 2), ("scrap_tin_can", 2) }, blocks: true);
                ctx.SeedLootContainerIds.Add(c.Id);
                IsoWorldGenContext.AddResourceNode(w, id + "_furniture", "破旧木衣柜", "prop_wood_furniture", WorldNodeKind.WoodFurniture,
                    minX + 3, maxY - 3, 55f, new[] { ("fuel_furniture_wood", 2), ("mat_wood_plank", 1) }, blocks: true, buildingId: id);
                if (optionalSeed)
                {
                    ctx.SeedOptionalBungalowIds.Add(id);
                }
            }
        }
    }
}
