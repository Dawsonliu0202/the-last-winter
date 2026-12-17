using System;
using System.Collections.Generic;

namespace ConcreteWinter.Iso.Core.WorldGen
{
    /// <summary>Wall surface material family. One family = one generated base-wall set.</summary>
    public enum WallMaterial
    {
        Concrete = 0,
        Brick = 1,
        Plaster = 2,
        Siding = 3,
        Tile = 4,
        Rust = 5
    }

    /// <summary>One perimeter wall cell plus the cut-away flag of the face it belongs to.</summary>
    public readonly struct FacadeCell
    {
        public readonly int X;
        public readonly int Y;
        public readonly bool HideWhenInside;

        public FacadeCell(int x, int y, bool hideWhenInside)
        {
            X = x;
            Y = y;
            HideWhenInside = hideWhenInside;
        }
    }

    /// <summary>
    /// Turns one "building material" decision into a composed facade instead of copying a
    /// complete facade sprite into every cell.
    ///
    /// Layer 1 (base):   wall_base_&lt;family&gt;_&lt;a|b&gt;  - plain surface, hash-varied.
    /// Layer 2 (detail): wall_det_&lt;kind&gt;             - sparse overlay, rhythm-gated,
    ///                                                  minimum 3 cells between same kind.
    /// Layer 3 (identity): handled by <see cref="FacadeKitCatalog"/> at the entrance only.
    ///
    /// Interior partitions never use exterior assets: they resolve to wall_int_&lt;family&gt;
    /// (no snow cap, cut-section top, wall-foot contact shadow).
    /// </summary>
    public static class FacadeSurfacePlanner
    {
        public const string BasePrefix = "wall_base_";
        public const string DetailPrefix = "wall_det_";
        public const string InteriorPrefix = "wall_int_";
        public const string SignPrefix = "wall_det_sign_";

        private const int SameDetailGap = 3;

        public enum DetailKind
        {
            None = 0,
            WindowLit = 1,
            WindowCold = 2,
            WindowBoard = 3,
            Shutter = 4,
            Crack = 5,
            Stain = 6,
            Pipe = 7,
            Vent = 8,
            Cornice = 9,
            Graffiti = 10
        }

        private const int DetailKindCount = 11;

        // ---------------------------------------------------------------- material mapping

        /// <summary>
        /// Maps the legacy whole-facade asset key (what the district builders still pass as
        /// RearWallArt / FrontWallArt) onto a material family.
        /// </summary>
        public static WallMaterial ResolveMaterial(string legacyArtKey)
        {
            string key = legacyArtKey ?? string.Empty;
            if (key.StartsWith(BasePrefix, StringComparison.Ordinal))
            {
                key = key.Substring(BasePrefix.Length);
            }
            if (key.Contains("brick")) return WallMaterial.Brick;
            if (key.Contains("concrete")) return WallMaterial.Concrete;
            if (key.Contains("plaster")) return WallMaterial.Plaster;
            if (key.Contains("siding") || key.Contains("home")) return WallMaterial.Siding;
            if (key.Contains("store") || key.Contains("tile")) return WallMaterial.Tile;
            if (key.Contains("rust") || key.Contains("metal") || key.Contains("iron")) return WallMaterial.Rust;
            return WallMaterial.Plaster;
        }

        public static string BaseArt(WallMaterial material, int variant)
        {
            string family;
            switch (material)
            {
                case WallMaterial.Brick: family = "brick"; break;
                case WallMaterial.Concrete: family = "concrete"; break;
                case WallMaterial.Siding: family = "siding"; break;
                case WallMaterial.Tile: family = "tile"; break;
                case WallMaterial.Rust: family = "rust"; break;
                default: family = "plaster"; break;
            }
            return BasePrefix + family + ((variant & 1) == 0 ? "_a" : "_b");
        }

