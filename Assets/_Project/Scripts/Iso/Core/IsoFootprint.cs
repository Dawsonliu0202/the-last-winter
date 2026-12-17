using System;
using System.Collections.Generic;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Non-rectangular building footprint. The old pipeline could only describe a building
    /// as min/max bounds, which is why all 38 buildings were rectangles and the city read as
    /// a tofu grid. A footprint starts as a rectangle and has rectangles carved out of it,
    /// which is enough to express L shapes, U shapes (courtyard open to one side), corner
    /// notches and collapsed-corner ruins while keeping the data-authoring trivial.
    /// </summary>
    public sealed class IsoFootprint
    {
        private readonly bool[] _cells;
        private readonly int _width;
        private readonly int _height;

        public int MinX { get; }
        public int MinY { get; }
        public int MaxX { get; }
        public int MaxY { get; }
        public int CellCount { get; private set; }
        public bool IsRectangle { get; private set; } = true;

        private IsoFootprint(int minX, int minY, int maxX, int maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
            _width = Math.Max(0, maxX - minX + 1);
            _height = Math.Max(0, maxY - minY + 1);
            _cells = new bool[_width * _height];
            for (int i = 0; i < _cells.Length; i++) _cells[i] = true;
            CellCount = _cells.Length;
        }

        public static IsoFootprint Rect(int minX, int minY, int maxX, int maxY)
        {
            return new IsoFootprint(minX, minY, maxX, maxY);
        }

        /// <summary>Removes a rectangle (inclusive bounds) from the footprint.</summary>
        public void CarveRect(int minX, int minY, int maxX, int maxY)
        {
            bool carved = false;
            for (int y = Math.Max(MinY, minY); y <= Math.Min(MaxY, maxY); y++)
            {
                for (int x = Math.Max(MinX, minX); x <= Math.Min(MaxX, maxX); x++)
                {
                    int i = (y - MinY) * _width + (x - MinX);
                    if (!_cells[i]) continue;
                    _cells[i] = false;
                    CellCount--;
                    carved = true;
                }
            }
            if (carved) IsRectangle = false;
        }

        public bool Contains(int x, int y)
        {
            if (x < MinX || y < MinY || x > MaxX || y > MaxY) return false;
            return _cells[(y - MinY) * _width + (x - MinX)];
        }

        public bool Contains(IsoCell cell) => Contains(cell.X, cell.Y);

        /// <summary>True when the neighbour at (x+dx, y+dy) is outside the footprint.</summary>
        public bool IsExposed(int x, int y, int dx, int dy)
        {
            if (!Contains(x, y)) return false;
            return !Contains(x + dx, y + dy);
        }

        public bool IsBoundary(int x, int y)
        {
            if (!Contains(x, y)) return false;
            return IsExposed(x, y, 1, 0) || IsExposed(x, y, -1, 0) ||
                   IsExposed(x, y, 0, 1) || IsExposed(x, y, 0, -1);
        }

        /// <summary>Nearest footprint cell to (x, y); returns false when the footprint is empty.</summary>
        public bool TryFindNearest(int x, int y, out IsoCell result, int maxRadius = 8)
        {
            result = default;
            if (CellCount == 0) return false;
            if (Contains(x, y))
            {
                result = new IsoCell(x, y);
                return true;
            }
            for (int r = 1; r <= maxRadius; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        if (Contains(x + dx, y + dy))
                        {
                            result = new IsoCell(x + dx, y + dy);
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public IEnumerable<IsoCell> Cells()
        {
            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    if (Contains(x, y)) yield return new IsoCell(x, y);
                }
            }
        }
    }
}
