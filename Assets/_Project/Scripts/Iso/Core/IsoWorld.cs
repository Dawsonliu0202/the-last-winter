using System;
using System.Collections.Generic;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Continuous, layered grid world. There are no zone portals: every building and
    /// district lives in the same tile coordinate space, and travel is ordinary movement.
    /// </summary>
    public sealed class IsoWorld
    {
        public const int WallHeightPixels = 72;

        private readonly IsoTile[] _tiles;
        private readonly bool[] _blocked;
        private readonly string[] _blockingEntityIds;

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<IsoBuilding> Buildings => _buildings;
        public IReadOnlyList<IsoArea> Areas => _areas;
        public IReadOnlyList<IsoEntity> Entities => _entities;

        private readonly List<IsoBuilding> _buildings = new List<IsoBuilding>();
        private readonly List<IsoArea> _areas = new List<IsoArea>();
        private readonly List<IsoEntity> _entities = new List<IsoEntity>();
        private readonly Dictionary<string, IsoEntity> _entitiesById = new Dictionary<string, IsoEntity>(StringComparer.Ordinal);

        public IsoWorld(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;
            _tiles = new IsoTile[width * height];
            _blocked = new bool[width * height];
            _blockingEntityIds = new string[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    _tiles[y * width + x] = new IsoTile();
                }
            }
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public IsoTile GetTile(int x, int y)
        {
            if (!InBounds(x, y)) throw new ArgumentOutOfRangeException($"Cell ({x},{y}) is outside the world.");
            return _tiles[y * Width + x];
        }

        public IsoTile GetTile(IsoCell cell) => GetTile(cell.X, cell.Y);

        public bool TryGetTile(int x, int y, out IsoTile tile)
        {
            if (!InBounds(x, y))
            {
                tile = null;
                return false;
            }
            tile = _tiles[y * Width + x];
            return true;
        }

        public void SetGround(int x, int y, IsoTileKind kind, string artKey)
        {
            var tile = GetTile(x, y);
            tile.Kind = kind;
            tile.ArtKey = artKey;
        }

        public void SetInterior(int x, int y, IsoTileKind kind, string artKey, string buildingId)
        {
            var tile = GetTile(x, y);
            tile.Kind = kind;
            tile.ArtKey = artKey;
            tile.BuildingId = buildingId;
            tile.IsWall = false;
            tile.WallArtKey = string.Empty;
        }

        public void SetWall(int x, int y, string buildingId, string wallArtKey, bool hideWhenInside)
        {
            var tile = GetTile(x, y);
            tile.BuildingId = buildingId;
            tile.IsWall = true;
            tile.WallArtKey = wallArtKey;
            tile.HideWallWhenInside = hideWhenInside;
        }

        public void AddBuilding(IsoBuilding building)
        {
            if (building == null) throw new ArgumentNullException(nameof(building));
            _buildings.Add(building);
        }

        public void AddArea(IsoArea area)
        {
            if (area == null) throw new ArgumentNullException(nameof(area));
            _areas.Add(area);
        }

        public IsoBuilding FindBuilding(string id)
        {
            for (int i = 0; i < _buildings.Count; i++)
            {
                if (string.Equals(_buildings[i].Id, id, StringComparison.Ordinal)) return _buildings[i];
            }
            return null;
        }

        public IsoEntity AddEntity(IsoEntity entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (string.IsNullOrEmpty(entity.Id)) throw new ArgumentException("Entity id is required.", nameof(entity));
            if (_entitiesById.ContainsKey(entity.Id)) throw new ArgumentException($"Duplicate entity id: {entity.Id}", nameof(entity));

            if (entity.Cells.Count == 0)
            {
                entity.Cells.Add(new IsoCell((int)Math.Floor(entity.X + 0.5f), (int)Math.Floor(entity.Y + 0.5f)));
            }

            _entities.Add(entity);
            _entitiesById[entity.Id] = entity;
            RefreshBlocking();
            return entity;
        }

        public IsoEntity FindEntity(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _entitiesById.TryGetValue(id, out var entity) ? entity : null;
        }

        public void RemoveEntity(string id)
        {
            if (_entitiesById.TryGetValue(id, out var entity))
            {
                entity.Removed = true;
                RefreshBlocking();
            }
        }

        public bool IsBlocked(int x, int y)
        {
            if (!InBounds(x, y)) return true;
            return _blocked[y * Width + x];
        }

        public bool IsBlocked(IsoCell cell) => IsBlocked(cell.X, cell.Y);

        public bool IsWall(int x, int y) => !InBounds(x, y) || _tiles[y * Width + x].IsWall;

        public string GetBlockingEntityId(int x, int y)
        {
            if (!InBounds(x, y)) return string.Empty;
            return _blockingEntityIds[y * Width + x] ?? string.Empty;
        }

        /// <summary>
        /// Rebuilds the combined static/dynamic blocking grid. Called only when movable
        /// blockers (doors, removed pickups) change, not every frame.
        /// </summary>
        public void RefreshBlocking()
        {
            for (int i = 0; i < _blocked.Length; i++)
            {
                var tile = _tiles[i];
                _blocked[i] = !tile.IsWalkableBase;
                _blockingEntityIds[i] = string.Empty;
            }

            for (int e = 0; e < _entities.Count; e++)
            {
                var entity = _entities[e];
                if (!entity.BlocksNow) continue;
                for (int c = 0; c < entity.Cells.Count; c++)
                {
                    var cell = entity.Cells[c];
                    if (!InBounds(cell.X, cell.Y)) continue;
                    int index = cell.Y * Width + cell.X;
                    _blocked[index] = true;
                    _blockingEntityIds[index] = entity.Id;
                }
            }
        }

        public IsoBuilding GetBuildingAt(int x, int y)
        {
            if (!InBounds(x, y)) return null;
            // Interior floors, wall cells and doorway thresholds all carry the building id.
            // Counting doorway tiles as "inside" lets the roof cut away before the player's
            // sprite would be hidden by it.
            string id = _tiles[y * Width + x].BuildingId;
            if (string.IsNullOrEmpty(id)) return null;
            return FindBuilding(id);
        }

        public IsoBuilding GetBuildingAt(float gridX, float gridY)
        {
            return GetBuildingAt(RoundToCell(gridX), RoundToCell(gridY));
        }

        public bool IsFootprintCellFree(IsoCell cell, IsoEntity ignore = null)
        {
            if (!InBounds(cell.X, cell.Y)) return false;
            if (IsBlocked(cell)) return false;
            for (int i = 0; i < _entities.Count; i++)
            {
                var e = _entities[i];
                if (e == ignore || e.Removed) continue;
                for (int c = 0; c < e.Cells.Count; c++)
                {
                    if (e.Cells[c] == cell) return false;
                }
            }
            return true;
        }

        public IsoArea GetAreaAt(int x, int y)
        {
            for (int i = 0; i < _areas.Count; i++)
            {
                var a = _areas[i];
                if (x >= a.MinX && x <= a.MaxX && y >= a.MinY && y <= a.MaxY) return a;
            }
            return null;
        }

        public IsoArea GetAreaAt(float gridX, float gridY)
        {
            return GetAreaAt(RoundToCell(gridX), RoundToCell(gridY));
        }

        public bool IsUnderpassAt(int x, int y)
        {
            var a = GetAreaAt(x, y);
            return a != null && a.IsUnderpass;
        }

        public string GetLocationName(float gridX, float gridY)
        {
            var b = GetBuildingAt(gridX, gridY);
            if (b != null) return b.DisplayName;
            var a = GetAreaAt(gridX, gridY);
            return a != null ? a.DisplayName : "灰港";
        }

        /// <summary>Chebyshev-adjacent walkable cells around an entity, excluding its own cells.</summary>
        public List<IsoCell> GetAdjacentCells(IsoEntity entity)
        {
            var result = new List<IsoCell>();
            var own = new HashSet<IsoCell>();
            for (int i = 0; i < entity.Cells.Count; i++) own.Add(entity.Cells[i]);

            for (int c = 0; c < entity.Cells.Count; c++)
            {
                var cell = entity.Cells[c];
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var n = new IsoCell(cell.X + dx, cell.Y + dy);
                        if (IsBlocked(n) || own.Contains(n) || result.Contains(n)) continue;
                        result.Add(n);
                    }
                }
            }
            return result;
        }

        public static int RoundToCell(float gridCoordinate)
        {
            return (int)Math.Floor(gridCoordinate + 0.5f);
        }

        /// <summary>
        /// Continuous collision probe used by direct WASD movement. A small radius keeps
        /// the character from clipping into walls while still allowing 1-tile doorways.
        /// </summary>
        public bool CanOccupy(float gridX, float gridY)
        {
            const float radius = 0.36f;
            for (int oy = -1; oy <= 1; oy += 2)
            {
                for (int ox = -1; ox <= 1; ox += 2)
                {
                    int cx = RoundToCell(gridX + ox * radius);
                    int cy = RoundToCell(gridY + oy * radius);
                    if (IsBlocked(cx, cy)) return false;
                }
            }
            return true;
        }

        public IsoCell NearestWalkableCell(int x, int y, int maxRadius = 8)
        {
            x = Math.Max(0, Math.Min(Width - 1, x));
            y = Math.Max(0, Math.Min(Height - 1, y));
            if (!IsBlocked(x, y)) return new IsoCell(x, y);

            for (int r = 1; r <= maxRadius; r++)
            {
                IsoCell best = default;
                int bestDist = int.MaxValue;
                bool found = false;
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int nx = x + dx;
                        int ny = y + dy;
                        if (!InBounds(nx, ny) || IsBlocked(nx, ny)) continue;
                        int d = dx * dx + dy * dy;
                        if (d < bestDist)
                        {
                            bestDist = d;
                            best = new IsoCell(nx, ny);
                            found = true;
                        }
                    }
                }
                if (found) return best;
            }
            return new IsoCell(x, y);
        }

        public IsoCell NearestWalkableCell(IsoCell cell, int maxRadius = 8) => NearestWalkableCell(cell.X, cell.Y, maxRadius);
    }
}
