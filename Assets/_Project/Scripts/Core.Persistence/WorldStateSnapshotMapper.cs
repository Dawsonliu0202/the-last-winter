using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Simulation;

namespace ConcreteWinter.Core.Persistence
{
    public static class WorldStateSnapshotMapper
    {
        public static WorldSaveData CaptureWorldData(SimulationEngine engine, GameMode mode)
        {
            if (engine == null) throw new ArgumentNullException(nameof(engine));

            var data = new WorldSaveData
            {
                SaveVersion = WorldSaveData.CurrentSchemaVersion,
                WorldSeed = engine.WorldSeed,
                Difficulty = engine.Difficulty.Current,
                GameMode = mode,
                DayCount = engine.Clock.Day,
                ClockMinutes = engine.Clock.MinuteOfDay,
                CurrentZone = engine.Survival.CurrentZone,
                CurrentFloor = engine.Survival.CurrentFloor,
                PlayerPosX = engine.Player.Position.X,
                PlayerPosZ = engine.Player.Position.Z,
                BodyTempC = engine.Player.BodyTempC,
                CoatWindproof = engine.Player.CoatWindproof,
                CoatWetness = engine.Player.CoatWetness,
                IsWearingMask = engine.Player.IsWearingMask,
                Health = engine.Survival.Health,
                Stamina = engine.Survival.Stamina,
                Hunger = engine.Survival.Hunger,
                Sanity = engine.Survival.Sanity,
                Decency = engine.Survival.Decency,
                Humanity = engine.Survival.Humanity,
                CashYuan = engine.Survival.CashYuan,
                CoatDurability = engine.Survival.CoatDurability,
                CoatLiningIsNewspaper = engine.Survival.CoatLiningIsNewspaper,
                CoatLiningInstalled = engine.Survival.CoatLiningInstalled,
                AxeDurability = engine.Survival.AxeDurability,
                AxeSharpness = engine.Survival.AxeSharpness,
                HasWireHook = engine.Survival.HasWireHook,
                HasIronPot = engine.Survival.HasIronPot,
                HasRadio = engine.Survival.HasRadio,
                LightActive = engine.Survival.LightActive,
                LightFuelMinutes = engine.Survival.LightFuelMinutes,
                WarmFoodBuffMinutes = engine.Survival.WarmFoodBuffMinutes,
                EmptyNestLonelyMinutes = engine.Survival.EmptyNestLonelyMinutes,
                IsAlive = engine.Survival.IsAlive,
                DeathReason = engine.Survival.DeathReason,
                ReachedEnding = engine.Survival.ReachedEnding,
                IsEndlessMode = engine.Survival.IsEndlessMode,
                InventoryCapacity = engine.Inventory.SlotCapacity,
                InventoryWaterproof = engine.Inventory.IsWaterproofReinforced,
                LaoZhouTrust = engine.Economy.LaoZhouTrust,
                LaoLangStatus = engine.AiEcosystem.LaoLangStatus,
                LaoLangTrust = engine.AiEcosystem.LaoLangTrust,
                LaoLangFedToday = engine.AiEcosystem.LaoLangFedToday,
                HasCookedHotFoodOnce = engine.Events.HasCookedHotFoodOnce,
                LastDynamicEventDay = engine.Events.LastDynamicEventDay
            };

            foreach (var item in engine.Inventory.Entries)
            {
                data.InventoryItems.Add(new InventoryItemEntry
                {
                    ItemId = item.ItemId,
                    Count = item.Count,
                    Spoilage = item.Spoilage,
                    RemainingShelfDays = item.RemainingShelfDays
                });
            }

            foreach (var ill in engine.Survival.Illnesses)
            {
                data.Illnesses.Add(new ActiveIllness
                {
                    Type = ill.Type,
                    Severity = ill.Severity,
                    MinutesActive = ill.MinutesActive,
                    TreatedPartial = ill.TreatedPartial
                });
            }

            foreach (var alc in engine.Survival.PendingAlcoholDrops)
            {
                data.PendingAlcoholDrops.Add(new AlcoholDropEntry
                {
                    TriggerInMinutes = alc.TriggerInMinutes,
                    BodyTempDropC = alc.BodyTempDropC
                });
            }

            data.CollectedMemoryIds.AddRange(engine.Survival.CollectedMemoryIds);
            data.TriggeredEventIds.AddRange(engine.Events.TriggeredEventIds);
            data.JournalEntries.AddRange(engine.Journal.Entries);

            foreach (var node in engine.World.Nodes.Values)
            {
                if (node.IsDepleted || !node.IsLocked && node.Health < node.MaxHealth || node.LootState != LootState.Unsearched)
                {
                    data.NodeDeltas.Add(new SavedNodeDelta
                    {
                        NodeId = node.NodeId,
                        Health = node.Health,
                        IsDepleted = node.IsDepleted,
                        IsLocked = node.IsLocked,
                        LootState = node.LootState,
                        RespawnAtMinute = node.RespawnAtMinute
                    });
                }
            }

            foreach (var s in engine.World.Shelters.Values)
            {
                var ss = new SavedShelterState
                {
                    ShelterId = s.ShelterId,
                    IsClaimed = s.IsClaimed,
                    WindbreakTier = s.WindbreakTier,
                    SleepingTier = s.SleepingTier,
                    StoveTier = s.StoveTier,
                    HasAlertBell = s.HasAlertBell,
                    HasStorageBox = s.HasStorageBox,
                    HasRepairBench = s.HasRepairBench,
                    RemainingFuelMinutes = s.RemainingFuelMinutes,
                    CurrentFireHeatBonusC = s.CurrentFireHeatBonusC,
                    CurrentSmokeLevel = s.CurrentSmokeLevel
                };
                foreach (var st in s.StorageItems)
                {
                    ss.StorageItems.Add(new InventoryItemEntry
                    {
                        ItemId = st.ItemId,
                        Count = st.Count,
                        Spoilage = st.Spoilage,
                        RemainingShelfDays = st.RemainingShelfDays
                    });
                }
                data.Shelters.Add(ss);
            }

            foreach (var npc in engine.AiEcosystem.Actors)
            {
                if (npc.Kind == NpcKind.Passerby) continue;
                data.NpcStates.Add(new SavedNpcState
                {
                    NpcId = npc.NpcId,
                    Zone = npc.Zone,
                    FloorIndex = npc.FloorIndex,
                    PosX = npc.Position.X,
                    PosZ = npc.Position.Z,
                    Health = npc.Health,
                    GuardState = npc.GuardState,
                    DogState = npc.DogState,
                    DogFeedCount = npc.DogFeedCount,
                    IsDefeated = npc.IsDefeated
                });
            }

            return data;
        }

