#!/usr/bin/env python3
"""Luban-compatible schema validator and C# config code/data generator for Concrete Winter."""

from __future__ import annotations

import json
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[2]
CONFIG_SOURCE = ROOT / "ConfigSource"
OUTPUT_DATA_DIRS = [
    ROOT / "Assets" / "_Project" / "ConfigData",
    ROOT / "Assets" / "StreamingAssets" / "ConfigData",
]
OUTPUT_CODE_FILE = ROOT / "Assets" / "_Project" / "Scripts" / "Core.Data" / "Generated" / "ConfigModels.g.cs"

VALID_ITEM_CATEGORIES = {"Fuel", "Food", "Med", "Scrap", "Tool", "Gear", "Quest"}
VALID_WEATHER_STAGES = {"FreezingRain", "EarlySnow", "ExtremeBlizzard", "SpringThaw", "EndlessColdSnap"}
VALID_DIFFICULTY_PRESETS = {"Story", "Standard", "HardcoreIronman", "Custom"}
VALID_SAVE_POLICIES = {"FreeManualAndAuto", "ShelterManualAndAuto", "IronmanPermadeath"}
VALID_RECIPE_CATEGORIES = {"FieldCraft", "GearUpgrade", "StoveCook"}
VALID_SHELTER_PARTS = {"WindbreakWall", "SleepingLayer", "HeatStove", "AlertBell", "StorageBox", "RepairBench"}


def load_json(name: str) -> list[dict[str, Any]]:
    path = CONFIG_SOURCE / name
    with path.open("r", encoding="utf-8") as f:
        data = json.load(f)
    if not isinstance(data, list):
        raise ValueError(f"{name} must contain a JSON array")
    return data


def validate_items(items: list[dict[str, Any]]) -> set[str]:
    seen_ids: set[str] = set()
    required = {
        "id", "name", "category", "weightKg", "slotSize", "maxStack", "perishDays",
        "hungerRestore", "tempDelta", "sanityDelta", "fuelBurnMinutes", "fuelHeatBonus",
        "smokeLevel", "sellPrice", "buyPrice", "disassembleTo",
    }
    for idx, item in enumerate(items):
        missing = required - item.keys()
        if missing:
            raise ValueError(f"items.json[{idx}] missing fields: {sorted(missing)}")
        item_id = item["id"]
        if not isinstance(item_id, str) or not item_id.strip():
            raise ValueError(f"items.json[{idx}] invalid id")
        if item_id in seen_ids:
            raise ValueError(f"Duplicate item id: {item_id}")
        seen_ids.add(item_id)
        if item["category"] not in VALID_ITEM_CATEGORIES:
            raise ValueError(f"Item {item_id} invalid category: {item['category']}")
        if item["weightKg"] < 0 or item["slotSize"] < 1 or item["maxStack"] < 1:
            raise ValueError(f"Item {item_id} has invalid weight/slot/stack")
        if not (0 <= item["smokeLevel"] <= 3):
            raise ValueError(f"Item {item_id} smokeLevel must be 0..3")
    return seen_ids


def validate_weather(stages: list[dict[str, Any]]) -> None:
    seen: set[str] = set()
    required = {
        "stageId", "displayName", "startDay", "endDay", "dayMeanTempC", "nightMinTempC",
        "baseWindLevel", "baseWetnessRatePerMin", "baseSnowLevel",
        "sunriseMinutes", "sunsetMinutes", "visibilityMeters",
    }
    for idx, stage in enumerate(stages):
        missing = required - stage.keys()
        if missing:
            raise ValueError(f"weather_curve.json[{idx}] missing fields: {sorted(missing)}")
        sid = stage["stageId"]
        if sid not in VALID_WEATHER_STAGES:
            raise ValueError(f"Invalid stageId: {sid}")
        if sid in seen:
            raise ValueError(f"Duplicate stageId: {sid}")
        seen.add(sid)
        if stage["endDay"] < stage["startDay"]:
            raise ValueError(f"Stage {sid} endDay < startDay")
        if not (0.0 <= stage["baseSnowLevel"] <= 1.0):
            raise ValueError(f"Stage {sid} baseSnowLevel out of range 0..1")


