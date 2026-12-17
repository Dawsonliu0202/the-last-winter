using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Integer tile coordinate. The continuous simulation uses the same coordinates as
    /// tile centres, so (9, 10) is the centre of cell (9, 10).
    /// </summary>
    public readonly struct IsoCell : IEquatable<IsoCell>
    {
        public int X { get; }
        public int Y { get; }

        public IsoCell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static IsoCell operator +(IsoCell a, IsoCell b) => new IsoCell(a.X + b.X, a.Y + b.Y);
        public static IsoCell operator -(IsoCell a, IsoCell b) => new IsoCell(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(IsoCell a, IsoCell b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(IsoCell a, IsoCell b) => !(a == b);

        public bool Equals(IsoCell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is IsoCell other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X},{Y})";
    }

    public enum IsoTileKind
    {
        Void = 0,
        Snow = 1,
        SnowDirt = 2,
        Road = 3,
        Sidewalk = 4,
        Ice = 5,
        UnderConcrete = 6,
        StoreFloor = 7,
        HomeFloor = 8
    }

    public enum IsoEntityKind
    {
        Decor = 0,
        Door = 1,
        Container = 2,
        Stove = 3,
        Bed = 4,
        Pickup = 5,
        Npc = 6,
        Dog = 7
    }

    /// <summary>
    /// Presentation-facing description of what an entity action opens. The simulation
    /// performs validation and effects for Immediate actions; modal actions are hosted by
    /// the presentation layer because they need a container/fuel/rest UI.
    /// </summary>
    public enum IsoActionType
    {
        Immediate = 0,
        OpenContainer = 1,
        OpenFuelPicker = 2,
        OpenRestPicker = 3,
        Dialogue = 4,
        OpenFeedPicker = 5,
        OpenCookPicker = 6,
        OpenTrade = 7,
        OpenShelter = 8
    }

    public static class IsoActionIds
    {
        public const string Open = "open";
        public const string Close = "close";
        public const string Breach = "breach";
        public const string Search = "search";
        public const string AddFuel = "add_fuel";
        public const string Ignite = "ignite";
        public const string Extinguish = "extinguish";
        public const string Cook = "cook";
        public const string Rest = "rest";
        public const string Take = "take";
        public const string Talk = "talk";
        public const string Trade = "trade";
        public const string Feed = "feed";
        public const string Pet = "pet";
        public const string Chop = "chop";
        public const string ChopHeavy = "chop_heavy";
        public const string BreachNode = "breach_node";
        public const string BreachNodeHeavy = "breach_node_heavy";
        public const string SearchNode = "search_node";
        public const string ReadClue = "read_clue";
        public const string DryCoat = "dry_coat";
        public const string RepairCoat = "repair_coat";
        public const string Shelter = "shelter";
        public const string UseStairs = "use_stairs";
    }

    public sealed class IsoActionOption
    {
        public string Id { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string ShortVerb { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public bool Enabled { get; set; } = true;
        public string DisabledReason { get; set; } = string.Empty;
        public IsoActionType Type { get; set; } = IsoActionType.Immediate;
        public string SfxKey { get; set; } = string.Empty;
    }

    public sealed class IsoItemStack
    {
        public string ItemId { get; set; } = string.Empty;
        public int Count { get; set; }

        public IsoItemStack() { }

        public IsoItemStack(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }
    }

    public sealed class IsoDoorState
    {
        public bool IsOpen { get; set; }
        public bool IsLocked { get; set; }
        public bool Breakable { get; set; } = true;
        /// <summary>
        /// Tool required to force this door. Empty means the fire axe. Used to build regional
        /// soft locks (a shutter wired shut needs the wire hook, not the axe) so the player
        /// cannot walk the whole city on day one.
        /// </summary>
        public string RequiredItemId { get; set; } = string.Empty;
        /// <summary>Player-facing reason shown when the required tool is missing.</summary>
        public string NoToolMessage { get; set; } = string.Empty;
        public string SoundOpen { get; set; } = "door_open";
        public string SoundClose { get; set; } = "door_close";
        public string SoundLocked { get; set; } = "door_locked";
    }

    public sealed class IsoContainerState
    {
        public List<IsoItemStack> Items { get; } = new List<IsoItemStack>();
        public int Capacity { get; set; } = 12;
        public bool Searched { get; set; }
        public string SearchSound { get; set; } = "search_cloth";
    }

    public sealed class IsoStoveState
    {
        public float FuelMinutes { get; set; }
        public bool IsLit { get; set; }
        public float LastFuelHeatBonusC { get; set; } = 22f;
        public int SmokeLevel { get; set; }
        public string CookMessage { get; set; } = string.Empty;
    }

    public sealed class IsoBedState
    {
        public string RestLabel { get; set; } = "躺下休息";
    }

    public sealed class IsoPickupState
    {
        public string ItemId { get; set; } = string.Empty;
        public int Count { get; set; } = 1;
    }

    public sealed class IsoNpcState
    {
        public string NpcId { get; set; } = string.Empty;
        public string PortraitKey { get; set; } = string.Empty;
        public string[] Lines { get; set; } = Array.Empty<string>();
        public bool CanTrade { get; set; }
    }

    public sealed class IsoDogState
    {
        public string DogId { get; set; } = "dog";
        public int FeedCount { get; set; }
        public bool IsTrusted { get; set; }
        public string[] Lines { get; set; } = Array.Empty<string>();
    }

    public enum IsoStairsTarget
    {
        PharmacySecondFloor = 1,
        GroundFloor = 0
    }

    public sealed class IsoStairsState
    {
        public string Label { get; set; } = "上楼";
        public IsoStairsTarget Target { get; set; } = IsoStairsTarget.PharmacySecondFloor;
        /// <summary>Generic floor id used by multi-building multi-floor worlds. When empty, falls back to Target.</summary>
        public string TargetFloorId { get; set; } = string.Empty;
        public string TravelMessage { get; set; } = string.Empty;
        public float TargetX { get; set; }
        public float TargetY { get; set; }
    }

    /// <summary>
    /// One interactive (or decorative) object in the continuous grid world. Optional
    /// state objects act like capability components: a cabinet may be a container, a
    /// stove has heat state, a door has lock/open state, and a single entity can carry
    /// more than one capability without adding new enum-wide switch branches.
    /// </summary>
    public sealed class IsoEntity
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string ArtKey { get; set; } = string.Empty;
        public IsoEntityKind Kind { get; set; } = IsoEntityKind.Decor;
        /// <summary>Visual anchor in continuous grid coordinates.</summary>
        public float X { get; set; }
        public float Y { get; set; }
        /// <summary>Cells occupied for blocking / interaction adjacency.</summary>
        public List<IsoCell> Cells { get; } = new List<IsoCell>();
        public bool BlocksMovement { get; set; }
        public bool BlocksSight { get; set; }
        public string BuildingId { get; set; } = string.Empty;
        /// <summary>Mounted decor (signs/awnings) also cut away while its building is active.</summary>
        public bool CutawayWithBuilding { get; set; }
        /// <summary>Roof vents/chimneys sit on the roof plane and disappear with the roof.</summary>
        public bool RoofMounted { get; set; }
        /// <summary>Height of the roof plane above the tile centre, in world units.</summary>
        public float RoofHeight { get; set; } = 2.25f;
        public bool Removed { get; set; }
        /// <summary>Render state can be pinned above roofs (e.g. tall signs).</summary>
        public int SortBias { get; set; }

        public IsoDoorState Door { get; set; }
        public IsoContainerState Container { get; set; }
        public IsoStoveState Stove { get; set; }
        public IsoBedState Bed { get; set; }
        public IsoPickupState Pickup { get; set; }
        public IsoNpcState Npc { get; set; }
        public IsoDogState Dog { get; set; }
        /// <summary>A counter or trader can carry a shop capability independently of a container.</summary>
        public IsoShopState Shop { get; set; }
        /// <summary>Resource/chop/breach capability. Reuses the tested WorldNodeState rules instead of
        /// maintaining a second implementation of health, loot and breach state.</summary>
        public WorldNodeState Node { get; set; }
        public IsoStairsState Stairs { get; set; }

        public bool IsInteractive =>
            Door != null || Container != null || Stove != null || Bed != null ||
            Pickup != null || Npc != null || Dog != null || Shop != null || Stairs != null ||
            (Node != null && Node.Kind != WorldNodeKind.GlassShards);

        public bool BlocksNow
        {
            get
            {
                if (Removed || !BlocksMovement) return false;
                if (Door != null) return !Door.IsOpen;
                return true;
            }
        }

        public bool IsAdjacentTo(IsoCell cell)
        {
            for (int i = 0; i < Cells.Count; i++)
            {
                int dx = Math.Abs(Cells[i].X - cell.X);
                int dy = Math.Abs(Cells[i].Y - cell.Y);
                if (dx <= 1 && dy <= 1) return true;
            }
            return false;
        }

        public float DistanceTo(float gridX, float gridY)
        {
            float best = float.MaxValue;
            if (Cells.Count == 0)
            {
                float dx = gridX - X;
                float dy = gridY - Y;
                return (float)Math.Sqrt(dx * dx + dy * dy);
            }

            for (int i = 0; i < Cells.Count; i++)
            {
                float dx = gridX - Cells[i].X;
                float dy = gridY - Cells[i].Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < best) best = d;
            }
            return best;
        }
    }

    public sealed class IsoBuilding
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        /// <summary>
        /// Building use program (store / pharmacy / bank / mall / residence / repair /
        /// bakery / park / zoo / industrial / ruin). Drives the facade identity kit:
        /// entrance fascia sign, awning and themed props.
        /// </summary>
        public string FacadeProgram { get; set; } = string.Empty;
        public int MinX { get; set; }
        public int MinY { get; set; }
        public int MaxX { get; set; }
        public int MaxY { get; set; }
        public int InteriorMinX { get; set; }
        public int InteriorMinY { get; set; }
        public int InteriorMaxX { get; set; }
        public int InteriorMaxY { get; set; }
        /// <summary>
        /// Non-rectangular footprint (L / U / corner notch). Null means the building is the
        /// plain bounding rectangle (legacy behaviour).
        /// </summary>
        public IsoFootprint Footprint { get; set; }
        public string RoofArtKey { get; set; } = "tile_roof_snow";
        public bool HideRoofWhenInside { get; set; } = true;
        public bool IsEnterable { get; set; } = true;
        /// <summary>Number of stacked wall blocks (1 = single storey, 2 = two storeys...).</summary>
        public int WallTiers { get; set; } = 1;
        /// <summary>World-space height of the roof plane above the tile centre.</summary>
        public float RoofLift => 2.25f * Math.Max(1, WallTiers);
    }

    public sealed class IsoArea
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int MinX { get; set; }
        public int MinY { get; set; }
        public int MaxX { get; set; }
        public int MaxY { get; set; }
        public bool IsUnderpass { get; set; }
        public bool IsIndoors { get; set; }
    }

    public sealed class IsoTile
    {
        public IsoTileKind Kind { get; set; } = IsoTileKind.Snow;
        public string ArtKey { get; set; } = "tile_snow_a";
        public string BuildingId { get; set; } = string.Empty;
        public bool IsWall { get; set; }
        public string WallArtKey { get; set; } = string.Empty;
        /// <summary>
        /// Optional sparse facade overlay drawn on top of <see cref="WallArtKey"/>
        /// (window / shutter / crack / stain / pipe / shop fascia). Empty means a plain
        /// base wall. Kept separate from the base key so repeating a wall never repeats
        /// a whole facade identity.
        /// </summary>
        public string WallDetailArtKey { get; set; } = string.Empty;
        public bool HideWallWhenInside { get; set; }

        public bool IsWalkableBase => !IsWall && Kind != IsoTileKind.Void;
    }
}
