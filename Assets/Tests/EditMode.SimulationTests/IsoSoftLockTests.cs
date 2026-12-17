using System;
using System.Collections.Generic;
using ConcreteWinter.Iso.Core;
using ConcreteWinter.Iso.Core.WorldGen;
using ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    /// <summary>
    /// Guards regional soft locks: a few doors are barred behind a specific tool so the player
    /// cannot tour the whole 320x240 city on day one, while the map stays fully reachable once
    /// the tool is in hand (no hard dead ends).
    /// </summary>
    [TestFixture]
    public sealed class IsoSoftLockTests
    {
        private const int WorldSeed = 20261215;

        private static IsoWorld Build()
        {
            return IsoSliceWorldBuilder.BuildSandbox(WorldSeed).GroundWorld;
        }

        private static int Flood(IsoWorld w, int startX, int startY, out HashSet<IsoCell> visited)
        {
            visited = new HashSet<IsoCell>();
            if (w.IsBlocked(startX, startY)) return 0;
            var start = new IsoCell(startX, startY);
            var queue = new Queue<IsoCell>();
            queue.Enqueue(start);
            visited.Add(start);
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    var next = new IsoCell(cell.X + dx[d], cell.Y + dy[d]);
                    if (!w.InBounds(next.X, next.Y)) continue;
                    if (visited.Contains(next)) continue;
                    if (w.IsBlocked(next)) continue;
                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }
            return visited.Count;
        }

        [Test]
        public void RegionalGatesExistAndRequireSpecificTools()
        {
            var w = Build();
            int lockedDoors = 0;
            bool wireHookGate = false;

            foreach (var e in w.Entities)
            {
                if (e.Door == null || !e.Door.IsLocked) continue;
                lockedDoors++;
                if (string.Equals(e.Door.RequiredItemId, "tool_wire_hook", StringComparison.Ordinal))
                {
                    wireHookGate = true;
                    Assert.IsFalse(string.IsNullOrEmpty(e.Door.NoToolMessage),
                        e.Id + " should explain which tool is needed");
                }
            }

            Assert.GreaterOrEqual(lockedDoors, 3, "expected at least 3 locked doors acting as regional gates");
            Assert.IsTrue(wireHookGate, "expected a wire-hook gate (a lock the axe cannot solve)");
        }

        [Test]
        public void DayOneAreaIsMeasuredAndGatedRoomsStaySealed()
        {
            var w = Build();

            // baseline: everything forced open
            var doors = new List<IsoEntity>();
            foreach (var e in w.Entities)
            {
                if (e.Door != null) doors.Add(e);
            }
            foreach (var d in doors) d.Door.IsOpen = true;
            w.RefreshBlocking();
            int openArea = Flood(w, (int)Math.Round(IsoSliceWorldBuilder.StartGridX),
                (int)Math.Round(IsoSliceWorldBuilder.StartGridY), out _);

            // locked start: the same world with the gates shut
            foreach (var d in doors) d.Door.IsOpen = d.Door.IsLocked ? false : d.Door.IsOpen;
            w.RefreshBlocking();
            int lockedArea = Flood(w, (int)Math.Round(IsoSliceWorldBuilder.StartGridX),
                (int)Math.Round(IsoSliceWorldBuilder.StartGridY), out var lockedCells);

            Assert.Greater(openArea, 5000, "the unlocked city should be a large walkable space");
            float ratio = (float)lockedArea / Math.Max(1, openArea);
            NUnit.Framework.TestContext.WriteLine(
                $"[softlock] day-one reachable {lockedArea} / unlocked {openArea} = {ratio:P1}");
            Assert.That(ratio, Is.LessThanOrEqualTo(0.92f),
                $"day-one reachable area {ratio:P1} of the full city; the river cordon should cut the south bank");
            Assert.That(ratio, Is.GreaterThanOrEqualTo(0.30f),
                $"day-one reachable area {ratio:P1} is too small; the start region must stay playable");

            // the warehouse behind the wire-hook shutter must be sealed at day one
            var building = w.FindBuilding("hardware_warehouse");
            Assert.IsNotNull(building, "hardware_warehouse is missing");
            bool interiorReached = false;
            for (int y = building.InteriorMinY; y <= building.InteriorMaxY && !interiorReached; y++)
            {
                for (int x = building.InteriorMinX; x <= building.InteriorMaxX; x++)
                {
                    if (w.IsBlocked(x, y)) continue;
                    if (!lockedCells.Contains(new IsoCell(x, y))) continue;
                    interiorReached = true;
                    break;
                }
            }
            Assert.IsFalse(interiorReached,
                "the wire-hook warehouse should be unreachable while its gate is locked");
        }

        [Test]
        public void RiverCordonIsActuallyBuiltAlongTheShore()
        {
            var bundle = IsoSliceWorldBuilder.BuildSandbox(WorldSeed);
            var w = bundle.GroundWorld;
            int fences = 0;
            bool gate = false;
            foreach (var e in w.Entities)
            {
                if (e.Removed) continue;
                if (e.Id.StartsWith("river_cordon_", StringComparison.Ordinal)) fences++;
                if (string.Equals(e.Id, RiverCheckpointBuilder.GateDoorId, StringComparison.Ordinal))
                {
                    gate = true;
                    Assert.IsTrue(e.Door != null && e.Door.IsLocked, "river gate must start locked");
                    Assert.AreEqual("tool_wire_hook", e.Door.RequiredItemId, "river gate should need the wire hook");
                }
            }
            NUnit.Framework.TestContext.WriteLine($"[rivercordon] fence posts={fences}");
            Assert.Greater(fences, 380, $"expected a fence line along the whole shore, found {fences}");
            Assert.IsTrue(gate, "river checkpoint gate is missing");
            Assert.IsTrue(bundle.GatedWaypoints.Contains("south_ferry"),
                "south ferry waypoint must be registered as gated");
        }

        [Test]
        public void RiverCordonSealsTheSouthBankUntilTheGateIsForced()
        {
            var w = Build();
            var ferryLanding = new IsoCell(186, 282);

            foreach (var e in w.Entities)
            {
                if (e.Door != null) e.Door.IsOpen = e.Door.IsLocked ? false : e.Door.IsOpen;
            }
            w.RefreshBlocking();
            Flood(w, (int)Math.Round(IsoSliceWorldBuilder.StartGridX),
                (int)Math.Round(IsoSliceWorldBuilder.StartGridY), out var lockedCells);
            Assert.IsFalse(lockedCells.Contains(ferryLanding),
                "the south ferry landing should be sealed while the river gate is wire-locked");

            foreach (var e in w.Entities)
            {
                if (e.Door != null) e.Door.IsOpen = true;
            }
            w.RefreshBlocking();
            Flood(w, (int)Math.Round(IsoSliceWorldBuilder.StartGridX),
                (int)Math.Round(IsoSliceWorldBuilder.StartGridY), out var openCells);
            Assert.IsTrue(openCells.Contains(ferryLanding),
                "the ferry landing must be reachable once the river gate is forced open");
        }

        [Test]
        public void EveryEnterableBuildingStaysReachableWhenGatesAreForced()
        {
            var w = Build();
            foreach (var e in w.Entities)
            {
                if (e.Door != null) e.Door.IsOpen = true;
            }
            w.RefreshBlocking();
            int openArea = Flood(w, (int)Math.Round(IsoSliceWorldBuilder.StartGridX),
                (int)Math.Round(IsoSliceWorldBuilder.StartGridY), out var cells);

            Assert.Greater(openArea, 5000, "the unlocked city should be walkable");
            foreach (var b in w.Buildings)
            {
                bool interiorReachable = false;
                for (int y = b.InteriorMinY; y <= b.InteriorMaxY && !interiorReachable; y++)
                {
                    for (int x = b.InteriorMinX; x <= b.InteriorMaxX; x++)
                    {
                        if (!w.IsBlocked(x, y) && cells.Contains(new IsoCell(x, y)))
                        {
                            interiorReachable = true;
                            break;
                        }
                    }
                }
                Assert.IsTrue(interiorReachable, $"{b.Id} interior is not reachable even with every door forced open");
            }
        }
    }
}
