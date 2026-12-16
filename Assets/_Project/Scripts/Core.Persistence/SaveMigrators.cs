using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Persistence
{
    public sealed class V1ToV2SaveMigrator : ISaveMigrator
    {
        public int FromVersion => 1;
        public int ToVersion => 2;

        public WorldSaveData Migrate(WorldSaveData source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            source.SaveVersion = 2;
            source.Difficulty ??= new DifficultyProfile();
            source.InventoryItems ??= new List<Simulation.InventoryItemEntry>();
            source.Illnesses ??= new List<Simulation.ActiveIllness>();
            source.PendingAlcoholDrops ??= new List<Simulation.AlcoholDropEntry>();
            source.CollectedMemoryIds ??= new List<string>();
            source.ZoneDeltas ??= new Dictionary<string, string>();
            source.NodeDeltas ??= new List<SavedNodeDelta>();
            source.Shelters ??= new List<SavedShelterState>();
            source.NpcStates ??= new List<SavedNpcState>();
            source.TriggeredEventIds ??= new List<string>();
            source.JournalEntries ??= new List<JournalEntryRecord>();

            if (source.InventoryCapacity < 12) source.InventoryCapacity = 12;
            if (source.Health <= 0f && source.IsAlive) source.Health = 150f;
            if (source.Stamina <= 0f && source.IsAlive) source.Stamina = 120f;
            if (source.Hunger <= 0f && source.IsAlive) source.Hunger = 150f;
            if (source.Sanity <= 0f && source.IsAlive) source.Sanity = 100f;
            if (source.AxeSharpness <= 0f) source.AxeSharpness = 1.0f;
            if (source.CoatWindproof <= 0f) source.CoatWindproof = 0.45f;
            return source;
        }
    }

    public sealed class SaveMigrationPipeline
    {
        private readonly List<ISaveMigrator> _migrators = new List<ISaveMigrator>
        {
            new V1ToV2SaveMigrator()
        };

        public WorldSaveData MigrateToLatest(WorldSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            bool progressed = true;
            while (data.SaveVersion < WorldSaveData.CurrentSchemaVersion && progressed)
            {
                progressed = false;
                for (int i = 0; i < _migrators.Count; i++)
                {
                    if (_migrators[i].FromVersion == data.SaveVersion)
                    {
                        data = _migrators[i].Migrate(data);
                        progressed = true;
                        break;
                    }
                }
            }
            return data;
        }
    }
}
