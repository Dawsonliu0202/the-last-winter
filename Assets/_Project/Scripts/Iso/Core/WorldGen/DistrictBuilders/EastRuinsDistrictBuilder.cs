using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// East Ruins District (x = 230..314, y = 60..169):
    /// North Complex — Qingyun International Unfinished Tower:
    /// - Construction fenced compound + Workers' Dormitory + Site Annex
    /// - Main Tower 1F Hall + independent 2F (unfinished_f2) + independent 3F Rooftop Shelter (unfinished_f3)
    /// South Complex — New Century Abandoned Mall:
    /// - Commercial plaza + 1F Grand Atrium + 6 Perimeter Corridor Shops (with rolling shutters & partitions)
    /// - Independent 2F Dark Warehouse + Electrical Room + Staff Breakroom (mall_f2)
    /// </summary>
    public static class EastRuinsDistrictBuilder
    {
        public const string UnfinishedFloor2Id = "unfinished_f2";
        public const string UnfinishedFloor3Id = "unfinished_f3";
        public const string MallFloor2Id = "mall_f2";

        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            ctx.AddArea(w, "east_unfinished_yard", "青云国际烂尾楼工地", 230, 60, 314, 111);
            ctx.AddArea(w, "east_mall_plaza", "新世纪废弃商场综合体", 230, 120, 314, 169);

            BuildQingyunTowerComplex(ctx, w);
            BuildNewCenturyMallComplex(ctx, w);
        }

        private static void BuildQingyunTowerComplex(IsoWorldGenContext ctx, IsoWorld w)
        {
            for (int y = 62; y <= 110; y++)
            {
                for (int x = 232; x <= 312; x++)
                {
                    double patch = Math.Sin(x * 0.23 + y * 0.19) + Math.Cos(x * 0.14 - y * 0.27);
                    w.SetGround(x, y, IsoTileKind.SnowDirt, patch > 0.2 ? "tile_snow_dirt" : "tile_snow_c");
                }
            }

            // 1. Main Tower 1F (x = 236..278, y = 64..98)
            var tower = new CompositeBuildingSpec
            {
                Id = "unfinished_building",
                DisplayName = "青云国际烂尾楼",
                MinX = 236, MinY = 64, MaxX = 278, MaxY = 98,
                WallTiers = 3,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 1
            };
            tower.CarveOuts.Add((268, 64, 278, 80));   // collapsed NE corner: L-shaped ruin shell
            tower.ExteriorDoors.Add(new DoorSpec
            {
                Id = "unfinished_door_s", DisplayName = "烂尾楼南主入口", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 257, Y = 98, Locked = false, IsPrimaryEntrance = true
            });
            tower.ExteriorDoors.Add(new DoorSpec
            {
                Id = "unfinished_door_w", DisplayName = "西侧施工门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 236, Y = 82, Locked = false
            });
            // Multi-room 1F concrete core: west lobby, central stairwell hall, east unfinished units
            tower.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 250, StartCoord = 65, EndCoord = 97, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 73, 74, 88, 89 }
            });
            tower.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 264, StartCoord = 65, EndCoord = 97, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 73, 74, 88, 89 }
            });
            tower.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 81, StartCoord = 237, EndCoord = 277, WallArtKey = "wall_concrete_a",
                OpenArchCoords = { 243, 244, 256, 257, 258, 270, 271 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, tower);

            // 1F loot, hazards, wood formwork & stairwell to 2F
            IsoWorldGenContext.AddStairs(w, "unfinished_stairs_1_to_2", "上烂尾楼二层", 257f, 70f, UnfinishedFloor2Id, 16f, 6f,
                "沿着没有护栏的毛坯水泥楼梯爬上烂尾楼二层。", tower.Id);
            ctx.AddLandmark("lm_unfinished_stairs", "烂尾楼楼梯", 257f, 70f, IsoLandmarkKind.Stairs, 2);

            IsoWorldGenContext.AddContainer(w, "unfinished_1f_crate_1", "施工材料木箱", "prop_crate_a", 241f, 69f, new[] { new IsoCell(241, 69) }, tower.Id,
                new[] { ("mat_plastic_sheet", 2), ("mat_wood_plank", 3), ("mat_wire", 2) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "unfinished_1f_crate_2", "废弃水泥袋与保温板", "prop_crate_b", 272f, 69f, new[] { new IsoCell(272, 69) }, tower.Id,
                new[] { ("mat_foam_pad", 2), ("scrap_iron", 3), ("fuel_cardboard", 2) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_unfinished_wood", "施工木模板堆", "prop_wood_furniture", WorldNodeKind.WoodFurniture,
                242f, 90f, 60f, new[] { ("fuel_furniture_wood", 3), ("mat_wood_plank", 2) }, blocks: true, buildingId: tower.Id);
            IsoWorldGenContext.AddResourceNode(w, "node_unfinished_scrap", "外露钢筋废料堆", "prop_scrap_pile", WorldNodeKind.ScrapPile,
                271f, 90f, 1f, new[] { ("scrap_iron", 3), ("scrap_copper_wire", 2) }, blocks: true, buildingId: tower.Id);
            IsoWorldGenContext.AddResourceNode(w, "node_glass_unfinished_1f", "烂尾楼大厅碎玻璃", "prop_glass_shards", WorldNodeKind.GlassShards,
                253f, 84f, 1f, null, blocks: false, buildingId: tower.Id);

            // Build independent 2F and 3F IsoWorlds for the tower
            BuildUnfinishedFloor2(ctx);
            BuildUnfinishedFloor3(ctx);

            // 2. Construction Workers' Dormitory (x = 284..310, y = 64..82)
            var dorm = new CompositeBuildingSpec
            {
                Id = "unfinished_dorm",
                DisplayName = "青云工地民工板房",
                MinX = 284, MinY = 64, MaxX = 310, MaxY = 82,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_concrete_b", FrontWallArt = "wall_concrete_a",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            dorm.ExteriorDoors.Add(new DoorSpec
            {
                Id = "unfinished_dorm_door", DisplayName = "板房铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 297, Y = 82, Locked = false, IsPrimaryEntrance = true
            });
            dorm.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 297, StartCoord = 65, EndCoord = 78, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 71, 72 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, dorm);
            IsoWorldGenContext.AddBed(w, "dorm_bed_1", "工地高低床", "prop_cot", 288f, 68f, new[] { new IsoCell(288, 68), new IsoCell(289, 68) }, dorm.Id);
            IsoWorldGenContext.AddContainer(w, "dorm_locker", "工友遗留铁皮柜", "prop_wardrobe", 287f, 76f, new[] { new IsoCell(287, 76) }, dorm.Id,
                new[] { ("mat_old_quilt", 1), ("mat_plastic_sheet", 2), ("food_raw_noodles", 2), ("med_gauze", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "dorm_crate", "泡面与工装箱", "prop_crate_b", 305f, 69f, new[] { new IsoCell(305, 69) }, dorm.Id,
                new[] { ("food_canned_spam", 2), ("tool_lighter", 1), ("mat_cotton", 1) }, blocks: true);

            // 3. Site Material Shed / Annex (x = 284..310, y = 88..106)
            var annex = new CompositeBuildingSpec
            {
                Id = "unfinished_annex",
                DisplayName = "工地配电与材料库",
                MinX = 284, MinY = 88, MaxX = 310, MaxY = 106,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_brick_c", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            annex.ExteriorDoors.Add(new DoorSpec
            {
                Id = "unfinished_annex_door", DisplayName = "材料库铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 284, Y = 97, Locked = true, SeedToggleable = true, IsPrimaryEntrance = true
            });
            BuildingBlueprintBuilder.Build(ctx, w, annex);
            IsoWorldGenContext.AddContainer(w, "annex_barrel_crate", "废油桶与铁皮管堆", "prop_crate_a", 296f, 93f, new[] { new IsoCell(296, 93) }, annex.Id,
                new[] { ("mat_oil_barrel", 1), ("mat_chimney_pipe", 2), ("scrap_copper_wire", 2) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "annex_wire_crate", "电缆轴箱", "prop_crate_b", 304f, 100f, new[] { new IsoCell(304, 100) }, annex.Id,
                new[] { ("mat_wire", 3), ("scrap_copper_wire", 2), ("mat_lock", 1) }, blocks: true);

            // Yard barriers
            IsoWorldGenContext.AddDecor(w, "unfinished_barrier_1", "施工围挡", "prop_road_barrier", 244f, 105f, new[] { new IsoCell(244, 105) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, "unfinished_barrier_2", "施工围挡", "prop_road_barrier", 270f, 105f, new[] { new IsoCell(270, 105) }, blocks: true);
        }

        private static void BuildUnfinishedFloor2(IsoWorldGenContext ctx)
        {
            var f2 = new IsoWorld(32, 24);
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 32; x++)
                    f2.SetGround(x, y, IsoTileKind.UnderConcrete, "tile_under_b");

            var spec = new CompositeBuildingSpec
            {
                Id = "unfinished_tower_f2",
                DisplayName = "青云烂尾楼·二层",
                MinX = 2, MinY = 2, MaxX = 29, MaxY = 21,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                RegisterLandmark = false
            };
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 12, StartCoord = 3, EndCoord = 20, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 10, 11, 16, 17 }
            });
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 20, StartCoord = 3, EndCoord = 20, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 10, 11 }
            });
            BuildingBlueprintBuilder.Build(ctx, f2, spec, UnfinishedFloor2Id);

            IsoWorldGenContext.AddStairs(f2, "unfinished_stairs_2_to_1", "下到一楼大厅", 16f, 6f, IsoGameSession.GroundFloorId, 257f, 72f,
                "扶着冰冷的混凝土墙回到烂尾楼一楼。", spec.Id);
            IsoWorldGenContext.AddStairs(f2, "unfinished_stairs_2_to_3", "爬上三层天台", 16f, 18f, UnfinishedFloor3Id, 14f, 14f,
                "跨过半截钢筋，爬上寒风呼啸的烂尾楼三层。", spec.Id);
            IsoWorldGenContext.AddContainer(f2, "unfinished_f2_crate_w", "二层工装木箱", "prop_crate_a", 6f, 8f, new[] { new IsoCell(6, 8) }, spec.Id,
                new[] { ("mat_foam_pad", 2), ("mat_plastic_sheet", 2), ("food_canned_spam", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(f2, "unfinished_f2_crate_e", "二层电工工具箱", "prop_crate_b", 25f, 8f, new[] { new IsoCell(25, 8) }, spec.Id,
                new[] { ("tool_flashlight", 1), ("scrap_copper_wire", 3), ("med_gauze", 2) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(f2, "node_unfinished_f2_wood", "未拆木脚手板", "prop_wood_furniture", WorldNodeKind.WoodFurniture,
                6f, 16f, 60f, new[] { ("fuel_furniture_wood", 3), ("mat_wood_plank", 2) }, blocks: true, buildingId: spec.Id);
            IsoWorldGenContext.AddResourceNode(f2, "node_glass_unfinished_f2", "二层碎玻璃渣", "prop_glass_shards", WorldNodeKind.GlassShards,
                23f, 15f, 1f, null, blocks: false, buildingId: spec.Id);

            ctx.RegisterUpperFloor(UnfinishedFloor2Id, "青云烂尾楼 · 二层", 1, f2);
        }

        private static void BuildUnfinishedFloor3(IsoWorldGenContext ctx)
        {
            var f3 = new IsoWorld(28, 20);
            for (int y = 0; y < 20; y++)
                for (int x = 0; x < 28; x++)
                    f3.SetGround(x, y, IsoTileKind.Snow, (x + y) % 2 == 0 ? "tile_snow_a" : "tile_snow_b");

            // Rooftop enclosed shelter alcove (north-west) + wind-swept open rooftop
            var spec = new CompositeBuildingSpec
            {
                Id = "unfinished_tower_f3",
                DisplayName = "青云烂尾楼·三层天台避风间",
                MinX = 3, MinY = 3, MaxX = 24, MaxY = 17,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_snow",
                HideRoofWhenInside = true,
                RegisterLandmark = false
            };
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 12, StartCoord = 4, EndCoord = 16, WallArtKey = "wall_concrete_b",
                InteriorDoors =
                {
                    new DoorSpec { Id = "unfinished_f3_alcove_door", DisplayName = "天台避风间木门", ArtKey = "door_wood", SoundKey = "door_wood", X = 12, Y = 10, Locked = true }
                }
            });
            BuildingBlueprintBuilder.Build(ctx, f3, spec, UnfinishedFloor3Id);

            IsoWorldGenContext.AddStairs(f3, "unfinished_stairs_3_to_2", "下到二层", 15f, 14f, UnfinishedFloor2Id, 16f, 16f,
                "顺着冰滑的楼梯井回到二层。", spec.Id);
            IsoWorldGenContext.AddBed(f3, "unfinished_f3_bed", "天台值班隔间行军床", "prop_cot", 6f, 7f, new[] { new IsoCell(6, 7), new IsoCell(7, 7) }, spec.Id);
            IsoWorldGenContext.AddStove(f3, "unfinished_f3_stove", "天台避风铁桶炉", "prop_fire_barrel", 9f, 12f, spec.Id);
            IsoWorldGenContext.AddContainer(f3, "unfinished_f3_stash", "前任留下的越冬铁箱", "prop_crate_b", 20f, 7f, new[] { new IsoCell(20, 7) }, spec.Id,
                new[] { ("food_canned_spam", 2), ("med_antipyretic", 2), ("fuel_coal_cinder", 3), ("mat_cotton", 1) }, blocks: true);

            ctx.RegisterUpperFloor(UnfinishedFloor3Id, "青云烂尾楼 · 三层天台", 2, f3);
        }

        private static void BuildNewCenturyMallComplex(IsoWorldGenContext ctx, IsoWorld w)
        {
            // Huge composite shopping mall (x = 234..310, y = 122..165): central atrium + 6 corridor shops
            var mall = new CompositeBuildingSpec
            {
                Id = "abandoned_mall",
                DisplayName = "新世纪废弃商场",
                MinX = 234, MinY = 122, MaxX = 310, MaxY = 165,
                WallTiers = 2,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_store_b", FrontWallArt = "wall_store_a",
                RoofArtKey = "tile_roof_tar",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 1
            };
            mall.CarveOuts.Add((300, 130, 310, 155)); // caved-in east wing: long L with an open bay
            mall.ExteriorDoors.Add(new DoorSpec
            {
                Id = "mall_door_w", DisplayName = "商场西主玻璃门", ArtKey = "door_store", SoundKey = "door_store",
                X = 234, Y = 143, Locked = false, IsPrimaryEntrance = true
            });
            mall.ExteriorDoors.Add(new DoorSpec
            {
                Id = "mall_door_n", DisplayName = "商场北门", ArtKey = "door_store", SoundKey = "door_store",
                X = 272, Y = 122, Locked = false
            });
            mall.ExteriorDoors.Add(new DoorSpec
            {
                Id = "mall_door_s", DisplayName = "商场南门", ArtKey = "door_store", SoundKey = "door_store",
                X = 272, Y = 165, Locked = false
            });

            // 6 Perimeter shop stalls around the open central atrium (x = 250..294, y = 133..154)
            // West Wing Shops (x = 235..249): North Food Shop & South Clothing Shop
            mall.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 250, StartCoord = 123, EndCoord = 139, WallArtKey = "wall_plaster_b",
                InteriorDoors = { new DoorSpec { Id = "mall_shop_food_door", DisplayName = "食品店门", ArtKey = "door_wood", SoundKey = "door_wood", X = 250, Y = 131, Locked = false, SeedToggleable = true } }
            });
            mall.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 250, StartCoord = 147, EndCoord = 164, WallArtKey = "wall_plaster_b",
                InteriorDoors = { new DoorSpec { Id = "mall_shop_cloth_door", DisplayName = "服装店门", ArtKey = "door_wood", SoundKey = "door_wood", X = 250, Y = 155, Locked = false, SeedToggleable = true } }
            });
            // North-Center Pharmacy/Cosmetics Booth (x = 255..268, y = 123..132)
            mall.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 132, StartCoord = 251, EndCoord = 268, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 260, 261 }
            });
            // North-East Hardware/Sports Shop (x = 276..294, y = 123..132)
            mall.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 132, StartCoord = 276, EndCoord = 294, WallArtKey = "wall_plaster_b",
                InteriorDoors = { new DoorSpec { Id = "mall_shop_hw_door", DisplayName = "户外五金店门", ArtKey = "door_metal", SoundKey = "door_metal", X = 285, Y = 132, Locked = true, SeedToggleable = true } }
            });
            // East Wing Shops (x = 295..309): Appliances Shop (north) & Security/Service Room (south)
            mall.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 294, StartCoord = 123, EndCoord = 141, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 135, 136 }
            });
            mall.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 294, StartCoord = 146, EndCoord = 164, WallArtKey = "wall_plaster_b",
                InteriorDoors = { new DoorSpec { Id = "mall_shop_sec_door", DisplayName = "物业值班室门", ArtKey = "door_metal", SoundKey = "door_metal", X = 294, Y = 155, Locked = true } }
            });
            mall.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 142, StartCoord = 295, EndCoord = 309, WallArtKey = "wall_plaster_a"
            });

            BuildingBlueprintBuilder.Build(ctx, w, mall);

            // Central Atrium decor & Escalator stairs to 2F
            IsoWorldGenContext.AddDecor(w, "mall_atrium_desk", "商场中庭服务台", "prop_counter", 272f, 144f, new[] { new IsoCell(272, 144) }, mall.Id, blocks: true);
            IsoWorldGenContext.AddDecor(w, "mall_atrium_bench_1", "中庭休息长椅", "prop_bench", 262f, 144f, new[] { new IsoCell(262, 144) }, mall.Id, blocks: true);
            IsoWorldGenContext.AddDecor(w, "mall_atrium_bench_2", "中庭休息长椅", "prop_bench", 282f, 144f, new[] { new IsoCell(282, 144) }, mall.Id, blocks: true);
            IsoWorldGenContext.AddStairs(w, "mall_stairs_up", "上商场二楼黑灯仓库", 272f, 136f, MallFloor2Id, 18f, 10f,
                "踩着停转的金属扶梯摸黑走上商场二层。", mall.Id);
            ctx.AddLandmark("lm_mall_stairs", "商场二楼扶梯", 272f, 136f, IsoLandmarkKind.Stairs, 2);

            // 6 Shops loot & rolling shutters!
            // Shop 1: Food shop (west-north)
            var sFood = IsoWorldGenContext.AddContainer(w, "mall_food_shelf", "食品超市货架", "prop_shelf_stocked", 241f, 128f, new[] { new IsoCell(241, 128) }, mall.Id,
                new[] { ("food_canned_spam", 2), ("food_raw_noodles", 2), ("food_water", 2) }, blocks: true);
            ctx.SeedLootContainerIds.Add(sFood.Id);
            IsoWorldGenContext.AddResourceNode(w, "node_mall_shutter_food", "食品店冷库卷帘门", "prop_rolling_shutter", WorldNodeKind.RollingShutter,
                245f, 134f, 80f, new[] { ("food_canned_spam", 3), ("food_cheap_liquor", 1) }, blocks: true, locked: true, buildingId: mall.Id);

            // Shop 2: Clothing shop (west-south)
            IsoWorldGenContext.AddContainer(w, "mall_cloth_rack", "棉服冬装衣架", "prop_wardrobe", 241f, 155f, new[] { new IsoCell(241, 155) }, mall.Id,
                new[] { ("mat_cotton", 3), ("mat_cloth", 3), ("mat_old_quilt", 1), ("mat_sewing_kit", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "mall_foam_box", "鞋垫与防潮垫箱", "prop_crate_a", 245f, 160f, new[] { new IsoCell(245, 160) }, mall.Id,
                new[] { ("mat_foam_pad", 2), ("mat_plastic_sheet", 2) }, blocks: true);

            // Shop 3: Med/Cosmetics booth (north-center)
            IsoWorldGenContext.AddContainer(w, "mall_med_cabinet", "药妆应急专柜", "prop_shelf_stocked", 259f, 126f, new[] { new IsoCell(259, 126) }, mall.Id,
                new[] { ("med_vaseline", 2), ("med_alcohol", 2), ("med_gauze", 2), ("med_antidiarrheal", 1) }, blocks: true);

            // Shop 4: Hardware/Outdoor shop (north-east)
            IsoWorldGenContext.AddContainer(w, "mall_hw_shelf", "户外五金专柜", "prop_shelf_stocked", 284f, 126f, new[] { new IsoCell(284, 126) }, mall.Id,
                new[] { ("tool_flashlight", 1), ("mat_whetstone", 1), ("mat_string", 2), ("mat_lock", 1) }, blocks: true);

            // Shop 5: Appliances shop (east-north)
            IsoWorldGenContext.AddContainer(w, "mall_elec_shelf", "旧小家电货架", "prop_shelf_stocked", 302f, 129f, new[] { new IsoCell(302, 129) }, mall.Id,
                new[] { ("scrap_appliance", 2), ("scrap_copper_wire", 2), ("tool_radio", 1) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_mall_shutter_elec", "数码库房卷帘门", "prop_rolling_shutter", WorldNodeKind.RollingShutter,
                302f, 137f, 90f, new[] { ("tool_flashlight", 1), ("scrap_copper_wire", 3), ("mat_wire", 2) }, blocks: true, locked: true, buildingId: mall.Id);

            // Shop 6: Security/Service room (east-south)
            IsoWorldGenContext.AddContainer(w, "mall_sec_locker", "商场物业柜", "prop_wardrobe", 303f, 154f, new[] { new IsoCell(303, 154) }, mall.Id,
                new[] { ("mat_plastic_sheet", 2), ("fuel_cardboard", 3), ("food_water", 2) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_glass_mall_1f", "中庭碎橱窗玻璃", "prop_glass_shards", WorldNodeKind.GlassShards,
                266f, 148f, 1f, null, blocks: false, buildingId: mall.Id);

            BuildMallFloor2(ctx);
        }

        private static void BuildMallFloor2(IsoWorldGenContext ctx)
        {
            var f2 = new IsoWorld(36, 22);
            for (int y = 0; y < 22; y++)
                for (int x = 0; x < 36; x++)
                    f2.SetGround(x, y, IsoTileKind.UnderConcrete, "tile_under_b");

            var spec = new CompositeBuildingSpec
            {
                Id = "abandoned_mall_f2",
                DisplayName = "新世纪商场·二层黑灯仓库",
                MinX = 2, MinY = 2, MaxX = 33, MaxY = 19,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_tar",
                RegisterLandmark = false
            };
            // Left: dark bulk warehouse; Center: escalator landing; Right: electrical room + staff breakroom
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 14, StartCoord = 3, EndCoord = 18, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 10, 11 }
            });
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 23, StartCoord = 3, EndCoord = 18, WallArtKey = "wall_concrete_b",
                InteriorDoors =
                {
                    new DoorSpec { Id = "mall_f2_elec_door", DisplayName = "配电室铁门", ArtKey = "door_metal", SoundKey = "door_metal", X = 23, Y = 7, Locked = true },
                    new DoorSpec { Id = "mall_f2_staff_door", DisplayName = "员工休息室木门", ArtKey = "door_wood", SoundKey = "door_wood", X = 23, Y = 15, Locked = false }
                }
            });
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 11, StartCoord = 24, EndCoord = 32, WallArtKey = "wall_concrete_a"
            });
            BuildingBlueprintBuilder.Build(ctx, f2, spec, MallFloor2Id);

            IsoWorldGenContext.AddStairs(f2, "mall_stairs_down", "下到商场一楼中庭", 18f, 10f, IsoGameSession.GroundFloorId, 272f, 138f,
                "摸黑顺着扶梯回到商场一楼中庭。", spec.Id);
            IsoWorldGenContext.AddContainer(f2, "mall_f2_wh_crate_1", "积灰百货周转箱", "prop_crate_a", 6f, 6f, new[] { new IsoCell(6, 6) }, spec.Id,
                new[] { ("food_canned_spam", 3), ("mat_plastic_sheet", 3), ("fuel_cardboard", 4) }, blocks: true);
            IsoWorldGenContext.AddContainer(f2, "mall_f2_wh_crate_2", "棉被库存箱", "prop_crate_b", 6f, 15f, new[] { new IsoCell(6, 15) }, spec.Id,
                new[] { ("mat_cotton", 3), ("mat_old_quilt", 1), ("mat_foam_pad", 2) }, blocks: true);
            IsoWorldGenContext.AddContainer(f2, "mall_f2_elec_box", "配电柜铜缆箱", "prop_crate_a", 28f, 6f, new[] { new IsoCell(28, 6) }, spec.Id,
                new[] { ("scrap_copper_wire", 4), ("tool_flashlight", 1), ("mat_wire", 3) }, blocks: true);
            IsoWorldGenContext.AddBed(f2, "mall_f2_staff_bed", "员工休息间折叠床", "prop_cot", 28f, 15f, new[] { new IsoCell(28, 15), new IsoCell(29, 15) }, spec.Id);
            IsoWorldGenContext.AddContainer(f2, "mall_f2_staff_locker", "员工值班衣柜", "prop_wardrobe", 31f, 13f, new[] { new IsoCell(31, 13) }, spec.Id,
                new[] { ("med_antipyretic", 1), ("food_raw_noodles", 2), ("mat_iron_pot", 1) }, blocks: true);

            ctx.RegisterUpperFloor(MallFloor2Id, "新世纪商场 · 二层仓库", 1, f2);
        }
    }
}