def validate_presets(presets: list[dict[str, Any]]) -> None:
    seen: set[str] = set()
    required = {
        "preset", "displayName", "ambientTempOffsetCelsius", "thermalLossMultiplier",
        "hungerDrainMultiplier", "sanityDrainMultiplier", "lootRichnessMultiplier",
        "shopPriceMultiplier", "illnessChanceMultiplier", "enemyAggroMultiplier",
        "savePolicy", "allowDeathRewindToMorning",
    }
    for idx, p in enumerate(presets):
        missing = required - p.keys()
        if missing:
            raise ValueError(f"difficulty_presets.json[{idx}] missing fields: {sorted(missing)}")
        pid = p["preset"]
        if pid not in VALID_DIFFICULTY_PRESETS:
            raise ValueError(f"Invalid difficulty preset: {pid}")
        if pid in seen:
            raise ValueError(f"Duplicate difficulty preset: {pid}")
        seen.add(pid)
        if p["savePolicy"] not in VALID_SAVE_POLICIES:
            raise ValueError(f"Invalid savePolicy in {pid}: {p['savePolicy']}")


def validate_recipes(recipes: list[dict[str, Any]], valid_items: set[str]) -> None:
    seen: set[str] = set()
    required = {
        "id", "name", "category", "requiresFire", "requiresIronPot", "minutesCost",
        "outputItemId", "outputCount", "effectTag", "ingredients",
    }
    for idx, r in enumerate(recipes):
        missing = required - r.keys()
        if missing:
            raise ValueError(f"recipes.json[{idx}] missing fields: {sorted(missing)}")
        rid = r["id"]
        if rid in seen:
            raise ValueError(f"Duplicate recipe id: {rid}")
        seen.add(rid)
        if r["category"] not in VALID_RECIPE_CATEGORIES:
            raise ValueError(f"Invalid recipe category in {rid}: {r['category']}")
        if r["outputItemId"] and r["outputItemId"] not in valid_items:
            raise ValueError(f"Recipe {rid} unknown outputItemId: {r['outputItemId']}")
        for ing in r["ingredients"]:
            if ing["id"] not in valid_items:
                raise ValueError(f"Recipe {rid} unknown ingredient: {ing['id']}")


def validate_shelter_upgrades(upgrades: list[dict[str, Any]], valid_items: set[str]) -> None:
    seen: set[str] = set()
    required = {
        "id", "partType", "tier", "name", "windBlockValue", "heatValue",
        "smokeReduction", "minutesCost", "ingredients",
    }
    for idx, u in enumerate(upgrades):
        missing = required - u.keys()
        if missing:
            raise ValueError(f"shelter_upgrades.json[{idx}] missing fields: {sorted(missing)}")
        uid = u["id"]
        if uid in seen:
            raise ValueError(f"Duplicate shelter upgrade id: {uid}")
        seen.add(uid)
        if u["partType"] not in VALID_SHELTER_PARTS:
            raise ValueError(f"Invalid partType in {uid}: {u['partType']}")
        for ing in u["ingredients"]:
            if ing["id"] not in valid_items:
                raise ValueError(f"Shelter upgrade {uid} unknown ingredient: {ing['id']}")


