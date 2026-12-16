using System.Collections.Generic;
using ConcreteWinter.Iso.Core;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    public static class IsoMath
    {
        public const float PixelsPerUnit = 32f;
        public const float WallLift = 0.5f;
        public const float RoofLift = 2.25f;

        /// <summary>Tile centre (x,y) to 2D world space. One grid step is one metre-ish.</summary>
        public static Vector2 GridToWorld(float x, float y)
        {
            return new Vector2(x - y, -(x + y) * 0.5f);
        }

        public static Vector2 GridToWorld(IsoCell cell) => GridToWorld(cell.X, cell.Y);

        public static Vector2 WorldToGrid(Vector2 world)
        {
            float sum = -2f * world.y;
            return new Vector2((sum + world.x) * 0.5f, (sum - world.x) * 0.5f);
        }

        /// <summary>
        /// Sprite-sheet row from a screen-space direction. Rows are S, SW, W, NW, N, NE, E, SE
        /// (0..7), which is how the authored character sheets are laid out.
        /// </summary>
        public static int FacingRow(Vector2 screenDirection)
        {
            if (screenDirection.sqrMagnitude < 0.0001f) return 0;
            float angle = Mathf.Atan2(screenDirection.y, screenDirection.x) * Mathf.Rad2Deg;
            int octant = Mathf.RoundToInt(angle / 45f);
            octant %= 8;
            if (octant < 0) octant += 8;
            // octant 0 = E, 1 = NE, 2 = N, 3 = NW, 4 = W, 5 = SW, 6 = S, 7 = SE.
            switch (octant)
            {
                case 0: return 6; // E
                case 1: return 5; // NE
                case 2: return 4; // N
                case 3: return 3; // NW
                case 4: return 2; // W
                case 5: return 1; // SW
                case 6: return 0; // S
                default: return 7; // SE
            }
        }

        public static Vector2 ScreenDirectionFromGrid(float dx, float dy)
        {
            return new Vector2(dx - dy, -(dx + dy) * 0.5f);
        }

        public static Color ToColor(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);
    }

    /// <summary>Small shared helpers for slicing authored character sheets at runtime.</summary>
    public static class IsoSpriteSheets
    {
        private static readonly Dictionary<string, Sprite[,]> Cache = new Dictionary<string, Sprite[,]>();

        public static Sprite[,] Slice(string key, Texture2D texture, int columns, int rows, int cellWidth, int cellHeight, Vector2 pivot, float pixelsPerUnit = 32f)
        {
            if (texture == null) return null;
            string cacheKey = key + ":" + texture.GetInstanceID();
            if (Cache.TryGetValue(cacheKey, out var cached)) return cached;

            var frames = new Sprite[rows, columns];
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < columns; col++)
                {
                    float x = col * cellWidth;
                    // Texture space is bottom-left; sheet rows are authored top-to-bottom.
                    float y = texture.height - (row + 1) * cellHeight;
                    var rect = new Rect(x, y, cellWidth, cellHeight);
                    var sprite = Sprite.Create(texture, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    sprite.name = $"{key}_{row}_{col}";
                    frames[row, col] = sprite;
                }
            }

            Cache[cacheKey] = frames;
            return frames;
        }
    }
}
