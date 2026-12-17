using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Core.Simulation;
using Newtonsoft.Json;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Full lossless serializer/deserializer between the live 2D isometric session
    /// (<see cref="IsoGameSession"/>) and the existing SHA-256 atomic persistence format
    /// (<see cref="WorldSaveData"/> / <see cref="SaveSlotMeta"/>).
    /// </summary>
    public static class IsoWorldSaveMapper
    {
        public const string IsoPayloadKey = "iso_world_v1";

        [Serializable]
        private sealed class IsoPayload
        {
            public string CurrentFloorId { get; set; } = IsoGameSession.GroundFloorId;
            public string ActiveLightSourceId { get; set; } = string.Empty;
            public bool HasFlashlight { get; set; }
            public bool IsCrouching { get; set; }
            public bool IsBegging { get; set; }
            public int ContinuousBeggingMinutes { get; set; }
            public int BeggingMinuteAccumulator { get; set; }
            public BeggingZoneType BeggingZone { get; set; } = BeggingZoneType.SubwayExit;
            public bool HasRestedAtHome { get; set; }
            public int NightsSurvived { get; set; }
            public int LastMorningAutosaveDay { get; set; } = 1;
            public float BonusCarryWeightKg { get; set; }
            public List<SavedIsoFloor> Floors { get; set; } = new List<SavedIsoFloor>();
            public List<SavedIsoShelterMeta> ShelterExtras { get; set; } = new List<SavedIsoShelterMeta>();
        }

        [Serializable]
        private sealed class SavedIsoFloor
        {
            public string FloorId { get; set; } = string.Empty;
            public int[] DiscoveredXY { get; set; } = Array.Empty<int>();
            public List<SavedIsoDoor> Doors { get; set; } = new List<SavedIsoDoor>();
            public List<SavedIsoContainer> Containers { get; set; } = new List<SavedIsoContainer>();
            public List<SavedIsoStove> Stoves { get; set; } = new List<SavedIsoStove>();
            public List<SavedIsoNode> Nodes { get; set; } = new List<SavedIsoNode>();
            public List<SavedIsoDog> Dogs { get; set; } = new List<SavedIsoDog>();
            public List<string> RemovedEntityIds { get; set; } = new List<string>();
            public List<SavedIsoPickup> DynamicPickups { get; set; } = new List<SavedIsoPickup>();
        }

        [Serializable]
        private sealed class SavedIsoDoor
        {
            public string Id { get; set; } = string.Empty;
            public bool IsOpen { get; set; }
            public bool IsLocked { get; set; }
        }

        [Serializable]
        private sealed class SavedIsoContainer
        {
            public string Id { get; set; } = string.Empty;
            public bool Searched { get; set; }
            public List<IsoItemStack> Items { get; set; } = new List<IsoItemStack>();
        }

        [Serializable]
        private sealed class SavedIsoStove
        {
            public string Id { get; set; } = string.Empty;
            public float FuelMinutes { get; set; }
            public bool IsLit { get; set; }
            public float LastFuelHeatBonusC { get; set; }
            public int SmokeLevel { get; set; }
        }

        [Serializable]
        private sealed class SavedIsoNode
        {
            public string Id { get; set; } = string.Empty;
            public float Health { get; set; }
            public bool IsDepleted { get; set; }
            public bool IsLocked { get; set; }
            public LootState LootState { get; set; }
            public long RespawnAtMinute { get; set; } = -1;
        }

        [Serializable]
        private sealed class SavedIsoDog
        {
            public string Id { get; set; } = string.Empty;
            public int FeedCount { get; set; }
            public bool IsTrusted { get; set; }
            public float X { get; set; }
            public float Y { get; set; }
        }

        [Serializable]
        private sealed class SavedIsoPickup
        {
            public string Id { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public float X { get; set; }
            public float Y { get; set; }
            public string ItemId { get; set; } = string.Empty;
            public int Count { get; set; }
        }

        [Serializable]
        private sealed class SavedIsoShelterMeta
        {
            public string ShelterId { get; set; } = string.Empty;
            public string StorageEntityId { get; set; } = string.Empty;
            public float StorageX { get; set; }
            public float StorageY { get; set; }
            public List<IsoItemStack> StorageItems { get; set; } = new List<IsoItemStack>();
        }

        public static DifficultyProfile CloneDifficulty(DifficultyProfile src)
        {
            if (src == null) return new DifficultyProfile();
            return new DifficultyProfile
            {
                Preset = src.Preset,
                AmbientTempOffsetCelsius = src.AmbientTempOffsetCelsius,
                ThermalLossMultiplier = src.ThermalLossMultiplier,
                HungerDrainMultiplier = src.HungerDrainMultiplier,
                SanityDrainMultiplier = src.SanityDrainMultiplier,
                LootRichnessMultiplier = src.LootRichnessMultiplier,
                ShopPriceMultiplier = src.ShopPriceMultiplier,
                IllnessChanceMultiplier = src.IllnessChanceMultiplier,
                EnemyAggroMultiplier = src.EnemyAggroMultiplier,
                SavePolicy = src.SavePolicy,
                AllowDeathRewindToMorning = src.AllowDeathRewindToMorning
            };
        }

        public static WorldSaveData CaptureWorldData(IsoGameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            var mode = (session.Survival.IsEndlessMode || session.RunConfig.EndlessMode)
                ? GameMode.EndlessSandbox
                : GameMode.Story45Days;

            var data = new WorldSaveData
            {
                SaveVersion = WorldSaveData.CurrentSchemaVersion,
                WorldSeed = session.RunConfig.WorldSeed,
                Difficulty = CloneDifficulty(session.Difficulty.Current),
                GameMode = mode,
                DayCount = session.Clock.Day,
                ClockMinutes = session.Clock.MinuteOfDay,
                CurrentZone = session.Survival.CurrentZone,
                CurrentFloor = session.Survival.CurrentFloor,
                PlayerPosX = session.PlayerGridX,
                PlayerPosZ = session.PlayerGridY,
                BodyTempC = session.Player.BodyTempC,
                CoatWindproof = session.Player.CoatWindproof,
                CoatWetness = session.Player.CoatWetness,
                IsWearingMask = session.Player.IsWearingMask,
                Health = session.Survival.Health,
                Stamina = session.Survival.Stamina,
                Hunger = session.Survival.Hunger,
                Sanity = session.Survival.Sanity,
                Decency = session.Survival.Decency,
                Humanity = session.Survival.Humanity,
                CashYuan = session.Survival.CashYuan,
                CoatDurability = session.Survival.CoatDurability,
                CoatLiningIsNewspaper = session.Survival.CoatLiningIsNewspaper,
                CoatLiningInstalled = session.Survival.CoatLiningInstalled,
                AxeDurability = session.Survival.AxeDurability,
                AxeSharpness = session.Survival.AxeSharpness,
                HasWireHook = session.Survival.HasWireHook,
                HasIronPot = session.Survival.HasIronPot,
                HasRadio = session.Survival.HasRadio,
                LightActive = session.Survival.LightActive,
                LightFuelMinutes = session.Survival.LightFuelMinutes,
                WarmFoodBuffMinutes = session.Survival.WarmFoodBuffMinutes,
                EmptyNestLonelyMinutes = session.Survival.EmptyNestLonelyMinutes,
                IsAlive = session.Survival.IsAlive,
                DeathReason = session.Survival.DeathReason ?? string.Empty,
                ReachedEnding = session.Survival.ReachedEnding,
                IsEndlessMode = session.Survival.IsEndlessMode,
                InventoryCapacity = session.Inventory.SlotCapacity,
                InventoryWaterproof = session.Inventory.IsWaterproofReinforced,
                LaoZhouTrust = session.Economy.LaoZhouTrust,
                LaoLangStatus = session.AiEcosystem.LaoLangStatus,
                LaoLangTrust = session.AiEcosystem.LaoLangTrust,
                LaoLangFedToday = session.AiEcosystem.LaoLangFedToday,
                HasCookedHotFoodOnce = session.Events.HasCookedHotFoodOnce,
                LastDynamicEventDay = session.Events.LastDynamicEventDay
            };

            foreach (var item in session.Inventory.Entries)
            {
                data.InventoryItems.Add(new InventoryItemEntry
                {
                    ItemId = item.ItemId,
                    Count = item.Count,
                    Spoilage = item.Spoilage,
                    RemainingShelfDays = item.RemainingShelfDays
                });
            }

            foreach (var ill in session.Survival.Illnesses)
            {
                data.Illnesses.Add(new ActiveIllness
                {
                    Type = ill.Type,
                    Severity = ill.Severity,
                    MinutesActive = ill.MinutesActive,
                    TreatedPartial = ill.TreatedPartial
                });
            }

            foreach (var alc in session.Survival.PendingAlcoholDrops)
            {
                data.PendingAlcoholDrops.Add(new AlcoholDropEntry
                {
                    TriggerInMinutes = alc.TriggerInMinutes,
                    BodyTempDropC = alc.BodyTempDropC
                });
            }

            data.CollectedMemoryIds.AddRange(session.Survival.CollectedMemoryIds);
            data.TriggeredEventIds.AddRange(session.Events.TriggeredEventIds);
            for (int i = 0; i < session.Journal.Entries.Count; i++)
            {
                var j = session.Journal.Entries[i];
                data.JournalEntries.Add(new JournalEntryRecord
                {
                    Day = j.Day,
                    Clock = j.Clock,
                    Title = j.Title,
                    Text = j.Text,
                    DistortedByLowSanity = j.DistortedByLowSanity
                });
            }

            foreach (var actor in session.AiEcosystem.Actors)
            {
                data.NpcStates.Add(new SavedNpcState
                {
                    NpcId = actor.NpcId,
                    Zone = actor.Zone,
                    FloorIndex = actor.FloorIndex,
                    PosX = actor.Position.X,
                    PosZ = actor.Position.Z,
                    Health = actor.Health,
                    GuardState = actor.GuardState,
                    DogState = actor.DogState,
                    DogFeedCount = actor.DogFeedCount,
                    IsDefeated = actor.IsDefeated
                });
            }

            var payload = new IsoPayload
            {
                CurrentFloorId = session.CurrentFloorId,
                ActiveLightSourceId = session.ActiveLightSourceId,
                HasFlashlight = session.Survival.HasFlashlight,
                IsCrouching = session.Survival.IsCrouching,
                IsBegging = session.Survival.IsBegging,
                ContinuousBeggingMinutes = session.Survival.ContinuousBeggingMinutes,
                BeggingMinuteAccumulator = session.Survival.BeggingMinuteAccumulator,
                BeggingZone = session.Survival.BeggingZone,
                HasRestedAtHome = session.HasRestedAtHome,
                NightsSurvived = session.NightsSurvived,
                LastMorningAutosaveDay = session.LastMorningAutosaveDay,
                BonusCarryWeightKg = session.Inventory.BonusCarryWeightKg
            };

            // Capture shelters and their storage containers.
            var groundWorld = session.GetFloorWorld(IsoGameSession.GroundFloorId) ?? session.World;
            for (int i = 0; i < session.Shelters.Count; i++)
            {
                var site = session.Shelters[i];
                var s = site.State;
                var stoveEntity = groundWorld.FindEntity(site.StoveEntityId);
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
                    RemainingFuelMinutes = stoveEntity?.Stove != null ? stoveEntity.Stove.FuelMinutes : s.RemainingFuelMinutes,
                    CurrentFireHeatBonusC = stoveEntity?.Stove != null ? stoveEntity.Stove.LastFuelHeatBonusC : s.CurrentFireHeatBonusC,
                    CurrentSmokeLevel = stoveEntity?.Stove != null ? stoveEntity.Stove.SmokeLevel : s.CurrentSmokeLevel
                };
                data.Shelters.Add(ss);

                var extra = new SavedIsoShelterMeta
                {
                    ShelterId = s.ShelterId,
                    StorageEntityId = site.StorageEntityId ?? string.Empty
                };
                if (!string.IsNullOrEmpty(site.StorageEntityId))
                {
                    var storage = groundWorld.FindEntity(site.StorageEntityId);
                    if (storage?.Container != null)
                    {
                        extra.StorageX = storage.X;
                        extra.StorageY = storage.Y;
                        for (int k = 0; k < storage.Container.Items.Count; k++)
                        {
                            var st = storage.Container.Items[k];
                            extra.StorageItems.Add(new IsoItemStack(st.ItemId, st.Count));
                        }
                    }
                }
                payload.ShelterExtras.Add(extra);
            }

            // Capture every registered floor's entities and discovery fog.
            foreach (var kv in session.FloorWorlds)
            {
                string floorId = kv.Key;
                var world = kv.Value;
                var savedFloor = new SavedIsoFloor { FloorId = floorId };

                if (session.DiscoveredByFloorId.TryGetValue(floorId, out var disc) && disc.Count > 0)
                {
                    var xy = new int[disc.Count * 2];
                    int ptr = 0;
                    foreach (var cell in disc)
                    {
                        xy[ptr++] = cell.X;
                        xy[ptr++] = cell.Y;
                    }
                    savedFloor.DiscoveredXY = xy;
                }

                for (int i = 0; i < world.Entities.Count; i++)
                {
                    var e = world.Entities[i];
                    if (e.Removed)
                    {
                        savedFloor.RemovedEntityIds.Add(e.Id);
                        continue;
                    }

                    if (e.Door != null)
                    {
                        savedFloor.Doors.Add(new SavedIsoDoor
                        {
                            Id = e.Id,
                            IsOpen = e.Door.IsOpen,
                            IsLocked = e.Door.IsLocked
                        });
                    }

                    if (e.Container != null && !e.Id.StartsWith("shelter_storage_", StringComparison.Ordinal))
                    {
                        var sc = new SavedIsoContainer
                        {
                            Id = e.Id,
                            Searched = e.Container.Searched
                        };
                        for (int k = 0; k < e.Container.Items.Count; k++)
                        {
                            var st = e.Container.Items[k];
                            sc.Items.Add(new IsoItemStack(st.ItemId, st.Count));
                        }
                        savedFloor.Containers.Add(sc);
                    }

                    if (e.Stove != null)
                    {
                        savedFloor.Stoves.Add(new SavedIsoStove
                        {
                            Id = e.Id,
                            FuelMinutes = e.Stove.FuelMinutes,
                            IsLit = e.Stove.IsLit,
                            LastFuelHeatBonusC = e.Stove.LastFuelHeatBonusC,
                            SmokeLevel = e.Stove.SmokeLevel
                        });
                    }

                    if (e.Node != null)
                    {
                        var sn = new SavedIsoNode
                        {
                            Id = e.Id,
                            Health = e.Node.Health,
                            IsDepleted = e.Node.IsDepleted,
                            IsLocked = e.Node.IsLocked,
                            LootState = e.Node.LootState,
                            RespawnAtMinute = e.Node.RespawnAtMinute
                        };
                        savedFloor.Nodes.Add(sn);
                        data.NodeDeltas.Add(new SavedNodeDelta
                        {
                            NodeId = e.Id,
                            Health = e.Node.Health,
                            IsDepleted = e.Node.IsDepleted,
                            IsLocked = e.Node.IsLocked,
                            LootState = e.Node.LootState,
                            RespawnAtMinute = e.Node.RespawnAtMinute
                        });
                    }

                    if (e.Dog != null)
                    {
                        savedFloor.Dogs.Add(new SavedIsoDog
                        {
                            Id = e.Id,
                            FeedCount = e.Dog.FeedCount,
                            IsTrusted = e.Dog.IsTrusted,
                            X = e.X,
                            Y = e.Y
                        });
                    }

                    if (e.Pickup != null)
                    {
                        savedFloor.DynamicPickups.Add(new SavedIsoPickup
                        {
                            Id = e.Id,
                            DisplayName = e.DisplayName,
                            X = e.X,
                            Y = e.Y,
                            ItemId = e.Pickup.ItemId,
                            Count = e.Pickup.Count
                        });
                    }
                }

                payload.Floors.Add(savedFloor);
            }

            data.ZoneDeltas[IsoPayloadKey] = JsonConvert.SerializeObject(payload);
            return data;
        }

        public static void UpdateMetaFromSession(SaveSlotMeta meta, IsoGameSession session)
        {
            if (meta == null) throw new ArgumentNullException(nameof(meta));
            if (session == null) throw new ArgumentNullException(nameof(session));

            meta.Difficulty = CloneDifficulty(session.Difficulty.Current);
            meta.DayCount = session.Clock.Day;
            meta.ClockMinutes = session.Clock.MinuteOfDay;
            meta.CurrentZoneId = session.World != null
                ? session.World.GetLocationName(session.PlayerGridX, session.PlayerGridY)
                : session.Survival.CurrentZone.ToString();
            meta.BodyTemp = session.Player.BodyTempC;
            meta.CashYuan = session.Survival.CashYuan;
            meta.GameMode = (session.Survival.IsEndlessMode || session.RunConfig.EndlessMode)
                ? GameMode.EndlessSandbox
                : GameMode.Story45Days;
            meta.IsDeadTombstone = !session.Survival.IsAlive &&
                                   session.Difficulty.Current.SavePolicy == SavePolicy.IronmanPermadeath;
            meta.DeathReason = session.Survival.DeathReason ?? string.Empty;
            meta.SaveVersion = WorldSaveData.CurrentSchemaVersion;
            meta.EndingSummary = session.Survival.ReachedEnding != EndingType.None
                ? session.Survival.ReachedEnding.ToString()
                : string.Empty;
        }

        public static List<string> SelectRelicItemIds(IsoGameSession session)
        {
            var relics = new List<string>();
            if (session == null) return relics;
            var entries = session.Inventory.Entries;
            for (int i = 0; i < entries.Count && relics.Count < 3; i++)
            {
                string id = entries[i].ItemId;
                if (!string.IsNullOrEmpty(id) && !relics.Contains(id))
                {
                    relics.Add(id);
                }
            }
            return relics;
        }

        public static IsoGameSession RestoreSession(ConfigTables configs, WorldSaveData save)
        {
            if (configs == null) throw new ArgumentNullException(nameof(configs));
            if (save == null) throw new ArgumentNullException(nameof(save));

            var diff = CloneDifficulty(save.Difficulty);
            bool endless = save.IsEndlessMode || save.GameMode == GameMode.EndlessSandbox;
            var runConfig = new IsoRunConfig
            {
                StartDay = Math.Max(1, save.DayCount),
                StartMinuteOfDay = Math.Max(0, Math.Min(1439, save.ClockMinutes)),
                WorldSeed = save.WorldSeed,
                Difficulty = diff,
                EndlessMode = endless,
                Ironman = diff.SavePolicy == SavePolicy.IronmanPermadeath,
                ModeId = endless ? "endless" : "story"
            };

            var session = new IsoGameSession(configs, runConfig, titlePreview: false);

            IsoPayload payload = null;
            if (save.ZoneDeltas != null && save.ZoneDeltas.TryGetValue(IsoPayloadKey, out string rawPayload) && !string.IsNullOrEmpty(rawPayload))
            {
                payload = JsonConvert.DeserializeObject<IsoPayload>(rawPayload);
            }

            // Thermal & survival core state
            session.Player.BodyTempC = save.BodyTempC;
            session.Player.CoatWindproof = save.CoatWindproof;
            session.Player.CoatWetness = save.CoatWetness;
            session.Player.IsWearingMask = save.IsWearingMask;

            session.Survival.CurrentZone = save.CurrentZone;
            session.Survival.CurrentFloor = save.CurrentFloor;
            session.Survival.Health = save.Health;
            session.Survival.Stamina = save.Stamina;
            session.Survival.Hunger = save.Hunger;
            session.Survival.Sanity = save.Sanity;
            session.Survival.Decency = save.Decency;
            session.Survival.Humanity = save.Humanity;
            session.Survival.CashYuan = save.CashYuan;
            session.Survival.CoatDurability = save.CoatDurability;
            session.Survival.CoatLiningIsNewspaper = save.CoatLiningIsNewspaper;
            session.Survival.CoatLiningInstalled = save.CoatLiningInstalled;
            session.Survival.AxeDurability = save.AxeDurability;
            session.Survival.AxeSharpness = save.AxeSharpness;
            session.Survival.HasWireHook = save.HasWireHook;
            session.Survival.HasIronPot = save.HasIronPot;
            session.Survival.HasRadio = save.HasRadio;
            session.Survival.LightActive = save.LightActive;
            session.Survival.LightFuelMinutes = save.LightFuelMinutes;
            session.Survival.WarmFoodBuffMinutes = save.WarmFoodBuffMinutes;
            session.Survival.EmptyNestLonelyMinutes = save.EmptyNestLonelyMinutes;
            session.Survival.IsAlive = save.IsAlive;
            session.Survival.DeathReason = save.DeathReason ?? string.Empty;
            session.Survival.ReachedEnding = save.ReachedEnding;
            session.Survival.IsEndlessMode = save.IsEndlessMode;

            // Inventory + illnesses + alcohol drops + memories
            session.Inventory.ClearAndLoad(save.InventoryItems, save.InventoryCapacity, save.InventoryWaterproof);
            if (payload != null)
            {
                session.Inventory.SetCapacity(save.InventoryCapacity, save.InventoryWaterproof, payload.BonusCarryWeightKg);
                session.SetActiveLightSourceId(payload.ActiveLightSourceId);
                session.Survival.HasFlashlight = payload.HasFlashlight;
                session.Survival.IsCrouching = payload.IsCrouching;
                session.Survival.IsBegging = payload.IsBegging;
                session.Survival.ContinuousBeggingMinutes = payload.ContinuousBeggingMinutes;
                session.Survival.BeggingMinuteAccumulator = payload.BeggingMinuteAccumulator;
                session.Survival.BeggingZone = payload.BeggingZone;
                session.SetProgressCounters(payload.HasRestedAtHome, payload.NightsSurvived);
                session.SetMorningAutosaveDay(payload.LastMorningAutosaveDay);
            }

            session.Survival.Illnesses.Clear();
            if (save.Illnesses != null)
            {
                for (int i = 0; i < save.Illnesses.Count; i++)
                {
                    var ill = save.Illnesses[i];
                    session.Survival.Illnesses.Add(new ActiveIllness
                    {
                        Type = ill.Type,
                        Severity = ill.Severity,
                        MinutesActive = ill.MinutesActive,
                        TreatedPartial = ill.TreatedPartial
                    });
                }
            }

            session.Survival.PendingAlcoholDrops.Clear();
            if (save.PendingAlcoholDrops != null)
            {
                for (int i = 0; i < save.PendingAlcoholDrops.Count; i++)
                {
                    var a = save.PendingAlcoholDrops[i];
                    session.Survival.PendingAlcoholDrops.Add(new AlcoholDropEntry
                    {
                        TriggerInMinutes = a.TriggerInMinutes,
                        BodyTempDropC = a.BodyTempDropC
                    });
                }
            }

            session.Survival.CollectedMemoryIds.Clear();
            if (save.CollectedMemoryIds != null)
            {
                for (int i = 0; i < save.CollectedMemoryIds.Count; i++)
                {
                    session.Survival.CollectedMemoryIds.Add(save.CollectedMemoryIds[i]);
                }
            }

            // Story, journal & economy
            session.Events.LoadState(save.TriggeredEventIds, save.HasCookedHotFoodOnce, save.LastDynamicEventDay);
            session.Journal.ClearAndLoad(save.JournalEntries);
            session.Economy.LaoZhouTrust = save.LaoZhouTrust;

            // AI & Lao Lang
            session.AiEcosystem.LaoLangStatus = save.LaoLangStatus;
            session.AiEcosystem.LaoLangTrust = save.LaoLangTrust;
            session.AiEcosystem.LaoLangFedToday = save.LaoLangFedToday;
            if (save.NpcStates != null)
            {
                for (int i = 0; i < save.NpcStates.Count; i++)
                {
                    var sn = save.NpcStates[i];
                    for (int a = 0; a < session.AiEcosystem.Actors.Count; a++)
                    {
                        var actor = session.AiEcosystem.Actors[a];
                        if (!string.Equals(actor.NpcId, sn.NpcId, StringComparison.Ordinal)) continue;
                        actor.Zone = sn.Zone;
                        actor.FloorIndex = sn.FloorIndex;
                        actor.Position = new Vector2D(sn.PosX, sn.PosZ);
                        actor.Health = sn.Health;
                        actor.GuardState = sn.GuardState;
                        actor.DogState = sn.DogState;
                        actor.DogFeedCount = sn.DogFeedCount;
                        actor.IsDefeated = sn.IsDefeated;
                        break;
                    }
                }
            }

            // Shelters
            var shelterMetaById = new Dictionary<string, SavedIsoShelterMeta>(StringComparer.Ordinal);
            if (payload?.ShelterExtras != null)
            {
                for (int i = 0; i < payload.ShelterExtras.Count; i++)
                {
                    shelterMetaById[payload.ShelterExtras[i].ShelterId] = payload.ShelterExtras[i];
                }
            }

            if (save.Shelters != null)
            {
                for (int i = 0; i < save.Shelters.Count; i++)
                {
                    var ss = save.Shelters[i];
                    var site = session.GetShelterSite(ss.ShelterId);
                    if (site == null) continue;
                    site.State.IsClaimed = ss.IsClaimed;
                    site.State.WindbreakTier = ss.WindbreakTier;
                    site.State.SleepingTier = ss.SleepingTier;
                    site.State.StoveTier = ss.StoveTier;
                    site.State.HasAlertBell = ss.HasAlertBell;
                    site.State.HasStorageBox = ss.HasStorageBox;
                    site.State.HasRepairBench = ss.HasRepairBench;
                    site.State.RemainingFuelMinutes = ss.RemainingFuelMinutes;
                    site.State.CurrentFireHeatBonusC = ss.CurrentFireHeatBonusC;
                    site.State.CurrentSmokeLevel = ss.CurrentSmokeLevel;

                    if (ss.StoveTier > 0)
                    {
                        session.ApplyShelterUpgradeEffects(site, ShelterPartType.HeatStove, ss.StoveTier);
                    }
                    if (ss.HasStorageBox)
                    {
                        if (shelterMetaById.TryGetValue(ss.ShelterId, out var extra))
                        {
                            session.EnsureShelterStorageForRestore(site, extra.StorageEntityId, extra.StorageX, extra.StorageY, extra.StorageItems);
                        }
                        else
                        {
                            session.ApplyShelterUpgradeEffects(site, ShelterPartType.StorageBox, 1);
                        }
                    }
                }
            }

            // Floors: discovery, doors, containers, stoves, nodes, dogs, pickups
            if (payload?.Floors != null)
            {
                for (int f = 0; f < payload.Floors.Count; f++)
                {
                    var sf = payload.Floors[f];
                    var floorWorld = session.GetFloorWorld(sf.FloorId);
                    if (floorWorld == null) continue;

                    var disc = session.GetDiscoveredCells(sf.FloorId);
                    disc.Clear();
                    if (sf.DiscoveredXY != null)
                    {
                        for (int p = 0; p + 1 < sf.DiscoveredXY.Length; p += 2)
                        {
                            disc.Add(new IsoCell(sf.DiscoveredXY[p], sf.DiscoveredXY[p + 1]));
                        }
                    }

                    if (sf.RemovedEntityIds != null)
                    {
                        for (int r = 0; r < sf.RemovedEntityIds.Count; r++)
                        {
                            floorWorld.RemoveEntity(sf.RemovedEntityIds[r]);
                        }
                    }

                    if (sf.Doors != null)
                    {
                        for (int d = 0; d < sf.Doors.Count; d++)
                        {
                            var sd = sf.Doors[d];
                            var e = floorWorld.FindEntity(sd.Id);
                            if (e?.Door == null) continue;
                            e.Door.IsOpen = sd.IsOpen;
                            e.Door.IsLocked = sd.IsLocked;
                        }
                    }

                    if (sf.Containers != null)
                    {
                        for (int c = 0; c < sf.Containers.Count; c++)
                        {
                            var sc = sf.Containers[c];
                            var e = floorWorld.FindEntity(sc.Id);
                            if (e?.Container == null) continue;
                            e.Container.Searched = sc.Searched;
                            e.Container.Items.Clear();
                            if (sc.Items != null)
                            {
                                for (int k = 0; k < sc.Items.Count; k++)
                                {
                                    if (!string.IsNullOrEmpty(sc.Items[k].ItemId) && sc.Items[k].Count > 0)
                                    {
                                        e.Container.Items.Add(new IsoItemStack(sc.Items[k].ItemId, sc.Items[k].Count));
                                    }
                                }
                            }
                        }
                    }

                    if (sf.Stoves != null)
                    {
                        for (int s = 0; s < sf.Stoves.Count; s++)
                        {
                            var st = sf.Stoves[s];
                            var e = floorWorld.FindEntity(st.Id);
                            if (e?.Stove == null) continue;
                            e.Stove.FuelMinutes = st.FuelMinutes;
                            e.Stove.IsLit = st.IsLit;
                            e.Stove.LastFuelHeatBonusC = st.LastFuelHeatBonusC;
                            e.Stove.SmokeLevel = st.SmokeLevel;
                        }
                    }

                    if (sf.Nodes != null)
                    {
                        for (int n = 0; n < sf.Nodes.Count; n++)
                        {
                            var sn = sf.Nodes[n];
                            var e = floorWorld.FindEntity(sn.Id);
                            if (e?.Node == null) continue;
                            e.Node.Health = sn.Health;
                            e.Node.IsDepleted = sn.IsDepleted;
                            e.Node.IsLocked = sn.IsLocked;
                            e.Node.LootState = sn.LootState;
                            e.Node.RespawnAtMinute = sn.RespawnAtMinute;
                        }
                    }

                    if (sf.Dogs != null)
                    {
                        for (int dg = 0; dg < sf.Dogs.Count; dg++)
                        {
                            var sdg = sf.Dogs[dg];
                            var e = floorWorld.FindEntity(sdg.Id);
                            if (e?.Dog == null) continue;
                            e.Dog.FeedCount = sdg.FeedCount;
                            e.Dog.IsTrusted = sdg.IsTrusted;
                            e.X = sdg.X;
                            e.Y = sdg.Y;
                        }
                    }

                    if (sf.DynamicPickups != null)
                    {
                        for (int pk = 0; pk < sf.DynamicPickups.Count; pk++)
                        {
                            var spk = sf.DynamicPickups[pk];
                            var existing = floorWorld.FindEntity(spk.Id);
                            if (existing != null)
                            {
                                existing.Removed = false;
                                existing.X = spk.X;
                                existing.Y = spk.Y;
                                if (existing.Pickup != null)
                                {
                                    existing.Pickup.ItemId = spk.ItemId;
                                    existing.Pickup.Count = spk.Count;
                                }
                            }
                            else
                            {
                                var e = new IsoEntity
                                {
                                    Id = spk.Id,
                                    DisplayName = string.IsNullOrEmpty(spk.DisplayName) ? session.GetItemName(spk.ItemId) : spk.DisplayName,
                                    ArtKey = "pickup",
                                    Kind = IsoEntityKind.Pickup,
                                    X = spk.X,
                                    Y = spk.Y,
                                    BlocksMovement = false,
                                    Pickup = new IsoPickupState { ItemId = spk.ItemId, Count = spk.Count }
                                };
                                e.Cells.Add(new IsoCell(IsoWorld.RoundToCell(spk.X), IsoWorld.RoundToCell(spk.Y)));
                                floorWorld.AddEntity(e);
                            }
                        }
                    }

                    floorWorld.RefreshBlocking();
                }
            }

            // Restore floor placement, AI visuals, tools, coat & thermal evaluation.
            string targetFloorId = payload != null && !string.IsNullOrEmpty(payload.CurrentFloorId)
                ? payload.CurrentFloorId
                : (save.CurrentFloor == 1 ? IsoGameSession.PharmacyFloor2Id : IsoGameSession.GroundFloorId);
            session.RestoreFloorPlacement(targetFloorId, save.PlayerPosX, save.PlayerPosZ);
            session.SyncAiForRestore();
            session.SyncToolsForRestore();
            session.RefreshCoatStateForRestore();
            session.UpdateEnvironmentContext();
            session.Weather.Step(session.Clock.CurrentTime);
            session.Thermal.EvaluateSnapshotOnly(session.Player, session.Weather.Current);
            return session;
        }
    }
}