CSHARP_TEMPLATE = """// <auto-generated>
// Generated by Tools/ConfigGen/gen_configs.py from ConfigSource/*.json (Luban-compatible schema).
// Do not edit manually; regenerate via `python Tools/ConfigGen/gen_configs.py`.
// </auto-generated>
#nullable enable

using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace ConcreteWinter.Core.Data.Generated
{
    public enum ItemCategory
    {
        Fuel = 0,
        Food = 1,
        Med = 2,
        Scrap = 3,
        Tool = 4,
        Gear = 5,
        Quest = 6
    }

    public enum RecipeCategory
    {
        FieldCraft = 0,
        GearUpgrade = 1,
        StoveCook = 2
    }

    public sealed class DisassembleEntry
    {
        [JsonProperty("id")]
        public string Id { get; private set; } = string.Empty;

        [JsonProperty("count")]
        public int Count { get; private set; }
    }

    public sealed class ItemConfig
    {
        [JsonProperty("id")]
        public string Id { get; private set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; private set; } = string.Empty;

        [JsonProperty("category")]
        [JsonConverter(typeof(StringEnumConverter))]
        public ItemCategory Category { get; private set; }

        [JsonProperty("weightKg")]
        public float WeightKg { get; private set; }

        [JsonProperty("slotSize")]
        public int SlotSize { get; private set; }

        [JsonProperty("maxStack")]
        public int MaxStack { get; private set; }

        [JsonProperty("perishDays")]
        public float PerishDays { get; private set; }

        [JsonProperty("hungerRestore")]
        public float HungerRestore { get; private set; }

        [JsonProperty("tempDelta")]
        public float TempDelta { get; private set; }

        [JsonProperty("sanityDelta")]
        public float SanityDelta { get; private set; }

        [JsonProperty("fuelBurnMinutes")]
        public float FuelBurnMinutes { get; private set; }

        [JsonProperty("fuelHeatBonus")]
        public float FuelHeatBonus { get; private set; }

        [JsonProperty("smokeLevel")]
        public int SmokeLevel { get; private set; }

        [JsonProperty("sellPrice")]
        public float SellPrice { get; private set; }

        [JsonProperty("buyPrice")]
        public float BuyPrice { get; private set; }

        [JsonProperty("disassembleTo")]
        public IReadOnlyList<DisassembleEntry> DisassembleTo { get; private set; } = Array.Empty<DisassembleEntry>();
    }

    public sealed class WeatherStageConfig
    {
        [JsonProperty("stageId")]
        [JsonConverter(typeof(StringEnumConverter))]
        public WeatherStageId StageId { get; private set; }

        [JsonProperty("displayName")]
        public string DisplayName { get; private set; } = string.Empty;

        [JsonProperty("startDay")]
        public int StartDay { get; private set; }

        [JsonProperty("endDay")]
        public int EndDay { get; private set; }

        [JsonProperty("dayMeanTempC")]
        public float DayMeanTempC { get; private set; }

        [JsonProperty("nightMinTempC")]
        public float NightMinTempC { get; private set; }

        [JsonProperty("baseWindLevel")]
        public int BaseWindLevel { get; private set; }

        [JsonProperty("baseWetnessRatePerMin")]
        public float BaseWetnessRatePerMin { get; private set; }

        [JsonProperty("baseSnowLevel")]
        public float BaseSnowLevel { get; private set; }

        [JsonProperty("sunriseMinutes")]
        public int SunriseMinutes { get; private set; }

        [JsonProperty("sunsetMinutes")]
        public int SunsetMinutes { get; private set; }

        [JsonProperty("visibilityMeters")]
        public float VisibilityMeters { get; private set; }
    }

    public sealed class DifficultyPresetConfig
    {
        [JsonProperty("preset")]
        [JsonConverter(typeof(StringEnumConverter))]
        public DifficultyPreset Preset { get; private set; }

        [JsonProperty("displayName")]
        public string DisplayName { get; private set; } = string.Empty;

        [JsonProperty("ambientTempOffsetCelsius")]
        public float AmbientTempOffsetCelsius { get; private set; }

        [JsonProperty("thermalLossMultiplier")]
        public float ThermalLossMultiplier { get; private set; }

        [JsonProperty("hungerDrainMultiplier")]
        public float HungerDrainMultiplier { get; private set; }

        [JsonProperty("sanityDrainMultiplier")]
        public float SanityDrainMultiplier { get; private set; }

        [JsonProperty("lootRichnessMultiplier")]
        public float LootRichnessMultiplier { get; private set; }

        [JsonProperty("shopPriceMultiplier")]
        public float ShopPriceMultiplier { get; private set; }

        [JsonProperty("illnessChanceMultiplier")]
        public float IllnessChanceMultiplier { get; private set; }

        [JsonProperty("enemyAggroMultiplier")]
        public float EnemyAggroMultiplier { get; private set; }

        [JsonProperty("savePolicy")]
        [JsonConverter(typeof(StringEnumConverter))]
        public SavePolicy SavePolicy { get; private set; }

        [JsonProperty("allowDeathRewindToMorning")]
        public bool AllowDeathRewindToMorning { get; private set; }

        public DifficultyProfile ToDifficultyProfile()
        {
            return new DifficultyProfile
            {
                Preset = Preset,
                AmbientTempOffsetCelsius = AmbientTempOffsetCelsius,
                ThermalLossMultiplier = ThermalLossMultiplier,
                HungerDrainMultiplier = HungerDrainMultiplier,
                SanityDrainMultiplier = SanityDrainMultiplier,
                LootRichnessMultiplier = LootRichnessMultiplier,
                ShopPriceMultiplier = ShopPriceMultiplier,
                IllnessChanceMultiplier = IllnessChanceMultiplier,
                EnemyAggroMultiplier = EnemyAggroMultiplier,
                SavePolicy = SavePolicy,
                AllowDeathRewindToMorning = AllowDeathRewindToMorning
            };
        }
    }

    public sealed class CraftRecipeConfig
    {
        [JsonProperty("id")]
        public string Id { get; private set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; private set; } = string.Empty;

        [JsonProperty("category")]
        [JsonConverter(typeof(StringEnumConverter))]
        public RecipeCategory Category { get; private set; }

        [JsonProperty("requiresFire")]
        public bool RequiresFire { get; private set; }

        [JsonProperty("requiresIronPot")]
        public bool RequiresIronPot { get; private set; }

        [JsonProperty("minutesCost")]
        public int MinutesCost { get; private set; }

        [JsonProperty("outputItemId")]
        public string OutputItemId { get; private set; } = string.Empty;

        [JsonProperty("outputCount")]
        public int OutputCount { get; private set; }

        [JsonProperty("effectTag")]
        public string EffectTag { get; private set; } = string.Empty;

        [JsonProperty("ingredients")]
        public IReadOnlyList<DisassembleEntry> Ingredients { get; private set; } = Array.Empty<DisassembleEntry>();
    }

    public sealed class ShelterUpgradeConfig
    {
        [JsonProperty("id")]
        public string Id { get; private set; } = string.Empty;

        [JsonProperty("partType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public ShelterPartType PartType { get; private set; }

        [JsonProperty("tier")]
        public int Tier { get; private set; }

        [JsonProperty("name")]
        public string Name { get; private set; } = string.Empty;

        [JsonProperty("windBlockValue")]
        public float WindBlockValue { get; private set; }

        [JsonProperty("heatValue")]
        public float HeatValue { get; private set; }

        [JsonProperty("smokeReduction")]
        public int SmokeReduction { get; private set; }

        [JsonProperty("minutesCost")]
        public int MinutesCost { get; private set; }

        [JsonProperty("ingredients")]
        public IReadOnlyList<DisassembleEntry> Ingredients { get; private set; } = Array.Empty<DisassembleEntry>();
    }

    public sealed class ConfigTables
    {
        public IReadOnlyDictionary<string, ItemConfig> Items { get; }
        public IReadOnlyList<WeatherStageConfig> WeatherStages { get; }
        public IReadOnlyDictionary<DifficultyPreset, DifficultyPresetConfig> DifficultyPresets { get; }
        public IReadOnlyDictionary<string, CraftRecipeConfig> Recipes { get; }
        public IReadOnlyList<CraftRecipeConfig> RecipeList { get; }
        public IReadOnlyList<ShelterUpgradeConfig> ShelterUpgrades { get; }

        public ConfigTables(
            IReadOnlyList<ItemConfig> items,
            IReadOnlyList<WeatherStageConfig> weatherStages,
            IReadOnlyList<DifficultyPresetConfig> difficultyPresets)
            : this(items, weatherStages, difficultyPresets, Array.Empty<CraftRecipeConfig>(), Array.Empty<ShelterUpgradeConfig>())
        {
        }

        public ConfigTables(
            IReadOnlyList<ItemConfig> items,
            IReadOnlyList<WeatherStageConfig> weatherStages,
            IReadOnlyList<DifficultyPresetConfig> difficultyPresets,
            IReadOnlyList<CraftRecipeConfig> recipes,
            IReadOnlyList<ShelterUpgradeConfig> shelterUpgrades)
        {
            var itemMap = new Dictionary<string, ItemConfig>(items.Count, StringComparer.Ordinal);
            foreach (var item in items)
            {
                itemMap[item.Id] = item;
            }
            Items = itemMap;

            var sortedStages = new List<WeatherStageConfig>(weatherStages);
            sortedStages.Sort((a, b) => a.StartDay.CompareTo(b.StartDay));
            WeatherStages = sortedStages;

            var presetMap = new Dictionary<DifficultyPreset, DifficultyPresetConfig>(difficultyPresets.Count);
            foreach (var preset in difficultyPresets)
            {
                presetMap[preset.Preset] = preset;
            }
            DifficultyPresets = presetMap;

            var recipeMap = new Dictionary<string, CraftRecipeConfig>(recipes.Count, StringComparer.Ordinal);
            foreach (var recipe in recipes)
            {
                recipeMap[recipe.Id] = recipe;
            }
            Recipes = recipeMap;
            RecipeList = new List<CraftRecipeConfig>(recipes);
            ShelterUpgrades = new List<ShelterUpgradeConfig>(shelterUpgrades);
        }

        public WeatherStageConfig GetWeatherStageForDay(int day)
        {
            foreach (var stage in WeatherStages)
            {
                if (day >= stage.StartDay && day <= stage.EndDay)
                {
                    return stage;
                }
            }
            return WeatherStages[WeatherStages.Count - 1];
        }

        public ShelterUpgradeConfig? GetShelterUpgrade(ShelterPartType partType, int tier)
        {
            foreach (var upgrade in ShelterUpgrades)
            {
                if (upgrade.PartType == partType && upgrade.Tier == tier)
                {
                    return upgrade;
                }
            }
            return null;
        }
    }
}
"""


