using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// Central Commercial District (x = 82..220, y = 90..169):
    /// North Streetfront:
    /// - 24H Bank ATM Self-Service Kiosk (independent windproof shelter)
    /// - 24H Convenience Store + Locked Back Stockroom (preserves store_front_door/store_stock_door/store_shelf_food/store_counter)
    /// - Huichun Pharmacy 1F + independent 2F pharmacy_f2 (preserves pharmacy_door_0/pharmacy_stairs_up/pharmacy_stairs_down)
    /// - Closed Northern Restaurant + Back Kitchen
    /// - Old Pawn & Clinic Annex
    /// South Streetfront:
    /// - Sunken Subway Plaza & Underground Shelter Canopy
    /// - Bus Depot Waiting Hall + Street Breakfast Stall
    /// - Old Bakery + Back Kitchen + Backdoor Alley (preserves stray_dog & BakeryBackdoor)
    /// - Old Community Reading Room / Annex
    /// - Lao Zheng Hardware & Repair Shop + Garage (repair_shop)
    /// - Abandoned Book & Sundry Shop
    /// - Rear Hardware Warehouse with Rolling Shutter
    /// </summary>
    public static class CentralCommercialDistrictBuilder
    {
        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            ctx.AddArea(w, "commercial_north", "灰港老商业街·北街", 82, 90, 221, 113);
            ctx.AddArea(w, "commercial_south", "灰港老商业街·南街", 82, 118, 221, 169);
            ctx.AddArea(w, "subway_plaza", "地铁下沉出入口广场", 82, 120, 114, 143);
            ctx.AddArea(w, "bakery_alley", "旧面包店后巷", 118, 144, 148, 152);

            // ------------------------------------------------------------------ 1. 24H Bank ATM Kiosk
            var atm = new CompositeBuildingSpec
            {
                Id = "atm_kiosk",
                DisplayName = "24H 银行 ATM 隔间",
                MinX = 88, MinY = 98, MaxX = 99, MaxY = 110,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_store_b", FrontWallArt = "wall_store_a",
                RoofArtKey = "tile_roof_store",
                LandmarkKind = IsoLandmarkKind.Shelter,
                LandmarkZoomTier = 2
            };
            atm.ExteriorDoors.Add(new DoorSpec
            {
                Id = "atm_kiosk_door", DisplayName = "ATM 玻璃推门", ArtKey = "door_store", SoundKey = "door_store",
                X = 93, Y = 110, Locked = false, IsPrimaryEntrance = true
            });
            BuildingBlueprintBuilder.Build(ctx, w, atm);
            IsoWorldGenContext.AddDecor(w, "atm_machine_1", "24H 自动取款机", "prop_atm_kiosk", 91f, 100f, new[] { new IsoCell(91, 100) }, atm.Id, blocks: true);
            IsoWorldGenContext.AddDecor(w, "atm_machine_2", "自助查询终端", "prop_atm_kiosk", 96f, 100f, new[] { new IsoCell(96, 100) }, atm.Id, blocks: true);
            IsoWorldGenContext.AddBed(w, "atm_bench_bed", "ATM 隔间靠墙硬纸板", "prop_bench", 96f, 106f, new[] { new IsoCell(96, 106) }, atm.Id);

            // ------------------------------------------------------------------ 2. 24H Convenience Store + Back Stockroom
            var store = new CompositeBuildingSpec
            {
                Id = "store",
                DisplayName = "24H 便利店",
                MinX = 104, MinY = 92, MaxX = 128, MaxY = 110,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_store_b", FrontWallArt = "wall_store_a",
                RoofArtKey = "tile_roof_store",
                LandmarkKind = IsoLandmarkKind.Trader,
                LandmarkZoomTier = 1
            };
            store.ExteriorDoors.Add(new DoorSpec
            {
                Id = "store_front_door", DisplayName = "便利店玻璃门", ArtKey = "door_store", SoundKey = "door_store",
                X = 116, Y = 110, Locked = false, IsPrimaryEntrance = true
            });
            store.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 100, StartCoord = 105, EndCoord = 127, WallArtKey = "wall_plaster_b",
                InteriorDoors =
                {
                    new DoorSpec { Id = "store_stock_door", DisplayName = "后仓铁门", ArtKey = "door_metal", SoundKey = "door_metal", X = 115, Y = 100, Locked = true }
                }
            });
            BuildingBlueprintBuilder.Build(ctx, w, store);
            IsoWorldGenContext.AddContainer(w, "store_shelf_food", "便利店食品货架", "prop_shelf_stocked", 110f, 105f, new[] { new IsoCell(110, 105) }, store.Id,
                new[] { ("food_steamed_bun", 2), ("food_raw_noodles", 2), ("food_water", 2) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "store_shelf_misc", "日用品货架", "prop_shelf_stocked", 122f, 105f, new[] { new IsoCell(122, 105) }, store.Id,
                new[] { ("tool_lighter", 1), ("mat_newspaper", 2), ("food_vinegar", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "store_fridge", "冰柜", "prop_fridge", 126f, 103f, new[] { new IsoCell(126, 103) }, store.Id,
                new[] { ("food_water", 2), ("food_canned_spam", 1) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, "store_counter", "24H 便利店收银台", "prop_shop_counter", 119f, 106f, new[] { new IsoCell(119, 106) }, store.Id, blocks: true);
            IsoWorldGenContext.AttachShop(w, "store_counter", "store");
            IsoWorldGenContext.AddContainer(w, "store_back_crate", "后仓货物箱", "prop_crate_b", 109f, 95f, new[] { new IsoCell(109, 95) }, store.Id,
                new[] { ("mat_old_quilt", 1), ("med_gauze", 2), ("tool_flashlight", 1), ("food_canned_spam", 2), ("scrap_copper_wire", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "store_back_crate_2", "后仓燃料箱", "prop_crate_a", 122f, 95f, new[] { new IsoCell(122, 95) }, store.Id,
                new[] { ("fuel_stump_log", 1), ("fuel_cardboard", 2), ("mat_wood_plank", 2) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, "store_sign", "24H 便利店招牌", "prop_store_sign", 116f, 110.2f, Array.Empty<IsoCell>(), store.Id, blocks: false, sortBias: 4, cutaway: true);
            IsoWorldGenContext.AddDecor(w, "store_awning", "便利店雨棚", "prop_awning", 116f, 110.5f, Array.Empty<IsoCell>(), store.Id, blocks: false, sortBias: 2, cutaway: true);

            // ------------------------------------------------------------------ 3. Huichun Pharmacy (1F + 2F pharmacy_f2)
            var pharm = new CompositeBuildingSpec
            {
                Id = "pharmacy",
                DisplayName = "回春药房",
                MinX = 132, MinY = 92, MaxX = 149, MaxY = 110,
                WallTiers = 2,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_plaster_b", FrontWallArt = "wall_plaster_a",
                RoofArtKey = "tile_roof_tar",
                LandmarkKind = IsoLandmarkKind.Trader,
                LandmarkZoomTier = 1
            };
            pharm.ExteriorDoors.Add(new DoorSpec
            {
                Id = "pharmacy_door_0", DisplayName = "药房玻璃门", ArtKey = "door_store", SoundKey = "door_store",
                X = 140, Y = 110, Locked = false, IsPrimaryEntrance = true
            });
            pharm.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 100, StartCoord = 133, EndCoord = 148, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 140, 141 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, pharm);
            IsoWorldGenContext.AddDecor(w, "pharmacy_counter", "回春药房柜台", "prop_shop_counter", 144f, 105f, new[] { new IsoCell(144, 105) }, pharm.Id, blocks: true);
            IsoWorldGenContext.AttachShop(w, "pharmacy_counter", "pharmacy");
            IsoWorldGenContext.AddContainer(w, "pharmacy_shelf_1", "非处方药架", "prop_shelf_stocked", 136f, 105f, new[] { new IsoCell(136, 105) }, pharm.Id,
                new[] { ("med_gauze", 2), ("med_vaseline", 1), ("med_alcohol", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "pharmacy_back_shelf", "后堂煎药柜", "prop_wardrobe", 145f, 95f, new[] { new IsoCell(145, 95) }, pharm.Id,
                new[] { ("med_antipyretic", 2), ("med_antidiarrheal", 2), ("mat_cotton", 1) }, blocks: true);
            IsoWorldGenContext.AddStairs(w, "pharmacy_stairs_up", "上药房二楼", 136f, 95f, IsoGameSession.PharmacyFloor2Id, 4f, 4f,
                "踩着窄木梯走上回春药房二楼。", pharm.Id);
            ctx.AddLandmark("lm_pharmacy_stairs", "药房楼梯", 136f, 95f, IsoLandmarkKind.Stairs, 2);
            BuildPharmacyFloor2(ctx);

            // ------------------------------------------------------------------ 4. Closed Northern Restaurant + Back Kitchen
            var rest = new CompositeBuildingSpec
            {
                Id = "closed_restaurant",
                DisplayName = "停业北方餐馆",
                MinX = 160, MinY = 92, MaxX = 186, MaxY = 110,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_brick_a", FrontWallArt = "wall_store_a",
                RoofArtKey = "tile_roof_store",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            rest.ExteriorDoors.Add(new DoorSpec
            {
                Id = "closed_restaurant_door", DisplayName = "餐馆卷帘木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 172, Y = 110, Locked = false, IsPrimaryEntrance = true
            });
            rest.ExteriorDoors.Add(new DoorSpec
            {
                Id = "closed_restaurant_backdoor", DisplayName = "后厨铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 178, Y = 92, Locked = true, SeedToggleable = true
            });
            rest.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 100, StartCoord = 161, EndCoord = 185, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 172, 173 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, rest);
            IsoWorldGenContext.AddStove(w, "restaurant_stove", "后厨大铁灶", "prop_chimney_stove", 165f, 95f, rest.Id);
            IsoWorldGenContext.AddContainer(w, "restaurant_pantry", "后厨干货架", "prop_shelf_stocked", 182f, 95f, new[] { new IsoCell(182, 95) }, rest.Id,
                new[] { ("food_raw_noodles", 2), ("food_vinegar", 2), ("food_canned_spam", 1), ("mat_iron_pot", 1) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "restaurant_table_wood", "废弃餐馆木桌", "prop_wood_furniture", WorldNodeKind.WoodFurniture,
                166f, 105f, 50f, new[] { ("fuel_furniture_wood", 2), ("mat_wood_plank", 1) }, blocks: true, buildingId: rest.Id);

            // ------------------------------------------------------------------ 5. Old Pawn & Clinic Annex
            var pawn = new CompositeBuildingSpec
            {
                Id = "pawn_clinic_annex",
                DisplayName = "旧典当行与杂物楼",
                MinX = 190, MinY = 92, MaxX = 216, MaxY = 110,
                WallTiers = 2,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_brick_b", FrontWallArt = "wall_brick_a",
                RoofArtKey = "tile_roof_tar",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            pawn.ExteriorDoors.Add(new DoorSpec
            {
                Id = "pawn_door", DisplayName = "典当行铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 203, Y = 110, Locked = false, SeedToggleable = true, IsPrimaryEntrance = true
            });
            pawn.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 203, StartCoord = 93, EndCoord = 104, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 98, 99 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, pawn);
            var pawnCrate = IsoWorldGenContext.AddContainer(w, "pawn_vault_crate", "当铺货箱", "prop_crate_b", 194f, 96f, new[] { new IsoCell(194, 96) }, pawn.Id,
                new[] { ("scrap_appliance", 1), ("tool_radio", 1), ("mat_lock", 1), ("scrap_copper_wire", 2) }, blocks: true);
            ctx.SeedLootContainerIds.Add(pawnCrate.Id);
            IsoWorldGenContext.AddContainer(w, "pawn_shelf", "柜台铁架", "prop_shelf_stocked", 212f, 96f, new[] { new IsoCell(212, 96) }, pawn.Id,
                new[] { ("mat_whetstone", 1), ("tool_lighter", 1), ("mat_sewing_kit", 1) }, blocks: true);

            // ------------------------------------------------------------------ 6. Subway Sunken Concourse Shelter
            var subway = new CompositeBuildingSpec
            {
                Id = "subway_shelter",
                DisplayName = "地铁出入口避风通道",
                MinX = 84, MinY = 122, MaxX = 106, MaxY = 138,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_tar",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 1
            };
            subway.ExteriorDoors.Add(new DoorSpec
            {
                Id = "subway_door_n", DisplayName = "地铁通道北口", ArtKey = "door_store", SoundKey = "door_store",
                X = 95, Y = 122, Locked = false, IsPrimaryEntrance = true
            });
            subway.ExteriorDoors.Add(new DoorSpec
            {
                Id = "subway_door_s", DisplayName = "地铁通道南口", ArtKey = "door_store", SoundKey = "door_store",
                X = 95, Y = 138, Locked = false
            });
            BuildingBlueprintBuilder.Build(ctx, w, subway);
            IsoWorldGenContext.AddDecor(w, "subway_canopy_n", "地铁口雨棚", "prop_subway_canopy", 95f, 121.2f, Array.Empty<IsoCell>(), subway.Id, blocks: false, cutaway: true);
            IsoWorldGenContext.AddDecor(w, "subway_bench_1", "通道长椅", "prop_bench", 88f, 128f, new[] { new IsoCell(88, 128) }, subway.Id, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_subway_trash", "地铁口垃圾箱", "prop_trash_bin", WorldNodeKind.TrashBin,
                102f, 126f, 1f, new[] { ("scrap_plastic_bottle", 2), ("mat_newspaper", 2), ("scrap_tin_can", 2) }, blocks: true, buildingId: subway.Id);

            // ------------------------------------------------------------------ 7. Bus Depot Waiting Hall + Street Breakfast Stall
            var bus = new CompositeBuildingSpec
            {
                Id = "bus_garage",
                DisplayName = "公交枢纽候车修车棚",
                MinX = 84, MinY = 146, MaxX = 112, MaxY = 166,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_b", FrontWallArt = "wall_concrete_a",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 1
            };
            bus.ExteriorDoors.Add(new DoorSpec
            {
                Id = "bus_garage_door_n", DisplayName = "候车厅北门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 98, Y = 146, Locked = false, IsPrimaryEntrance = true
            });
            bus.ExteriorDoors.Add(new DoorSpec
            {
                Id = "bus_garage_door_s", DisplayName = "车棚南门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 98, Y = 166, Locked = false
            });
            bus.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 98, StartCoord = 150, EndCoord = 162, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 155, 156 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, bus);
            IsoWorldGenContext.AddContainer(w, "bus_oil_crate", "维修油桶架", "prop_crate_a", 88f, 152f, new[] { new IsoCell(88, 152) }, bus.Id,
                new[] { ("mat_oil_barrel", 1), ("scrap_iron", 3), ("mat_foam_pad", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "bus_wait_crate", "失物招领柜", "prop_wardrobe", 107f, 152f, new[] { new IsoCell(107, 152) }, bus.Id,
                new[] { ("mat_cloth", 2), ("mat_newspaper", 2), ("food_water", 1) }, blocks: true);
            // Street breakfast stall outside between subway & bakery
            IsoWorldGenContext.AddDecor(w, "breakfast_awning", "街头早点摊棚", "prop_awning", 112f, 130f, Array.Empty<IsoCell>(), blocks: false);
            IsoWorldGenContext.AddDecor(w, "breakfast_table", "早点摊木桌", "prop_table", 112f, 132f, new[] { new IsoCell(112, 132) }, blocks: true);
            ctx.AddLandmark("lm_breakfast_stall", "街头早点摊", 112f, 131f, IsoLandmarkKind.Building, 2);

            // ------------------------------------------------------------------ 8. Old Bakery + Back Kitchen + Alley + Stray Dog
            var bakery = new CompositeBuildingSpec
            {
                Id = "bakery",
                DisplayName = "旧面包店",
                MinX = 120, MinY = 124, MaxX = 146, MaxY = 143,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_brick_a", FrontWallArt = "wall_home_b",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 1
            };
            bakery.ExteriorDoors.Add(new DoorSpec
            {
                Id = "bakery_front_door", DisplayName = "旧面包店木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 133, Y = 124, Locked = false, IsPrimaryEntrance = true
            });
            bakery.ExteriorDoors.Add(new DoorSpec
            {
                Id = "bakery_back_door", DisplayName = "面包店后门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 133, Y = 143, Locked = false
            });
            bakery.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 134, StartCoord = 121, EndCoord = 145, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 132, 133, 134 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, bakery);
            IsoWorldGenContext.AddContainer(w, "bakery_counter_box", "冷掉的面包柜", "prop_shelf_stocked", 126f, 129f, new[] { new IsoCell(126, 129) }, bakery.Id,
                new[] { ("food_bakery_bread", 2), ("fuel_cardboard", 2) }, blocks: true);
            IsoWorldGenContext.AddStove(w, "bakery_oven", "停电旧烤炉", "prop_chimney_stove", 141f, 138f, bakery.Id);
            // Backdoor golden-window bread node & stray dog in alley (y = 145..148)
            IsoWorldGenContext.AddResourceNode(w, "node_bakery_backdoor", "面包店后门塑料袋", "prop_trashbags", WorldNodeKind.BakeryBackdoor,
                130f, 146f, 1f, new[] { ("food_bakery_bread", 2), ("fuel_cardboard", 1) }, blocks: true);
            IsoWorldGenContext.AddDog(w, "stray_dog", "面包店后巷的流浪狗", "char_dog", 136f, 147f, new IsoCell(136, 147),
                new[]
                {
                    "一条瘦得肋骨分明的土狗，缩在面包店后巷避风。",
                    "它盯着你手里的袋子，耳朵微微抖了一下。"
                });

            // ------------------------------------------------------------------ 9. Old Community Reading Room / Annex
            var annex = new CompositeBuildingSpec
            {
                Id = "bakery_annex",
                DisplayName = "街道旧阅览室",
                MinX = 120, MinY = 154, MaxX = 146, MaxY = 167,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_home_a", FrontWallArt = "wall_home_b",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            annex.ExteriorDoors.Add(new DoorSpec
            {
                Id = "bakery_annex_door", DisplayName = "阅览室木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 133, Y = 167, Locked = false, SeedToggleable = true, IsPrimaryEntrance = true
            });
            BuildingBlueprintBuilder.Build(ctx, w, annex);
            IsoWorldGenContext.AddContainer(w, "annex_bookshelf", "旧报刊架", "prop_shelf_stocked", 125f, 158f, new[] { new IsoCell(125, 158) }, annex.Id,
                new[] { ("mat_newspaper", 6), ("fuel_cardboard", 2) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "annex_chair_wood", "阅览室长桌", "prop_wood_furniture", WorldNodeKind.WoodFurniture,
                139f, 160f, 50f, new[] { ("fuel_furniture_wood", 2), ("mat_wood_plank", 1) }, blocks: true, buildingId: annex.Id);

            // ------------------------------------------------------------------ 10. Lao Zheng Hardware & Repair Shop + Garage
            var repair = new CompositeBuildingSpec
            {
                Id = "repair_shop",
                DisplayName = "老郑五金修理铺",
                MinX = 160, MinY = 122, MaxX = 188, MaxY = 144,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_brick_b", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Trader,
                LandmarkZoomTier = 1
            };
            repair.ExteriorDoors.Add(new DoorSpec
            {
                Id = "repair_shop_door", DisplayName = "修理铺铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 174, Y = 122, Locked = false, IsPrimaryEntrance = true
            });
            repair.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 175, StartCoord = 123, EndCoord = 143, WallArtKey = "wall_concrete_a",
                OpenArchCoords = { 132, 133 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, repair);
            IsoWorldGenContext.AddDecor(w, "repair_counter", "老郑五金柜台", "prop_shop_counter", 168f, 127f, new[] { new IsoCell(168, 127) }, repair.Id, blocks: true);
            IsoWorldGenContext.AttachShop(w, "repair_counter", "repair_shop");
            IsoWorldGenContext.AddContainer(w, "repair_tool_crate", "五金材料箱", "prop_crate_a", 164f, 138f, new[] { new IsoCell(164, 138) }, repair.Id,
                new[] { ("mat_wire", 2), ("mat_plastic_sheet", 2), ("mat_whetstone", 1), ("mat_chimney_pipe", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "repair_garage_crate", "车库废旧轮胎垫箱", "prop_crate_b", 183f, 136f, new[] { new IsoCell(183, 136) }, repair.Id,
                new[] { ("mat_foam_pad", 2), ("mat_oil_barrel", 1), ("scrap_iron", 3) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_memory_axe", "工作台角落的铭牌", "prop_memory_clue", WorldNodeKind.MemoryClue,
                182f, 126f, 1f, null, blocks: false, memoryItemId: "quest_memory_axe", buildingId: repair.Id);

            // ------------------------------------------------------------------ 11. Abandoned Book & Sundry Shop
            var sundry = new CompositeBuildingSpec
            {
                Id = "sundry_shop",
                DisplayName = "旧音像杂货铺",
                MinX = 192, MinY = 122, MaxX = 218, MaxY = 144,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_store_b", FrontWallArt = "wall_store_a",
                RoofArtKey = "tile_roof_store",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            sundry.ExteriorDoors.Add(new DoorSpec
            {
                Id = "sundry_shop_door", DisplayName = "杂货铺玻璃门", ArtKey = "door_store", SoundKey = "door_store",
                X = 205, Y = 122, Locked = false, SeedToggleable = true, IsPrimaryEntrance = true
            });
            sundry.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 135, StartCoord = 193, EndCoord = 217, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 205, 206 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, sundry);
            var sundryShelf = IsoWorldGenContext.AddContainer(w, "sundry_shelf", "积灰杂货架", "prop_shelf_stocked", 198f, 129f, new[] { new IsoCell(198, 129) }, sundry.Id,
                new[] { ("mat_string", 2), ("mat_newspaper", 3), ("scrap_plastic_bottle", 2), ("tool_lighter", 1) }, blocks: true);
            ctx.SeedLootContainerIds.Add(sundryShelf.Id);
            IsoWorldGenContext.AddResourceNode(w, "sundry_radio", "柜台旧二手收音机", "prop_radio_prop", WorldNodeKind.RadioProp,
                212f, 139f, 1f, new[] { ("tool_radio", 1), ("scrap_copper_wire", 1) }, blocks: true, buildingId: sundry.Id);

            // ------------------------------------------------------------------ 12. Rear Hardware Warehouse with Rolling Shutter
            var wh = new CompositeBuildingSpec
            {
                Id = "hardware_warehouse",
                DisplayName = "商业街后院库房",
                MinX = 164, MinY = 152, MaxX = 206, MaxY = 167,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            wh.ExteriorDoors.Add(new DoorSpec
            {
                Id = "hardware_wh_door", DisplayName = "库房铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 185, Y = 167, Locked = true, IsPrimaryEntrance = true,
                RequiredItemId = "tool_wire_hook",
                NoToolMessage = "卷帘被一圈铁丝绞死了，得弄个铁丝钩才能撬开。"
            });
            wh.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 185, StartCoord = 153, EndCoord = 163, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 158, 159 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, wh);
            IsoWorldGenContext.AddContainer(w, "wh_crate_1", "堆叠板材箱", "prop_crate_a", 172f, 157f, new[] { new IsoCell(172, 157) }, wh.Id,
                new[] { ("mat_wood_plank", 3), ("mat_plastic_sheet", 2), ("fuel_cardboard", 3) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_wh_shutter", "生锈内仓卷帘门", "prop_rolling_shutter", WorldNodeKind.RollingShutter,
                198f, 159f, 90f, new[] { ("mat_chimney_pipe", 1), ("scrap_iron", 3), ("mat_lock", 1) }, blocks: true, locked: true, buildingId: wh.Id);
        }

        private static void BuildPharmacyFloor2(IsoWorldGenContext ctx)
        {
            var w = new IsoWorld(20, 15);
            for (int y = 0; y < 15; y++)
            {
                for (int x = 0; x < 20; x++)
                {
                    w.SetGround(x, y, IsoTileKind.UnderConcrete, "tile_under_b");
                }
            }

            var spec = new CompositeBuildingSpec
            {
                Id = "pharmacy_floor2",
                DisplayName = "回春药房二楼",
                MinX = 2, MinY = 2, MaxX = 17, MaxY = 12,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_plaster_b", FrontWallArt = "wall_plaster_a",
                RoofArtKey = "tile_roof_tar",
                RegisterLandmark = false
            };
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 10, StartCoord = 3, EndCoord = 11, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 7, 8 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, spec, IsoGameSession.PharmacyFloor2Id);

            IsoWorldGenContext.AddStairs(w, "pharmacy_stairs_down", "下楼回药房", 4f, 4f, IsoGameSession.GroundFloorId, 136f, 97f,
                "顺着窄木梯回到回春药房一楼。", spec.Id);
            IsoWorldGenContext.AddContainer(w, "pharmacy_up_shelf", "楼上药柜", "prop_shelf_stocked", 14f, 5f, new[] { new IsoCell(14, 5) }, spec.Id,
                new[] { ("med_antipyretic", 2), ("med_antidiarrheal", 1), ("med_gauze", 2), ("med_vaseline", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "pharmacy_up_desk", "值班医生的抽屉", "prop_table", 7f, 10f, new[] { new IsoCell(7, 10) }, spec.Id,
                new[] { ("food_water", 1), ("mat_newspaper", 2), ("tool_radio", 1), ("med_alcohol", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "pharmacy_up_cabinet", "旧文件柜", "prop_wardrobe", 15f, 10f, new[] { new IsoCell(15, 10) }, spec.Id,
                new[] { ("mat_old_quilt", 1), ("mat_sewing_kit", 1), ("food_canned_spam", 1) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_glass_pharmacy_up", "二楼碎玻璃", "prop_glass_shards", WorldNodeKind.GlassShards,
                12f, 8f, 1f, null, blocks: false, buildingId: spec.Id);

            ctx.RegisterUpperFloor(IsoGameSession.PharmacyFloor2Id, "回春药房 · 二楼", 1, w);
        }
    }
}
