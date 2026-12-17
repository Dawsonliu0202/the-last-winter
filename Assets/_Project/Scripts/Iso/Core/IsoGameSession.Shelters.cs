using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Simulation;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Two authored shelter sites (the underpass and the gatehouse) share the tested
    /// ShelterSimulator build tree. Tier upgrades change windblock, bedding, stove heat,
    /// night-alert and storage behaviour on the live Iso world.
    /// </summary>
    public sealed partial class IsoGameSession
    {
        private readonly List<IsoShelterSite> _shelters = new List<IsoShelterSite>();
        public IReadOnlyList<IsoShelterSite> Shelters => _shelters;

        private void RegisterIsoShelters()
        {
            _shelters.Clear();
            var underpass = new IsoShelterSite
            {
                Id = "iso_underpass",
                BedEntityId = "home_bedroll",
                StoveEntityId = "home_fire",
                State = new ShelterState
                {
                    ShelterId = "iso_underpass",
                    DisplayName = "高架桥洞",
                    Zone = ZoneId.BridgeHub,
                    FloorIndex = 0,
                    SiteType = ShelterSiteType.BridgeUnderpass,
                    Position = new Vector2D(22f, 100f),
                    IsIndoors = false,
                    FireAllowed = true
                }
            };
            var gatehouse = new IsoShelterSite
            {
                Id = "iso_gatehouse",
                BedEntityId = "gatehouse_bed",
                StoveEntityId = "gatehouse_stove",
                State = new ShelterState
                {
                    ShelterId = "iso_gatehouse",
                    DisplayName = "老居民楼门卫室",
                    Zone = ZoneId.OldResidential,
                    FloorIndex = 0,
                    SiteType = ShelterSiteType.GuardBooth,
                    Position = new Vector2D(90f, 80f),
                    IsIndoors = true,
                    FireAllowed = true
                }
            };
            var bungalow1 = new IsoShelterSite
            {
                Id = "iso_bungalow_1",
                BedEntityId = "bungalow1_bed",
                StoveEntityId = "bungalow1_stove",
                State = new ShelterState
                {
                    ShelterId = "iso_bungalow_1",
                    DisplayName = "待拆废弃平房·一号院",
                    Zone = ZoneId.BridgeHub,
                    FloorIndex = 0,
                    SiteType = ShelterSiteType.AbandonedBungalow,
                    Position = new Vector2D(15f, 129f),
                    IsIndoors = true,
                    FireAllowed = true
                }
            };
            var heatingWell = new IsoShelterSite
            {
                Id = "iso_heating_well",
                BedEntityId = "heating_well_bed",
                StoveEntityId = "heating_well_pipe",
                State = new ShelterState
                {
                    ShelterId = "iso_heating_well",
                    DisplayName = "地下暖气管道井",
                    Zone = ZoneId.BridgeHub,
                    FloorIndex = 0,
                    SiteType = ShelterSiteType.SteamVent,
                    Position = new Vector2D(15f, 68f),
                    IsIndoors = true,
                    FireAllowed = true
                }
            };
            var atmKiosk = new IsoShelterSite
            {
                Id = "iso_atm_kiosk",
                BedEntityId = "atm_bench_bed",
                StoveEntityId = string.Empty,
                State = new ShelterState
                {
                    ShelterId = "iso_atm_kiosk",
                    DisplayName = "24H 银行 ATM 隔间",
                    Zone = ZoneId.CommercialStreet,
                    FloorIndex = 0,
                    SiteType = ShelterSiteType.AtmKiosk,
                    Position = new Vector2D(94f, 104f),
                    IsIndoors = true,
                    FireAllowed = false
                }
            };
            var rangerCabin = new IsoShelterSite
            {
                Id = "iso_ranger_cabin",
                BedEntityId = "ranger_bed",
                StoveEntityId = "ranger_stove",
                State = new ShelterState
                {
                    ShelterId = "iso_ranger_cabin",
                    DisplayName = "北郊废弃护林小屋",
                    Zone = ZoneId.NorthWasteland,
                    FloorIndex = 0,
                    SiteType = ShelterSiteType.AbandonedBungalow,
                    Position = new Vector2D(142f, 18f),
                    IsIndoors = true,
                    FireAllowed = true
                }
            };
            _shelters.Add(underpass);
            _shelters.Add(gatehouse);
            _shelters.Add(bungalow1);
            _shelters.Add(heatingWell);
            _shelters.Add(atmKiosk);
            _shelters.Add(rangerCabin);
            for (int i = 0; i < _shelters.Count; i++)
            {
                var state = _shelters[i].State;
                _aiWorld.Shelters[state.ShelterId] = state;
            }

            var gateStove = World.FindEntity("gatehouse_stove");
            if (gateStove?.Stove != null)
            {
                gateStove.Stove.CookMessage = "门卫室铁炉";
            }
        }

        public IsoShelterSite GetShelterForBed(IsoEntity bed)
        {
            if (bed == null) return null;
            for (int i = 0; i < _shelters.Count; i++)
            {
                if (string.Equals(_shelters[i].BedEntityId, bed.Id, StringComparison.Ordinal)) return _shelters[i];
            }
            return null;
        }

        public IsoShelterSite GetShelterSite(string shelterId)
        {
            for (int i = 0; i < _shelters.Count; i++)
            {
                if (string.Equals(_shelters[i].State.ShelterId, shelterId, StringComparison.Ordinal)) return _shelters[i];
            }
            return null;
        }

        public IsoActionResult ClaimShelter(IsoEntity bed)
        {
            var site = GetShelterForBed(bed);
            if (site == null) return IsoActionResult.Fail("这里没有可认领的庇护所点位。");
            if (site.State.IsClaimed) return IsoActionResult.Fail("这个点位已经认领了。");
            site.State.IsClaimed = true;
            Notify($"认领了庇护所点位：{site.State.DisplayName}。接下来可以搭建防风墙、睡眠层和炉子。");
            NotifyChanged();
            return IsoActionResult.Ok($"认领了 {site.State.DisplayName}。", "ui_confirm");
        }

        public static int NextShelterTier(ShelterState state, ShelterPartType part)
        {
            switch (part)
            {
                case ShelterPartType.WindbreakWall: return state.WindbreakTier + 1;
                case ShelterPartType.SleepingLayer: return state.SleepingTier + 1;
                case ShelterPartType.HeatStove: return state.StoveTier + 1;
                case ShelterPartType.AlertBell: return state.HasAlertBell ? 2 : 1;
                case ShelterPartType.StorageBox: return state.HasStorageBox ? 2 : 1;
                case ShelterPartType.RepairBench: return state.HasRepairBench ? 2 : 1;
                default: return 99;
            }
        }

        public bool CanUpgradeShelter(IsoEntity bed, ShelterPartType part, out string reason)
        {
            reason = string.Empty;
            var site = GetShelterForBed(bed);
            if (site == null) { reason = "这里没有可建造的庇护所点位。"; return false; }
            int tier = NextShelterTier(site.State, part);
            var upgrade = Configs.GetShelterUpgrade(part, tier);
            if (upgrade == null) { reason = "该部件已达最高等级。"; return false; }
            for (int i = 0; i < upgrade.Ingredients.Count; i++)
            {
                var ing = upgrade.Ingredients[i];
                if (!Inventory.HasItem(ing.Id, ing.Count))
                {
                    reason = $"缺少材料：{GetItemName(ing.Id)} ×{ing.Count}";
                    return false;
                }
            }
            return true;
        }

        public IsoActionResult UpgradeShelter(IsoEntity bed, ShelterPartType part)
        {
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");
            var site = GetShelterForBed(bed);
            if (site == null) return IsoActionResult.Fail("这里没有可建造的庇护所点位。");
            if (!CanUpgradeShelter(bed, part, out string reason)) return IsoActionResult.Fail(reason);
            int tier = NextShelterTier(site.State, part);
            var upgrade = Configs.GetShelterUpgrade(part, tier);
            var result = ShelterRules.UpgradePart(site.State, part, Inventory, Clock, EventBus);
            if (!result.Success) return IsoActionResult.Fail(result.Message);

            AdvanceMinutesNoNotify(upgrade.MinutesCost);
            ApplyShelterUpgradeEffects(site, part, tier);
            UpdateEnvironmentContext();
            NotifyChanged();
            return IsoActionResult.Ok($"建造完成：{upgrade.Name}", "chop_wood");
        }

        internal void ApplyShelterUpgradeEffects(IsoShelterSite site, ShelterPartType part, int tier)
        {
            if (part == ShelterPartType.HeatStove)
            {
                if (_stoveByEntity.TryGetValue(site.StoveEntityId, out var source))
                {
                    source.BaseHeatC = tier >= 3 ? 38f : (tier == 2 ? 32f : 26f);
                    source.EffectiveRadius = tier >= 3 ? 4.5f : (tier == 2 ? 4.0f : 3.4f);
                }
            }
            else if (part == ShelterPartType.StorageBox)
            {
                EnsureShelterStorage(site);
            }
        }

        internal void EnsureShelterStorageForRestore(IsoShelterSite site, string entityId, float x, float y, IReadOnlyList<IsoItemStack> items)
        {
            if (site == null) return;
            var groundWorld = GetFloorWorld(GroundFloorId) ?? World;
            string resolvedId = string.IsNullOrEmpty(entityId) ? "shelter_storage_" + site.Id : entityId;
            var existing = groundWorld.FindEntity(resolvedId);
            if (existing == null)
            {
                var cell = new IsoCell(IsoWorld.RoundToCell(x), IsoWorld.RoundToCell(y));
                if (!groundWorld.InBounds(cell.X, cell.Y) || !groundWorld.IsFootprintCellFree(cell))
                {
                    var free = FindShelterFreeCell(site.State.Position.X, site.State.Position.Z);
                    if (!free.HasValue) return;
                    cell = free.Value;
                }
                existing = new IsoEntity
                {
                    Id = resolvedId,
                    DisplayName = site.State.DisplayName + "储物木箱",
                    ArtKey = "prop_storage_crate",
                    Kind = IsoEntityKind.Container,
                    X = cell.X,
                    Y = cell.Y,
                    BlocksMovement = true,
                    Container = new IsoContainerState { Capacity = 12, Searched = true, SearchSound = "cloth" }
                };
                existing.Cells.Add(cell);
                groundWorld.AddEntity(existing);
            }
            site.StorageEntityId = existing.Id;
            if (existing.Container != null && items != null)
            {
                existing.Container.Items.Clear();
                for (int i = 0; i < items.Count; i++)
                {
                    if (!string.IsNullOrEmpty(items[i].ItemId) && items[i].Count > 0)
                    {
                        existing.Container.Items.Add(new IsoItemStack(items[i].ItemId, items[i].Count));
                    }
                }
            }
        }

        private void EnsureShelterStorage(IsoShelterSite site)
        {
            if (!string.IsNullOrEmpty(site.StorageEntityId) && World.FindEntity(site.StorageEntityId) != null) return;
            var cellNullable = FindShelterFreeCell(site.State.Position.X, site.State.Position.Z);
            if (!cellNullable.HasValue) return;
            var cell = cellNullable.Value;
            string id = "shelter_storage_" + site.Id;
            var entity = new IsoEntity
            {
                Id = id,
                DisplayName = site.State.DisplayName + "储物木箱",
                ArtKey = "prop_storage_crate",
                Kind = IsoEntityKind.Container,
                X = cell.X,
                Y = cell.Y,
                BlocksMovement = true,
                Container = new IsoContainerState { Capacity = 12, Searched = true, SearchSound = "cloth" }
            };
            entity.Cells.Add(cell);
            World.AddEntity(entity);
            site.StorageEntityId = id;
        }

        private IsoCell? FindShelterFreeCell(float x, float y)
        {
            int cx = IsoWorld.RoundToCell(x);
            int cy = IsoWorld.RoundToCell(y);
            for (int r = 1; r <= 6; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int nx = cx + dx;
                        int ny = cy + dy;
                        if (!World.InBounds(nx, ny)) continue;
                        var cell = new IsoCell(nx, ny);
                        if (World.IsFootprintCellFree(cell)) return cell;
                    }
                }
            }
            return null;
        }

        public BeddingTier ResolveBeddingTier(IsoEntity bedEntity)
        {
            if (bedEntity == null) return BeddingTier.BareConcrete;
            var site = GetShelterForBed(bedEntity);
            BeddingTier baseTier = bedEntity.Id switch
            {
                "home_bedroll" => BeddingTier.Tier1Cardboard,
                "gatehouse_bed" => BeddingTier.Tier2FoamPad,
                "railway_bed" => BeddingTier.Tier3RaisedBed,
                _ => BeddingTier.Tier2FoamPad
            };
            if (site == null) return baseTier;
            BeddingTier built = site.State.SleepingTier switch
            {
                1 => BeddingTier.Tier1Cardboard,
                2 => BeddingTier.Tier2FoamPad,
                3 => BeddingTier.Tier3RaisedBed,
                _ => BeddingTier.BareConcrete
            };
            return (BeddingTier)Math.Max((int)baseTier, (int)built);
        }

        /// <summary>Called while sleeping; a built alert bell catches approaching thugs.</summary>
        public bool CheckShelterAlertBell()
        {
            for (int i = 0; i < _shelters.Count; i++)
            {
                var site = _shelters[i];
                if (!site.State.HasAlertBell) continue;
                if (!string.Equals(site.BedEntityId, Survival.ActiveSleepShelterId, StringComparison.Ordinal)) continue;
                for (int a = 0; a < AiEcosystem.Actors.Count; a++)
                {
                    var actor = AiEcosystem.Actors[a];
                    if (actor.IsDefeated || actor.Zone != Survival.CurrentZone) continue;
                    if (actor.Kind != NpcKind.Thug) continue;
                    float dx = actor.Position.X - PlayerGridX;
                    float dy = actor.Position.Z - PlayerGridY;
                    if (dx * dx + dy * dy <= 8.0f * 8.0f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public string GetActiveShelterName()
        {
            for (int i = 0; i < _shelters.Count; i++)
            {
                if (string.Equals(_shelters[i].BedEntityId, Survival.ActiveSleepShelterId, StringComparison.Ordinal))
                {
                    return _shelters[i].State.DisplayName;
                }
            }
            return string.Empty;
        }
    }
}
