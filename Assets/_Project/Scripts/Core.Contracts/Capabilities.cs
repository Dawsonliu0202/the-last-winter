using System;
using System.Collections.Generic;

namespace ConcreteWinter.Core.Contracts
{
    public interface IActorContext
    {
        string ActorId { get; }
        Vector2D Position { get; }
        bool HasFireAxe { get; }
        bool HasWireHook { get; }
        bool IsWearingMask { get; }
        float AxeSharpness { get; }
        float ActorStrength { get; }
    }

    public readonly struct ChopResult
    {
        public bool Completed { get; }
        public float RemainingHealth { get; }
        public float StaminaCost { get; }
        public IReadOnlyList<ItemStack> DroppedItems { get; }

        public ChopResult(bool completed, float remainingHealth, float staminaCost, IReadOnlyList<ItemStack> droppedItems)
        {
            Completed = completed;
            RemainingHealth = remainingHealth;
            StaminaCost = staminaCost;
            DroppedItems = droppedItems ?? Array.Empty<ItemStack>();
        }
    }

    public readonly struct BreachProgress
    {
        public bool Breached { get; }
        public float ProgressNormalized { get; }
        public float NoiseEmittedMeters { get; }

        public BreachProgress(bool breached, float progressNormalized, float noiseEmittedMeters)
        {
            Breached = breached;
            ProgressNormalized = progressNormalized;
            NoiseEmittedMeters = noiseEmittedMeters;
        }
    }

    public enum LootState
    {
        Unsearched = 0,
        Searched = 1,
        Locked = 2,
        Empty = 3
    }

    public readonly struct ItemStack
    {
        public string ItemId { get; }
        public int Count { get; }

        public ItemStack(string itemId, int count)
        {
            ItemId = itemId ?? string.Empty;
            Count = count;
        }
    }

    public enum ShelterPartType
    {
        WindbreakWall = 0,
        SleepingLayer = 1,
        HeatStove = 2,
        AlertBell = 3,
        StorageBox = 4,
        RepairBench = 5
    }

    public interface IInteractable
    {
        string InteractionPromptKey { get; }
        bool CanInteract(IActorContext ctx);
    }

    public interface IChoppable
    {
        ChopResult ApplyChop(float axeSharpness, float actorStrength);
    }

    public interface IBreachable
    {
        float RequiredNoiseRadius { get; }
        BreachProgress ApplyBreach(float power);
    }

    public interface IBurnable
    {
        float BurnMinutes { get; }
        float HeatBonusC { get; }
        int SmokeLevel { get; }
    }

    public interface IHeatSource
    {
        string SourceId { get; }
        Vector2D Position { get; }
        bool IsActive { get; }
        float EffectiveRadius { get; }
        float GetHeatAtDistance(float distMeters);
    }

    public interface ILootable
    {
        LootState State { get; }
        IReadOnlyList<ItemStack> Open(bool hasWireHook);
    }

    public interface IShelterPart
    {
        ShelterPartType PartType { get; }
        int Tier { get; }
        float WindBlockBonus { get; }
    }
}