        public static string DetailArt(DetailKind kind)
        {
            switch (kind)
            {
                case DetailKind.WindowLit: return DetailPrefix + "window_lit";
                case DetailKind.WindowCold: return DetailPrefix + "window_cold";
                case DetailKind.WindowBoard: return DetailPrefix + "window_board";
                case DetailKind.Shutter: return DetailPrefix + "shutter";
                case DetailKind.Crack: return DetailPrefix + "crack";
                case DetailKind.Stain: return DetailPrefix + "stain";
                case DetailKind.Pipe: return DetailPrefix + "pipe";
                case DetailKind.Vent: return DetailPrefix + "vent";
                case DetailKind.Cornice: return DetailPrefix + "cornice";
                case DetailKind.Graffiti: return DetailPrefix + "graffiti";
                default: return string.Empty;
            }
        }

        /// <summary>Interior / cut-section wall family for a building program.</summary>
        public static string InteriorArt(string program, string requestedLegacyKey = "", int variantSeed = 0)
        {
            if (!string.IsNullOrEmpty(requestedLegacyKey) &&
                requestedLegacyKey.StartsWith(InteriorPrefix, StringComparison.Ordinal))
            {
                return requestedLegacyKey;
            }

            bool alt = (variantSeed & 1) == 1;
            switch ((program ?? string.Empty).ToLowerInvariant())
            {
                case "store":
                case "mall":
                case "bank":
                case "pharmacy":
                case "bakery":
                    return InteriorPrefix + (alt ? "plaster" : "tile");
                case "residence":
                case "shelter":
                    return InteriorPrefix + (alt ? "plaster" : "panel");
                case "industrial":
                case "ruin":
                case "zoo":
                    return InteriorPrefix + (alt ? "plaster" : "concrete");
                default:
                    return InteriorPrefix + "plaster";
            }
        }

        /// <summary>
        /// Sparse interior-only overlay. Interiors never get windows, shutters or shop signs,
        /// but a damp stain, a spray tag or a vent keeps long corridors from reading as a
        /// single flat material.
        /// </summary>
        public static string InteriorDetailArt(string program, int hash)
        {
            int roll = hash % 1000;
            switch ((program ?? string.Empty).ToLowerInvariant())
            {
                case "store":
                case "mall":
                case "bank":
                case "pharmacy":
                case "bakery":
                    return roll < 45 ? DetailPrefix + "stain" : string.Empty;
                case "industrial":
                case "ruin":
                case "zoo":
                    if (roll < 55) return DetailPrefix + "stain";
                    if (roll < 95) return DetailPrefix + "graffiti";
                    if (roll < 125) return DetailPrefix + "vent";
                    return string.Empty;
                default:
                    if (roll < 50) return DetailPrefix + "stain";
                    if (roll < 80) return DetailPrefix + "graffiti";
                    return string.Empty;
            }
        }

        // ---------------------------------------------------------------- exterior pass

        public static void ApplyExterior(IsoWorldGenContext ctx, IsoWorld world, IsoBuilding building,
            string program, WallMaterial material, IList<FacadeCell> perimeter, int seedOffset = 0)
        {
            if (world == null || building == null || perimeter == null || perimeter.Count == 0) return;

            int seed = IsoWorldGenContext.Hash(building.MinX, building.MinY, 7919 + seedOffset);
            var style = StyleFor(program, material);

            // Split the ring into the four runs so the rhythm is per wall, not per ring.
            var run = new List<FacadeCell>(64);
            var lastByKind = new int[DetailKindCount];
            for (int i = 0; i < lastByKind.Length; i++) lastByKind[i] = -1000;

            int windowStep = style.WindowStep;
            int windowOffset = IsoWorldGenContext.Hash(building.MinX, building.MaxY, seed + 31) % Math.Max(2, windowStep);

            for (int i = 0; i < perimeter.Count; i++)
            {
                var cell = perimeter[i];
                bool runBreak = i > 0 && !IsContiguous(perimeter[i - 1], cell);
                if (runBreak || i == 0)
                {
                    // flush the previous run
                    if (run.Count > 0)
                    {
                        PlanRun(world, building, run, style, material, seed + run.Count * 131, windowStep, windowOffset, lastByKind);
                        run.Clear();
                    }
                }
                run.Add(cell);
            }
            if (run.Count > 0)
            {
                PlanRun(world, building, run, style, material, seed + run.Count * 131, windowStep, windowOffset, lastByKind);
            }
        }