        public static void UpdateMetaFromEngine(SaveSlotMeta meta, SimulationEngine engine)
        {
            meta.Difficulty = engine.Difficulty.Current;
            meta.DayCount = engine.Clock.Day;
            meta.ClockMinutes = engine.Clock.MinuteOfDay;
            meta.CurrentZoneId = engine.Survival.CurrentZone.ToString();
            meta.BodyTemp = engine.Player.BodyTempC;
            meta.CashYuan = engine.Survival.CashYuan;
            meta.GameMode = engine.Survival.IsEndlessMode ? GameMode.EndlessSandbox : meta.GameMode;
            meta.IsDeadTombstone = !engine.Survival.IsAlive && engine.Difficulty.Current.SavePolicy == SavePolicy.IronmanPermadeath;
            meta.DeathReason = engine.Survival.DeathReason;
            meta.SaveVersion = WorldSaveData.CurrentSchemaVersion;
        }

        public static SimulationEngine RestoreEngine(
            IConfigRepository configs,
            WorldSaveData save,
            IEventBus eventBus,
            IGameCommandDispatcher commands,
            IReadOnlyList<LegacyCorpseSeed> legacyCorpses = null)
        {
            var difficulty = new StaticDifficultyProvider(save.Difficulty ?? new DifficultyProfile());
            var engine = new SimulationEngine(
                configs,
                difficulty,
                eventBus,
                commands,
                startDay: Math.Max(1, save.DayCount),
                startMinuteOfDay: Math.Max(0, Math.Min(1439, save.ClockMinutes)),
                worldSeed: save.WorldSeed,
                legacyCorpses: legacyCorpses,
                startInEndlessMode: save.IsEndlessMode || save.GameMode == GameMode.EndlessSandbox);

            engine.Player.Position = new Vector2D(save.PlayerPosX, save.PlayerPosZ);
            engine.Player.BodyTempC = save.BodyTempC;
            engine.Player.CoatWindproof = save.CoatWindproof;
            engine.Player.CoatWetness = save.CoatWetness;
            engine.Player.IsWearingMask = save.IsWearingMask;

            engine.Survival.CurrentZone = save.CurrentZone;
            engine.Survival.CurrentFloor = save.CurrentFloor;
            engine.Survival.Health = save.Health;
            engine.Survival.Stamina = save.Stamina;
            engine.Survival.Hunger = save.Hunger;
            engine.Survival.Sanity = save.Sanity;
            engine.Survival.Decency = save.Decency;
            engine.Survival.Humanity = save.Humanity;
            engine.Survival.CashYuan = save.CashYuan;
            engine.Survival.CoatDurability = save.CoatDurability;
            engine.Survival.CoatLiningIsNewspaper = save.CoatLiningIsNewspaper;
            engine.Survival.CoatLiningInstalled = save.CoatLiningInstalled;
            engine.Survival.AxeDurability = save.AxeDurability;
            engine.Survival.AxeSharpness = save.AxeSharpness;
            engine.Survival.HasWireHook = save.HasWireHook;
            engine.Survival.HasIronPot = save.HasIronPot;
            engine.Survival.HasRadio = save.HasRadio;
            engine.Survival.LightActive = save.LightActive;
            engine.Survival.LightFuelMinutes = save.LightFuelMinutes;
            engine.Survival.WarmFoodBuffMinutes = save.WarmFoodBuffMinutes;
            engine.Survival.EmptyNestLonelyMinutes = save.EmptyNestLonelyMinutes;
            engine.Survival.IsAlive = save.IsAlive;
            engine.Survival.DeathReason = save.DeathReason ?? string.Empty;
            engine.Survival.ReachedEnding = save.ReachedEnding;
            engine.Survival.IsEndlessMode = save.IsEndlessMode;
            engine.Survival.IsIndoorsDarkness = save.CurrentZone == ZoneId.AbandonedMall;

            engine.Inventory.ClearAndLoad(save.InventoryItems, save.InventoryCapacity, save.InventoryWaterproof);
            engine.Survival.Illnesses.Clear();
            engine.Survival.Illnesses.AddRange(save.Illnesses);
            engine.Survival.PendingAlcoholDrops.Clear();
            engine.Survival.PendingAlcoholDrops.AddRange(save.PendingAlcoholDrops);
            engine.Survival.CollectedMemoryIds.Clear();
            foreach (string id in save.CollectedMemoryIds) engine.Survival.CollectedMemoryIds.Add(id);

            foreach (var nd in save.NodeDeltas)
            {
                if (engine.World.Nodes.TryGetValue(nd.NodeId, out var node))
                {
                    node.Health = nd.Health;
                    node.IsDepleted = nd.IsDepleted;
                    node.IsLocked = nd.IsLocked;
                    node.LootState = nd.LootState;
                    node.RespawnAtMinute = nd.RespawnAtMinute;
                }
            }

            foreach (var ss in save.Shelters)
            {
                if (engine.World.Shelters.TryGetValue(ss.ShelterId, out var shelter))
                {
                    shelter.IsClaimed = ss.IsClaimed;
                    shelter.WindbreakTier = ss.WindbreakTier;
                    shelter.SleepingTier = ss.SleepingTier;
                    shelter.StoveTier = ss.StoveTier;
                    shelter.HasAlertBell = ss.HasAlertBell;
                    shelter.HasStorageBox = ss.HasStorageBox;
                    shelter.HasRepairBench = ss.HasRepairBench;
                    shelter.RemainingFuelMinutes = ss.RemainingFuelMinutes;
                    shelter.CurrentFireHeatBonusC = ss.CurrentFireHeatBonusC;
                    shelter.CurrentSmokeLevel = ss.CurrentSmokeLevel;
                    shelter.StorageItems.Clear();
                    shelter.StorageItems.AddRange(ss.StorageItems);
                }
            }

            engine.Economy.LaoZhouTrust = save.LaoZhouTrust;
            engine.AiEcosystem.LaoLangStatus = save.LaoLangStatus;
            engine.AiEcosystem.LaoLangTrust = save.LaoLangTrust;
            engine.AiEcosystem.LaoLangFedToday = save.LaoLangFedToday;

            foreach (var sn in save.NpcStates)
            {
                for (int i = 0; i < engine.AiEcosystem.Actors.Count; i++)
                {
                    var a = engine.AiEcosystem.Actors[i];
                    if (a.NpcId == sn.NpcId)
                    {
                        a.Zone = sn.Zone;
                        a.FloorIndex = sn.FloorIndex;
                        a.Position = new Vector2D(sn.PosX, sn.PosZ);
                        a.Health = sn.Health;
                        a.GuardState = sn.GuardState;
                        a.DogState = sn.DogState;
                        a.DogFeedCount = sn.DogFeedCount;
                        a.IsDefeated = sn.IsDefeated;
                        break;
                    }
                }
            }

            engine.Events.LoadState(save.TriggeredEventIds, save.HasCookedHotFoodOnce, save.LastDynamicEventDay);
            engine.Journal.ClearAndLoad(save.JournalEntries);

            engine.Shelters.SyncHeatSources(engine.World, engine.Survival.CurrentZone, engine.Survival.CurrentFloor, engine.HeatSources);
            var w = engine.Weather.Evaluate(engine.Clock.CurrentTime);
            engine.Thermal.EvaluateSnapshotOnly(engine.Player, w);
            engine.PublishSnapshots();
            return engine;
        }
    }
}
