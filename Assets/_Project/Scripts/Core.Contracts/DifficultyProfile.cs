using System;

namespace ConcreteWinter.Core.Contracts
{
    public enum DifficultyPreset
    {
        Story = 0,
        Standard = 1,
        HardcoreIronman = 2,
        Custom = 3
    }

    public enum SavePolicy
    {
        FreeManualAndAuto = 0,
        ShelterManualAndAuto = 1,
        IronmanPermadeath = 2
    }

    [Serializable]
    public sealed class DifficultyProfile
    {
        public DifficultyPreset Preset { get; set; } = DifficultyPreset.Standard;
        public float AmbientTempOffsetCelsius { get; set; } = 0f;
        public float ThermalLossMultiplier { get; set; } = 1.0f;
        public float HungerDrainMultiplier { get; set; } = 1.0f;
        public float SanityDrainMultiplier { get; set; } = 1.0f;
        public float LootRichnessMultiplier { get; set; } = 1.0f;
        public float ShopPriceMultiplier { get; set; } = 1.0f;
        public float IllnessChanceMultiplier { get; set; } = 1.0f;
        public float EnemyAggroMultiplier { get; set; } = 1.0f;
        public SavePolicy SavePolicy { get; set; } = SavePolicy.ShelterManualAndAuto;
        public bool AllowDeathRewindToMorning { get; set; } = false;
    }

    public interface IReadOnlyDifficultyProvider
    {
        DifficultyProfile Current { get; }
    }

    public sealed class StaticDifficultyProvider : IReadOnlyDifficultyProvider
    {
        public DifficultyProfile Current { get; }

        public StaticDifficultyProvider(DifficultyProfile profile)
        {
            Current = profile ?? throw new ArgumentNullException(nameof(profile));
        }

        public static StaticDifficultyProvider CreateStandard() => new StaticDifficultyProvider(new DifficultyProfile());
    }
}