def main() -> None:
    items = load_json("items.json")
    weather = load_json("weather_curve.json")
    presets = load_json("difficulty_presets.json")
    recipes = load_json("recipes.json")
    upgrades = load_json("shelter_upgrades.json")

    valid_items = validate_items(items)
    validate_weather(weather)
    validate_presets(presets)
    validate_recipes(recipes, valid_items)
    validate_shelter_upgrades(upgrades, valid_items)

    OUTPUT_CODE_FILE.parent.mkdir(parents=True, exist_ok=True)
    with OUTPUT_CODE_FILE.open("w", encoding="utf-8", newline="\n") as f:
        f.write(CSHARP_TEMPLATE)

    for out_dir in OUTPUT_DATA_DIRS:
        out_dir.mkdir(parents=True, exist_ok=True)
        for filename, payload in (
            ("items.json", items),
            ("weather_curve.json", weather),
            ("difficulty_presets.json", presets),
            ("recipes.json", recipes),
            ("shelter_upgrades.json", upgrades),
        ):
            with (out_dir / filename).open("w", encoding="utf-8", newline="\n") as f:
                json.dump(payload, f, ensure_ascii=False, indent=2)

    print(
        f"Validated and exported {len(items)} items, {len(weather)} weather stages, "
        f"{len(presets)} presets, {len(recipes)} recipes, {len(upgrades)} shelter upgrades."
    )


if __name__ == "__main__":
    main()
