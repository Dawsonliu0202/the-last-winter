using System;

namespace ConcreteWinter.Iso.Core.WorldGen
{
    /// <summary>
    /// Paints the 320x240 Grayport natural base terrain:
    /// - North woodland clearings and organic noise-curved forest slopes
    /// - Urban winter snow plateau
    /// - South naturally curving frozen Grayport river shoreline, shoals and wide river ice
    /// - Perimeter framing (natural trees, berms, fences, river expanse) so the camera never hits raw void
    /// </summary>
    public static class WorldTerrainGenerator
    {
        /// <summary>
        /// Organic curving river shoreline Y coordinate for any column X in [0..319].
        /// Undulates smoothly across the south edge and sweeps further south beneath the
        /// SE Starlight Amusement Park peninsula.
        /// </summary>
        public static int GetRiverShoreY(int x)
        {
            double fx = x;
            // Base gentle river meander
            double wave = 7.0 * Math.Sin(fx * 0.032 + 0.5)
                        + 4.5 * Math.Cos(fx * 0.071 - 0.8)
                        + 2.2 * Math.Sin(fx * 0.145 + 1.3);
            double baseY = 252.0 + wave;

            // Smooth S-curve transition pushing shore south around SE Amusement Park (x > 218)
            if (x > 300)
            {
                double t = Math.Max(0.0, Math.Min(1.0, (x - 300.0) / 34.0));
                double smooth = t * t * (3.0 - 2.0 * t);
                baseY += smooth * 30.0;
            }
            return (int)Math.Round(Math.Max(238.0, Math.Min(292.0, baseY)));
        }

        /// <summary>Organic north woodland southern tree-line curve around y = 42..50.</summary>
        public static int GetForestSouthY(int x)
        {
            double fx = x;
            double wave = 3.8 * Math.Sin(fx * 0.045 + 0.9) + 2.2 * Math.Cos(fx * 0.095 - 0.4);
            return (int)Math.Round(Math.Max(39.0, Math.Min(49.0, 44.0 + wave)));
        }

        public static void Generate(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;
            int width = w.Width;
            int height = w.Height;

            // 1. Base snow & organic snow-dirt patches across the 320x240 grid
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int h = IsoWorldGenContext.Hash(x, y, 11);
                    string snowArt = (h % 3) switch
                    {
                        0 => "tile_snow_a",
                        1 => "tile_snow_b",
                        _ => "tile_snow_c"
                    };
                    w.SetGround(x, y, IsoTileKind.Snow, snowArt);
                }
            }

            // 2. North Forest natural ground modulation (y = 0..50)
            for (int x = 0; x < width; x++)
            {
                int forestEdge = GetForestSouthY(x);
                for (int y = 0; y < forestEdge; y++)
                {
                    double patch = Math.Sin(x * 0.09 + y * 0.11) + Math.Cos(x * 0.05 - y * 0.08);
                    if (patch > 0.72 && (IsoWorldGenContext.Hash(x, y, 23) % 3 != 0))
                    {
                        w.SetGround(x, y, IsoTileKind.SnowDirt, "tile_snow_dirt");
                    }
                }
            }

            // 3. South Curving Grayport River, embankment & frozen shoals
            for (int x = 0; x < width; x++)
            {
                int shoreY = GetRiverShoreY(x);
                // Embankment slope / snow-dirt bank just north of water
                for (int y = Math.Max(shoreY - 5, 230); y < shoreY; y++)
                {
                    if (y == shoreY - 3 || y == shoreY - 2)
                    {
                        // Stone riverfront embankment promenade (west & central)
                        if (x >= 8 && x <= width - 8)
                        {
                            w.SetGround(x, y, IsoTileKind.Sidewalk, (x + y) % 3 == 0 ? "tile_sidewalk_b" : "tile_sidewalk_a");
                        }
                        else
                        {
                            w.SetGround(x, y, IsoTileKind.SnowDirt, "tile_snow_dirt");
                        }
                    }
                    else
                    {
                        w.SetGround(x, y, IsoTileKind.SnowDirt, (IsoWorldGenContext.Hash(x, y, 37) % 2 == 0) ? "tile_snow_dirt" : "tile_snow_c");
                    }
                }

                // Frozen river ice sheet from curving shoreline down to southern map edge
                for (int y = shoreY; y < height; y++)
                {
                    w.SetGround(x, y, IsoTileKind.Ice, "tile_ice");
                }
            }

