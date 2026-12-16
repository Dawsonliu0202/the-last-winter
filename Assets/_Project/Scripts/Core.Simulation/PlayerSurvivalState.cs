using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class AlcoholDropEntry
    {
        public int TriggerInMinutes { get; set; }
        public float BodyTempDropC { get; set; }
    }

    public sealed class ActiveIllness
    {
        public IllnessType Type { get; set; }
        public float Severity { get; set; } = 1.0f;
        public int MinutesActive { get; set; }
        public bool TreatedPartial { get; set; }
    }

    public sealed class PlayerSurvivalState
    {
        public float Health { get; set; } = 150f;
        public float BaseMaxHealth { get; set; } = 150f;
        public float Stamina { get; set; } = 120f;
        public float MaxStamina { get; set; } = 120f;
        public float Hunger { get; set; } = 150f;
        public float MaxHunger { get; set; } = 150f;
        public float Sanity { get; set; } = 100f;
        public float MaxSanity { get; set; } = 100f;

        public float Decency { get; set; } = 75f;  // 0..100
        public float Humanity { get; set; } = 50f; // 0..100
        public float CashYuan { get; set; } = 12.0f;

        // Zone & posture
        public ZoneId CurrentZone { get; set; } = ZoneId.BridgeHub;
        public int CurrentFloor { get; set; } = 0;
        public bool IsCrouching { get; set; }
        public bool IsRunning { get; set; }
        public bool IsAlive { get; set; } = true;
        public string DeathReason { get; set; } = string.Empty;

        // Coat & Axe & Tools
        public float CoatDurability { get; set; } = 100f; // 0..100
        public bool CoatLiningIsNewspaper { get; set; }
        public bool CoatLiningInstalled { get; set; }
        public float AxeDurability { get; set; } = 100f;  // 0..100
        public float AxeSharpness { get; set; } = 1.0f;   // 0.6..1.35
        public bool HasFireAxe { get; set; } = true;
        public bool HasWireHook { get; set; }
        public bool HasIronPot { get; set; } = true;
        public bool HasRadio { get; set; }
        public bool HasFlashlight { get; set; }
        public bool LightActive { get; set; }
        public float LightFuelMinutes { get; set; } = 60f;

        // Begging & Sleep & Buffs
        public bool IsBegging { get; set; }
        public BeggingZoneType BeggingZone { get; set; } = BeggingZoneType.SubwayExit;
        public int ContinuousBeggingMinutes { get; set; }
        public int BeggingMinuteAccumulator { get; set; }
        public string ActiveSleepShelterId { get; set; } = string.Empty;
        public int SleepRemainingMinutes { get; set; }
        public int WarmFoodBuffMinutes { get; set; }
        public int ColdWetExposureMinutes { get; set; }
        public int EmptyNestLonelyMinutes { get; set; }
        public bool IsMovingThisMinute { get; set; }
        public bool IsIndoorsDarkness { get; set; }

        public List<AlcoholDropEntry> PendingAlcoholDrops { get; } = new List<AlcoholDropEntry>();
        public List<ActiveIllness> Illnesses { get; } = new List<ActiveIllness>();
        public HashSet<string> CollectedMemoryIds { get; } = new HashSet<string>(StringComparer.Ordinal);
        public EndingType ReachedEnding { get; set; } = EndingType.None;
        public bool IsEndlessMode { get; set; }

        public float EffectiveMaxHealth
        {
            get
            {
                float maxHp = BaseMaxHealth;
                if (HasIllness(IllnessType.Frostbite))
                {
                    maxHp -= 15f;
                }
                return Math.Max(40f, maxHp);
            }
        }

        public bool HasIllness(IllnessType type)
        {
            for (int i = 0; i < Illnesses.Count; i++)
            {
                if (Illnesses[i].Type == type) return true;
            }
            return false;
        }

        public ActiveIllness GetIllness(IllnessType type)
        {
            for (int i = 0; i < Illnesses.Count; i++)
            {
                if (Illnesses[i].Type == type) return Illnesses[i];
            }
            return null;
        }
    }
}
