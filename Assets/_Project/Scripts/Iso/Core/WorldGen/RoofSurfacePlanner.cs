using System;
using System.Collections.Generic;

namespace ConcreteWinter.Iso.Core.WorldGen
{
    /// <summary>
    /// Roof composition: per-cell variants instead of one sprite tiled over the whole
    /// footprint, a parapet/eave rim on the footprint border, and a program-weighted
    /// clutter quota on the inner roof.
    /// </summary>
    public static class RoofSurfacePlanner
    {
        /// <summary>"tile_roof_home" -> "home".</summary>
        public static string FamilyOf(string roofArtKey)
        {
            string key = roofArtKey ?? string.Empty;
            const string prefix = "tile_roof_";
            if (key.StartsWith(prefix, StringComparison.Ordinal))
            {
                key = key.Substring(prefix.Length);
                int underscore = key.IndexOf('_');
                if (underscore > 0) key = key.Substring(0, underscore);
            }
            return string.IsNullOrEmpty(key) ? "snow" : key;
        }

        public static bool IsPerimeter(IsoBuilding b, int x, int y)
        {
            if (b.Footprint != null) return b.Footprint.IsBoundary(x, y);
            return x == b.MinX || x == b.MaxX || y == b.MinY || y == b.MaxY;
        }

        /// <summary>Roof plane only covers the footprint (a carved notch stays open sky).</summary>
        public static bool HasRoofAt(IsoBuilding b, int x, int y)
        {
            if (b.Footprint == null) return true;
            return b.Footprint.Contains(x, y);
        }

        /// <summary>Parapet / eave trim key for the footprint border cells.</summary>
        public static string EdgeKey(string roofArtKey)
        {
            return "tile_roof_edge_" + FamilyOf(roofArtKey);
        }

        /// <summary>Second-phase variant for an interior roof cell (falls back to the base key).</summary>
        public static string VariantKey(string roofArtKey, int x, int y, int seed)
        {
            int h = IsoWorldGenContext.Hash(x, y, seed + 4211);
            if ((h & 3) == 0)
            {
                string family = FamilyOf(roofArtKey);
                return "tile_roof_" + family + "_b";
            }
            return roofArtKey;
        }

        /// <summary>
        /// Sparse roof clutter. Quota scales with roof area, positions are deterministic per
        /// building, and the inner margin keeps every piece clear of the parapet rim.
        /// </summary>
        public static void AddClutter(IsoWorldGenContext ctx, IsoWorld world, IsoBuilding building, string program)
        {
            if (world == null || building == null) return;
            if (!building.HideRoofWhenInside) return; // boxcars / open ruins: no roof plane to dress

            int width = building.MaxX - building.MinX + 1;
            int height = building.MaxY - building.MinY + 1;
            if (width < 4 || height < 4) return;

            int area = width * height;
            int quota = Math.Max(1, Math.Min(5, area / 55));
            var pool = PoolFor(program);
            var used = new HashSet<IsoCell>();
            int seed = IsoWorldGenContext.Hash(building.MinX, building.MinY, 5309);

            int placed = 0;
            for (int attempt = 0; attempt < quota * 12 && placed < quota; attempt++)
            {
                int hx = IsoWorldGenContext.Hash(building.MinX + attempt, building.MinY + attempt * 3, seed);
                int px = building.MinX + 2 + hx % Math.Max(1, width - 4);
                int py = building.MinY + 2 + (hx >> 8) % Math.Max(1, height - 4);
                if (px <= building.MinX + 1 || px >= building.MaxX - 1) continue;
                if (py <= building.MinY + 1 || py >= building.MaxY - 1) continue;
                if (building.Footprint != null && !building.Footprint.Contains(px, py)) continue;

                var cell = new IsoCell(px, py);
                if (used.Contains(cell)) continue;
                used.Add(cell);

                string art = pool[(hx >> 4) % pool.Length];
                IsoWorldGenContext.AddRoofDecor(world, building.Id, $"{building.Id}_roof_{placed}", art, px, py);
                placed++;
            }
        }

        private static string[] PoolFor(string program)
        {
            switch ((program ?? string.Empty).ToLowerInvariant())
            {
                case "residence":
                case "shelter":
                    return new[] { "prop_roof_watertank", "prop_roof_chimney", "prop_skylight", "prop_roof_vent" };
                case "store":
                case "mall":
                case "bank":
                case "pharmacy":
                case "bakery":
                    return new[] { "prop_roof_ac", "prop_roof_vent", "prop_skylight", "prop_roof_watertank" };
                case "industrial":
                case "ruin":
                case "zoo":
                    return new[] { "prop_roof_vent", "prop_roof_chimney", "prop_roof_ac", "prop_roof_watertank" };
                default:
                    return new[] { "prop_roof_vent", "prop_roof_ac", "prop_roof_chimney" };
            }
        }
    }
}
