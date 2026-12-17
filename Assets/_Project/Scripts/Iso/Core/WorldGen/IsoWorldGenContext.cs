using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;

namespace ConcreteWinter.Iso.Core.WorldGen
{
    public enum IsoLandmarkKind
    {
        District = 0,
        Building = 1,
        Shelter = 2,
        Trader = 3,
        Clue = 4,
        Nature = 5,
        Stairs = 6
    }

    public sealed class IsoMapLandmark
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string FloorId { get; set; } = IsoGameSession.GroundFloorId;
        public float GridX { get; set; }
        public float GridY { get; set; }
        public IsoLandmarkKind Kind { get; set; } = IsoLandmarkKind.Building;
        /// <summary>0 = visible at all zoom levels (districts), 1 = medium zoom (major buildings), 2 = high zoom (detail POIs).</summary>
        public int MinZoomTier { get; set; } = 1;
    }

    public sealed class IsoFloorRegistration
    {
        public string FloorId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int FloorIndex { get; set; }
        public IsoWorld World { get; set; }
    }

    public sealed class IsoWorldBundle
    {
        public int WorldSeed { get; set; }
        public IsoWorld GroundWorld { get; set; }
        public List<IsoFloorRegistration> Floors { get; } = new List<IsoFloorRegistration>();
        public List<IsoMapLandmark> Landmarks { get; } = new List<IsoMapLandmark>();
        public Dictionary<string, IsoCell> DistrictWaypoints { get; } = new Dictionary<string, IsoCell>(StringComparer.Ordinal);
        /// <summary>Waypoints that sit behind an area-scale soft lock (river cordon, checkpoint).</summary>
        public HashSet<string> GatedWaypoints { get; } = new HashSet<string>(StringComparer.Ordinal);
        public List<IsoCell> BuildingApproachCells { get; } = new List<IsoCell>();
        public List<string> SeedVariantTags { get; } = new List<string>();
    }

    /// <summary>
    /// Shared mutable context passed through the Stage 2 modular world generation pipeline
    /// (Terrain -> Roads -> 6 Districts -> Upper Floors -> Semi-Sandbox Seed Variator).
    /// </summary>
    public sealed class IsoWorldGenContext
    {
        public const int WorldWidth = 448;
        public const int WorldHeight = 320;

        public int WorldSeed { get; }
        public Random Rng { get; }
        public IsoWorld Ground { get; }
        public IsoWorldBundle Bundle { get; }

        /// <summary>Tracks cells directly in front of doors or stairs so scatter passes never block entrances.</summary>
        public HashSet<IsoCell> ReservedClearCells { get; } = new HashSet<IsoCell>();

        /// <summary>Secondary doors that SemiSandboxPoiVariator may toggle locked/unlocked by seed.</summary>
        public List<string> SeedToggleDoorIds { get; } = new List<string>();

        /// <summary>Secondary containers that SemiSandboxPoiVariator may add seed-dependent bonus loot to.</summary>
        public List<string> SeedLootContainerIds { get; } = new List<string>();

        /// <summary>Secondary bungalows that SemiSandboxPoiVariator may mark habitable or rubble-filled.</summary>
        public List<string> SeedOptionalBungalowIds { get; } = new List<string>();

        private int _autoEntityCounter;

        public IsoWorldGenContext(int worldSeed)
        {
            WorldSeed = worldSeed;
            Rng = new Random(worldSeed ^ 0x47524159);
            Ground = new IsoWorld(WorldWidth, WorldHeight);
            Bundle = new IsoWorldBundle
            {
                WorldSeed = worldSeed,
                GroundWorld = Ground
            };
            Bundle.Floors.Add(new IsoFloorRegistration
            {
                FloorId = IsoGameSession.GroundFloorId,
                DisplayName = "地面 · 灰港市",
                FloorIndex = 0,
                World = Ground
            });
        }

        public static int Hash(int x, int y, int salt = 0)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + salt * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return Math.Abs(h ^ (h >> 16));
            }
        }

        public string NextId(string prefix) => $"{prefix}_{++_autoEntityCounter}";

        public void RegisterUpperFloor(string floorId, string displayName, int floorIndex, IsoWorld floorWorld)
        {
            floorWorld.RefreshBlocking();
            Bundle.Floors.Add(new IsoFloorRegistration
            {
                FloorId = floorId,
                DisplayName = displayName,
                FloorIndex = floorIndex,
                World = floorWorld
            });
        }

        public void ReserveClearArea(int cx, int cy, int radius = 1)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    ReservedClearCells.Add(new IsoCell(cx + dx, cy + dy));
                }
            }
        }

        public void AddLandmark(string id, string name, float x, float y, IsoLandmarkKind kind, int minZoomTier = 1, string floorId = IsoGameSession.GroundFloorId)
        {
            Bundle.Landmarks.Add(new IsoMapLandmark
            {
                Id = id,
                Name = name,
                FloorId = floorId,
                GridX = x,
                GridY = y,
                Kind = kind,
                MinZoomTier = minZoomTier
            });
        }

        public void AddArea(IsoWorld w, string id, string displayName, int minX, int minY, int maxX, int maxY, bool isUnderpass = false, bool isIndoors = false)
        {
            w.AddArea(new IsoArea
            {
                Id = id,
                DisplayName = displayName,
                MinX = minX,
                MinY = minY,
                MaxX = maxX,
                MaxY = maxY,
                IsUnderpass = isUnderpass,
                IsIndoors = isIndoors
            });
        }

        // ------------------------------------------------------------------ shared entity helpers

        public static void SetWall(IsoWorld w, int x, int y, string buildingId, string artKey, bool hideWhenInside)
        {
            if (!w.InBounds(x, y)) return;
            w.SetWall(x, y, buildingId, artKey, hideWhenInside);
        }

        public static IsoEntity AddDoor(IsoWorld w, string id, string name, string art, int x, int y, string buildingId, bool locked, string soundKey,
            string requiredItemId = "", string noToolMessage = "")
        {
            if (w.FindEntity(id) != null) return w.FindEntity(id);
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Door,
                X = x,
                Y = y,
                BlocksMovement = true,
                BlocksSight = true,
                BuildingId = buildingId,
                Door = new IsoDoorState
                {
                    IsOpen = false,
                    IsLocked = locked,
                    Breakable = true,
                    RequiredItemId = requiredItemId ?? string.Empty,
                    NoToolMessage = noToolMessage ?? string.Empty,
                    SoundOpen = soundKey + "_open",
                    SoundClose = soundKey + "_close",
                    SoundLocked = soundKey + "_locked"
                }
            };
            e.Cells.Add(new IsoCell(x, y));
            return w.AddEntity(e);
        }

        public static IsoEntity AddContainer(IsoWorld w, string id, string name, string art, float x, float y,
            IsoCell[] cells, string buildingId, (string id, int count)[] loot, bool blocks)
        {
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Container,
                X = x,
                Y = y,
                BlocksMovement = blocks,
                BuildingId = buildingId,
                Container = new IsoContainerState { Capacity = 12 }
            };
            if (cells != null) e.Cells.AddRange(cells);
            if (loot != null)
            {
                for (int i = 0; i < loot.Length; i++)
                {
                    e.Container.Items.Add(new IsoItemStack(loot[i].id, loot[i].count));
                }
            }
            return w.AddEntity(e);
        }

        public static IsoEntity AddStove(IsoWorld w, string id, string name, string art, float x, float y, string buildingId, float fuelMinutes = 0f, bool initiallyLit = false)
        {
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Stove,
                X = x,
                Y = y,
                BlocksMovement = true,
                BuildingId = buildingId,
                Stove = new IsoStoveState { FuelMinutes = fuelMinutes, IsLit = initiallyLit }
            };
            e.Cells.Add(new IsoCell(IsoWorld.RoundToCell(x), IsoWorld.RoundToCell(y)));
            return w.AddEntity(e);
        }

        public static IsoEntity AddBed(IsoWorld w, string id, string name, string art, float x, float y, IsoCell[] cells, string buildingId)
        {
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Bed,
                X = x,
                Y = y,
                BlocksMovement = true,
                BuildingId = buildingId,
                Bed = new IsoBedState()
            };
            if (cells != null) e.Cells.AddRange(cells);
            return w.AddEntity(e);
        }

        public static IsoEntity AddPickup(IsoWorld w, string id, string name, string itemId, float x, float y, int count, string buildingId = "")
        {
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = "pickup",
                Kind = IsoEntityKind.Pickup,
                X = x,
                Y = y,
                BlocksMovement = false,
                BuildingId = buildingId,
                Pickup = new IsoPickupState { ItemId = itemId, Count = count }
            };
            e.Cells.Add(new IsoCell(IsoWorld.RoundToCell(x), IsoWorld.RoundToCell(y)));
            return w.AddEntity(e);
        }

        public static IsoEntity AddNpc(IsoWorld w, string id, string name, string art, float x, float y, IsoCell cell, string[] lines, bool canTrade = false, string portraitKey = "portrait_laozhou")
        {
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Npc,
                X = x,
                Y = y,
                BlocksMovement = true,
                Npc = new IsoNpcState
                {
                    NpcId = id,
                    PortraitKey = portraitKey,
                    Lines = lines,
                    CanTrade = canTrade
                }
            };
            e.Cells.Add(cell);
            return w.AddEntity(e);
        }

        public static IsoEntity AddDog(IsoWorld w, string id, string name, string art, float x, float y, IsoCell cell, string[] lines)
        {
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Dog,
                X = x,
                Y = y,
                BlocksMovement = false,
                Dog = new IsoDogState { DogId = id, Lines = lines }
            };
            e.Cells.Add(cell);
            return w.AddEntity(e);
        }

        public static IsoEntity AddDecor(IsoWorld w, string id, string name, string art, float x, float y,
            IsoCell[] cells, string buildingId = "", bool blocks = false, int sortBias = 0, bool cutaway = false)
        {
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Decor,
                X = x,
                Y = y,
                BlocksMovement = blocks,
                BuildingId = buildingId,
                SortBias = sortBias,
                CutawayWithBuilding = cutaway
            };
            if (cells != null) e.Cells.AddRange(cells);
            return w.AddEntity(e);
        }

        public static void AddRoofDecor(IsoWorld w, string buildingId, string id, string art, float x, float y)
        {
            var b = w.FindBuilding(buildingId);
            float height = b != null ? b.RoofLift : 2.25f;
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = string.Empty,
                ArtKey = art,
                Kind = IsoEntityKind.Decor,
                X = x,
                Y = y,
                BlocksMovement = false,
                BuildingId = buildingId,
                CutawayWithBuilding = true,
                RoofMounted = true,
                RoofHeight = height
            };
            e.Cells.Add(new IsoCell(IsoWorld.RoundToCell(x), IsoWorld.RoundToCell(y)));
            w.AddEntity(e);
        }

        public static void AttachShop(IsoWorld w, string entityId, string shopId)
        {
            var e = w.FindEntity(entityId);
            if (e == null) return;
            e.Shop = new IsoShopState
            {
                ShopId = shopId,
                DisplayName = IsoShopCatalog.GetDisplayName(shopId),
                BuysScrap = IsoShopCatalog.BuysScrap(shopId)
            };
        }

        public static IsoEntity AddStairs(IsoWorld w, string id, string label, float x, float y,
            string targetFloorId, float targetX, float targetY, string travelMessage = "", string buildingId = "")
        {
            var targetEnum = string.Equals(targetFloorId, IsoGameSession.GroundFloorId, StringComparison.Ordinal)
                ? IsoStairsTarget.GroundFloor
                : IsoStairsTarget.PharmacySecondFloor;
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = label,
                ArtKey = "prop_pallet",
                Kind = IsoEntityKind.Decor,
                X = x,
                Y = y,
                BlocksMovement = false,
                BuildingId = buildingId,
                Stairs = new IsoStairsState
                {
                    Label = label,
                    Target = targetEnum,
                    TargetFloorId = targetFloorId,
                    TravelMessage = travelMessage,
                    TargetX = targetX,
                    TargetY = targetY
                }
            };
            e.Cells.Add(new IsoCell(IsoWorld.RoundToCell(x), IsoWorld.RoundToCell(y)));
            return w.AddEntity(e);
        }

        public static IsoEntity AddResourceNode(IsoWorld w, string id, string name, string art, WorldNodeKind kind,
            float x, float y, float maxHealth, (string id, int count)[] loot, bool blocks, bool initiallyDepleted = false,
            bool locked = false, string memoryItemId = "", string buildingId = "")
        {
            var node = new WorldNodeState
            {
                NodeId = id,
                DisplayName = name,
                Kind = kind,
                Position = new Vector2D(x, y),
                MaxHealth = maxHealth,
                Health = maxHealth,
                IsDepleted = initiallyDepleted,
                IsLocked = locked,
                LootState = initiallyDepleted ? LootState.Searched : LootState.Unsearched,
                MemoryItemId = memoryItemId ?? string.Empty
            };
            if (loot != null)
            {
                for (int i = 0; i < loot.Length; i++)
                {
                    node.LootItems.Add(new ItemStack(loot[i].id, loot[i].count));
                }
            }
            var e = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Decor,
                X = x,
                Y = y,
                BlocksMovement = blocks,
                BuildingId = buildingId,
                Node = node
            };
            e.Cells.Add(new IsoCell(IsoWorld.RoundToCell(x), IsoWorld.RoundToCell(y)));
            return w.AddEntity(e);
        }
    }
}
