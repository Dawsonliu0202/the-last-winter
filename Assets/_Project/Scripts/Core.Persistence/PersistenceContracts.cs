using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace ConcreteWinter.Core.Persistence
{
    public enum GameMode
    {
        Story45Days = 0,
        EndlessSandbox = 1
    }

    [Serializable]
    public sealed class SaveSlotMeta
    {
        public string SlotId { get; set; } = string.Empty;
        public string SlotName { get; set; } = string.Empty;

        [JsonConverter(typeof(StringEnumConverter))]
        public GameMode GameMode { get; set; } = GameMode.Story45Days;

        public DifficultyProfile Difficulty { get; set; } = new DifficultyProfile();
        public int DayCount { get; set; } = 1;
        public int ClockMinutes { get; set; } = 390;
        public string CurrentZoneId { get; set; } = "BridgeHub";
        public float BodyTemp { get; set; } = 37.0f;
        public float CashYuan { get; set; } = 12.0f;
        public bool IsDeadTombstone { get; set; } = false;
        public string DeathReason { get; set; } = string.Empty;
        public string LastSavedUtc { get; set; } = string.Empty;
        public int SaveVersion { get; set; } = 2;
        public string EndingSummary { get; set; } = string.Empty;
    }

    [Serializable]
    public sealed class BackupSlotInfo
    {
        public string FileName { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public int DayCount { get; set; }
        public string LastWriteUtc { get; set; } = string.Empty;
    }

    [Serializable]
    public sealed class LegacyCorpseRecord
    {
        public ZoneId Zone { get; set; }
        public float X { get; set; }
        public float Z { get; set; }
        public string Epitaph { get; set; } = string.Empty;
        public List<string> RelicItemIds { get; set; } = new List<string>();
    }

    [Serializable]
    public sealed class GlobalMetaData
    {
        public bool EndlessModeUnlocked { get; set; }
        public List<LegacyCorpseRecord> LegacyCorpseSites { get; set; } = new List<LegacyCorpseRecord>();
        public List<string> UnlockedAchievements { get; set; } = new List<string>();
    }

    [Serializable]
    public sealed class SavedNodeDelta
    {
        public string NodeId { get; set; } = string.Empty;
        public float Health { get; set; }
        public bool IsDepleted { get; set; }
        public bool IsLocked { get; set; }
        public LootState LootState { get; set; }
        public long RespawnAtMinute { get; set; } = -1;
    }

    [Serializable]
    public sealed class SavedShelterState
    {
        public string ShelterId { get; set; } = string.Empty;
        public bool IsClaimed { get; set; }
        public int WindbreakTier { get; set; }
        public int SleepingTier { get; set; }
        public int StoveTier { get; set; }
        public bool HasAlertBell { get; set; }
        public bool HasStorageBox { get; set; }
        public bool HasRepairBench { get; set; }
        public float RemainingFuelMinutes { get; set; }
        public float CurrentFireHeatBonusC { get; set; }
        public int CurrentSmokeLevel { get; set; }
        public List<InventoryItemEntry> StorageItems { get; set; } = new List<InventoryItemEntry>();
    }

    [Serializable]
    public sealed class SavedNpcState
    {
        public string NpcId { get; set; } = string.Empty;
        public ZoneId Zone { get; set; }
        public int FloorIndex { get; set; }
        public float PosX { get; set; }
        public float PosZ { get; set; }
        public float Health { get; set; }
        public GuardState GuardState { get; set; }
        public StrayDogState DogState { get; set; }
        public int DogFeedCount { get; set; }
        public bool IsDefeated { get; set; }
    }

    [Serializable]
    public sealed class WorldSaveData
    {
        public const int CurrentSchemaVersion = 2;

        public int SaveVersion { get; set; } = CurrentSchemaVersion;
        public int WorldSeed { get; set; } = 20261215;
        public DifficultyProfile Difficulty { get; set; } = new DifficultyProfile();
        public GameMode GameMode { get; set; } = GameMode.Story45Days;

        public int DayCount { get; set; } = 1;
        public int ClockMinutes { get; set; } = 390;
        public ZoneId CurrentZone { get; set; } = ZoneId.BridgeHub;
        public int CurrentFloor { get; set; }
        public float PlayerPosX { get; set; }
        public float PlayerPosZ { get; set; }

        // Thermal
        public float BodyTempC { get; set; } = 37.0f;
        public float CoatWindproof { get; set; } = 0.45f;
        public float CoatWetness { get; set; }
        public bool IsWearingMask { get; set; } = true;

        // Survival
        public float Health { get; set; } = 150f;
        public float Stamina { get; set; } = 120f;
        public float Hunger { get; set; } = 150f;
        public float Sanity { get; set; } = 100f;
        public float Decency { get; set; } = 75f;
        public float Humanity { get; set; } = 50f;
        public float CashYuan { get; set; } = 12f;
        public float CoatDurability { get; set; } = 100f;
        public bool CoatLiningIsNewspaper { get; set; }
        public bool CoatLiningInstalled { get; set; }
        public float AxeDurability { get; set; } = 100f;
        public float AxeSharpness { get; set; } = 1.0f;
        public bool HasWireHook { get; set; }
        public bool HasIronPot { get; set; } = true;
        public bool HasRadio { get; set; }
        public bool LightActive { get; set; }
        public float LightFuelMinutes { get; set; } = 60f;
        public int WarmFoodBuffMinutes { get; set; }
        public int EmptyNestLonelyMinutes { get; set; }
        public bool IsAlive { get; set; } = true;
        public string DeathReason { get; set; } = string.Empty;
        public EndingType ReachedEnding { get; set; } = EndingType.None;
        public bool IsEndlessMode { get; set; }

        // Inventory
        public int InventoryCapacity { get; set; } = 12;
        public bool InventoryWaterproof { get; set; }
        public List<InventoryItemEntry> InventoryItems { get; set; } = new List<InventoryItemEntry>();
        public List<ActiveIllness> Illnesses { get; set; } = new List<ActiveIllness>();
        public List<AlcoholDropEntry> PendingAlcoholDrops { get; set; } = new List<AlcoholDropEntry>();
        public List<string> CollectedMemoryIds { get; set; } = new List<string>();

        // World & Shelters & NPCs & Story
        public Dictionary<string, string> ZoneDeltas { get; set; } = new Dictionary<string, string>();
        public List<SavedNodeDelta> NodeDeltas { get; set; } = new List<SavedNodeDelta>();
        public List<SavedShelterState> Shelters { get; set; } = new List<SavedShelterState>();
        public float LaoZhouTrust { get; set; }
        public LaoLangState LaoLangStatus { get; set; } = LaoLangState.Dormant;
        public int LaoLangTrust { get; set; }
        public bool LaoLangFedToday { get; set; }
        public List<SavedNpcState> NpcStates { get; set; } = new List<SavedNpcState>();

        public List<string> TriggeredEventIds { get; set; } = new List<string>();
        public bool HasCookedHotFoodOnce { get; set; }
        public int LastDynamicEventDay { get; set; } = -10;
        public List<JournalEntryRecord> JournalEntries { get; set; } = new List<JournalEntryRecord>();
    }

    [Serializable]
    public sealed class SaveEnvelope
    {
        public int SchemaVersion { get; set; }
        public string Sha256 { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = string.Empty;
    }

    public interface ISaveMigrator
    {
        int FromVersion { get; }
        int ToVersion { get; }
        WorldSaveData Migrate(WorldSaveData source);
    }

    public interface ISaveRepository
    {
        IReadOnlyList<SaveSlotMeta> ListSlots();
        WorldSaveData LoadWorld(string slotId);
        void SaveAtomic(SaveSlotMeta meta, WorldSaveData data, bool createMorningBackup);
        IReadOnlyList<BackupSlotInfo> ListBackups(string slotId);
        WorldSaveData LoadBackup(string slotId, string backupFileName);
        void RenameSlot(string slotId, string newName);
        void DeleteSlot(string slotId);
        void SealIronmanTombstone(SaveSlotMeta meta, WorldSaveData data, IReadOnlyList<string> relicItemIds);
        GlobalMetaData LoadGlobalMeta();
        void SaveGlobalMeta(GlobalMetaData globalMeta);
    }
}
