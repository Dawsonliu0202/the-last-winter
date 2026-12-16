using System;
using System.Collections.Generic;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>Eight-direction A* over walkable tiles, with no diagonal corner cutting.</summary>
    public static class IsoPathfinder
    {
        private const float StraightCost = 1f;
        private const float DiagonalCost = 1.41421356f;

        private static readonly IsoCell[] Neighbours =
        {
            new IsoCell(1, 0), new IsoCell(-1, 0), new IsoCell(0, 1), new IsoCell(0, -1),
            new IsoCell(1, 1), new IsoCell(1, -1), new IsoCell(-1, 1), new IsoCell(-1, -1)
        };

        public static List<IsoCell> FindPath(IsoWorld world, IsoCell start, IsoCell goal, bool includeStart = false)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (!world.InBounds(start.X, start.Y) || !world.InBounds(goal.X, goal.Y)) return null;
            if (world.IsBlocked(goal)) return null;
            if (start == goal) return new List<IsoCell>();

            int width = world.Width;
            int count = width * world.Height;
            var gScore = new float[count];
            var fScore = new float[count];
            var cameFrom = new int[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++)
            {
                gScore[i] = float.MaxValue;
                fScore[i] = float.MaxValue;
                cameFrom[i] = -1;
            }

            int startIndex = start.Y * width + start.X;
            int goalIndex = goal.Y * width + goal.X;
            gScore[startIndex] = 0f;
            fScore[startIndex] = Heuristic(start, goal);

            var open = new MinHeap(count);
            open.Push(startIndex, fScore[startIndex]);

            while (open.Count > 0)
            {
                int currentIndex = open.Pop();
                if (closed[currentIndex]) continue;
                if (currentIndex == goalIndex)
                {
                    return Reconstruct(cameFrom, currentIndex, width, includeStart);
                }
                closed[currentIndex] = true;

                var current = new IsoCell(currentIndex % width, currentIndex / width);
                for (int n = 0; n < Neighbours.Length; n++)
                {
                    var offset = Neighbours[n];
                    var next = current + offset;
                    if (!world.InBounds(next.X, next.Y) || world.IsBlocked(next)) continue;

                    bool diagonal = offset.X != 0 && offset.Y != 0;
                    if (diagonal)
                    {
                        // Both orthogonal shoulders must be open, so characters never slip
                        // diagonally through a wall corner or closed door.
                        if (world.IsBlocked(current.X + offset.X, current.Y) ||
                            world.IsBlocked(current.X, current.Y + offset.Y))
                        {
                            continue;
                        }
                    }

                    int nextIndex = next.Y * width + next.X;
                    if (closed[nextIndex]) continue;

                    float tentative = gScore[currentIndex] + (diagonal ? DiagonalCost : StraightCost);
                    if (tentative >= gScore[nextIndex]) continue;

                    cameFrom[nextIndex] = currentIndex;
                    gScore[nextIndex] = tentative;
                    fScore[nextIndex] = tentative + Heuristic(next, goal);
                    open.Push(nextIndex, fScore[nextIndex]);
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

            List<IsoCell> best = null;
            IsoCell bestEnd = start;
            float bestCost = float.MaxValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (world.IsBlocked(candidate)) continue;
                var path = FindPath(world, start, candidate);
                if (path == null) continue;
                float cost = path.Count + Heuristic(start, candidate) * 0.01f;
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = path;
                    bestEnd = candidate;
                }
            }

            endCell = bestEnd;
            return best;
        }

        public static bool IsInInteractionRange(IsoEntity entity, float gridX, float gridY)
        {
            if (entity == null) return false;
            for (int i = 0; i < entity.Cells.Count; i++)
            {
                int px = IsoWorld.RoundToCell(gridX);
                int py = IsoWorld.RoundToCell(gridY);
                int dx = Math.Abs(entity.Cells[i].X - px);
                int dy = Math.Abs(entity.Cells[i].Y - py);
                if (dx <= 1 && dy <= 1) return true;
            }
            return false;
        }

        private static float Heuristic(IsoCell a, IsoCell b)
        {
            int dx = Math.Abs(a.X - b.X);
            int dy = Math.Abs(a.Y - b.Y);
            int diagonal = Math.Min(dx, dy);
            int straight = Math.Max(dx, dy) - diagonal;
            return diagonal * DiagonalCost + straight * StraightCost;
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

        private sealed class MinHeap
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
