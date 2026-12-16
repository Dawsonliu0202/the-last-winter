using System.Collections.Generic;
using ConcreteWinter.Iso.Core;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    /// <summary>
    /// Guards the expanded 68x52 Grayport slice: every enterable building must have a
    /// visible door, its interior must be reachable through that door once it is open,
    /// and the authored district must be internally consistent.
    /// </summary>
    public sealed class IsoWorldExpansionTests
    {
        [Test]
        public void WorldIsExpandedAndStartIsWalkable()
        {
            var world = IsoSliceWorldBuilder.Build();
            Assert.GreaterOrEqual(world.Width, 60);
            Assert.GreaterOrEqual(world.Height, 48);
            Assert.AreEqual(IsoSliceWorldBuilder.Width, world.Width);
            Assert.AreEqual(IsoSliceWorldBuilder.Height, world.Height);
            Assert.IsFalse(world.IsBlocked(IsoWorld.RoundToCell(IsoSliceWorldBuilder.StartGridX), IsoWorld.RoundToCell(IsoSliceWorldBuilder.StartGridY)));
        }

        [Test]
        public void EntityAndBuildingIdsAreUnique()
        {
            var world = IsoSliceWorldBuilder.Build();
            var entityIds = new HashSet<string>();
            foreach (var entity in world.Entities)
            {
                Assert.IsTrue(entityIds.Add(entity.Id), "duplicate entity id: " + entity.Id);
                Assert.IsTrue(world.InBounds(IsoWorld.RoundToCell(entity.X), IsoWorld.RoundToCell(entity.Y)), "entity out of bounds: " + entity.Id);
            }
            var buildingIds = new HashSet<string>();
            foreach (var building in world.Buildings)
            {
                Assert.IsTrue(buildingIds.Add(building.Id), "duplicate building id: " + building.Id);
            }
        }

        [Test]
        public void EveryDistrictBuildingHasADoorAndVisibleInterior()
        {
            var world = IsoSliceWorldBuilder.Build();
            Assert.GreaterOrEqual(world.Buildings.Count, 7);
            foreach (var building in world.Buildings)
            {
                Assert.IsTrue(building.IsEnterable, building.Id);
                Assert.IsTrue(building.InteriorMinX > building.MinX && building.InteriorMinY > building.MinY, building.Id);
                Assert.IsTrue(building.InteriorMaxX < building.MaxX && building.InteriorMaxY < building.MaxY, building.Id);
                Assert.IsFalse(string.IsNullOrEmpty(building.RoofArtKey), building.Id);

                IsoEntity door = null;
                foreach (var entity in world.Entities)
                {
                    if (entity.Door == null || entity.BuildingId != building.Id) continue;
                    Assert.IsFalse(world.GetTile(entity.Cells[0]).IsWall, "door overlaps a wall: " + entity.Id);
                    Assert.AreEqual(building, world.GetBuildingAt(entity.Cells[0].X, entity.Cells[0].Y), "door is not inside its building: " + entity.Id);
                    if (door == null) door = entity;
                }
                Assert.IsNotNull(door, "no door for " + building.Id);
            }
        }

        [Test]
        public void AllEnterableBuildingsCanBeEnteredThroughTheirDoors()
        {
            var world = IsoSliceWorldBuilder.Build();
            foreach (var building in world.Buildings)
            {
                var doors = new List<IsoEntity>();
                foreach (var entity in world.Entities)
                {
                    if (entity.Door != null && entity.BuildingId == building.Id) doors.Add(entity);
                }
                Assert.Greater(doors.Count, 0, building.Id);

                IsoCell start = default;
                bool foundOutside = false;
                foreach (var door in doors)
                {
                    IsoCell cell = door.Cells[0];
                    int[] dx = { 1, -1, 0, 0 };
                    int[] dy = { 0, 0, 1, -1 };
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cell.X + dx[d], ny = cell.Y + dy[d];
                        if (!world.InBounds(nx, ny)) continue;
                        if (world.GetBuildingAt(nx, ny) == building) continue;
                        if (world.IsBlocked(nx, ny)) continue;
                        start = new IsoCell(nx, ny);
                        foundOutside = true;
                        break;
                    }
                    if (foundOutside) break;
                }
                Assert.IsTrue(foundOutside, "no approachable outside cell for " + building.Id);

                bool wasOpen = doors[0].Door.IsOpen;
                foreach (var door in doors) door.Door.IsOpen = true;
                world.RefreshBlocking();

                IsoCell goal = default;
                bool foundInside = false;
                for (int y = building.InteriorMinY; y <= building.InteriorMaxY && !foundInside; y++)
                {
                    for (int x = building.InteriorMinX; x <= building.InteriorMaxX; x++)
                    {
                        if (world.IsBlocked(x, y)) continue;
                        goal = new IsoCell(x, y);
                        foundInside = true;
                        break;
                    }
                }
                Assert.IsTrue(foundInside, "no walkable interior cell for " + building.Id);

                var path = IsoPathfinder.FindPath(world, start, goal);
                Assert.IsNotNull(path, "no open-door path into " + building.Id);
                Assert.Greater(path.Count, 0, building.Id);

                foreach (var door in doors) door.Door.IsOpen = wasOpen;
                world.RefreshBlocking();
            }
        }
    }
}
