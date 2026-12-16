using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using ConcreteWinter.Core.Contracts;
using Newtonsoft.Json;

namespace ConcreteWinter.Core.Persistence
{
    public sealed class FileSaveRepository : ISaveRepository
    {
        public const int MaxMorningBackups = 3;

        private readonly string _rootDirectory;
        private readonly SaveMigrationPipeline _migrator = new SaveMigrationPipeline();
        private readonly Action<string> _preReplaceFaultInjector;

        public string RootDirectory => _rootDirectory;
        public string GlobalMetaPath => Path.Combine(_rootDirectory, "meta_global.json");
        public string SlotsDirectory => Path.Combine(_rootDirectory, "slots");

        public FileSaveRepository(string rootDirectory, Action<string> preReplaceFaultInjector = null)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("Save root directory cannot be empty.", nameof(rootDirectory));

            _rootDirectory = rootDirectory;
            _preReplaceFaultInjector = preReplaceFaultInjector;
            Directory.CreateDirectory(_rootDirectory);
            Directory.CreateDirectory(SlotsDirectory);
        }

        public string GetSlotDir(string slotId) => Path.Combine(SlotsDirectory, slotId);

        public IReadOnlyList<SaveSlotMeta> ListSlots()
        {
            var result = new List<SaveSlotMeta>();
            if (!Directory.Exists(SlotsDirectory)) return result;

            foreach (string dir in Directory.GetDirectories(SlotsDirectory))
            {
                string metaPath = Path.Combine(dir, "meta.json");
                if (!File.Exists(metaPath)) continue;
                try
                {
                    var meta = JsonConvert.DeserializeObject<SaveSlotMeta>(File.ReadAllText(metaPath, Encoding.UTF8));
                    if (meta != null) result.Add(meta);
                }
                catch
                {
                    // Skip corrupted meta index without crashing launcher
                }
            }

            result.Sort((a, b) => string.CompareOrdinal(b.LastSavedUtc, a.LastSavedUtc));
            return result;
        }

        public WorldSaveData LoadWorld(string slotId)
        {
            string worldPath = Path.Combine(GetSlotDir(slotId), "world.sav");
            return ReadAndVerifyWorldFile(worldPath);
        }

        public IReadOnlyList<BackupSlotInfo> ListBackups(string slotId)
        {
            var list = new List<BackupSlotInfo>();
            string backupsDir = Path.Combine(GetSlotDir(slotId), "backups");
            if (!Directory.Exists(backupsDir)) return list;

            foreach (string file in Directory.GetFiles(backupsDir, "*.sav", SearchOption.TopDirectoryOnly))
            {
                var info = new FileInfo(file);
                int day = 0;
                string name = Path.GetFileNameWithoutExtension(file);
                if (name.StartsWith("day_", StringComparison.Ordinal))
                {
                    var parts = name.Split('_');
                    if (parts.Length >= 2) int.TryParse(parts[1], out day);
                }
                list.Add(new BackupSlotInfo
                {
                    FileName = Path.GetFileName(file),
                    FullPath = file,
                    DayCount = day,
                    LastWriteUtc = info.LastWriteTimeUtc.ToString("O")
                });
            }

            list.Sort((a, b) => string.CompareOrdinal(b.LastWriteUtc, a.LastWriteUtc));
            return list;
        }

        public WorldSaveData LoadBackup(string slotId, string backupFileName)
        {
            string path = Path.Combine(GetSlotDir(slotId), "backups", backupFileName);
            return ReadAndVerifyWorldFile(path);
        }

        public void SaveAtomic(SaveSlotMeta meta, WorldSaveData data, bool createMorningBackup)
        {
            if (meta == null) throw new ArgumentNullException(nameof(meta));
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (string.IsNullOrWhiteSpace(meta.SlotId))
                throw new ArgumentException("SlotId cannot be empty.", nameof(meta));

            string slotDir = GetSlotDir(meta.SlotId);
            Directory.CreateDirectory(slotDir);

            meta.SaveVersion = WorldSaveData.CurrentSchemaVersion;
            meta.LastSavedUtc = DateTime.UtcNow.ToString("O");
            data.SaveVersion = WorldSaveData.CurrentSchemaVersion;

            string worldPath = Path.Combine(slotDir, "world.sav");
            string worldTmpPath = Path.Combine(slotDir, "world.sav.tmp");
            string metaPath = Path.Combine(slotDir, "meta.json");
            string metaTmpPath = Path.Combine(slotDir, "meta.json.tmp");

            // 1. Serialize payload + SHA-256 envelope
            string payloadJson = JsonConvert.SerializeObject(data, Formatting.Indented);
            string hash = ComputeSha256Hex(payloadJson);
            var envelope = new SaveEnvelope
            {
                SchemaVersion = data.SaveVersion,
                Sha256 = hash,
                PayloadJson = payloadJson
            };
            string envelopeJson = JsonConvert.SerializeObject(envelope);

            // 2. Write & flush .tmp to disk
            WriteAndFlushUtf8(worldTmpPath, envelopeJson);

            // Optional fault injection hook for crash/power-loss resilience testing
            _preReplaceFaultInjector?.Invoke(worldTmpPath);

            // 3. Create morning backup if requested & non-ironman
            if (createMorningBackup && meta.Difficulty.SavePolicy != SavePolicy.IronmanPermadeath && File.Exists(worldPath))
            {
                string backupsDir = Path.Combine(slotDir, "backups");
                Directory.CreateDirectory(backupsDir);
                string backupPath = Path.Combine(backupsDir, $"day_{data.DayCount:D3}_morning.sav");
                File.Copy(worldPath, backupPath, overwrite: true);
                PruneOldBackups(backupsDir, MaxMorningBackups);
            }

            // 4. Atomic replace world.sav
            AtomicReplace(worldTmpPath, worldPath);

            // 5. Atomic replace meta.json (< 2KB summary)
            string metaJson = JsonConvert.SerializeObject(meta, Formatting.Indented);
            WriteAndFlushUtf8(metaTmpPath, metaJson);
            AtomicReplace(metaTmpPath, metaPath);
        }

