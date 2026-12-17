using System;

namespace ConcreteWinter.Iso.Core.WorldGen
{
    /// <summary>
    /// Builds Grayport's macro 320x240 street grid, winding northern woodland dirt trails,
    /// old wooden river pier, half-collapsed cross-river bridge, streetlamps and signposts.
    /// </summary>
    public static class RoadNetworkBuilder
    {
        public const int NorthRingY = 54;   // y = 54..57
        public const int CentralBlvdY = 114; // y = 114..117
        public const int SouthRiverAveY = 172; // y = 172..175

        public const int WestAveX = 76;     // x = 76..79
        public const int CentralAveX = 152; // x = 152..155
        public const int EastAveX = 224;    // x = 224..227

        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            // 1. Three major East-West Boulevards (run the full 448-wide map)
            PaintHorizontalRoad(w, 4, w.Width - 5, NorthRingY);
            PaintHorizontalRoad(w, 4, w.Width - 5, CentralBlvdY);
            PaintHorizontalRoad(w, 4, w.Width - 5, SouthRiverAveY);

            // 2. North-South Avenues. The two eastern ones only exist in the expanded
            //    industrial strip, which is what gives that district its own block rhythm.
            PaintVerticalRoad(w, WestAveX, 52, 184);
            PaintVerticalRoad(w, CentralAveX, 52, 184);
            PaintVerticalRoad(w, EastAveX, 52, 300);
            PaintVerticalRoad(w, 296, 52, 300);
            PaintVerticalRoad(w, 368, 52, 300);

            // 3. Organic winding North Forest dirt trails (connecting city ring road to forest clearings)
            PaintWindingTrailY(w, startX: 98, startY: 51, endY: 12, phase: 0.4, amp: 8.0);
            PaintWindingTrailY(w, startX: 192, startY: 51, endY: 14, phase: 1.9, amp: 9.0);
            PaintWindingTrailX(w, startX: 60, endX: 254, baseY: 25, phase: 0.7, amp: 4.5);

            // 4. Old Wooden Pier jutting onto the curving frozen river (x = 136..140)
            int pierStart = WorldTerrainGenerator.GetRiverShoreY(138) - 2;
            int pierEnd = Math.Min(w.Height - 10, pierStart + 18);
            for (int y = pierStart; y <= pierEnd; y++)
            {
                for (int x = 136; x <= 140; x++)
                {
                    w.SetGround(x, y, IsoTileKind.Sidewalk, "tile_wood_deck");
                }
            }
            // Pier wooden posts (non-blocking at edge or side)
            for (int y = pierStart + 2; y <= pierEnd; y += 5)
            {
                IsoWorldGenContext.AddDecor(w, ctx.NextId("pier_post_l"), "旧码头木桩", "prop_tree_stump", 135f, y, new[] { new IsoCell(135, y) }, blocks: true);
                IsoWorldGenContext.AddDecor(w, ctx.NextId("pier_post_r"), "旧码头木桩", "prop_tree_stump", 141f, y, new[] { new IsoCell(141, y) }, blocks: true);
            }
            ctx.AddLandmark("lm_old_pier", "旧木码头栈桥", 138f, pierStart + 8, IsoLandmarkKind.Nature, 1);