        private static bool IsContiguous(FacadeCell a, FacadeCell b)
        {
            int dx = Math.Abs(a.X - b.X);
            int dy = Math.Abs(a.Y - b.Y);
            return (dx + dy) == 1 && a.HideWhenInside == b.HideWhenInside;
        }

        private static void PlanRun(IsoWorld world, IsoBuilding building, List<FacadeCell> run, FacadeStyle style,
            WallMaterial material, int runSeed, int windowStep, int windowOffset, int[] lastByKind)
        {
            int count = run.Count;
            for (int i = 0; i < count; i++)
            {
                var cell = run[i];
                if (!world.InBounds(cell.X, cell.Y)) continue;

                // ---- layer 1: plain base, hash-varied (variants are low-contrast by design)
                int variant = IsoWorldGenContext.Hash(cell.X, cell.Y, runSeed) & 1;
                string baseKey = BaseArt(material, variant);
                world.SetWall(cell.X, cell.Y, building.Id, baseKey, cell.HideWhenInside);

                // keep the two cells at each end of a run clean: that is where corners and
                // the entrance fascia live.
                if (i < 1 || i > count - 2) continue;
                if (IsFootprintCorner(building, cell.X, cell.Y)) continue;

                var tile = world.GetTile(cell.X, cell.Y);
                tile.WallDetailArtKey = string.Empty;

                // ---- layer 2a: windows on a rhythm so spacing reads as architecture
                if (windowStep > 0)
                {
                    int rhythmIndex = ((i - windowOffset) % windowStep + windowStep) % windowStep;
                    if (rhythmIndex == 0)
                    {
                        var kind = PickWindowKind(style, IsoWorldGenContext.Hash(cell.X, cell.Y, runSeed + 17));
                        if (i - lastByKind[(int)kind] >= SameDetailGap)
                        {
                            lastByKind[(int)kind] = i;
                            tile.WallDetailArtKey = DetailArt(kind);
                            continue;
                        }
                    }
                }

                // ---- layer 2b: sparse non-window details
                int roll = IsoWorldGenContext.Hash(cell.X, cell.Y, runSeed + 977) % 1000;
                if (roll >= style.SparsePermille) continue;

                var sparse = PickSparseKind(style, IsoWorldGenContext.Hash(cell.X, cell.Y, runSeed + 1231), i, count);
                if (sparse == DetailKind.None) continue;
                if (i - lastByKind[(int)sparse] < SameDetailGap) continue;
                lastByKind[(int)sparse] = i;
                tile.WallDetailArtKey = DetailArt(sparse);
            }
        }

        private static bool IsFootprintCorner(IsoBuilding b, int x, int y)
        {
            bool verticalEdge = x == b.MinX || x == b.MaxX;
            bool horizontalEdge = y == b.MinY || y == b.MaxY;
            return verticalEdge && horizontalEdge;
        }

        private static DetailKind PickWindowKind(FacadeStyle style, int hash)
        {
            int roll = hash % 100;
            if (style.AllowLitWindows && roll < style.LitWindowPercent) return DetailKind.WindowLit;
            if (style.AllowBoardedWindows && roll >= 100 - style.BoardedWindowPercent) return DetailKind.WindowBoard;
            return DetailKind.WindowCold;
        }

