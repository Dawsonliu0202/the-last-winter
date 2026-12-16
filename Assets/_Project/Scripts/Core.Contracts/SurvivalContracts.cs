using System;
using System.Collections.Generic;

namespace ConcreteWinter.Core.Contracts
{
    public enum IllnessType
    {
        Frostbite = 0,
        Gastroenteritis = 1,
        Laceration = 2,
        Fever = 3
    }

    public enum ZoneId
    {
        BridgeHub = 0,
        CommercialStreet = 1,
        OldResidential = 2,
        NorthWasteland = 3,
        UnfinishedBuilding = 4,
        AbandonedPark = 5,
        AbandonedMall = 6
    }

    public enum EndingType
    {
        None = 0,
        NamelessNight = 1,
        ConcreteGhost = 2,
        WalkTheRoadAgain = 3
    }

    public enum BeggingZoneType
    {
        StreetCorner = 0,
        SubwayExit = 1,
        CommercialEntrance = 2
    }

    public enum ShelterSiteType
    {
        BridgeUnderpass = 0,
        AtmKiosk = 1,
        AbandonedBungalow = 2,
        SteamVent = 3,
        GuardBooth = 4,
        RuinEnclosedRoom = 5
    }

    public enum WorldNodeKind
    {
        TrashBin = 0,
        BakeryBackdoor = 1,
        TreeBranchPile = 2,
        TreeStump = 3,
        WoodFurniture = 4,
        ScrapPile = 5,
        CoalPile = 6,
        RollingShutter = 7,
        ZooIronGate = 8,
        BrokenStairs = 9,
        GlassShards = 10,
        LaoZhouShop = 11,
        ConvenienceStore = 12,
        Pharmacy = 13,
        AtmKiosk = 14,
        ShelterAnchor = 15,
        ZonePortal = 16,
        MemoryClue = 17,
        LegacyCorpse = 18,
        RadioProp = 19,
        AccountantBox = 20
    }

    public enum NpcKind
    {
        Passerby = 0,
        SecurityGuard = 1,
        StrayDog = 2,
        Thug = 3,
        LaoZhou = 4,
        LaoLang = 5,
        RunawayYouth = 6
    }

    public enum StrayDogState
    {
        Foraging = 0,
        Watchful = 1,
        Hostile = 2,
        Flee = 3,
        Calm = 4,
        Trusted = 5
    }

    public enum GuardState
    {
        Patrol = 0,
        Alert = 1,
        Evict = 2,
        DenyService = 3
    }

    public enum LaoLangState
    {
        Dormant = 0,
        Dependent = 1,
        Mutual = 2,
        Departed = 3
    }

    public enum AudioCueId
    {
        FootstepSnow = 0,
        AxeChopWood = 1,
        AxeBreachMetal = 2,
        FireIgnite = 3,
        CookBoil = 4,
        CoinDrop = 5,
        GuardWhistle = 6,
        DogBark = 7,
        MaskToggle = 8,
        JournalWrite = 9,
        AlertBellRing = 10,
        RadioStatic = 11,
        GlassStep = 12
    }

    [Serializable]
    public sealed class InventorySlotSnapshot
    {
        public int SlotIndex { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public int Count { get; set; }
        public float WeightKg { get; set; }
        public float Spoilage { get; set; } // 0 = fresh, 1 = spoiled
        public float RemainingShelfDays { get; set; } = -1f;
    }

    public readonly struct SurvivalSnapshot
    {
        public float Health { get; }
        public float MaxHealth { get; }
        public float Stamina { get; }
        public float MaxStamina { get; }
        public float Hunger { get; }
        public float MaxHunger { get; }
        public float Sanity { get; }
        public float MaxSanity { get; }
        public float Decency { get; }
        public float Humanity { get; }
        public float CashYuan { get; }
        public float CarryWeightKg { get; }
        public float MaxCarryWeightKg { get; }
        public bool IsOverweight { get; }
        public bool IsBegging { get; }
        public bool IsSleeping { get; }
        public bool IsCrouching { get; }
        public bool IsAlive { get; }
        public ZoneId CurrentZone { get; }
        public int CurrentFloor { get; }
        public float MoveSpeedMultiplier { get; }
        public bool IsBleeding { get; }
        public bool HasIllness { get; }
        public bool IsLowSanityHallucinating { get; }

        public SurvivalSnapshot(
            float health, float maxHealth,
            float stamina, float maxStamina,
            float hunger, float maxHunger,
            float sanity, float maxSanity,
            float decency, float humanity, float cashYuan,
            float carryWeightKg, float maxCarryWeightKg,
            bool isBegging, bool isSleeping, bool isCrouching, bool isAlive,
            ZoneId currentZone, int currentFloor, float moveSpeedMultiplier,
            bool isBleeding, bool hasIllness, bool isLowSanityHallucinating)
        {
            Health = health;
            MaxHealth = maxHealth;
            Stamina = stamina;
            MaxStamina = maxStamina;
            Hunger = hunger;
            MaxHunger = maxHunger;
            Sanity = sanity;
            MaxSanity = maxSanity;
            Decency = decency;
            Humanity = humanity;
            CashYuan = cashYuan;
            CarryWeightKg = carryWeightKg;
            MaxCarryWeightKg = maxCarryWeightKg;
            IsOverweight = carryWeightKg > maxCarryWeightKg;
            IsBegging = isBegging;
            IsSleeping = isSleeping;
            IsCrouching = isCrouching;
            IsAlive = isAlive;
            CurrentZone = currentZone;
            CurrentFloor = currentFloor;
            MoveSpeedMultiplier = moveSpeedMultiplier;
            IsBleeding = isBleeding;
            HasIllness = hasIllness;
            IsLowSanityHallucinating = isLowSanityHallucinating;
        }
    }

    [Serializable]
    public sealed class StoryEventOption
    {
        public string OptionId { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Hint { get; set; } = string.Empty;
    }

    [Serializable]
    public sealed class StoryEventPrompt
    {
        public string EventId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public List<StoryEventOption> Options { get; set; } = new List<StoryEventOption>();
    }

    [Serializable]
    public sealed class JournalEntryRecord
    {
        public int Day { get; set; }
        public string Clock { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public bool DistortedByLowSanity { get; set; }
    }

    public readonly struct GameActionResult
    {
        public bool Success { get; }
        public string Message { get; }

        public GameActionResult(bool success, string message)
        {
            Success = success;
            Message = message ?? string.Empty;
        }
    }
}
