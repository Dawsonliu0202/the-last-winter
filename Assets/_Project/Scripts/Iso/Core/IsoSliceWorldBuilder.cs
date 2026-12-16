using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Hand-authored vertical slice: a continuous 68x52 district of Grayport around the
    /// underpass, Lao Zhou's yard, the 24h convenience store, the old gatehouse and the
    /// east/south streets. The layout is data, not a stack of runtime cubes; the
    /// presentation only chooses authored art.
    /// </summary>
    public static class IsoSliceWorldBuilder
    {
        public const int Width = 68;
        public const int Height = 52;
        public const int StartDay = 13;
        public const int StartMinuteOfDay = 13 * 60 + 20;
        public const float StartGridX = 10f;
        public const float StartGridY = 11f;
        public const int TitleMinuteOfDay = 17 * 60 + 35;

        public static IsoWorld Build()
        {
            var world = new IsoWorld(Width, Height);
            PaintBaseTerrain(world);
            PaintRoadsAndSidewalks(world);
            PaintBoundaryWalls(world);
            PaintOuterLots(world);

            BuildStore(world);
            BuildGatehouse(world);
            BuildUnderpass(world);
            BuildScrapyard(world);
            BuildBackAlley(world);
            BuildSouthLots(world);
            BuildEastDistrict(world);
            BuildSouthDistrict(world);
            BuildStreetDressing(world);

            world.RefreshBlocking();
            return world;
        }

        private static void PaintBaseTerrain(IsoWorld w)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int v = Hash(x, y) % 3;
                    string art = v == 0 ? "tile_snow_a" : v == 1 ? "tile_snow_b" : "tile_snow_c";
                    w.SetGround(x, y, IsoTileKind.Snow, art);
                }
            }
        }

        private static void PaintRoadsAndSidewalks(IsoWorld w)
        {
            // East-west boulevard and southern cross street.
            for (int x = 0; x < Width; x++)
            {
                for (int y = 19; y <= 22; y++) SetRoad(w, x, y, "h");
                for (int y = 39; y <= 42; y++) SetRoad(w, x, y, "h");
            }

            // Two north-south avenues: the old valve road and the new east avenue.
            for (int y = 0; y < Height; y++)
            {
                for (int x = 26; x <= 29; x++) SetRoad(w, x, y, "v");
                for (int x = 48; x <= 51; x++) SetRoad(w, x, y, "v");
            }

            for (int x = 0; x < Width; x++)
            {
                SetSidewalk(w, x, 17);
                SetSidewalk(w, x, 18);
                SetSidewalk(w, x, 23);
                SetSidewalk(w, x, 24);
                SetSidewalk(w, x, 37);
                SetSidewalk(w, x, 38);
                SetSidewalk(w, x, 43);
                SetSidewalk(w, x, 44);
            }

            for (int y = 0; y < Height; y++)
            {
                SetSidewalk(w, 24, y);
                SetSidewalk(w, 25, y);
                SetSidewalk(w, 30, y);
                SetSidewalk(w, 31, y);
                SetSidewalk(w, 46, y);
                SetSidewalk(w, 47, y);
                SetSidewalk(w, 52, y);
                SetSidewalk(w, 53, y);
            }

            // Narrow snowy footpaths in front of the north and south building rows.
            for (int x = 0; x < Width; x++)
            {
                PaintFootpath(w, x, 25);
                PaintFootpath(w, x, 36);
            }
        }

        private static void PaintFootpath(IsoWorld w, int x, int y)
        {
            if (!w.InBounds(x, y)) return;
            var tile = w.GetTile(x, y);
            if (tile.IsWall || tile.Kind == IsoTileKind.Road || tile.Kind == IsoTileKind.Sidewalk) return;
            w.SetGround(x, y, IsoTileKind.SnowDirt, (x & 1) == 0 ? "tile_snow_dirt" : "tile_snow_b");
        }

        private static void SetRoad(IsoWorld w, int x, int y, string orientation)
        {
            // Road art choice is intentionally deterministic; cracked variants and the
            // intersection tiles break up the repeat.
            bool intersection = (x >= 26 && x <= 29 && ((y >= 19 && y <= 22) || (y >= 39 && y <= 42))) ||
                                (x >= 48 && x <= 51 && ((y >= 19 && y <= 22) || (y >= 39 && y <= 42)));
            string art = intersection
                ? "tile_road_b"
                : (Hash(x, y) % 5 == 0 ? "tile_road_c" : (Hash(x, y) % 2 == 0 ? "tile_road_a" : "tile_road_b"));
            w.SetGround(x, y, IsoTileKind.Road, art);
        }

        private static void SetSidewalk(IsoWorld w, int x, int y)
        {
            if (!w.InBounds(x, y)) return;
            // Preserve roads over sidewalks.
            if (w.GetTile(x, y).Kind == IsoTileKind.Road) return;
            w.SetGround(x, y, IsoTileKind.Sidewalk, Hash(x, y) % 3 == 0 ? "tile_sidewalk_b" : "tile_sidewalk_a");
        }

        private static void PaintBoundaryWalls(IsoWorld w)
        {
            for (int x = 0; x < Width; x++)
            {
                SetBoundaryWall(w, x, 0, "wall_concrete_a");
                SetBoundaryWall(w, x, Height - 1, "wall_concrete_b");
            }
            for (int y = 0; y < Height; y++)
            {
                SetBoundaryWall(w, 0, y, Hash(0, y) % 2 == 0 ? "wall_brick_a" : "wall_concrete_a");
                SetBoundaryWall(w, Width - 1, y, Hash(Width - 1, y) % 2 == 0 ? "wall_brick_b" : "wall_concrete_b");
            }
        }

        private static void SetBoundaryWall(IsoWorld w, int x, int y, string art)
        {
            w.SetWall(x, y, string.Empty, art, hideWhenInside: false);
        }

        private static void PaintOuterLots(IsoWorld w)
        {
            // North service strip behind the underpass / scrapyard walls.
            for (int y = 1; y <= 4; y++)
            {
                for (int x = 1; x <= 22; x++)
                {
                    w.SetGround(x, y, IsoTileKind.SnowDirt, Hash(x, y) % 2 == 0 ? "tile_snow_dirt" : "tile_snow_c");
                }
            }

            // The shared yard in front of the store and along the north-east edge.
            for (int y = 1; y <= 4; y++)
            {
                for (int x = 30; x <= 45; x++)
                {
                    if (x >= 24 && x <= 31) continue;
                    w.SetGround(x, y, IsoTileKind.SnowDirt, Hash(x, y) % 2 == 0 ? "tile_snow_dirt" : "tile_snow_b");
                }
                for (int x = 54; x <= 66; x++)
                {
                    w.SetGround(x, y, IsoTileKind.SnowDirt, Hash(x, y) % 2 == 0 ? "tile_snow_dirt" : "tile_snow_b");
                }
            }

            // Open yard strip between the store and the new east avenue.
            for (int y = 5; y <= 16; y++)
            {
                for (int x = 43; x <= 45; x++)
                {
                    w.SetGround(x, y, IsoTileKind.SnowDirt, Hash(x, y) % 2 == 0 ? "tile_snow_dirt" : "tile_snow_c");
                }
            }

            // Bakery alley and the rubble lot west of it.
            for (int y = 25; y <= 28; y++)
            {
                for (int x = 30; x <= 42; x++)
                {
                    w.SetGround(x, y, IsoTileKind.SnowDirt, Hash(x, y) % 2 == 0 ? "tile_snow_dirt" : "tile_snow_b");
                }
            }
            for (int y = 26; y <= 34; y++)
            {
                for (int x = 1; x <= 22; x++)
                {
                    if (x >= 3 && x <= 12 && y >= 26 && y <= 34) continue;
                    if (x >= 13 && x <= 22) continue;
                    w.SetGround(x, y, IsoTileKind.SnowDirt, Hash(x, y) % 2 == 0 ? "tile_snow_dirt" : "tile_snow_c");
                }
            }

            for (int y = 26; y <= 34; y++)
            {
                for (int x = 13; x <= 22; x++)
                {
                    w.SetGround(x, y, IsoTileKind.SnowDirt, Hash(x, y) % 2 == 0 ? "tile_snow_dirt" : "tile_snow_c");
                }
            }

            // Add location names used by the HUD. Building names win before these.
            w.AddArea(new IsoArea { Id = "underpass", DisplayName = "高架桥洞", MinX = 4, MinY = 5, MaxX = 12, MaxY = 16, IsUnderpass = true });
            w.AddArea(new IsoArea { Id = "scrapyard", DisplayName = "老周废品收购站", MinX = 13, MinY = 5, MaxX = 22, MaxY = 16 });
            w.AddArea(new IsoArea { Id = "store_alley", DisplayName = "便利店后巷", MinX = 30, MinY = 1, MaxX = 42, MaxY = 4 });
            w.AddArea(new IsoArea { Id = "bakery_alley", DisplayName = "旧面包店后巷", MinX = 30, MinY = 25, MaxX = 42, MaxY = 28 });
            w.AddArea(new IsoArea { Id = "yard", DisplayName = "老居民楼", MinX = 3, MinY = 26, MaxX = 12, MaxY = 36 });
            w.AddArea(new IsoArea { Id = "rubble", DisplayName = "拆迁空地", MinX = 13, MinY = 26, MaxX = 22, MaxY = 36 });
            w.AddArea(new IsoArea { Id = "east_alley", DisplayName = "便利店东巷", MinX = 42, MinY = 1, MaxX = 45, MaxY = 16 });
            w.AddArea(new IsoArea { Id = "east_yard", DisplayName = "便利店东巷", MinX = 42, MinY = 25, MaxX = 45, MaxY = 36 });
            w.AddArea(new IsoArea { Id = "east_north", DisplayName = "商业东街", MinX = 46, MinY = 1, MaxX = 67, MaxY = 16 });
            w.AddArea(new IsoArea { Id = "east_south", DisplayName = "东街南段", MinX = 46, MinY = 25, MaxX = 67, MaxY = 36 });
            w.AddArea(new IsoArea { Id = "south_street", DisplayName = "灰港南街", MinX = 0, MinY = 36, MaxX = 67, MaxY = 44 });
            w.AddArea(new IsoArea { Id = "south_blocks", DisplayName = "南街后院", MinX = 0, MinY = 45, MaxX = 67, MaxY = 50 });
            w.AddArea(new IsoArea { Id = "street", DisplayName = "灰港大道", MinX = 0, MinY = 17, MaxX = 67, MaxY = 25 });
        }

        // ------------------------------------------------------------------ store

        private static void BuildStore(IsoWorld w)
        {
            const string id = "store";
            var building = new IsoBuilding
            {
                Id = id,
                DisplayName = "24H 便利店",
                MinX = 31, MinY = 5, MaxX = 41, MaxY = 16,
                InteriorMinX = 32, InteriorMinY = 6, InteriorMaxX = 40, InteriorMaxY = 15,
                RoofArtKey = "tile_roof_store",
                HideRoofWhenInside = true,
                IsEnterable = true
            };
            w.AddBuilding(building);

            for (int y = 6; y <= 15; y++)
            {
                for (int x = 32; x <= 40; x++)
                {
                    w.SetInterior(x, y, IsoTileKind.StoreFloor, Hash(x, y) % 5 == 0 ? "tile_floor_store_b" : "tile_floor_store_a", id);
                }
            }

            // Perimeter walls. South and east walls are camera-facing and cut away inside.
            for (int x = 31; x <= 41; x++)
            {
                if (x != 36) Wall(w, x, 16, id, "wall_store_a", hideWhenInside: true);
                Wall(w, x, 5, id, (x % 3 == 0) ? "wall_concrete_a" : "wall_brick_a", hideWhenInside: false);
            }
            for (int y = 5; y <= 16; y++)
            {
                Wall(w, 31, y, id, (y % 3 == 0) ? "wall_concrete_b" : "wall_brick_b", hideWhenInside: false);
                Wall(w, 41, y, id, "wall_store_b", hideWhenInside: true);
            }

            // Front door threshold has floor, no wall.
            w.SetInterior(36, 16, IsoTileKind.StoreFloor, "tile_floor_store_a", id);

            // Stockroom partition: x=36 wall (y=6..9), y=10 wall (x=32..34), door at (35,10).
            for (int y = 6; y <= 9; y++) Wall(w, 36, y, id, "wall_concrete_b", hideWhenInside: true);
            for (int x = 32; x <= 34; x++) Wall(w, x, 10, id, "wall_concrete_a", hideWhenInside: true);
            w.SetInterior(35, 10, IsoTileKind.StoreFloor, "tile_floor_store_b", id);

            AddDoor(w, "store_front_door", "便利店玻璃门", "door_store", 36, 16, id, locked: false, "door_store");
            AddDoor(w, "store_stock_door", "后仓铁门", "door_metal", 35, 10, id, locked: true, "door_metal");

            // Sales floor fittings.
            AddContainer(w, "store_shelf_food", "零食货架", "prop_shelf_stocked",
                33f, 14f, new[] { new IsoCell(33, 14) }, id,
                new[] { ("food_canned_spam", 2), ("food_bakery_bread", 2), ("food_convenience_ramen", 1) }, blocks: true);
            AddContainer(w, "store_shelf_daily", "日用品货架", "prop_shelf_stocked",
                37f, 13f, new[] { new IsoCell(37, 13) }, id,
                new[] { ("food_water", 2), ("food_steamed_bun", 1), ("mat_newspaper", 2), ("fuel_cardboard", 1) }, blocks: true);
            AddContainer(w, "store_fridge", "冷柜", "prop_fridge",
                39f, 6f, new[] { new IsoCell(39, 6) }, id,
                new[] { ("food_water", 2), ("food_canned_spam", 1), ("food_cheap_liquor", 1) }, blocks: true);
            AddContainer(w, "store_counter", "收银台", "prop_counter",
                38.5f, 14f, new[] { new IsoCell(38, 14), new IsoCell(39, 14) }, id,
                new[] { ("tool_lighter", 1), ("food_canned_spam", 1), ("scrap_tin_can", 1) }, blocks: true);

            // Back-stock room.
            AddContainer(w, "store_back_crate", "后仓货物箱", "prop_crate_b",
                33f, 6f, new[] { new IsoCell(33, 6) }, id,
                new[] { ("mat_old_quilt", 1), ("med_gauze", 2), ("tool_flashlight", 1), ("food_canned_spam", 2), ("scrap_copper_wire", 1) }, blocks: true);
            AddContainer(w, "store_back_crate_2", "后仓燃料箱", "prop_crate_a",
                32f, 8f, new[] { new IsoCell(32, 8) }, id,
                new[] { ("fuel_stump_log", 1), ("fuel_cardboard", 2), ("mat_wood_plank", 2) }, blocks: true);

            AddDecor(w, "store_sign", "24H 便利店招牌", "prop_store_sign", 36f, 16.15f, Array.Empty<IsoCell>(), id, blocks: false, sortBias: 4, cutaway: true);
            AddDecor(w, "store_awning", "便利店雨棚", "prop_awning", 36f, 16.45f, Array.Empty<IsoCell>(), id, blocks: false, sortBias: 2, cutaway: true);

            AddRoofDecor(w, id, "store_roof_vent_1", "prop_roof_vent", 34f, 8f);
            AddRoofDecor(w, id, "store_roof_vent_2", "prop_roof_vent", 39f, 12f);
            AddRoofDecor(w, id, "store_roof_ac", "prop_roof_ac", 33f, 13f);
            AddRoofDecor(w, id, "store_roof_chimney", "prop_roof_chimney", 40f, 7f);
            AddRoofDecor(w, id, "store_roof_skylight", "prop_skylight", 37f, 9f);
        }

        // ------------------------------------------------------------------ gatehouse

        private static void BuildGatehouse(IsoWorld w)
        {
            const string id = "gatehouse";
            var building = new IsoBuilding
            {
                Id = id,
                DisplayName = "老居民楼门卫室",
                MinX = 3, MinY = 26, MaxX = 12, MaxY = 33,
                InteriorMinX = 4, InteriorMinY = 27, InteriorMaxX = 11, InteriorMaxY = 32,
                RoofArtKey = "tile_roof_home",
                HideRoofWhenInside = true,
                IsEnterable = true
            };
            w.AddBuilding(building);

            for (int y = 27; y <= 32; y++)
            {
                for (int x = 4; x <= 11; x++)
                {
                    w.SetInterior(x, y, IsoTileKind.HomeFloor, (x + y) % 4 == 0 ? "tile_floor_home_b" : "tile_floor_home_a", id);
                }
            }

            for (int x = 3; x <= 12; x++)
            {
                Wall(w, x, 26, id, "wall_home_a", hideWhenInside: false);
                if (x != 7) Wall(w, x, 33, id, "wall_home_b", hideWhenInside: true);
            }
            for (int y = 26; y <= 33; y++)
            {
                Wall(w, 3, y, id, "wall_brick_a", hideWhenInside: false);
                Wall(w, 12, y, id, "wall_home_b", hideWhenInside: true);
            }
            w.SetInterior(7, 33, IsoTileKind.HomeFloor, "tile_floor_home_a", id);
            AddDoor(w, "gatehouse_door", "门卫室木门", "door_wood", 7, 33, id, locked: false, "door_wood");

            AddContainer(w, "gatehouse_wardrobe", "旧衣柜", "prop_wardrobe",
                4f, 27f, new[] { new IsoCell(4, 27) }, id,
                new[] { ("mat_old_quilt", 1), ("med_gauze", 2), ("med_vaseline", 1), ("food_steamed_bun", 1) }, blocks: true);
            AddContainer(w, "gatehouse_cabinet", "床头柜", "prop_crate_a",
                11f, 32f, new[] { new IsoCell(11, 32) }, id,
                new[] { ("fuel_twig", 3), ("tool_lighter", 1), ("food_canned_spam", 1) }, blocks: true);
            AddBed(w, "gatehouse_bed", "旧木床", "prop_cot", 4.5f, 31f, new[] { new IsoCell(4, 31), new IsoCell(5, 31) }, id);
            AddDecor(w, "gatehouse_table", "门卫室旧桌", "prop_table", 9f, 29f, new[] { new IsoCell(9, 29) }, id, blocks: true);
            AddDecor(w, "gatehouse_chair", "旧木椅", "prop_chair", 8f, 29f, new[] { new IsoCell(8, 29) }, id, blocks: true);

            AddRoofDecor(w, id, "gatehouse_roof_chimney", "prop_roof_chimney", 10f, 30f);
            AddRoofDecor(w, id, "gatehouse_roof_vent", "prop_roof_vent", 5f, 28f);
            AddRoofDecor(w, id, "gatehouse_roof_skylight", "prop_skylight", 8f, 31f);
        }

        // ------------------------------------------------------------------ underpass

        private static void BuildUnderpass(IsoWorld w)
        {
            for (int y = 6; y <= 16; y++)
            {
                for (int x = 4; x <= 12; x++)
                {
                    w.SetGround(x, y, IsoTileKind.UnderConcrete, (x + y) % 5 == 0 ? "tile_under_b" : "tile_under_a");
                }
            }

            // Concrete back wall across the underpass and scrapyard north edge.
            for (int x = 4; x <= 22; x++)
            {
                w.SetWall(x, 5, string.Empty, Hash(x, 5) % 2 == 0 ? "wall_concrete_a" : "wall_concrete_b", hideWhenInside: false);
            }

            AddDecor(w, "underpass_col_1", "高架桥墩", "prop_overpass_column", 5f, 8f, new[] { new IsoCell(5, 8) }, "", blocks: true);
            AddDecor(w, "underpass_col_2", "高架桥墩", "prop_overpass_column", 12f, 8f, new[] { new IsoCell(12, 8) }, "", blocks: true);
            AddDecor(w, "underpass_col_3", "高架桥墩", "prop_overpass_column", 5f, 14f, new[] { new IsoCell(5, 14) }, "", blocks: true);
            AddDecor(w, "underpass_col_4", "高架桥墩", "prop_overpass_column", 12f, 14f, new[] { new IsoCell(12, 14) }, "", blocks: true);

            AddStove(w, "home_fire", "铁皮火桶", "prop_fire_barrel", 9f, 10f, "", fuelMinutes: 0f, initiallyLit: false);
            AddBed(w, "home_bedroll", "铺开的旧睡袋", "prop_bedroll", 7f, 12f, new[] { new IsoCell(7, 12) }, "");
            AddContainer(w, "home_crate", "桥洞杂物箱", "prop_crate_a", 5f, 10f, new[] { new IsoCell(5, 10) }, "",
                new[] { ("fuel_twig", 5), ("fuel_cardboard", 2), ("mat_cloth", 1), ("mat_newspaper", 2) }, blocks: true);
            AddContainer(w, "home_crate_food", "捡来的保温箱", "prop_crate_b", 11f, 13f, new[] { new IsoCell(11, 13) }, "",
                new[] { ("food_steamed_bun", 2), ("mat_wire", 1), ("fuel_twig", 2) }, blocks: true);
            AddDecor(w, "home_table", "折叠小桌", "prop_table", 6f, 6f, new[] { new IsoCell(6, 6) }, "", blocks: true);
            AddPickup(w, "pickup_twig_1", "干树枝", "fuel_twig", 8f, 15f, 2, "");
            AddPickup(w, "pickup_twig_2", "干树枝", "fuel_twig", 11f, 7f, 2, "");
            AddPickup(w, "pickup_twig_3", "干树枝", "fuel_twig", 4f, 11f, 1, "");
            AddPickup(w, "pickup_bottle", "废塑料瓶", "scrap_plastic_bottle", 6f, 16f, 1, "");
            AddPickup(w, "pickup_can", "空易拉罐", "scrap_tin_can", 10f, 16f, 1, "");
        }

        // ------------------------------------------------------------------ scrapyard

        private static void BuildScrapyard(IsoWorld w)
        {
            for (int y = 6; y <= 16; y++)
            {
                for (int x = 13; x <= 22; x++)
                {
                    w.SetGround(x, y, IsoTileKind.SnowDirt, (x + y) % 3 == 0 ? "tile_snow_dirt" : "tile_snow_c");
                }
            }

            // A two-tile fence line encloses the yard, leaving a two-tile gate in the
            // middle through which the player reaches the sidewalk.
            foreach (int x in new[] { 13, 15, 19, 21 })
            {
                AddDecor(w, $"scrap_fence_{x}", "废铁围栏", "prop_chain_fence", x + 0.5f, 15f,
                    new[] { new IsoCell(x, 15), new IsoCell(x + 1, 15) }, "", blocks: true);
            }

            AddNpc(w, "laozhou", "老周", "char_laozhou", 17f, 9f, new IsoCell(17, 9),
                new[]
                {
                    "“又是你啊，桥洞那点火还烧着没？”",
                    "“便利店这两天看得松，后仓那扇铁门还锁着。你要是有斧子，兴许能撬开。”",
                    "“天黑以后别在街上晃。废品站后头我留了一箱干柴，自己拿。”",
                    "“面包店后头那条狗，认吃不认人。有剩的就丢它一口。”"
                }, canTrade: false);

            AddDecor(w, "scrap_awning", "废品站雨棚", "prop_awning", 17f, 8.4f, Array.Empty<IsoCell>(), "", blocks: false, sortBias: 2);
            AddContainer(w, "scrap_pile_1", "废铜烂铁堆", "prop_scrap_pile", 20f, 7f, new[] { new IsoCell(20, 7) }, "",
                new[] { ("scrap_iron", 2), ("scrap_copper_wire", 1), ("mat_wire", 1), ("scrap_tin_can", 2) }, blocks: true);
            AddContainer(w, "scrap_crate_1", "老周留的干柴箱", "prop_crate_a", 14f, 9f, new[] { new IsoCell(14, 9) }, "",
                new[] { ("fuel_twig", 4), ("fuel_cardboard", 3), ("mat_wood_plank", 1) }, blocks: true);
            AddContainer(w, "scrap_crate_2", "旧家电包装箱", "prop_crate_b", 19f, 12f, new[] { new IsoCell(19, 12) }, "",
                new[] { ("scrap_plastic_bottle", 2), ("scrap_tin_can", 2), ("mat_cloth", 1) }, blocks: true);
            AddDecor(w, "scrap_pallet", "靠墙木托盘", "prop_pallet", 21f, 10f, new[] { new IsoCell(21, 10) }, "", blocks: false);
            AddDecor(w, "scrap_bags", "打包好的废品袋", "prop_trashbags", 16f, 14f, new[] { new IsoCell(16, 14) }, "", blocks: true);
            AddPickup(w, "pickup_scrap_wire", "一截铜线", "scrap_copper_wire", 18f, 14f, 1, "");
        }

        // ------------------------------------------------------------------ back alley

        private static void BuildBackAlley(IsoWorld w)
        {
            AddContainer(w, "alley_dumpster", "便利店后巷垃圾箱", "prop_dumpster", 33.5f, 3f, new[] { new IsoCell(33, 3), new IsoCell(34, 3) }, "",
                new[] { ("scrap_tin_can", 2), ("fuel_cardboard", 2), ("food_bakery_bread", 1), ("mat_cloth", 1) }, blocks: true);
            AddDecor(w, "alley_bags_1", "堆在墙角的垃圾袋", "prop_trashbags", 38f, 4f, new[] { new IsoCell(38, 4) }, "", blocks: true);
            AddDecor(w, "alley_crates", "叠放的塑料周转箱", "prop_crate_b", 40f, 3f, new[] { new IsoCell(40, 3) }, "", blocks: true);
            AddPickup(w, "pickup_alley_tin", "空易拉罐", "scrap_tin_can", 37f, 2f, 1, "");
            AddPickup(w, "pickup_alley_paper", "被风吹来的旧报纸", "mat_newspaper", 32f, 2f, 1, "");

            for (int x = 31; x <= 42; x += 3)
            {
                AddDecor(w, $"alley_tree_{x}", "光秃的街树", "prop_bare_tree", x, 1.1f, new[] { new IsoCell(x, 1) }, "", blocks: true);
            }
        }

        // ------------------------------------------------------------------ southern lots

        private static void BuildSouthLots(IsoWorld w)
        {
            // The old bakery is now a real, enterable room. Its north wall faces the
            // bakery alley and has a wooden back door beside the old shop front.
            const string bakery = "bakery";
            var b = new IsoBuilding
            {
                Id = bakery,
                DisplayName = "旧面包店",
                MinX = 31, MinY = 29, MaxX = 41, MaxY = 34,
                InteriorMinX = 32, InteriorMinY = 30, InteriorMaxX = 40, InteriorMaxY = 33,
                RoofArtKey = "tile_roof_home",
                HideRoofWhenInside = true,
                IsEnterable = true
            };
            w.AddBuilding(b);
            for (int y = 30; y <= 33; y++)
            {
                for (int x = 32; x <= 40; x++)
                {
                    w.SetInterior(x, y, IsoTileKind.HomeFloor, (x + y) % 4 == 0 ? "tile_floor_home_b" : "tile_floor_home_a", bakery);
                }
            }
            for (int x = 31; x <= 41; x++)
            {
                Wall(w, x, 29, bakery, "wall_plaster_a", hideWhenInside: false);
                if (x != 36) Wall(w, x, 34, bakery, "wall_brick_a", hideWhenInside: true);
            }
            for (int y = 29; y <= 34; y++)
            {
                Wall(w, 31, y, bakery, "wall_brick_b", hideWhenInside: false);
                Wall(w, 41, y, bakery, "wall_plaster_b", hideWhenInside: true);
            }
            w.SetInterior(36, 34, IsoTileKind.HomeFloor, "tile_floor_home_a", bakery);
            AddDoor(w, "bakery_front_door", "旧面包店木门", "door_wood", 36, 34, bakery, locked: false, "door_wood");

            AddDecor(w, "bakery_sign", "旧面包店招牌", "sign_bakery", 36f, 34.2f, Array.Empty<IsoCell>(), bakery, blocks: false, sortBias: 4, cutaway: true);
            AddDecor(w, "bakery_awning", "面包店旧雨棚", "prop_awning_green", 36f, 34.55f, Array.Empty<IsoCell>(), bakery, blocks: false, sortBias: 2, cutaway: true);
            AddContainer(w, "bakery_counter", "面包店柜台", "prop_counter", 38.5f, 31f, new[] { new IsoCell(38, 31), new IsoCell(39, 31) }, bakery,
                new[] { ("food_bakery_bread", 2), ("food_warm_bread", 1), ("food_steamed_bun", 1) }, blocks: true);
            AddContainer(w, "bakery_crate", "面粉与杂货箱", "prop_crate_a", 32f, 32f, new[] { new IsoCell(32, 32) }, bakery,
                new[] { ("food_raw_noodles", 1), ("mat_cloth", 1), ("fuel_cardboard", 2), ("food_bakery_bread", 1) }, blocks: true);
            AddDecor(w, "bakery_table", "烤炉旁旧桌", "prop_table", 33f, 30f, new[] { new IsoCell(33, 30) }, bakery, blocks: true);
            AddDecor(w, "bakery_chair", "旧木椅", "prop_chair", 34f, 30f, new[] { new IsoCell(34, 30) }, bakery, blocks: true);
            AddDecor(w, "bakery_box", "空面粉箱", "prop_cardboard_box", 40f, 33f, new[] { new IsoCell(40, 33) }, bakery, blocks: false);
            AddRoofDecor(w, bakery, "bakery_roof_chimney", "prop_roof_chimney", 38f, 31f);
            AddRoofDecor(w, bakery, "bakery_roof_vent", "prop_roof_vent", 34f, 31f);
            AddRoofDecor(w, bakery, "bakery_roof_ac", "prop_roof_ac", 39f, 33f);

            AddContainer(w, "bakery_dumpster", "面包店后巷垃圾箱", "prop_dumpster", 38.5f, 26f, new[] { new IsoCell(38, 26), new IsoCell(39, 26) }, "",
                new[] { ("food_bakery_bread", 2), ("food_trash_leftovers", 1), ("scrap_tin_can", 2) }, blocks: true);
            AddDecor(w, "bakery_bags", "后巷垃圾袋", "prop_trashbags", 33f, 26f, new[] { new IsoCell(33, 26) }, "", blocks: true);
            AddDog(w, "stray_dog", "面包店后巷的流浪狗", "char_dog", 35f, 27f, new IsoCell(35, 27));
            AddPickup(w, "pickup_bakery_tin", "踩扁的易拉罐", "scrap_tin_can", 37f, 27f, 1, "");
            AddPickup(w, "pickup_bakery_paper", "沾雪的旧报纸", "mat_newspaper", 32f, 27.5f, 1, "");

            // Rubble lot.
            AddDecor(w, "rubble_column_a", "拆迁留下的混凝土块", "prop_overpass_column", 15f, 30f, new[] { new IsoCell(15, 30) }, "", blocks: true);
            AddDecor(w, "rubble_column_b", "拆迁留下的混凝土块", "prop_overpass_column", 20f, 32f, new[] { new IsoCell(20, 32) }, "", blocks: true);
            AddContainer(w, "rubble_crate", "拆迁户留下的木箱", "prop_crate_b", 17f, 29f, new[] { new IsoCell(17, 29) }, "",
                new[] { ("mat_wood_plank", 2), ("mat_newspaper", 2), ("fuel_twig", 2) }, blocks: true);
            AddDecor(w, "rubble_car", "雪里的旧轿车", "prop_abandoned_car", 19.5f, 28f, new[] { new IsoCell(19, 28), new IsoCell(20, 28) }, "", blocks: true);
            AddDecor(w, "rubble_bags", "建筑垃圾袋", "prop_trashbags", 14f, 27f, new[] { new IsoCell(14, 27) }, "", blocks: true);
            AddDecor(w, "rubble_tree", "枯树", "prop_bare_tree", 21f, 29f, new[] { new IsoCell(21, 29) }, "", blocks: true);

            // The guardhouse plot and the rubble lot are separated by a line of bare trees
            // and snowbanks; the 2x1 fence sprite is kept for the horizontal scrapyard line.
            for (int y = 28; y <= 34; y += 2)
            {
                AddDecor(w, $"yard_separator_{y}", "院墙边的枯树", "prop_bare_tree", 13f, y, new[] { new IsoCell(13, y) }, "", blocks: true);
            }

            // Snowbanks / trees along the southern edge inside the boundary.
            for (int x = 4; x <= 9; x += 2)
            {
                AddDecor(w, $"yard_tree_{x}", "院里的枯树", "prop_bare_tree", x, 34f, new[] { new IsoCell(x, 34) }, "", blocks: true);
            }
            AddDecor(w, "yard_snowbank", "积雪堆", "prop_snowbank_a", 2f, 31f, new[] { new IsoCell(2, 31) }, "", blocks: true);
            AddDecor(w, "yard_snowbank_b", "积雪堆", "prop_snowbank_b", 2f, 32f, new[] { new IsoCell(2, 32) }, "", blocks: true);
        }

        // ------------------------------------------------------------------ east district

        private static void BuildEastDistrict(IsoWorld w)
        {
            // Warm pharmacy with a glazed shopfront and a wood door.
            var pharmacy = AddRectBuilding(w, "pharmacy", "回春药房", 55, 5, 64, 15,
                "tile_roof_tar", "wall_plaster_b", "wall_plaster_a", "wall_plaster_b", "wall_plaster_b",
                IsoTileKind.StoreFloor, "tile_floor_store_a", "tile_floor_store_b",
                (60, 15, "door_wood", false));
            pharmacy.WallTiers = 2;
            AddDecor(w, "pharmacy_sign", "回春药房招牌", "sign_pharmacy", 60f, 15.2f, Array.Empty<IsoCell>(), "pharmacy", blocks: false, sortBias: 4, cutaway: true);
            AddDecor(w, "pharmacy_awning", "药房雨棚", "prop_awning_green", 60f, 15.55f, Array.Empty<IsoCell>(), "pharmacy", blocks: false, sortBias: 2, cutaway: true);
            AddContainer(w, "pharmacy_shelf_1", "西药架", "prop_shelf_stocked", 57f, 11f, new[] { new IsoCell(57, 11) }, "pharmacy",
                new[] { ("med_gauze", 2), ("med_vaseline", 2), ("med_antipyretic", 1), ("med_antidiarrheal", 1) }, blocks: true);
            AddContainer(w, "pharmacy_shelf_2", "常备药与补给", "prop_shelf_stocked", 62f, 11f, new[] { new IsoCell(62, 11) }, "pharmacy",
                new[] { ("med_gauze", 1), ("food_water", 2), ("mat_cloth", 1), ("food_bakery_bread", 1) }, blocks: true);
            AddContainer(w, "pharmacy_counter", "药房柜台", "prop_counter", 59.5f, 12f, new[] { new IsoCell(59, 12), new IsoCell(60, 12) }, "pharmacy",
                new[] { ("med_vaseline", 1), ("tool_lighter", 1), ("food_water", 1) }, blocks: true);
            AddContainer(w, "pharmacy_cabinet", "药房铁柜", "prop_wardrobe", 63f, 6f, new[] { new IsoCell(63, 6) }, "pharmacy",
                new[] { ("med_gauze", 2), ("med_antipyretic", 1), ("mat_old_quilt", 1), ("food_convenience_ramen", 1) }, blocks: true);
            AddDecor(w, "pharmacy_chair", "给等候的人留的椅子", "prop_chair", 63f, 8f, new[] { new IsoCell(63, 8) }, "pharmacy", blocks: true);
            AddDecor(w, "pharmacy_box", "拆了一半的药箱", "prop_cardboard_box", 61f, 6f, new[] { new IsoCell(61, 6) }, "pharmacy", blocks: false);

            AddRoofDecor(w, "pharmacy", "pharmacy_skylight", "prop_skylight", 58f, 9f);
            AddRoofDecor(w, "pharmacy", "pharmacy_vent", "prop_roof_vent", 62f, 7f);
            AddRoofDecor(w, "pharmacy", "pharmacy_pipe", "prop_roof_chimney", 56f, 13f);

            // The east avenue's north side sits behind the pharmacy in a small service yard.
            AddContainer(w, "pharmacy_dumpster", "药房后巷垃圾箱", "prop_dumpster", 59.5f, 3f, new[] { new IsoCell(59, 3), new IsoCell(60, 3) }, "",
                new[] { ("scrap_tin_can", 1), ("mat_newspaper", 2), ("food_bakery_bread", 1), ("mat_cloth", 1) }, blocks: true);
            AddDecor(w, "pharmacy_yard_crates", "药房后巷纸箱", "prop_crate_b", 64f, 3f, new[] { new IsoCell(64, 3) }, "", blocks: true);
            AddPickup(w, "pickup_pharmacy_paper", "被雨雪打湿的旧报纸", "mat_newspaper", 56f, 2f, 1, "");
            AddPickup(w, "pickup_pharmacy_tin", "空易拉罐", "scrap_tin_can", 62f, 2f, 1, "");

            // Repair shop: a south-facing metal door onto the footpath and the south street.
            AddRectBuilding(w, "repair_shop", "老郑修理铺", 54, 26, 64, 35,
                "tile_roof_rust", "wall_brick_c", "wall_brick_a", "wall_plaster_a", "wall_concrete_b",
                IsoTileKind.StoreFloor, "tile_floor_store_b", "tile_floor_store_a",
                (59, 35, "door_metal", false));
            AddDecor(w, "repair_sign", "老郑修理铺招牌", "sign_repair", 59f, 35.2f, Array.Empty<IsoCell>(), "repair_shop", blocks: false, sortBias: 4, cutaway: true);
            AddDecor(w, "repair_table", "修理工作台", "prop_table", 58f, 31f, new[] { new IsoCell(58, 31) }, "repair_shop", blocks: true);
            AddDecor(w, "repair_chair", "焊工凳子", "prop_chair", 60f, 31f, new[] { new IsoCell(60, 31) }, "repair_shop", blocks: true);
            AddContainer(w, "repair_counter", "零件柜台", "prop_counter", 56.5f, 29f, new[] { new IsoCell(56, 29), new IsoCell(57, 29) }, "repair_shop",
                new[] { ("tool_wire_hook", 1), ("tool_lighter", 1), ("scrap_copper_wire", 2), ("mat_wire", 2), ("mat_nails", 2) }, blocks: true);
            AddContainer(w, "repair_scrap", "待修的旧家电堆", "prop_scrap_pile", 57f, 33f, new[] { new IsoCell(57, 33) }, "repair_shop",
                new[] { ("scrap_iron", 2), ("scrap_copper_wire", 1), ("mat_wire", 1), ("scrap_appliance", 1) }, blocks: true);
            AddContainer(w, "repair_crate", "工具木箱", "prop_crate_b", 62f, 28f, new[] { new IsoCell(62, 28) }, "repair_shop",
                new[] { ("fuel_furniture_wood", 1), ("mat_wood_plank", 2), ("tool_flashlight", 1), ("fuel_twig", 2) }, blocks: true);
            AddContainer(w, "repair_fridge", "旧冰柜", "prop_fridge", 62f, 33f, new[] { new IsoCell(62, 33) }, "repair_shop",
                new[] { ("food_canned_spam", 1), ("food_cheap_liquor", 1), ("food_water", 1) }, blocks: true);
            AddDecor(w, "repair_car_part", "拆到一半的旧车壳", "prop_abandoned_car", 60f, 30f, new[] { new IsoCell(60, 30), new IsoCell(61, 30) }, "repair_shop", blocks: true);
            AddDecor(w, "repair_floor_cable", "地上的旧电缆", "prop_ice_patch", 55f, 32f, new[] { new IsoCell(55, 32) }, "repair_shop", blocks: false);
            AddRoofDecor(w, "repair_shop", "repair_watertank", "prop_roof_watertank", 62f, 30f);
            AddRoofDecor(w, "repair_shop", "repair_chimney", "prop_roof_chimney", 56f, 32f);
            AddRoofDecor(w, "repair_shop", "repair_vent", "prop_roof_vent", 60f, 27f);

            AddDecor(w, "repair_barrel_exterior", "门口的空油桶", "prop_trash_can", 55f, 25.2f, new[] { new IsoCell(55, 25) }, "", blocks: true);
            AddPickup(w, "pickup_repair_bolt", "锈铁钉", "mat_nails", 61f, 25.2f, 1, "");

            // Sidewalk and street dressing for the new east blocks.
            AddDecor(w, "east_lamp_1", "路灯", "prop_streetlamp", 47f, 9f, new[] { new IsoCell(47, 9) }, "", blocks: true);
            AddDecor(w, "east_lamp_2", "路灯", "prop_streetlamp", 52f, 14f, new[] { new IsoCell(52, 14) }, "", blocks: true);
            AddDecor(w, "east_lamp_3", "路灯", "prop_streetlamp", 47f, 30f, new[] { new IsoCell(47, 30) }, "", blocks: true);
            AddDecor(w, "east_lamp_4", "路灯", "prop_streetlamp", 52.5f, 35f, new[] { new IsoCell(52, 35) }, "", blocks: true);
            AddDecor(w, "east_car_1", "雪里的报废轿车", "prop_abandoned_car", 56.5f, 20f, new[] { new IsoCell(56, 20), new IsoCell(57, 20) }, "", blocks: true);
            AddDecor(w, "east_car_2", "雪里的报废轿车", "prop_abandoned_car", 61.5f, 21f, new[] { new IsoCell(61, 21), new IsoCell(62, 21) }, "", blocks: true);
            AddDecor(w, "east_bench", "公交站旧长椅", "prop_bench", 52.5f, 11f, new[] { new IsoCell(52, 11), new IsoCell(53, 11) }, "", blocks: true);
            AddDecor(w, "east_bus_sign", "灰港公交站牌", "sign_bus", 52.5f, 10f, Array.Empty<IsoCell>(), "", blocks: false, sortBias: 2);
            AddDecor(w, "east_trashcan", "街边垃圾桶", "prop_trash_can", 53f, 17f, new[] { new IsoCell(53, 17) }, "", blocks: true);
            AddDecor(w, "east_pickup_bottle", "路边废瓶", "prop_cardboard_box", 47f, 4f, new[] { new IsoCell(47, 4) }, "", blocks: false);
            AddPickup(w, "pickup_east_bottle", "废塑料瓶", "scrap_plastic_bottle", 47.4f, 5f, 1, "");

            int[] eastTrees = { 43, 57, 63 };
            for (int i = 0; i < eastTrees.Length; i++)
            {
                int x = eastTrees[i];
                AddDecor(w, $"east_tree_{x}", "街边枯树", "prop_bare_tree", x, 0.8f, new[] { new IsoCell(x, 1) }, "", blocks: true);
            }
            AddDecor(w, "east_snowbank_1", "积雪堆", "prop_snowbank_a", 65.2f, 9f, new[] { new IsoCell(65, 9) }, "", blocks: true);
            AddDecor(w, "east_snowbank_2", "积雪堆", "prop_snowbank_b", 65.2f, 13f, new[] { new IsoCell(65, 13) }, "", blocks: true);
            AddDecor(w, "east_snowbank_3", "积雪堆", "prop_snowbank_a", 65.2f, 31f, new[] { new IsoCell(65, 31) }, "", blocks: true);
        }

        // ------------------------------------------------------------------ south district

        private static void BuildSouthDistrict(IsoWorld w)
        {
            // Old bus repair shed. The double metal door faces east onto the open yard;
            // the footpath side (north) is now a plain wall so the entrance stays visible.
            AddRectBuilding(w, "bus_garage", "灰港公交修理棚", 4, 45, 21, 50,
                "tile_roof_rust", "wall_concrete_b", "wall_brick_a", "wall_concrete_a", "wall_brick_b",
                IsoTileKind.StoreFloor, "tile_floor_store_b", "tile_floor_store_a",
                (21, 47, "door_metal", false), (21, 48, "door_metal", false));
            AddDecor(w, "bus_garage_sign", "灰港公交修理棚招牌", "sign_bus", 22f, 46.5f, Array.Empty<IsoCell>(), "", blocks: false, sortBias: 4, cutaway: false);
            AddDecor(w, "bus_car", "拆掉轮子的旧公交", "prop_abandoned_car", 7.5f, 47.5f, new[] { new IsoCell(7, 47), new IsoCell(8, 47) }, "bus_garage", blocks: true);
            AddContainer(w, "bus_crate_1", "公交零件箱", "prop_crate_b", 15f, 47f, new[] { new IsoCell(15, 47) }, "bus_garage",
                new[] { ("scrap_iron", 2), ("mat_wire", 2), ("mat_nails", 1), ("tool_flashlight", 1) }, blocks: true);
            AddContainer(w, "bus_crate_2", "废票箱与杂物", "prop_crate_a", 19f, 49f, new[] { new IsoCell(19, 49) }, "bus_garage",
                new[] { ("mat_newspaper", 2), ("mat_cloth", 2), ("fuel_cardboard", 2) }, blocks: true);
            AddDecor(w, "bus_scrap", "报废发动机", "prop_scrap_pile", 17f, 48f, new[] { new IsoCell(17, 48) }, "bus_garage", blocks: true);
            AddDecor(w, "bus_table", "修理棚旧桌", "prop_table", 5f, 49f, new[] { new IsoCell(5, 49) }, "bus_garage", blocks: true);
            AddRoofDecor(w, "bus_garage", "bus_roof_ac", "prop_roof_ac", 8f, 48f);
            AddRoofDecor(w, "bus_garage", "bus_roof_vent", "prop_roof_vent", 17f, 47f);
            AddRoofDecor(w, "bus_garage", "bus_roof_chimney", "prop_roof_chimney", 20f, 49f);

            // Railway workers' flats: a second, colder safehouse.
            var railway = AddRectBuilding(w, "railway_flats", "铁路家属楼", 32, 45, 44, 50,
                "tile_roof_tar", "wall_plaster_a", "wall_brick_b", "wall_brick_a", "wall_plaster_b",
                IsoTileKind.HomeFloor, "tile_floor_home_a", "tile_floor_home_b",
                (44, 47, "door_wood", false));
            railway.WallTiers = 2;
            AddDecor(w, "railway_sign", "铁路家属楼门牌", "sign_residential", 45f, 46.5f, Array.Empty<IsoCell>(), "", blocks: false, sortBias: 4, cutaway: false);
            AddBed(w, "railway_bed", "铁路职工的旧床", "prop_cot", 34.5f, 48f, new[] { new IsoCell(34, 48), new IsoCell(35, 48) }, "railway_flats");
            AddContainer(w, "railway_wardrobe", "掉漆的衣柜", "prop_wardrobe", 33f, 46f, new[] { new IsoCell(33, 46) }, "railway_flats",
                new[] { ("mat_old_quilt", 1), ("med_gauze", 1), ("med_vaseline", 1), ("food_steamed_bun", 1) }, blocks: true);
            AddContainer(w, "railway_cabinet", "床头柜", "prop_crate_a", 43f, 48f, new[] { new IsoCell(43, 48) }, "railway_flats",
                new[] { ("tool_lighter", 1), ("fuel_twig", 2), ("food_water", 1) }, blocks: true);
            AddDecor(w, "railway_table", "饭桌", "prop_table", 41f, 47f, new[] { new IsoCell(41, 47) }, "railway_flats", blocks: true);
            AddDecor(w, "railway_chair", "木椅", "prop_chair", 42f, 47f, new[] { new IsoCell(42, 47) }, "railway_flats", blocks: true);
            AddRoofDecor(w, "railway_flats", "railway_watertank", "prop_roof_watertank", 42f, 47f);
            AddRoofDecor(w, "railway_flats", "railway_vent", "prop_roof_vent", 35f, 48f);

            // South street furniture and closed yards.
            AddDecor(w, "south_lamp_1", "路灯", "prop_streetlamp", 16f, 38f, new[] { new IsoCell(16, 38) }, "", blocks: true);
            AddDecor(w, "south_lamp_2", "路灯", "prop_streetlamp", 38f, 38f, new[] { new IsoCell(38, 38) }, "", blocks: true);
            AddDecor(w, "south_lamp_3", "路灯", "prop_streetlamp", 60f, 43f, new[] { new IsoCell(60, 43) }, "", blocks: true);
            AddDecor(w, "south_lamp_4", "路灯", "prop_streetlamp", 8f, 43f, new[] { new IsoCell(8, 43) }, "", blocks: true);
            AddDecor(w, "south_car_1", "雪里的报废轿车", "prop_abandoned_car", 17.5f, 40f, new[] { new IsoCell(17, 40), new IsoCell(18, 40) }, "", blocks: true);
            AddDecor(w, "south_car_2", "雪里的报废轿车", "prop_abandoned_car", 41.5f, 41f, new[] { new IsoCell(41, 41), new IsoCell(42, 41) }, "", blocks: true);
            AddDecor(w, "south_car_3", "雪里的报废轿车", "prop_abandoned_car", 60.5f, 40.5f, new[] { new IsoCell(60, 40), new IsoCell(61, 40) }, "", blocks: true);
            AddDecor(w, "south_bench", "南街长椅", "prop_bench", 34.5f, 38f, new[] { new IsoCell(34, 38), new IsoCell(35, 38) }, "", blocks: true);
            AddDecor(w, "south_trashcan", "街边垃圾桶", "prop_trash_can", 36f, 37.5f, new[] { new IsoCell(36, 37) }, "", blocks: true);
            AddDecor(w, "south_snowbank_1", "积雪堆", "prop_snowbank_a", 2f, 46f, new[] { new IsoCell(2, 46) }, "", blocks: true);
            AddDecor(w, "south_snowbank_2", "积雪堆", "prop_snowbank_b", 24f, 46f, new[] { new IsoCell(24, 46) }, "", blocks: true);
            AddDecor(w, "south_snowbank_3", "积雪堆", "prop_snowbank_a", 46f, 47f, new[] { new IsoCell(46, 47) }, "", blocks: true);
            AddDecor(w, "south_snowbank_4", "积雪堆", "prop_snowbank_b", 66f, 47f, new[] { new IsoCell(66, 47) }, "", blocks: true);
            AddDecor(w, "south_tree_1", "枯树", "prop_bare_tree", 2.2f, 48f, new[] { new IsoCell(2, 48) }, "", blocks: true);
            AddDecor(w, "south_tree_2", "枯树", "prop_bare_tree", 46.2f, 46f, new[] { new IsoCell(46, 46) }, "", blocks: true);
            AddDecor(w, "south_tree_3", "枯树", "prop_bare_tree", 66f, 48.5f, new[] { new IsoCell(66, 49) }, "", blocks: true);
            AddPickup(w, "pickup_south_bottle", "废塑料瓶", "scrap_plastic_bottle", 30f, 48f, 1, "");
            AddPickup(w, "pickup_south_tin", "空易拉罐", "scrap_tin_can", 47f, 46.5f, 1, "");

            // A closed lot on the far south-west with a service fence.
            for (int x = 24; x <= 30; x += 2)
            {
                AddDecor(w, $"south_fence_{x}", "旧围挡", "prop_chain_fence", x + 0.5f, 49.5f, new[] { new IsoCell(x, 49), new IsoCell(x + 1, 49) }, "", blocks: true);
            }
            AddContainer(w, "south_lot_crate", "围挡里的货箱", "prop_crate_b", 27f, 47f, new[] { new IsoCell(27, 47) }, "",
                new[] { ("fuel_twig", 3), ("mat_cloth", 1), ("scrap_tin_can", 2) }, blocks: true);
        }

        // ------------------------------------------------------------------ shared building helper

        private static IsoBuilding AddRectBuilding(IsoWorld w, string id, string name, int minX, int minY, int maxX, int maxY,
            string roofArt, string wallNorth, string wallSouth, string wallWest, string wallEast,
            IsoTileKind floorKind, string floorA, string floorB,
            params (int X, int Y, string Art, bool Locked)[] doors)
        {
            var building = new IsoBuilding
            {
                Id = id,
                DisplayName = name,
                MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY,
                InteriorMinX = minX + 1, InteriorMinY = minY + 1, InteriorMaxX = maxX - 1, InteriorMaxY = maxY - 1,
                RoofArtKey = roofArt,
                HideRoofWhenInside = true,
                IsEnterable = true
            };
            w.AddBuilding(building);

            for (int y = minY + 1; y <= maxY - 1; y++)
            {
                for (int x = minX + 1; x <= maxX - 1; x++)
                {
                    w.SetInterior(x, y, floorKind, Hash(x, y) % 4 == 0 ? floorB : floorA, id);
                }
            }

            // Door thresholds are interior floor tiles with a door entity on them.
            for (int i = 0; i < doors.Length; i++)
            {
                w.SetInterior(doors[i].X, doors[i].Y, floorKind, floorA, id);
            }

            for (int x = minX; x <= maxX; x++)
            {
                if (!IsDoor(doors, x, minY)) Wall(w, x, minY, id, wallNorth, hideWhenInside: x == maxX);
                if (!IsDoor(doors, x, maxY)) Wall(w, x, maxY, id, wallSouth, hideWhenInside: true);
            }
            for (int y = minY; y <= maxY; y++)
            {
                if (!IsDoor(doors, minX, y)) Wall(w, minX, y, id, wallWest, hideWhenInside: y == maxY);
                if (!IsDoor(doors, maxX, y)) Wall(w, maxX, y, id, wallEast, hideWhenInside: true);
            }

            for (int i = 0; i < doors.Length; i++)
            {
                AddDoor(w, id + "_door_" + i, name + "的门", doors[i].Art, doors[i].X, doors[i].Y, id, doors[i].Locked, doors[i].Art);
            }
            return building;
        }

        private static bool IsDoor((int X, int Y, string Art, bool Locked)[] doors, int x, int y)
        {
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i].X == x && doors[i].Y == y) return true;
            }
            return false;
        }

        private static void AddRoofDecor(IsoWorld w, string buildingId, string id, string art, float x, float y)
        {
            var e = BaseEntity(w, id, "", art, x, y, IsoEntityKind.Decor, buildingId);
            e.BlocksMovement = false;
            e.CutawayWithBuilding = true;
            e.RoofMounted = true;
            var building = string.IsNullOrEmpty(buildingId) ? null : w.FindBuilding(buildingId);
            e.RoofHeight = building != null ? building.RoofLift : 2.25f;
            e.SortBias = 1;
            e.Cells.Add(new IsoCell((int)Math.Floor(x + 0.5f), (int)Math.Floor(y + 0.5f)));
            w.AddEntity(e);
        }

        // ------------------------------------------------------------------ street dressing

        private static void BuildStreetDressing(IsoWorld w)
        {
            // Road barricades where the avenue/boulevard meets the boundary walls.
            // The map rim walls block movement; the barricades are physical set dressing
            // placed just inside the walls, so they do not need to own collision cells.
            AddDecor(w, "road_barrier_w1", "封路路障", "prop_road_barrier", 2.5f, 20f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_w2", "封路路障", "prop_road_barrier", 2.5f, 21.5f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_w3", "封路路障", "prop_road_barrier", 2.5f, 40f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_w4", "封路路障", "prop_road_barrier", 2.5f, 41.5f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_e1", "封路路障", "prop_road_barrier", 65.5f, 20f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_e2", "封路路障", "prop_road_barrier", 65.5f, 21.5f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_e3", "封路路障", "prop_road_barrier", 65.5f, 40f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_e4", "封路路障", "prop_road_barrier", 65.5f, 41.5f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_n1", "封路路障", "prop_road_barrier", 27.5f, 2.5f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_n2", "封路路障", "prop_road_barrier", 49.5f, 2.5f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_s1", "封路路障", "prop_road_barrier", 27.5f, 49.5f, Array.Empty<IsoCell>(), "", blocks: false);
            AddDecor(w, "road_barrier_s2", "封路路障", "prop_road_barrier", 49.5f, 49.5f, Array.Empty<IsoCell>(), "", blocks: false);

            // Abandoned cars, lamps and street signs.
            AddDecor(w, "street_car_1", "雪里的报废轿车", "prop_abandoned_car", 14.5f, 20f, new[] { new IsoCell(14, 20), new IsoCell(15, 20) }, "", blocks: true);
            AddDecor(w, "street_car_2", "雪里的报废轿车", "prop_abandoned_car", 34.5f, 21f, new[] { new IsoCell(34, 21), new IsoCell(35, 21) }, "", blocks: true);

            AddDecor(w, "lamp_underpass", "路灯", "prop_streetlamp", 13f, 17.2f, new[] { new IsoCell(13, 17) }, "", blocks: true);
            AddDecor(w, "lamp_store", "路灯", "prop_streetlamp", 30.2f, 18f, new[] { new IsoCell(30, 18) }, "", blocks: true);
            AddDecor(w, "lamp_avenue", "路灯", "prop_streetlamp", 25f, 22f, new[] { new IsoCell(25, 22) }, "", blocks: true);
            AddDecor(w, "lamp_south", "路灯", "prop_streetlamp", 24f, 30f, new[] { new IsoCell(24, 30) }, "", blocks: true);
            AddDecor(w, "street_sign_1", "灰港大道路牌", "prop_street_sign", 24f, 17f, new[] { new IsoCell(24, 17) }, "", blocks: true);
            AddDecor(w, "street_sign_2", "桥洞街路牌", "prop_street_sign", 31f, 23f, new[] { new IsoCell(31, 23) }, "", blocks: true);

            // Snowbanks and trees around the north-west snowfield (outside the underpass wall).
            for (int x = 2; x <= 22; x += 3)
            {
                AddDecor(w, $"north_tree_{x}", "枯树", "prop_bare_tree", x, 3.2f, new[] { new IsoCell(x, 3) }, "", blocks: true);
            }
            AddDecor(w, "north_snowbank_a", "积雪堆", "prop_snowbank_a", 2f, 8f, new[] { new IsoCell(2, 8) }, "", blocks: true);
            AddDecor(w, "north_snowbank_b", "积雪堆", "prop_snowbank_b", 2f, 12f, new[] { new IsoCell(2, 12) }, "", blocks: true);
            AddDecor(w, "north_snowbank_c", "积雪堆", "prop_snowbank_b", 42f, 8f, new[] { new IsoCell(42, 8) }, "", blocks: true);
            AddDecor(w, "north_snowbank_d", "积雪堆", "prop_snowbank_a", 42f, 12f, new[] { new IsoCell(42, 12) }, "", blocks: true);
            AddDecor(w, "south_snowbank_a", "积雪堆", "prop_snowbank_a", 2f, 27f, new[] { new IsoCell(2, 27) }, "", blocks: true);
            AddDecor(w, "south_snowbank_b", "积雪堆", "prop_snowbank_b", 2f, 34f, new[] { new IsoCell(2, 34) }, "", blocks: true);
        }

        // ------------------------------------------------------------------ helpers

        private static void Wall(IsoWorld w, int x, int y, string buildingId, string art, bool hideWhenInside)
        {
            w.SetWall(x, y, buildingId, art, hideWhenInside);
        }

        private static IsoEntity BaseEntity(IsoWorld w, string id, string name, string art, float x, float y, IsoEntityKind kind, string buildingId)
        {
            return new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                X = x,
                Y = y,
                Kind = kind,
                BuildingId = buildingId ?? string.Empty
            };
        }

        private static void AddDecor(IsoWorld w, string id, string name, string art, float x, float y, IsoCell[] cells, string buildingId, bool blocks, int sortBias = 0, bool cutaway = false)
        {
            var e = BaseEntity(w, id, name, art, x, y, IsoEntityKind.Decor, buildingId);
            e.BlocksMovement = blocks;
            if (blocks)
            {
                for (int i = 0; i < cells.Length; i++) e.Cells.Add(cells[i]);
            }
            e.SortBias = sortBias;
            e.CutawayWithBuilding = cutaway;
            if (cells.Length > 0)
            {
                e.Cells.Clear();
                if (blocks) for (int i = 0; i < cells.Length; i++) e.Cells.Add(cells[i]);
                else if (cells.Length == 1) e.Cells.Add(cells[0]);
            }
            if (e.Cells.Count == 0)
            {
                e.Cells.Add(new IsoCell((int)Math.Floor(x + 0.5f), (int)Math.Floor(y + 0.5f)));
            }
            w.AddEntity(e);
        }

        private static void AddDoor(IsoWorld w, string id, string name, string art, int x, int y, string buildingId, bool locked, string soundKey)
        {
            var e = BaseEntity(w, id, name, art, x, y, IsoEntityKind.Door, buildingId);
            e.BlocksMovement = true;
            e.Cells.Add(new IsoCell(x, y));
            e.Door = new IsoDoorState
            {
                IsOpen = false,
                IsLocked = locked,
                Breakable = locked,
                SoundOpen = "door_open",
                SoundClose = "door_close",
                SoundLocked = "door_locked"
            };
            e.CutawayWithBuilding = !string.IsNullOrEmpty(buildingId);
            w.AddEntity(e);
        }

        private static void AddContainer(IsoWorld w, string id, string name, string art, float x, float y, IsoCell[] cells, string buildingId, (string id, int count)[] items, bool blocks = true)
        {
            var e = BaseEntity(w, id, name, art, x, y, IsoEntityKind.Container, buildingId);
            e.BlocksMovement = blocks;
            for (int i = 0; i < cells.Length; i++) e.Cells.Add(cells[i]);
            e.Container = new IsoContainerState { Capacity = 16 };
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].count > 0) e.Container.Items.Add(new IsoItemStack(items[i].id, items[i].count));
            }
            // Containers live inside rooms; they stay visible when the roof/walls cut away.
            e.CutawayWithBuilding = false;
            w.AddEntity(e);
        }

        private static void AddStove(IsoWorld w, string id, string name, string art, float x, float y, string buildingId, float fuelMinutes, bool initiallyLit)
        {
            var e = BaseEntity(w, id, name, art, x, y, IsoEntityKind.Stove, buildingId);
            e.BlocksMovement = true;
            e.Cells.Add(new IsoCell((int)Math.Floor(x + 0.5f), (int)Math.Floor(y + 0.5f)));
            e.Stove = new IsoStoveState
            {
                FuelMinutes = fuelMinutes,
                IsLit = initiallyLit,
                LastFuelHeatBonusC = 22f
            };
            w.AddEntity(e);
        }

        private static void AddBed(IsoWorld w, string id, string name, string art, float x, float y, IsoCell[] cells, string buildingId)
        {
            var e = BaseEntity(w, id, name, art, x, y, IsoEntityKind.Bed, buildingId);
            e.BlocksMovement = false;
            for (int i = 0; i < cells.Length; i++) e.Cells.Add(cells[i]);
            e.Bed = new IsoBedState();
            w.AddEntity(e);
        }

        private static void AddPickup(IsoWorld w, string id, string name, string itemId, float x, float y, int count, string buildingId)
        {
            var e = BaseEntity(w, id, name, "pickup", x, y, IsoEntityKind.Pickup, buildingId);
            e.BlocksMovement = false;
            e.Cells.Add(new IsoCell((int)Math.Floor(x + 0.5f), (int)Math.Floor(y + 0.5f)));
            e.Pickup = new IsoPickupState { ItemId = itemId, Count = count };
            w.AddEntity(e);
        }

        private static void AddNpc(IsoWorld w, string id, string name, string art, float x, float y, IsoCell cell, string[] lines, bool canTrade)
        {
            var e = BaseEntity(w, id, name, art, x, y, IsoEntityKind.Npc, "");
            e.BlocksMovement = true;
            e.Cells.Add(cell);
            e.Npc = new IsoNpcState
            {
                NpcId = id,
                PortraitKey = "portrait_laozhou",
                Lines = lines,
                CanTrade = canTrade
            };
            w.AddEntity(e);
        }

        private static void AddDog(IsoWorld w, string id, string name, string art, float x, float y, IsoCell cell)
        {
            var e = BaseEntity(w, id, name, art, x, y, IsoEntityKind.Dog, "");
            e.BlocksMovement = false;
            e.Cells.Add(cell);
            e.Dog = new IsoDogState
            {
                DogId = id,
                Lines = new[]
                {
                    "一条瘦得能看见肋骨的土狗，脖子上还挂着半截褪色的红绳。",
                    "它盯着你手里的东西，尾巴压得很低。"
                }
            };
            w.AddEntity(e);
        }

        private static int Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return h & 0x7fffffff;
            }
        }
    }
}