        public void RenameSlot(string slotId, string newName)
        {
            string metaPath = Path.Combine(GetSlotDir(slotId), "meta.json");
            if (!File.Exists(metaPath)) throw new FileNotFoundException("Save slot metadata missing.", metaPath);

            var meta = JsonConvert.DeserializeObject<SaveSlotMeta>(File.ReadAllText(metaPath, Encoding.UTF8));
            if (meta == null) return;
            meta.SlotName = string.IsNullOrWhiteSpace(newName) ? meta.SlotName : newName.Trim();
            string tmp = metaPath + ".tmp";
            WriteAndFlushUtf8(tmp, JsonConvert.SerializeObject(meta, Formatting.Indented));
            AtomicReplace(tmp, metaPath);
        }

        public void DeleteSlot(string slotId)
        {
            string slotDir = GetSlotDir(slotId);
            if (Directory.Exists(slotDir))
            {
                Directory.Delete(slotDir, recursive: true);
            }
        }

        public void SealIronmanTombstone(SaveSlotMeta meta, WorldSaveData data, IReadOnlyList<string> relicItemIds)
        {
            if (meta == null) throw new ArgumentNullException(nameof(meta));
            if (data == null) throw new ArgumentNullException(nameof(data));

            meta.IsDeadTombstone = true;
            meta.DeathReason = string.IsNullOrEmpty(data.DeathReason) ? "倒在灰港风雪里" : data.DeathReason;
            SaveAtomic(meta, data, createMorningBackup: false);

            var global = LoadGlobalMeta();
            var relics = new List<string>();
            if (relicItemIds != null)
            {
                for (int i = 0; i < relicItemIds.Count && relics.Count < 3; i++)
                {
                    if (!string.IsNullOrEmpty(relicItemIds[i])) relics.Add(relicItemIds[i]);
                }
            }

            global.LegacyCorpseSites.Add(new LegacyCorpseRecord
            {
                Zone = data.CurrentZone,
                X = data.PlayerPosX,
                Z = data.PlayerPosZ,
                Epitaph = $"{meta.SlotName} · 撑过 {data.DayCount} 天",
                RelicItemIds = relics
            });
            if (global.LegacyCorpseSites.Count > 12)
            {
                global.LegacyCorpseSites.RemoveAt(0);
            }
            SaveGlobalMeta(global);
        }

        public GlobalMetaData LoadGlobalMeta()
        {
            if (!File.Exists(GlobalMetaPath)) return new GlobalMetaData();
            try
            {
                var data = JsonConvert.DeserializeObject<GlobalMetaData>(File.ReadAllText(GlobalMetaPath, Encoding.UTF8));
                return data ?? new GlobalMetaData();
            }
            catch
            {
                return new GlobalMetaData();
            }
        }

        public void SaveGlobalMeta(GlobalMetaData globalMeta)
        {
            if (globalMeta == null) return;
            string tmp = GlobalMetaPath + ".tmp";
            WriteAndFlushUtf8(tmp, JsonConvert.SerializeObject(globalMeta, Formatting.Indented));
            AtomicReplace(tmp, GlobalMetaPath);
        }

        private WorldSaveData ReadAndVerifyWorldFile(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Save file not found: {filePath}", filePath);

            string raw = File.ReadAllText(filePath, Encoding.UTF8);

            // Try envelope format first (SHA-256 protected)
            var envelope = JsonConvert.DeserializeObject<SaveEnvelope>(raw);
            WorldSaveData world;
            if (envelope != null && !string.IsNullOrEmpty(envelope.PayloadJson) && !string.IsNullOrEmpty(envelope.Sha256))
            {
                string actualHash = ComputeSha256Hex(envelope.PayloadJson);
                if (!string.Equals(actualHash, envelope.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException($"Save file checksum mismatch (corrupted): {filePath}");
                }
                world = JsonConvert.DeserializeObject<WorldSaveData>(envelope.PayloadJson);
            }
            else
            {
                // Legacy v1 plain WorldSaveData JSON support for ISaveMigrator chain
                world = JsonConvert.DeserializeObject<WorldSaveData>(raw);
            }

            if (world == null)
                throw new InvalidDataException($"Failed to deserialize WorldSaveData: {filePath}");

            return _migrator.MigrateToLatest(world);
        }

        private static void WriteAndFlushUtf8(string path, string content)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 8192, FileOptions.WriteThrough);
            fs.Write(bytes, 0, bytes.Length);
            fs.Flush(flushToDisk: true);
        }

        private static void AtomicReplace(string tmpPath, string targetPath)
        {
            if (File.Exists(targetPath))
            {
                string backupTemp = targetPath + ".bak";
                File.Replace(tmpPath, targetPath, backupTemp, ignoreMetadataErrors: true);
                if (File.Exists(backupTemp))
                {
                    File.Delete(backupTemp);
                }
            }
            else
            {
                File.Move(tmpPath, targetPath);
            }
        }

        private static void PruneOldBackups(string backupsDir, int maxKeep)
        {
            var files = new DirectoryInfo(backupsDir).GetFiles("*.sav");
            if (files.Length <= maxKeep) return;
            Array.Sort(files, (a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
            for (int i = maxKeep; i < files.Length; i++)
            {
                files[i].Delete();
            }
        }

        public static string ComputeSha256Hex(string text)
        {
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var sb = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
            {
                sb.Append(hash[i].ToString("x2"));
            }
            return sb.ToString();
        }
    }
}