        private static DetailKind PickSparseKind(FacadeStyle style, int hash, int index, int count)
        {
            int roll = hash % 100;
            int acc = 0;

            // a drainpipe lives near one end of a run, never in the middle
            bool nearEnd = index <= 2 || index >= count - 3;
            if (nearEnd && style.AllowPipes && roll < 14) return DetailKind.Pipe;
            acc += style.AllowPipes ? 14 : 0;

            if (style.AllowVents && roll >= acc && roll < acc + 12) return DetailKind.Vent;
            acc += style.AllowVents ? 12 : 0;

            if (style.AllowGraffiti && roll >= acc && roll < acc + 18) return DetailKind.Graffiti;
            acc += style.AllowGraffiti ? 18 : 0;

            if (roll >= acc && roll < acc + 26) return DetailKind.Stain;
            acc += 26;

            if (roll >= acc && roll < acc + 34) return DetailKind.Crack;
            acc += 34;

            // cornice hugs the top of the wall on a few cells only
            if (roll >= acc && roll < acc + 10) return DetailKind.Cornice;
            return DetailKind.None;
        }

        // ---------------------------------------------------------------- interior pass

        /// <summary>Re-material an interior partition run: interior family, no detail, no snow.</summary>
        public static void ApplyInteriorRun(IsoWorld world, string program, string buildingId,
            bool vertical, int fixedCoord, int startCoord, int endCoord, string requestedLegacyKey,
            Func<int, bool> skipCoord = null)
        {
            string art = InteriorArt(program, requestedLegacyKey);
            for (int c = startCoord; c <= endCoord; c++)
            {
                if (skipCoord != null && skipCoord(c)) continue;
                int x = vertical ? fixedCoord : c;
                int y = vertical ? c : fixedCoord;
                if (!world.InBounds(x, y)) continue;
                var tile = world.GetTile(x, y);
                if (tile.IsWall) continue;
                world.SetWall(x, y, buildingId, art, hideWhenInside: false);
            }
        }

        // ---------------------------------------------------------------- style table

        public sealed class FacadeStyle
        {
            public int WindowStep = 5;
            public int SparsePermille = 55;
            public int LitWindowPercent = 18;
            public int BoardedWindowPercent = 22;
            public bool AllowLitWindows = true;
            public bool AllowBoardedWindows = true;
            public bool AllowPipes = true;
            public bool AllowVents = true;
            public bool AllowGraffiti = true;
        }

        public static FacadeStyle StyleFor(string program, WallMaterial material)
        {
            var style = new FacadeStyle();
            switch ((program ?? string.Empty).ToLowerInvariant())
            {
                case "store":
                case "mall":
                case "bank":
                case "pharmacy":
                case "bakery":
                    style.WindowStep = 4;
                    style.SparsePermille = 60;
                    style.LitWindowPercent = 42;
                    style.BoardedWindowPercent = 12;
                    style.AllowGraffiti = true;
                    break;
                case "residence":
                case "shelter":
                    style.WindowStep = 5;
                    style.SparsePermille = 65;
                    style.LitWindowPercent = 14;
                    style.BoardedWindowPercent = 30;
                    break;
                case "industrial":
                    style.WindowStep = 8;
                    style.SparsePermille = 45;
                    style.LitWindowPercent = 0;
                    style.AllowLitWindows = false;
                    style.BoardedWindowPercent = 18;
                    style.AllowVents = true;
                    break;
                case "ruin":
                    style.WindowStep = 6;
                    style.SparsePermille = 55;
                    style.LitWindowPercent = 0;
                    style.AllowLitWindows = false;
                    style.BoardedWindowPercent = 40;
                    break;
                default:
                    style.WindowStep = 5;
                    break;
            }

            // material overrides: a corrugated iron wall gets no windows at all
            if (material == WallMaterial.Rust)
            {
                style.WindowStep = 0;
                style.AllowLitWindows = false;
                style.AllowBoardedWindows = false;
                style.SparsePermille = 70;
            }
            return style;
        }
    }
}
