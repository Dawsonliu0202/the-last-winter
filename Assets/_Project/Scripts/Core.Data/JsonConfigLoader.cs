using System;
using System.Collections.Generic;
using System.IO;
using ConcreteWinter.Core.Data.Generated;
using Newtonsoft.Json;

namespace ConcreteWinter.Core.Data
{
    public interface IConfigRepository
    {
        ConfigTables Tables { get; }
    }

    public sealed class JsonConfigLoader : IConfigRepository
    {
        public ConfigTables Tables { get; }

        public JsonConfigLoader(ConfigTables tables)
        {
            Tables = tables ?? throw new ArgumentNullException(nameof(tables));
        }

        public static JsonConfigLoader LoadFromDirectory(string configDirectory)
        {
            if (string.IsNullOrWhiteSpace(configDirectory))
                throw new ArgumentException("Config directory cannot be empty.", nameof(configDirectory));
            if (!Directory.Exists(configDirectory))
                throw new DirectoryNotFoundException($"Config directory not found: {configDirectory}");

            var items = LoadArray<ItemConfig>(Path.Combine(configDirectory, "items.json"));
            var stages = LoadArray<WeatherStageConfig>(Path.Combine(configDirectory, "weather_curve.json"));
            var presets = LoadArray<DifficultyPresetConfig>(Path.Combine(configDirectory, "difficulty_presets.json"));
            var recipes = LoadArrayOptional<CraftRecipeConfig>(Path.Combine(configDirectory, "recipes.json"));
            var shelterUpgrades = LoadArrayOptional<ShelterUpgradeConfig>(Path.Combine(configDirectory, "shelter_upgrades.json"));

            return new JsonConfigLoader(new ConfigTables(items, stages, presets, recipes, shelterUpgrades));
        }

        private static IReadOnlyList<T> LoadArray<T>(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Missing config file: {filePath}", filePath);

            string json = File.ReadAllText(filePath);
            var list = JsonConvert.DeserializeObject<List<T>>(json);
            return list ?? new List<T>();
        }

        private static IReadOnlyList<T> LoadArrayOptional<T>(string filePath)
        {
            if (!File.Exists(filePath))
                return Array.Empty<T>();

            string json = File.ReadAllText(filePath);
            var list = JsonConvert.DeserializeObject<List<T>>(json);
            return list ?? new List<T>();
        }
    }
}
