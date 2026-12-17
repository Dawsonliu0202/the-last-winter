using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class WorldNodeState : IInteractable, IChoppable, IBreachable, ILootable
    {
        public string NodeId { get; set; } = string.Empty;
        public ZoneId Zone { get; set; }
        public int FloorIndex { get; set; }
        public WorldNodeKind Kind { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public Vector2D Position { get; set; }
        public float Health { get; set; } = 100f;
        public float MaxHealth { get; set; } = 100f;
        public bool IsDepleted { get; set; }
        public bool IsLocked { get; set; }
        public LootState LootState { get; set; } = LootState.Unsearched;
        public long RespawnAtMinute { get; set; } = -1;
        public ZoneId PortalTargetZone { get; set; }
        public int PortalTargetFloor { get; set; }
        public string MemoryItemId { get; set; } = string.Empty;
        public List<ItemStack> LootItems { get; set; } = new List<ItemStack>();
        public string InteractionPromptKey => DisplayName;
        public LootState State => LootState;
        public float RequiredNoiseRadius => Kind == WorldNodeKind.RollingShutter ? 28f : (Kind == WorldNodeKind.ZooIronGate ? 22f : 14f);

        public bool CanInteract(IActorContext ctx)
        {
            if (IsDepleted && Kind != WorldNodeKind.ZonePortal && Kind != WorldNodeKind.LaoZhouShop
                && Kind != WorldNodeKind.ConvenienceStore && Kind != WorldNodeKind.Pharmacy && Kind != WorldNodeKind.AtmKiosk)
                return false;
            return true;
        }

        public ChopResult ApplyChop(float axeSharpness, float actorStrength)
        {
            if (IsDepleted || (Kind != WorldNodeKind.TreeBranchPile && Kind != WorldNodeKind.TreeStump && Kind != WorldNodeKind.WoodFurniture))
            {
                return new ChopResult(false, Health, 0f, Array.Empty<ItemStack>());
            }

            float dmg = (26f + actorStrength * 10f) * axeSharpness;
            Health = Math.Max(0f, Health - dmg);
            bool done = Health <= 0f;
            if (done) IsDepleted = true;

            var drops = done ? (IReadOnlyList<ItemStack>)new List<ItemStack>(LootItems) : Array.Empty<ItemStack>();
            return new ChopResult(done, Health, 18f, drops);
        }

        public BreachProgress ApplyBreach(float power)
        {
            if (!IsLocked || IsDepleted)
                return new BreachProgress(true, 1f, 0f);

            Health = Math.Max(0f, Health - power);
            bool breached = Health <= 0f;
            if (breached)
            {
                IsLocked = false;
                IsDepleted = true;
                LootState = LootState.Unsearched;
            }
            float norm = 1f - (Health / Math.Max(1f, MaxHealth));
            return new BreachProgress(breached, norm, RequiredNoiseRadius);
        }

        public IReadOnlyList<ItemStack> Open(bool hasWireHook)
        {
            if (IsLocked || LootState == LootState.Searched || LootState == LootState.Empty)
                return Array.Empty<ItemStack>();

            LootState = LootState.Searched;
            IsDepleted = true;
            var result = new List<ItemStack>(LootItems);
            if (hasWireHook && result.Count > 0 && Kind == WorldNodeKind.TrashBin)
            {
                // Wire hook increases scrap/bottle yield by +1 on trash bins
                var first = result[0];
                result[0] = new ItemStack(first.ItemId, first.Count + 1);
            }
            return result;
        }
    }

    public sealed class ShelterState : IHeatSource, IShelterPart
    {
        public string ShelterId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public ZoneId Zone { get; set; }
        public int FloorIndex { get; set; }
        public ShelterSiteType SiteType { get; set; }
        public Vector2D Position { get; set; }
        public bool IsClaimed { get; set; }
        public bool IsIndoors { get; set; }
        public bool FireAllowed { get; set; } = true;
        public float AmbientWarmthBonusC { get; set; }

        public int WindbreakTier { get; set; } // 0..3
        public int SleepingTier { get; set; }  // 0..3
        public int StoveTier { get; set; }     // 0..3
        public bool HasAlertBell { get; set; }
        public bool HasStorageBox { get; set; }
        public bool HasRepairBench { get; set; }

        public float RemainingFuelMinutes { get; set; }
        public float CurrentFireHeatBonusC { get; set; }
        public int CurrentSmokeLevel { get; set; }
        public bool IsFireLit => RemainingFuelMinutes > 0f;
        public bool IsActive => IsFireLit || AmbientWarmthBonusC > 0f;
        public string SourceId => ShelterId;
        public float EffectiveRadius => StoveTier >= 2 ? 3.5f : 2.8f;

        public ShelterPartType PartType => ShelterPartType.WindbreakWall;
        public int Tier => WindbreakTier;
        public float WindBlockBonus
        {
            get
            {
                float built = WindbreakTier switch
                {
                    1 => 0.40f,
                    2 => 0.75f,
                    3 => 0.95f,
                    _ => 0f
                };
                float siteBase = SiteType == ShelterSiteType.AtmKiosk || SiteType == ShelterSiteType.GuardBooth || SiteType == ShelterSiteType.RuinEnclosedRoom ? 0.85f : 0.10f;
                return Math.Max(siteBase, built);
            }
        }

        public List<InventoryItemEntry> StorageItems { get; } = new List<InventoryItemEntry>();

        public BeddingTier GetBeddingTier() => SleepingTier switch
        {
            1 => BeddingTier.Tier1Cardboard,
            2 => BeddingTier.Tier2FoamPad,
            3 => BeddingTier.Tier3RaisedBed,
            _ => BeddingTier.BareConcrete
        };

        public float GetHeatAtDistance(float distMeters)
        {
            if (distMeters < 0f || distMeters > EffectiveRadius) return 0f;

            float total = 0f;
            if (IsFireLit)
            {
                float stoveCenter = StoveTier switch
                {
                    1 => Math.Max(18f, CurrentFireHeatBonusC),
                    2 => Math.Max(30f, CurrentFireHeatBonusC + 6f),
                    3 => Math.Max(34f, CurrentFireHeatBonusC + 8f),
                    _ => Math.Max(16f, CurrentFireHeatBonusC)
                };
                total += stoveCenter / (1.0f + 0.25f * distMeters * distMeters);
            }
            if (AmbientWarmthBonusC > 0f)
            {
                total += AmbientWarmthBonusC / (1.0f + 0.15f * distMeters * distMeters);
            }
            return total;
        }
    }

    public sealed class LegacyCorpseSeed
    {
        public ZoneId Zone { get; set; }
        public float X { get; set; }
        public float Z { get; set; }
        public string Epitaph { get; set; } = string.Empty;
        public List<string> RelicItemIds { get; set; } = new List<string>();
    }

    public sealed class WorldState
    {
        public int WorldSeed { get; set; }
        public Dictionary<string, WorldNodeState> Nodes { get; } = new Dictionary<string, WorldNodeState>(StringComparer.Ordinal);
        public Dictionary<string, ShelterState> Shelters { get; } = new Dictionary<string, ShelterState>(StringComparer.Ordinal);
        public HashSet<string> UnlockedZoneDeltas { get; } = new HashSet<string>(StringComparer.Ordinal);

        public IEnumerable<WorldNodeState> GetNodesInZone(ZoneId zone, int floor = -999)
        {
            foreach (var n in Nodes.Values)
            {
                if (n.Zone == zone && (floor == -999 || n.FloorIndex == floor))
                    yield return n;
            }
        }

        public IEnumerable<ShelterState> GetSheltersInZone(ZoneId zone)
        {
            foreach (var s in Shelters.Values)
            {
                if (s.Zone == zone) yield return s;
            }
        }
    }
}
