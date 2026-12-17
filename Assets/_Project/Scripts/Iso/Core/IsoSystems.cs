using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Simulation;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>Bridges one authored shelter site to its bed, stove and optional storage box.</summary>
    public sealed class IsoShelterSite
    {
        public string Id { get; set; } = string.Empty;
        public ShelterState State { get; set; }
        public string BedEntityId { get; set; } = string.Empty;
        public string StoveEntityId { get; set; } = string.Empty;
        public string StorageEntityId { get; set; } = string.Empty;
    }

    /// <summary>
    /// Pure data describing how a single 45-day run starts. Story mode always starts on
    /// Day 1; the old slice started on Day 13 for a shorter demo, which hid most of the
    /// event spine. Difficulty is looked up from the generated config tables when a run
    /// begins, so presets and custom parameters are data rather than hard-coded numbers.
    /// </summary>
    public sealed class IsoRunConfig
    {
        public int StartDay { get; set; } = 1;
        public int StartMinuteOfDay { get; set; } = 390;
        public int WorldSeed { get; set; } = 20261215;
        public DifficultyProfile Difficulty { get; set; } = new DifficultyProfile();
        public bool EndlessMode { get; set; }
        public bool Ironman { get; set; }
        public string ModeId { get; set; } = "story";

        public static IsoRunConfig CreateDefault() => new IsoRunConfig();

        public static IsoRunConfig Create(IReadOnlyDictionary<DifficultyPreset, DifficultyPresetConfig> presets,
            DifficultyPreset preset, int seed, bool endless, bool ironman, int startDay = 1, int startMinute = 390)
        {
            DifficultyProfile profile;
            if (preset == DifficultyPreset.Custom)
            {
                profile = new DifficultyProfile { Preset = DifficultyPreset.Custom };
            }
            else if (presets != null && presets.TryGetValue(preset, out var cfg))
            {
                profile = cfg.ToDifficultyProfile();
            }
            else
            {
                profile = new DifficultyProfile { Preset = preset };
            }

            if (ironman)
            {
                profile.SavePolicy = SavePolicy.IronmanPermadeath;
                profile.AllowDeathRewindToMorning = false;
            }

            return new IsoRunConfig
            {
                Difficulty = profile,
                WorldSeed = seed,
                EndlessMode = endless,
                Ironman = ironman,
                StartDay = Math.Max(1, startDay),
                StartMinuteOfDay = Math.Max(0, Math.Min(1439, startMinute)),
                ModeId = endless ? "endless" : "story"
            };
        }
    }

    /// <summary>Shop capability attached to a counter or NPC. Kept data-only so both the
    /// simulation and UI can reason about it without Unity types.</summary>
    public sealed class IsoShopState
    {
        public string ShopId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool BuysScrap { get; set; }
    }

    public static class IsoShopCatalog
    {
        private static readonly Dictionary<string, string[]> Stocks = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "hub_laozhou", new[] { "tool_lighter", "mat_whetstone", "mat_sewing_kit", "mat_lock", "med_gauze", "med_antipyretic", "med_antidiarrheal" } },
            { "store", new[] { "food_steamed_bun", "food_water", "food_convenience_ramen", "food_cheap_liquor", "food_raw_noodles", "food_vinegar", "food_hot_soup", "food_roasted_sweet_potato", "fuel_coal_cinder", "tool_lighter", "tool_flashlight" } },
            { "pharmacy", new[] { "med_antipyretic", "med_antidiarrheal", "med_gauze", "med_vaseline", "med_alcohol", "mat_sewing_kit" } },
            { "repair_shop", new[] { "tool_flashlight", "tool_lighter", "mat_whetstone", "mat_lock", "mat_sewing_kit", "mat_old_quilt", "fuel_coal_cinder" } }
        };

        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "hub_laozhou", "老周废品站" },
            { "store", "24H 便利店" },
            { "pharmacy", "回春药房" },
            { "repair_shop", "老郑修理铺" }
        };

        public static IReadOnlyList<string> GetStock(string shopId)
        {
            return shopId != null && Stocks.TryGetValue(shopId, out var stock) ? stock : Array.Empty<string>();
        }

        public static string GetDisplayName(string shopId)
        {
            return shopId != null && Names.TryGetValue(shopId, out var name) ? name : shopId;
        }

        public static bool BuysScrap(string shopId) => string.Equals(shopId, "hub_laozhou", StringComparison.Ordinal);
    }
}
