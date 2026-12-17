using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// North-West District (x = 82..220, y = 60..88):
    /// - Old Residential Gatehouse (preserves gatehouse_door / gatehouse_bed / gatehouse_stove)
    /// - 2 Multi-Room Old Residential Apartment Blocks (hallway + flats + courtyard fences)
    /// - Old Community Boiler House & Coal Pit
    /// - Demolition Rubble Yard with choppable furniture
    /// - Railway Family Flats (1F + independent 2F railway_f2 via stairs)
    /// - Abandoned Open-Air Market Management Room & Stalls
    /// </summary>
    public static class NorthWestResidentialDistrictBuilder
    {
        public const string RailwayFloor2Id = "railway_f2";

        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            ctx.AddArea(w, "nw_residential", "西北老居民楼群", 82, 60, 149, 88);
            ctx.AddArea(w, "nw_demolition", "老城区拆迁荒院", 120, 74, 149, 88);
            ctx.AddArea(w, "railway_quarter", "铁路家属区与菜市场", 158, 60, 221, 88);

            // ------------------------------------------------------------------ 1. Old Gatehouse (preserves core IDs)
            var gateSpec = new CompositeBuildingSpec
            {
                Id = "gatehouse",
                DisplayName = "老居民楼门卫室",
                MinX = 84, MinY = 74, MaxX = 96, MaxY = 85,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_home_a", FrontWallArt = "wall_home_b",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Shelter,
                LandmarkZoomTier = 1
            };
            gateSpec.ExteriorDoors.Add(new DoorSpec
            {
                Id = "gatehouse_door", DisplayName = "门卫室木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 90, Y = 85, Locked = false, IsPrimaryEntrance = true
            });
            BuildingBlueprintBuilder.Build(ctx, w, gateSpec);
            IsoWorldGenContext.AddContainer(w, "gatehouse_wardrobe", "旧衣柜", "prop_wardrobe", 86f, 76f, new[] { new IsoCell(86, 76) }, "gatehouse",
                new[] { ("mat_old_quilt", 1), ("med_gauze", 2), ("med_vaseline", 1), ("food_steamed_bun", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "gatehouse_cabinet", "床头柜", "prop_crate_a", 94f, 83f, new[] { new IsoCell(94, 83) }, "gatehouse",
                new[] { ("fuel_twig", 3), ("tool_lighter", 1), ("food_canned_spam", 1) }, blocks: true);
            IsoWorldGenContext.AddBed(w, "gatehouse_bed", "旧木床", "prop_cot", 86.5f, 82f, new[] { new IsoCell(86, 82), new IsoCell(87, 82) }, "gatehouse");
            IsoWorldGenContext.AddStove(w, "gatehouse_stove", "门卫室铁炉", "prop_chimney_stove", 90f, 76f, "gatehouse");
            IsoWorldGenContext.AddDecor(w, "gatehouse_table", "门卫室旧桌", "prop_table", 92f, 79f, new[] { new IsoCell(92, 79) }, "gatehouse", blocks: true);

            // ------------------------------------------------------------------ 2. Old Residential Block #1 (3 rooms: hallway + 2 flats)
            var res1 = new CompositeBuildingSpec
            {
                Id = "res_block_1",
                DisplayName = "老居民楼一号院",
                MinX = 84, MinY = 60, MaxX = 114, MaxY = 71,
                WallTiers = 2,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_brick_a", FrontWallArt = "wall_brick_b",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            res1.ExteriorDoors.Add(new DoorSpec
            {
                Id = "res_block_1_door", DisplayName = "一单元铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 99, Y = 71, Locked = false, IsPrimaryEntrance = true
            });
            res1.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 95, StartCoord = 61, EndCoord = 70, WallArtKey = "wall_plaster_b",
                InteriorDoors =
                {
                    new DoorSpec { Id = "res1_flat_w_door", DisplayName = "101室木门", ArtKey = "door_wood", SoundKey = "door_wood", X = 95, Y = 66, Locked = false, SeedToggleable = true }
                }
            });
            res1.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 103, StartCoord = 61, EndCoord = 70, WallArtKey = "wall_plaster_b",
                InteriorDoors =
                {
                    new DoorSpec { Id = "res1_flat_e_door", DisplayName = "102室木门", ArtKey = "door_wood", SoundKey = "door_wood", X = 103, Y = 66, Locked = true, SeedToggleable = true }
                }
            });
            BuildingBlueprintBuilder.Build(ctx, w, res1);
            var res1c1 = IsoWorldGenContext.AddContainer(w, "res1_wardrobe_w", "101室旧大衣柜", "prop_wardrobe", 87f, 63f, new[] { new IsoCell(87, 63) }, res1.Id,
                new[] { ("mat_old_quilt", 1), ("mat_cloth", 2), ("med_antipyretic", 1) }, blocks: true);
            ctx.SeedLootContainerIds.Add(res1c1.Id);
            IsoWorldGenContext.AddBed(w, "res1_bed_w", "101室旧单人床", "prop_cot", 88f, 68f, new[] { new IsoCell(88, 68), new IsoCell(89, 68) }, res1.Id);
            IsoWorldGenContext.AddContainer(w, "res1_cabinet_e", "102室储物柜", "prop_crate_b", 111f, 63f, new[] { new IsoCell(111, 63) }, res1.Id,
                new[] { ("food_canned_spam", 2), ("food_water", 2), ("mat_sewing_kit", 1) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "res1_furniture", "102室旧餐桌", "prop_wood_furniture", WorldNodeKind.WoodFurniture,
                108f, 68f, 55f, new[] { ("fuel_furniture_wood", 2), ("mat_wood_plank", 1) }, blocks: true, buildingId: res1.Id);
            IsoWorldGenContext.AddResourceNode(w, "node_memory_lawsuit_ground", "破损赔偿判决书残页", "prop_memory_clue", WorldNodeKind.MemoryClue,
                91f, 64f, 1f, null, blocks: false, memoryItemId: "quest_memory_lawsuit", buildingId: res1.Id);
            ctx.AddLandmark("lm_clue_lawsuit", "判决书线索", 91f, 64f, IsoLandmarkKind.Clue, 2);

            // ------------------------------------------------------------------ 3. Old Residential Block #2 (3 rooms)
            var res2 = new CompositeBuildingSpec
            {
                Id = "res_block_2",
                DisplayName = "老居民楼二号院",
                MinX = 118, MinY = 60, MaxX = 148, MaxY = 72,
                WallTiers = 2,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_brick_b", FrontWallArt = "wall_home_b",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            res2.CarveOuts.Add((142, 60, 148, 66));   // boiler annex removed: notched slab
            res2.ExteriorDoors.Add(new DoorSpec
            {
                Id = "res_block_2_door", DisplayName = "二单元木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 133, Y = 72, Locked = false, IsPrimaryEntrance = true
            });
            res2.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 129, StartCoord = 61, EndCoord = 71, WallArtKey = "wall_plaster_a",
                OpenArchCoords = { 66, 67 }
            });
            res2.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 137, StartCoord = 61, EndCoord = 71, WallArtKey = "wall_plaster_a",
                InteriorDoors =
                {
                    new DoorSpec { Id = "res2_flat_e_door", DisplayName = "202室木门", ArtKey = "door_wood", SoundKey = "door_wood", X = 137, Y = 66, Locked = false, SeedToggleable = true }
                }
            });
            BuildingBlueprintBuilder.Build(ctx, w, res2);
            var res2c1 = IsoWorldGenContext.AddContainer(w, "res2_crate_w", "搬空留下的纸箱", "prop_crate_a", 121f, 63f, new[] { new IsoCell(121, 63) }, res2.Id,
                new[] { ("fuel_cardboard", 3), ("mat_newspaper", 3), ("scrap_plastic_bottle", 2) }, blocks: true);
            ctx.SeedLootContainerIds.Add(res2c1.Id);
            IsoWorldGenContext.AddContainer(w, "res2_wardrobe_e", "202室杂物柜", "prop_wardrobe", 145f, 63f, new[] { new IsoCell(145, 63) }, res2.Id,
                new[] { ("mat_cotton", 1), ("med_gauze", 2), ("food_raw_noodles", 2) }, blocks: true);

            // ------------------------------------------------------------------ 4. Old Community Boiler House (coal + chimney)
            var boiler = new CompositeBuildingSpec
            {
                Id = "res_boiler_house",
                DisplayName = "老居民区锅炉房",
                MinX = 100, MinY = 74, MaxX = 115, MaxY = 85,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_brick_c", FrontWallArt = "wall_brick_a",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            boiler.ExteriorDoors.Add(new DoorSpec
            {
                Id = "res_boiler_door", DisplayName = "锅炉房铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 107, Y = 85, Locked = false, IsPrimaryEntrance = true
            });
            BuildingBlueprintBuilder.Build(ctx, w, boiler);
            IsoWorldGenContext.AddStove(w, "boiler_furnace", "废弃燃煤小锅炉", "prop_chimney_stove", 104f, 77f, boiler.Id);
            IsoWorldGenContext.AddResourceNode(w, "node_boiler_coal", "锅炉房煤渣池", "prop_coal_pile", WorldNodeKind.CoalPile,
                111f, 78f, 1f, new[] { ("fuel_coal_cinder", 4) }, blocks: true, buildingId: boiler.Id);
            IsoWorldGenContext.AddContainer(w, "boiler_toolbox", "锅炉房铁皮柜", "prop_crate_a", 112f, 82f, new[] { new IsoCell(112, 82) }, boiler.Id,
                new[] { ("mat_chimney_pipe", 1), ("scrap_iron", 3), ("mat_wire", 2) }, blocks: true);

            // Demolition rubble yard (x = 120..148, y = 76..86)
            for (int y = 76; y <= 86; y++)
            {
                for (int x = 120; x <= 148; x++)
                {
                    w.SetGround(x, y, IsoTileKind.SnowDirt, "tile_snow_dirt");
                }
            }
            IsoWorldGenContext.AddResourceNode(w, "node_demo_furn_1", "拆迁场破衣柜", "prop_wood_furniture", WorldNodeKind.WoodFurniture,
                126f, 80f, 55f, new[] { ("fuel_furniture_wood", 3), ("mat_wood_plank", 2) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_demo_furn_2", "拆迁场废木门板", "prop_wood_furniture", WorldNodeKind.WoodFurniture,
                138f, 82f, 55f, new[] { ("fuel_furniture_wood", 2), ("mat_wood_plank", 2) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_demo_scrap", "拆迁废铁堆", "prop_scrap_pile", WorldNodeKind.ScrapPile,
                132f, 78f, 1f, new[] { ("scrap_iron", 2), ("scrap_copper_wire", 1), ("mat_plastic_sheet", 1) }, blocks: true);

            // ------------------------------------------------------------------ 5. Railway Family Flats (1F + 2F railway_f2)
            var flats = new CompositeBuildingSpec
            {
                Id = "railway_flats",
                DisplayName = "铁路家属楼",
                MinX = 160, MinY = 60, MaxX = 192, MaxY = 76,
                WallTiers = 2,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_brick_b", FrontWallArt = "wall_home_a",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Shelter,
                LandmarkZoomTier = 1
            };
            flats.CarveOuts.Add((160, 60, 170, 66));   // stair well cut out of the NW corner: L block
            flats.ExteriorDoors.Add(new DoorSpec
            {
                Id = "railway_flats_door", DisplayName = "家属楼单元门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 176, Y = 76, Locked = false, IsPrimaryEntrance = true
            });
            flats.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 171, StartCoord = 61, EndCoord = 75, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 68, 69 }
            });
            flats.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 181, StartCoord = 61, EndCoord = 75, WallArtKey = "wall_plaster_b",
                InteriorDoors =
                {
                    new DoorSpec { Id = "railway_102_door", DisplayName = "东户木门", ArtKey = "door_wood", SoundKey = "door_wood", X = 181, Y = 69, Locked = false, SeedToggleable = true }
                }
            });
            BuildingBlueprintBuilder.Build(ctx, w, flats);
            IsoWorldGenContext.AddBed(w, "railway_bed", "老式弹簧铁床", "prop_bed_wood", 164f, 64f,
                new[] { new IsoCell(164, 64), new IsoCell(165, 64) }, flats.Id);
            IsoWorldGenContext.AddContainer(w, "railway_wardrobe", "家属楼五斗橱", "prop_wardrobe", 163f, 71f, new[] { new IsoCell(163, 71) }, flats.Id,
                new[] { ("mat_old_quilt", 1), ("mat_sewing_kit", 1), ("med_vaseline", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "railway_pantry", "厨房干粮箱", "prop_crate_b", 188f, 64f, new[] { new IsoCell(188, 64) }, flats.Id,
                new[] { ("food_raw_noodles", 2), ("food_canned_spam", 1), ("food_water", 2), ("mat_iron_pot", 1) }, blocks: true);
            IsoWorldGenContext.AddStairs(w, "railway_stairs_up", "上家属楼二楼", 176f, 63f, RailwayFloor2Id, 10f, 11f,
                "踏着掉漆的水泥楼梯走上家属楼二楼。", flats.Id);
            ctx.AddLandmark("lm_railway_stairs", "家属楼楼梯", 176f, 63f, IsoLandmarkKind.Stairs, 2);

            BuildRailwayFloor2(ctx);

            // ------------------------------------------------------------------ 6. Abandoned Open-Air Market + Office
            var market = new CompositeBuildingSpec
            {
                Id = "res_market_office",
                DisplayName = "废弃菜市场管理房",
                MinX = 196, MinY = 62, MaxX = 218, MaxY = 75,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_plaster_b", FrontWallArt = "wall_plaster_a",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            market.ExteriorDoors.Add(new DoorSpec
            {
                Id = "res_market_door", DisplayName = "管理房铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 207, Y = 75, Locked = false, IsPrimaryEntrance = true
            });
            market.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 209, StartCoord = 63, EndCoord = 74, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 69, 70 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, market);
            IsoWorldGenContext.AddContainer(w, "market_office_crate", "菜场摊位塑料布箱", "prop_crate_a", 200f, 65f, new[] { new IsoCell(200, 65) }, market.Id,
                new[] { ("mat_plastic_sheet", 2), ("mat_string", 2), ("fuel_cardboard", 3) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "market_scale_crate", "旧秤与杂物箱", "prop_crate_b", 214f, 66f, new[] { new IsoCell(214, 66) }, market.Id,
                new[] { ("scrap_iron", 2), ("food_steamed_bun", 1), ("mat_newspaper", 2) }, blocks: true);

            // Outdoor market stalls
            for (int sx = 198; sx <= 216; sx += 6)
            {
                IsoWorldGenContext.AddDecor(w, ctx.NextId("market_awning"), "废弃菜摊雨棚", "prop_awning_green", sx, 81f, Array.Empty<IsoCell>(), blocks: false);
                IsoWorldGenContext.AddDecor(w, ctx.NextId("market_table"), "积雪菜摊台", "prop_table", sx, 83f, new[] { new IsoCell(sx, 83) }, blocks: true);
            }
        }

        private static void BuildRailwayFloor2(IsoWorldGenContext ctx)
        {
            var f2 = new IsoWorld(22, 16);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 22; x++)
                {
                    f2.SetGround(x, y, IsoTileKind.UnderConcrete, "tile_under_b");
                }
            }

            var spec = new CompositeBuildingSpec
            {
                Id = "railway_flats_f2",
                DisplayName = "铁路家属楼二楼",
                MinX = 2, MinY = 2, MaxX = 19, MaxY = 13,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_plaster_b", FrontWallArt = "wall_plaster_a",
                RoofArtKey = "tile_roof_home",
                RegisterLandmark = false
            };
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 9, StartCoord = 3, EndCoord = 12, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 8, 9 }
            });
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 13, StartCoord = 3, EndCoord = 12, WallArtKey = "wall_plaster_b",
                InteriorDoors =
                {
                    new DoorSpec { Id = "railway_f2_room_door", DisplayName = "202卧室木门", ArtKey = "door_wood", SoundKey = "door_wood", X = 13, Y = 8, Locked = false }
                }
            });
            BuildingBlueprintBuilder.Build(ctx, f2, spec, RailwayFloor2Id);

            IsoWorldGenContext.AddStairs(f2, "railway_stairs_down", "下楼回一楼", 11f, 11f, IsoGameSession.GroundFloorId, 176f, 65f,
                "顺着水泥楼梯回到铁路家属楼一楼。", spec.Id);
            IsoWorldGenContext.AddBed(f2, "railway_f2_bed", "二楼木板床", "prop_bed_wood", 5f, 5f, new[] { new IsoCell(5, 5), new IsoCell(6, 5) }, spec.Id);
            IsoWorldGenContext.AddContainer(f2, "railway_f2_wardrobe", "退休工人的衣橱", "prop_wardrobe", 4f, 10f, new[] { new IsoCell(4, 10) }, spec.Id,
                new[] { ("mat_cotton", 2), ("mat_old_quilt", 1), ("mat_foam_pad", 1), ("med_antipyretic", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(f2, "railway_f2_desk", "旧书桌抽屉", "prop_table", 16f, 5f, new[] { new IsoCell(16, 5) }, spec.Id,
                new[] { ("tool_radio", 1), ("food_canned_spam", 1), ("mat_newspaper", 3) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(f2, "node_memory_lawsuit", "泛黄的旧文件袋", "prop_memory_clue", WorldNodeKind.MemoryClue,
                16f, 10f, 1f, null, blocks: false, memoryItemId: "quest_memory_lawsuit", buildingId: spec.Id);

            ctx.RegisterUpperFloor(RailwayFloor2Id, "铁路家属楼 · 二楼", 1, f2);
        }
    }
}