            // 5. Half-Collapsed Cross-River Old Bridge (x = 62..67)
            int bridgeStart = WorldTerrainGenerator.GetRiverShoreY(64) - 4;
            int bridgeEnd = Math.Min(w.Height - 12, bridgeStart + 20);
            for (int y = bridgeStart; y <= bridgeEnd; y++)
            {
                for (int x = 62; x <= 67; x++)
                {
                    if (y >= bridgeEnd - 2 && (x == 62 || x == 67)) continue; // jagged broken deck
                    w.SetGround(x, y, IsoTileKind.Road, (x + y) % 3 == 0 ? "tile_road_c" : "tile_road_b");
                }
            }
            IsoWorldGenContext.AddDecor(w, ctx.NextId("bridge_barrier_1"), "断桥警戒栏", "prop_road_barrier", 63f, bridgeEnd - 1, new[] { new IsoCell(63, bridgeEnd - 1) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, ctx.NextId("bridge_barrier_2"), "断桥警戒栏", "prop_road_barrier", 66f, bridgeEnd - 1, new[] { new IsoCell(66, bridgeEnd - 1) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, ctx.NextId("bridge_car"), "断桥废弃轿车", "prop_abandoned_car", 64.5f, bridgeStart + 8, new[] { new IsoCell(64, bridgeStart + 8), new IsoCell(65, bridgeStart + 8) }, blocks: true);
            ctx.AddLandmark("lm_broken_bridge", "封冻断桥", 64f, bridgeStart + 9, IsoLandmarkKind.Nature, 1);

            // 6. Streetlamps & zone signposts along main boulevards
            int[] lampXs = { 24, 52, 92, 124, 146, 168, 198, 236, 262, 294, 322, 348, 396, 424 };
            foreach (int lx in lampXs)
            {
                PlaceLampIfClear(ctx, lx, CentralBlvdY - 2);
                PlaceLampIfClear(ctx, lx, NorthRingY + 5);
                PlaceLampIfClear(ctx, lx, SouthRiverAveY - 2);
            }

            // Major intersection signposts
            IsoWorldGenContext.AddDecor(w, ctx.NextId("sign_west_hub"), "西区路牌", "prop_zone_signpost", WestAveX - 2, CentralBlvdY - 2, new[] { new IsoCell(WestAveX - 2, CentralBlvdY - 2) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, ctx.NextId("sign_central"), "灰港商业街路牌", "prop_zone_signpost", CentralAveX - 2, CentralBlvdY - 2, new[] { new IsoCell(CentralAveX - 2, CentralBlvdY - 2) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, ctx.NextId("sign_east"), "东郊废墟路牌", "prop_zone_signpost", EastAveX - 2, CentralBlvdY - 2, new[] { new IsoCell(EastAveX - 2, CentralBlvdY - 2) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, ctx.NextId("sign_park"), "星海游乐场路牌", "prop_zone_signpost", EastAveX + 5, SouthRiverAveY + 5, new[] { new IsoCell(EastAveX + 5, SouthRiverAveY + 5) }, blocks: true);

            // 6b. Sight breakers on the boulevards. A dead-straight 4-lane road lets the
            //     player see three districts away; a derelict wagon / barricade line parked
            //     across two of the four lanes cuts the sightline while leaving a walkable gap.
            AddStreetBlockage(ctx, 92, CentralBlvdY, 2);
            AddStreetBlockage(ctx, 178, SouthRiverAveY, 2);
            AddStreetBlockage(ctx, 120, NorthRingY, 1);
            AddStreetBlockage(ctx, 40, CentralBlvdY, 1);
            AddStreetBlockage(ctx, 336, NorthRingY, 2);
            AddStreetBlockage(ctx, 336, CentralBlvdY, 1);

            // District connectivity waypoints (guaranteed walkable centers of all 6 districts)
            ctx.Bundle.DistrictWaypoints["west_hub"] = new IsoCell(40, CentralBlvdY + 1);
            ctx.Bundle.DistrictWaypoints["nw_residential"] = new IsoCell(116, NorthRingY + 1);
            ctx.Bundle.DistrictWaypoints["central_commercial"] = new IsoCell(CentralAveX + 1, CentralBlvdY + 1);
            ctx.Bundle.DistrictWaypoints["east_ruins"] = new IsoCell(250, CentralBlvdY + 1);
            ctx.Bundle.DistrictWaypoints["se_park"] = new IsoCell(252, SouthRiverAveY + 1);
            ctx.Bundle.DistrictWaypoints["north_forest"] = new IsoCell(140, 26);
            ctx.Bundle.DistrictWaypoints["south_river"] = new IsoCell(138, pierStart - 1);
            ctx.Bundle.DistrictWaypoints["east_industrial"] = new IsoCell(336, CentralBlvdY + 1);
            ctx.Bundle.DistrictWaypoints["south_ferry"] = new IsoCell(188, 286);
        }

        /// <summary>
        /// Parks a derelict long wagon plus a barricade across `lanes` lanes of a 4-lane
        /// boulevard, always leaving at least two lanes walkable so it is a sight break and
        /// not a wall.
        /// </summary>
        private static void AddStreetBlockage(IsoWorldGenContext ctx, int x, int roadY, int lanes)
        {
            var w = ctx.Ground;
            int blocked = Math.Min(lanes, 2);
            for (int k = 0; k < blocked; k++)
            {
                int y = roadY + 1 + k;
                if (!w.InBounds(x, y)) return;
                var c0 = new IsoCell(x, y);
                var c1 = new IsoCell(x + 1, y);
                if (ctx.ReservedClearCells.Contains(c0) || ctx.ReservedClearCells.Contains(c1)) continue;
                if (!w.IsFootprintCellFree(c0) || !w.IsFootprintCellFree(c1)) continue;
                string art = k == 0 ? "prop_rail_car" : "prop_abandoned_car";
                string label = k == 0 ? "横在街心的报废车厢" : "堵住半条道的破轿车";
                IsoWorldGenContext.AddDecor(w, ctx.NextId("street_block"), label, art, x + 0.5f, y,
                    new[] { c0, c1 }, blocks: true);
            }
            // barricade line ahead of the wreck, still leaving the far lanes open
            var bx = new IsoCell(x + 3, roadY + 1);
            if (w.IsFootprintCellFree(bx) && !ctx.ReservedClearCells.Contains(bx))
            {
                IsoWorldGenContext.AddDecor(w, ctx.NextId("street_barrier"), "封路围挡", "prop_road_barrier",
                    x + 3, roadY + 1, new[] { bx }, blocks: true);
            }
        }

        private static void PlaceLampIfClear(IsoWorldGenContext ctx, int x, int y)
        {
            var w = ctx.Ground;
            if (!w.InBounds(x, y)) return;
            var cell = new IsoCell(x, y);
            if (ctx.ReservedClearCells.Contains(cell)) return;
            if (!w.IsFootprintCellFree(cell)) return;
            IsoWorldGenContext.AddDecor(w, ctx.NextId("lamp"), "街头路灯", "prop_streetlamp", x, y, new[] { cell }, blocks: true);
        }

        private static void PaintHorizontalRoad(IsoWorld w, int x0, int x1, int roadY)
        {
            for (int x = x0; x <= x1; x++)
            {
                if (!w.InBounds(x, roadY)) continue;
                for (int dy = 0; dy < 4; dy++)
                {
                    int y = roadY + dy;
                    if (!w.InBounds(x, y)) continue;
                    string art = (IsoWorldGenContext.Hash(x, y, 7) % 5 == 0)
                        ? "tile_road_c"
                        : ((x + y) % 2 == 0 ? "tile_road_a" : "tile_road_b");
                    w.SetGround(x, y, IsoTileKind.Road, art);
                }
                PaintSidewalkTile(w, x, roadY - 2);
                PaintSidewalkTile(w, x, roadY - 1);
                PaintSidewalkTile(w, x, roadY + 4);
                PaintSidewalkTile(w, x, roadY + 5);
            }
        }

        private static void PaintVerticalRoad(IsoWorld w, int roadX, int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int dx = 0; dx < 4; dx++)
                {
                    int x = roadX + dx;
                    if (!w.InBounds(x, y)) continue;
                    string art = (IsoWorldGenContext.Hash(x, y, 13) % 5 == 0)
                        ? "tile_road_c"
                        : ((x + y) % 2 == 0 ? "tile_road_a" : "tile_road_b");
                    w.SetGround(x, y, IsoTileKind.Road, art);
                }
                PaintSidewalkTile(w, roadX - 2, y);
                PaintSidewalkTile(w, roadX - 1, y);
                PaintSidewalkTile(w, roadX + 4, y);
                PaintSidewalkTile(w, roadX + 5, y);
            }
        }

        private static void PaintSidewalkTile(IsoWorld w, int x, int y)
        {
            if (!w.InBounds(x, y)) return;
            var tile = w.GetTile(x, y);
            if (tile.Kind == IsoTileKind.Road || tile.IsWall || tile.Kind == IsoTileKind.Void) return;
            w.SetGround(x, y, IsoTileKind.Sidewalk, (IsoWorldGenContext.Hash(x, y, 19) % 3 == 0) ? "tile_sidewalk_b" : "tile_sidewalk_a");
        }

        private static void PaintWindingTrailY(IsoWorld w, int startX, int startY, int endY, double phase, double amp)
        {
            int step = endY < startY ? -1 : 1;
            for (int y = startY; y != endY + step; y += step)
            {
                int cx = startX + (int)Math.Round(Math.Sin(y * 0.14 + phase) * amp);
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx;
                    if (!w.InBounds(x, y)) continue;
                    if (w.GetTile(x, y).Kind == IsoTileKind.Void) continue;
                    w.SetGround(x, y, IsoTileKind.SnowDirt, "tile_snow_dirt");
                }
            }
        }

        private static void PaintWindingTrailX(IsoWorld w, int startX, int endX, int baseY, double phase, double amp)
        {
            for (int x = startX; x <= endX; x++)
            {
                int cy = baseY + (int)Math.Round(Math.Sin(x * 0.055 + phase) * amp);
                for (int dy = -1; dy <= 1; dy++)
                {
                    int y = cy + dy;
                    if (!w.InBounds(x, y)) continue;
                    if (w.GetTile(x, y).Kind == IsoTileKind.Void) continue;
                    w.SetGround(x, y, IsoTileKind.SnowDirt, "tile_snow_dirt");
                }
            }
        }
    }
}
