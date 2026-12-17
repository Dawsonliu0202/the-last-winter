using System;
using System.Collections.Generic;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Reusable, zero-GC scratch workspace for A* pathfinding across large sandbox grids
    /// (e.g., 320x240 = 76,800 tiles). Generation stamps eliminate full-grid array clears.
    /// </summary>
    public sealed class IsoPathfinderWorkspace
    {
        private int _capacity;
        private int _generation = 1;
        internal float[] GScore = Array.Empty<float>();
        internal int[] CameFrom = Array.Empty<int>();
        internal int[] SeenStamp = Array.Empty<int>();
        internal int[] ClosedStamp = Array.Empty<int>();
        internal int[] GoalStamp = Array.Empty<int>();
        internal readonly IsoPathfinder.MinHeap Open = new IsoPathfinder.MinHeap(256);

        internal int BeginSearch(int cellCount)
        {
            if (cellCount > _capacity)
            {
                _capacity = cellCount;
                GScore = new float[cellCount];
                CameFrom = new int[cellCount];
                SeenStamp = new int[cellCount];
                ClosedStamp = new int[cellCount];
                GoalStamp = new int[cellCount];
                _generation = 1;
            }

            _generation++;
            if (_generation >= int.MaxValue - 4)
            {
                Array.Clear(SeenStamp, 0, _capacity);
                Array.Clear(ClosedStamp, 0, _capacity);
                Array.Clear(GoalStamp, 0, _capacity);
                _generation = 2;
            }

            Open.Clear();
            return _generation;
        }
    }

    /// <summary>
    /// Eight-direction A* over walkable tiles with no diagonal corner cutting.
    /// Uses generation-stamped reusable buffers and single-pass multi-goal search so
    /// large sandbox worlds (320x240+) pathfind quickly without per-click GC spikes.
    /// </summary>
    public static class IsoPathfinder
    {
        public const int DefaultMaxExpandedNodes = 24576;
        private const float StraightCost = 1f;
        private const float DiagonalCost = 1.41421356f;

        [ThreadStatic]
        private static IsoPathfinderWorkspace _sharedWorkspace;

        private static IsoPathfinderWorkspace Shared => _sharedWorkspace ?? (_sharedWorkspace = new IsoPathfinderWorkspace());

        private static readonly IsoCell[] Neighbours =
        {
            new IsoCell(1, 0), new IsoCell(-1, 0), new IsoCell(0, 1), new IsoCell(0, -1),
            new IsoCell(1, 1), new IsoCell(1, -1), new IsoCell(-1, 1), new IsoCell(-1, -1)
        };

        public static List<IsoCell> FindPath(IsoWorld world, IsoCell start, IsoCell goal, bool includeStart = false)
        {
            return FindPath(world, start, goal, includeStart, DefaultMaxExpandedNodes, Shared);
        }

        public static List<IsoCell> FindPath(
            IsoWorld world,
            IsoCell start,
            IsoCell goal,
            bool includeStart,
            int maxExpandedNodes,
            IsoPathfinderWorkspace workspace = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (!world.InBounds(start.X, start.Y) || !world.InBounds(goal.X, goal.Y)) return null;
            if (world.IsBlocked(goal)) return null;
            if (start == goal) return includeStart ? new List<IsoCell> { start } : new List<IsoCell>();

            var ws = workspace ?? Shared;
            int width = world.Width;
            int count = width * world.Height;
            int gen = ws.BeginSearch(count);

            int startIndex = start.Y * width + start.X;
            int goalIndex = goal.Y * width + goal.X;

            ws.SeenStamp[startIndex] = gen;
            ws.GScore[startIndex] = 0f;
            ws.CameFrom[startIndex] = -1;
            ws.Open.Push(startIndex, Heuristic(start, goal));

            int expanded = 0;
            int budget = maxExpandedNodes > 0 ? maxExpandedNodes : DefaultMaxExpandedNodes;

            while (ws.Open.Count > 0 && expanded < budget)
            {
                int currentIndex = ws.Open.Pop();
                if (ws.ClosedStamp[currentIndex] == gen) continue;
                if (currentIndex == goalIndex)
                {
                    return Reconstruct(ws.CameFrom, currentIndex, width, includeStart);
                }

                ws.ClosedStamp[currentIndex] = gen;
                expanded++;

                int cx = currentIndex % width;
                int cy = currentIndex / width;
                float currentG = ws.GScore[currentIndex];

                for (int n = 0; n < Neighbours.Length; n++)
                {
                    var offset = Neighbours[n];
                    int nx = cx + offset.X;
                    int ny = cy + offset.Y;
                    if (!world.InBounds(nx, ny) || world.IsBlocked(nx, ny)) continue;

                    bool diagonal = offset.X != 0 && offset.Y != 0;
                    if (diagonal)
                    {
                        if (world.IsBlocked(cx + offset.X, cy) || world.IsBlocked(cx, cy + offset.Y))
                        {
                            continue;
                        }
                    }

                    int nextIndex = ny * width + nx;
                    if (ws.ClosedStamp[nextIndex] == gen) continue;

                    float tentative = currentG + (diagonal ? DiagonalCost : StraightCost);
                    if (ws.SeenStamp[nextIndex] == gen && tentative >= ws.GScore[nextIndex]) continue;

                    ws.SeenStamp[nextIndex] = gen;
                    ws.CameFrom[nextIndex] = currentIndex;
                    ws.GScore[nextIndex] = tentative;
                    ws.Open.Push(nextIndex, tentative + Heuristic(nx, ny, goal.X, goal.Y));
                }
            }

            return null;
        }

        /// <summary>
        /// Single-pass multi-goal A* search to the nearest reachable cell in <paramref name="goals"/>.
        /// Replaces repeated per-candidate A* calls in FindPathToEntity.
        /// </summary>
        public static List<IsoCell> FindPathToAny(
            IsoWorld world,
            IsoCell start,
            IReadOnlyList<IsoCell> goals,
            out IsoCell reachedGoal,
            bool includeStart = false,
            int maxExpandedNodes = DefaultMaxExpandedNodes,
            IsoPathfinderWorkspace workspace = null)
        {
            reachedGoal = start;
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (goals == null || goals.Count == 0 || !world.InBounds(start.X, start.Y)) return null;

            var ws = workspace ?? Shared;
            int width = world.Width;
            int count = width * world.Height;
            int gen = ws.BeginSearch(count);

            int validGoals = 0;
            for (int i = 0; i < goals.Count; i++)
            {
                var g = goals[i];
                if (!world.InBounds(g.X, g.Y) || world.IsBlocked(g)) continue;
                if (g == start)
                {
                    reachedGoal = start;
                    return includeStart ? new List<IsoCell> { start } : new List<IsoCell>();
                }
                ws.GoalStamp[g.Y * width + g.X] = gen;
                validGoals++;
            }
            if (validGoals == 0) return null;

            int startIndex = start.Y * width + start.X;
            ws.SeenStamp[startIndex] = gen;
            ws.GScore[startIndex] = 0f;
            ws.CameFrom[startIndex] = -1;
            ws.Open.Push(startIndex, MinHeuristic(start.X, start.Y, goals, world));

            int expanded = 0;
            int budget = maxExpandedNodes > 0 ? maxExpandedNodes : DefaultMaxExpandedNodes;

            while (ws.Open.Count > 0 && expanded < budget)
            {
                int currentIndex = ws.Open.Pop();
                if (ws.ClosedStamp[currentIndex] == gen) continue;

                if (ws.GoalStamp[currentIndex] == gen)
                {
                    reachedGoal = new IsoCell(currentIndex % width, currentIndex / width);
                    return Reconstruct(ws.CameFrom, currentIndex, width, includeStart);
                }

                ws.ClosedStamp[currentIndex] = gen;
                expanded++;

                int cx = currentIndex % width;
                int cy = currentIndex / width;
                float currentG = ws.GScore[currentIndex];

                for (int n = 0; n < Neighbours.Length; n++)
                {
                    var offset = Neighbours[n];
                    int nx = cx + offset.X;
                    int ny = cy + offset.Y;
                    if (!world.InBounds(nx, ny) || world.IsBlocked(nx, ny)) continue;

                    bool diagonal = offset.X != 0 && offset.Y != 0;
                    if (diagonal)
                    {
                        if (world.IsBlocked(cx + offset.X, cy) || world.IsBlocked(cx, cy + offset.Y))
                        {
                            continue;
                        }
                    }

                    int nextIndex = ny * width + nx;
                    if (ws.ClosedStamp[nextIndex] == gen) continue;

                    float tentative = currentG + (diagonal ? DiagonalCost : StraightCost);
                    if (ws.SeenStamp[nextIndex] == gen && tentative >= ws.GScore[nextIndex]) continue;

                    ws.SeenStamp[nextIndex] = gen;
                    ws.CameFrom[nextIndex] = currentIndex;
                    ws.GScore[nextIndex] = tentative;
                    ws.Open.Push(nextIndex, tentative + MinHeuristic(nx, ny, goals, world));
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the shortest path to a tile from which the entity can be used. If already
        /// in range, an empty path is returned. The end cell is always walkable and never
        /// one of the entity's own cells.
        /// </summary>
        public static List<IsoCell> FindPathToEntity(IsoWorld world, IsoCell start, IsoEntity entity, out IsoCell endCell)
        {
            endCell = start;
            if (world == null || entity == null) return null;

            if (entity.IsAdjacentTo(start))
            {
                return new List<IsoCell>();
            }

            var candidates = world.GetAdjacentCells(entity);
            if (candidates.Count == 0) return null;

            return FindPathToAny(world, start, candidates, out endCell, includeStart: false);
        }

        public static bool IsInInteractionRange(IsoEntity entity, float gridX, float gridY)
        {
            if (entity == null) return false;
            int px = IsoWorld.RoundToCell(gridX);
            int py = IsoWorld.RoundToCell(gridY);
            for (int i = 0; i < entity.Cells.Count; i++)
            {
                int dx = Math.Abs(entity.Cells[i].X - px);
                int dy = Math.Abs(entity.Cells[i].Y - py);
                if (dx <= 1 && dy <= 1) return true;
            }
            return false;
        }

        private static float Heuristic(IsoCell a, IsoCell b) => Heuristic(a.X, a.Y, b.X, b.Y);

        private static float Heuristic(int ax, int ay, int bx, int by)
        {
            int dx = Math.Abs(ax - bx);
            int dy = Math.Abs(ay - by);
            int diagonal = Math.Min(dx, dy);
            int straight = Math.Max(dx, dy) - diagonal;
            return diagonal * DiagonalCost + straight * StraightCost;
        }

        private static float MinHeuristic(int x, int y, IReadOnlyList<IsoCell> goals, IsoWorld world)
        {
            float best = float.MaxValue;
            for (int i = 0; i < goals.Count; i++)
            {
                var g = goals[i];
                if (!world.InBounds(g.X, g.Y) || world.IsBlocked(g)) continue;
                float h = Heuristic(x, y, g.X, g.Y);
                if (h < best) best = h;
            }
            return best < float.MaxValue ? best : 0f;
        }

        private static List<IsoCell> Reconstruct(int[] cameFrom, int endIndex, int width, bool includeStart)
        {
            var reversed = new List<IsoCell>();
            int index = endIndex;
            while (index >= 0)
            {
                reversed.Add(new IsoCell(index % width, index / width));
                index = cameFrom[index];
            }

            reversed.Reverse();
            if (!includeStart && reversed.Count > 0)
            {
                reversed.RemoveAt(0);
            }
            return reversed;
        }

        internal sealed class MinHeap
        {
            private struct Entry
            {
                public int Index;
                public float Key;
            }

            private Entry[] _items;
            private int _count;

            public int Count => _count;

            public MinHeap(int capacity)
            {
                _items = new Entry[Math.Max(4, capacity)];
            }

            public void Clear() => _count = 0;

            public void Push(int index, float key)
            {
                if (_count == _items.Length) Array.Resize(ref _items, _items.Length * 2);
                int i = _count++;
                _items[i] = new Entry { Index = index, Key = key };
                while (i > 0)
                {
                    int parent = (i - 1) >> 1;
                    if (_items[parent].Key <= _items[i].Key) break;
                    (_items[parent], _items[i]) = (_items[i], _items[parent]);
                    i = parent;
                }
            }

            public int Pop()
            {
                int result = _items[0].Index;
                _count--;
                if (_count > 0)
                {
                    _items[0] = _items[_count];
                    int i = 0;
                    while (true)
                    {
                        int left = i * 2 + 1;
                        if (left >= _count) break;
                        int right = left + 1;
                        int smallest = left;
                        if (right < _count && _items[right].Key < _items[left].Key) smallest = right;
                        if (_items[i].Key <= _items[smallest].Key) break;
                        (_items[i], _items[smallest]) = (_items[smallest], _items[i]);
                        i = smallest;
                    }
                }
                return result;
            }
        }
    }
}
