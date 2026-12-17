using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// South-East District (x = 230..314, y = 178..224):
    /// - Starlight Abandoned Amusement Park (faded circus arch, ticket & souvenir house,
    ///   snack & cold-storage house, giant Ferris wheel landmark, collapsed circus tent)
    /// - Old Zoo Ruins (iron cage gate, black bear hall & beast cages, feed room & keeper duty room,
    ///   memory clues quest_memory_bear & quest_memory_mask)
    /// </summary>
    public static class SouthEastParkDistrictBuilder
    {
        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            ctx.AddArea(w, "abandoned_park", "星海废弃游乐场", 230, 178, 314, 224);
            ctx.AddArea(w, "old_zoo_grounds", "老动物园旧兽舍群", 232, 196, 290, 222);

            // Park plaza organic snow-drift patches
            for (int y = 178; y <= 198; y++)
            {
                for (int x = 234; x <= 306; x++)
                {
                    double patch = Math.Sin(x * 0.26 + y * 0.18) + Math.Cos(x * 0.15 - y * 0.31);
                    if (patch > 0.55) w.SetGround(x, y, IsoTileKind.SnowDirt, "tile_snow_dirt");
                }
            }

            // Grand faded amusement park arch & Ferris wheel landmarks
            IsoWorldGenContext.AddDecor(w, "park_arch", "褪色星海游乐场拱门", "prop_circus_arch", 258f, 180f, Array.Empty<IsoCell>(), blocks: false, sortBias: 4);
            IsoWorldGenContext.AddDecor(w, "park_ferris_wheel", "停转摩天轮基座", "prop_ferris_wheel", 300f, 198f,
                new[] { new IsoCell(299, 198), new IsoCell(300, 198), new IsoCell(301, 198) }, blocks: true, sortBias: 6);
            ctx.AddLandmark("lm_ferris_wheel", "废弃摩天轮", 300f, 198f, IsoLandmarkKind.Building, 1);

            // 1. Ticket Booth & Souvenir Shop (x = 234..252, y = 182..194)
            var souvenir = new CompositeBuildingSpec
            {
                Id = "park_souvenir_house",
                DisplayName = "游乐场售票与纪念品屋",
                MinX = 234, MinY = 182, MaxX = 252, MaxY = 194,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_store_b", FrontWallArt = "wall_store_a",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            souvenir.ExteriorDoors.Add(new DoorSpec
            {
                Id = "park_souvenir_door", DisplayName = "售票屋木门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 243, Y = 182, Locked = false, IsPrimaryEntrance = true
            });
            souvenir.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 243, StartCoord = 185, EndCoord = 193, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 188, 189 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, souvenir);
            IsoWorldGenContext.AddContainer(w, "park_souvenir_crate", "积雪纪念品箱", "prop_crate_a", 238f, 189f, new[] { new IsoCell(238, 189) }, souvenir.Id,
                new[] { ("mat_cloth", 2), ("mat_newspaper", 2), ("fuel_cardboard", 3), ("scrap_plastic_bottle", 2) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_memory_mask", "褪色马戏团票根", "prop_memory_clue", WorldNodeKind.MemoryClue,
                248f, 189f, 1f, null, blocks: false, memoryItemId: "quest_memory_mask", buildingId: souvenir.Id);
            ctx.AddLandmark("lm_clue_mask", "马戏票根线索", 248f, 189f, IsoLandmarkKind.Clue, 2);

            // 2. Snack Kiosk & Cold-Storage Room (x = 264..286, y = 182..194)
            var snack = new CompositeBuildingSpec
            {
                Id = "park_snack_house",
                DisplayName = "游乐场小卖部冷柜间",
                MinX = 264, MinY = 182, MaxX = 286, MaxY = 194,
                FloorKind = IsoTileKind.StoreFloor,
                FloorArtA = "tile_floor_store_a", FloorArtB = "tile_floor_store_b",
                RearWallArt = "wall_plaster_b", FrontWallArt = "wall_store_a",
                RoofArtKey = "tile_roof_store",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            snack.ExteriorDoors.Add(new DoorSpec
            {
                Id = "park_snack_door", DisplayName = "小卖部铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 275, Y = 182, Locked = false, SeedToggleable = true, IsPrimaryEntrance = true
            });
            snack.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 276, StartCoord = 185, EndCoord = 193, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 189 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, snack);
            IsoWorldGenContext.AddContainer(w, "park_snack_fridge", "断电冷柜", "prop_fridge", 282f, 188f, new[] { new IsoCell(282, 188) }, snack.Id,
                new[] { ("food_canned_spam", 2), ("food_water", 2), ("food_cheap_liquor", 1) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "park_snack_shelf", "空瘪零食架", "prop_shelf_stocked", 269f, 188f, new[] { new IsoCell(269, 188) }, snack.Id,
                new[] { ("food_raw_noodles", 2), ("scrap_tin_can", 3), ("tool_lighter", 1) }, blocks: true);

            // 3. Old Zoo Ruins: Iron Gate, Bear Sign, Black Bear Hall (x = 236..262, y = 200..216)
            IsoWorldGenContext.AddDecor(w, "zoo_bear_sign", "斑驳黑熊馆指示牌", "prop_bear_sign", 245f, 198f, new[] { new IsoCell(245, 198) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_zoo_iron_gate", "生锈猛兽区铁栅门", "prop_zoo_gate", WorldNodeKind.ZooIronGate,
                256f, 198f, 95f, new[] { ("scrap_iron", 3), ("mat_lock", 1), ("food_canned_spam", 1) }, blocks: true, locked: true);

            var zoo = new CompositeBuildingSpec
            {
                Id = "old_zoo",
                DisplayName = "老动物园·黑熊馆旧兽舍",
                MinX = 236, MinY = 200, MaxX = 262, MaxY = 216,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_brick_c", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Clue,
                LandmarkZoomTier = 1
            };
            zoo.CarveOuts.Add((252, 200, 262, 207)); // collapsed NE feed store: notch in the cage block
            zoo.ExteriorDoors.Add(new DoorSpec
            {
                Id = "old_zoo_door", DisplayName = "黑熊馆铁门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 249, Y = 200, Locked = false, IsPrimaryEntrance = true
            });
            // Beast cage corridor partition
            zoo.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 249, StartCoord = 204, EndCoord = 215, WallArtKey = "wall_concrete_b",
                OpenArchCoords = { 208, 209 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, zoo);
            IsoWorldGenContext.AddResourceNode(w, "node_memory_bear", "落灰的黑熊饲喂记录本", "prop_memory_clue", WorldNodeKind.MemoryClue,
                241f, 208f, 1f, null, blocks: false, memoryItemId: "quest_memory_bear", buildingId: zoo.Id);
            IsoWorldGenContext.AddContainer(w, "zoo_cage_crate", "旧铁笼角落工具箱", "prop_crate_a", 256f, 210f, new[] { new IsoCell(256, 210) }, zoo.Id,
                new[] { ("mat_wire", 2), ("mat_string", 2), ("mat_whetstone", 1), ("med_alcohol", 1) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_glass_zoo", "兽舍破窗碎玻璃", "prop_glass_shards", WorldNodeKind.GlassShards,
                254f, 204f, 1f, null, blocks: false, buildingId: zoo.Id);

            // 4. Old Zoo Feed Room & Keeper's Duty Room (x = 266..288, y = 200..216)
            var keeper = new CompositeBuildingSpec
            {
                Id = "zoo_keeper_house",
                DisplayName = "老动物园·饲料房与值班室",
                MinX = 266, MinY = 200, MaxX = 288, MaxY = 216,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_home_a", FrontWallArt = "wall_brick_a",
                RoofArtKey = "tile_roof_home",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            keeper.ExteriorDoors.Add(new DoorSpec
            {
                Id = "zoo_keeper_door", DisplayName = "饲养员值班室门", ArtKey = "door_wood", SoundKey = "door_wood",
                X = 277, Y = 200, Locked = false, IsPrimaryEntrance = true
            });
            keeper.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 277, StartCoord = 203, EndCoord = 215, WallArtKey = "wall_plaster_b",
                OpenArchCoords = { 209, 210 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, keeper);
            IsoWorldGenContext.AddBed(w, "keeper_bed", "饲养员值班单人床", "prop_cot", 270f, 208f, new[] { new IsoCell(270, 208), new IsoCell(271, 208) }, keeper.Id);
            IsoWorldGenContext.AddStove(w, "keeper_stove", "值班室铸铁炉", "prop_chimney_stove", 272f, 213f, keeper.Id);
            IsoWorldGenContext.AddContainer(w, "keeper_feed_crate", "饲料房铁皮桶箱", "prop_crate_b", 283f, 208f, new[] { new IsoCell(283, 208) }, keeper.Id,
                new[] { ("food_canned_spam", 2), ("mat_iron_pot", 1), ("mat_old_quilt", 1), ("fuel_stump_log", 2) }, blocks: true);

            // Park winter trees & benches
            IsoWorldGenContext.AddDecor(w, "park_tree_1", "游乐场枯树", "prop_dead_tree", 292f, 210f, new[] { new IsoCell(292, 210) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, "park_tree_2", "游乐场枯树", "prop_dead_tree", 296f, 186f, new[] { new IsoCell(296, 186) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "node_park_stump", "游乐场风折树桩", "prop_tree_stump", WorldNodeKind.TreeStump,
                292f, 216f, 65f, new[] { ("fuel_stump_log", 2), ("fuel_twig", 3) }, blocks: true);
        }
    }
}