            // 4. Natural perimeter framing (blocking edges so player stays inside while edges look natural)
            // North edge: earthen snow slope + chain fence + dense dead trees
            for (int x = 0; x < width; x++)
            {
                w.SetGround(x, 0, IsoTileKind.Void, "tile_snow_a");
                w.SetGround(x, 1, IsoTileKind.Void, "tile_snow_b");
                if (x >= 3 && x < width - 3 && x % 4 == 0)
                {
                    IsoWorldGenContext.AddDecor(w, ctx.NextId("edge_n_tree"), "北郊防风林",
                        (x % 8 == 0) ? "prop_dead_tree" : "prop_bare_tree",
                        x, 2.2f, new[] { new IsoCell(x, 2) }, blocks: true);
                }
                if (x >= 4 && x < width - 4 && x % 6 == 2)
                {
                    IsoWorldGenContext.AddDecor(w, ctx.NextId("edge_n_snow"), "积雪土坡",
                        (x % 12 == 2) ? "prop_snowbank_a" : "prop_snowbank_b",
                        x, 3.0f, new[] { new IsoCell(x, 3) }, blocks: true);
                }
            }

            // West & East borders: outer city walls above river shoreline, natural open ice on river
            for (int y = 2; y < height; y++)
            {
                int westShore = GetRiverShoreY(1);
                int eastShore = GetRiverShoreY(width - 2);

                if (y < westShore)
                {
                    IsoWorldGenContext.SetWall(w, 0, y, string.Empty, (y % 2 == 0) ? "wall_base_concrete_a" : "wall_base_concrete_b", hideWhenInside: false);
                    IsoWorldGenContext.SetWall(w, 1, y, string.Empty, (y % 3 == 0) ? "wall_base_brick_a" : "wall_base_concrete_a", hideWhenInside: false);
                }
                else
                {
                    w.SetGround(0, y, IsoTileKind.Void, "tile_ice");
                    w.SetGround(1, y, IsoTileKind.Void, "tile_ice");
                }

                if (y < eastShore)
                {
                    IsoWorldGenContext.SetWall(w, width - 1, y, string.Empty, (y % 2 == 0) ? "wall_base_concrete_b" : "wall_base_concrete_a", hideWhenInside: false);
                    IsoWorldGenContext.SetWall(w, width - 2, y, string.Empty, (y % 3 == 0) ? "wall_base_brick_b" : "wall_base_concrete_b", hideWhenInside: false);
                }
                else
                {
                    w.SetGround(width - 1, y, IsoTileKind.Void, "tile_ice");
                    w.SetGround(width - 2, y, IsoTileKind.Void, "tile_ice");
                }
            }

            // South edge: unwalkable far-river ice line (keeps wide ice visual with zero ugly concrete wall!)
            for (int x = 0; x < width; x++)
            {
                w.SetGround(x, height - 1, IsoTileKind.Void, "tile_ice");
                w.SetGround(x, height - 2, IsoTileKind.Void, "tile_ice");
                if (x >= 6 && x < width - 6 && x % 11 == 0)
                {
                    IsoWorldGenContext.AddDecor(w, ctx.NextId("edge_s_ice"), "河心冰脊",
                        "prop_snowbank_a", x, height - 3, new[] { new IsoCell(x, height - 3) }, blocks: true);
                }
            }

            // Register macro district areas & top-level map landmarks (MinZoomTier = 0)
            ctx.AddArea(w, "north_forest", "北郊枯树林", 2, 2, width - 3, 50);
            ctx.AddArea(w, "riverbank", "南岸灰港冻河", 2, 232, width - 3, height - 3);

            ctx.AddLandmark("dist_north_forest", "北郊 · 枯树林坡地", 156f, 22f, IsoLandmarkKind.District, 0);
            ctx.AddLandmark("dist_west_hub", "西区 · 高架桥与老铁路", 40f, 118f, IsoLandmarkKind.District, 0);
            ctx.AddLandmark("dist_nw_res", "西北区 · 老居民楼群", 132f, 72f, IsoLandmarkKind.District, 0);
            ctx.AddLandmark("dist_central", "中区 · 灰港老商业街", 154f, 128f, IsoLandmarkKind.District, 0);
            ctx.AddLandmark("dist_east_ruins", "东区 · 烂尾楼与旧商场", 270f, 118f, IsoLandmarkKind.District, 0);
            ctx.AddLandmark("dist_se_park", "东南区 · 游乐场与旧兽舍", 270f, 198f, IsoLandmarkKind.District, 0);
            ctx.AddLandmark("dist_south_river", "南岸 · 灰港冻河滩涂", 118f, 204f, IsoLandmarkKind.District, 0);
        }
    }
}
