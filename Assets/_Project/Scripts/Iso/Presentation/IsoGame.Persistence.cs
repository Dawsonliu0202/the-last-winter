using System;
using System.Collections.Generic;
using System.IO;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Iso.Core;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Multi-slot atomic save integration for the 2D isometric runtime: connects
    /// FileSaveRepository + IsoWorldSaveMapper to title continue/slot-manager/new-game-config,
    /// pause manual save, daily 06:00 morning backups, and Ironman tombstone sealing.
    /// </summary>
    public sealed partial class IsoGame
    {
        private FileSaveRepository _saveRepository;
        private bool _confirmExitWithoutSave;

        public SaveSlotMeta ActiveSlotMeta { get; private set; }
        public bool HasActiveSaveSlot => ActiveSlotMeta != null;
        public bool ConfirmingExitWithoutSave => _confirmExitWithoutSave;

        private void InitializePersistence(string qaDir)
        {
            string saveRoot = !string.IsNullOrEmpty(qaDir)
                ? Path.Combine(qaDir, "_qa_saves")
                : Path.Combine(Application.persistentDataPath, "Saves");
            _saveRepository = new FileSaveRepository(saveRoot);
        }

        private void EnsureSaveRepository()
        {
            if (_saveRepository == null)
            {
                _saveRepository = new FileSaveRepository(Path.Combine(Application.persistentDataPath, "Saves"));
            }
        }

        public IReadOnlyList<SaveSlotMeta> ListSaveSlots()
        {
            EnsureSaveRepository();
            return _saveRepository.ListSlots();
        }

        public SaveSlotMeta GetLatestPlayableSlot()
        {
            var slots = ListSaveSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsDeadTombstone) return slots[i];
            }
            return null;
        }

        public IReadOnlyList<BackupSlotInfo> ListSlotBackups(string slotId)
        {
            EnsureSaveRepository();
            if (string.IsNullOrEmpty(slotId)) return Array.Empty<BackupSlotInfo>();
            return _saveRepository.ListBackups(slotId);
        }

        public GlobalMetaData LoadGlobalMeta()
        {
            EnsureSaveRepository();
            return _saveRepository.LoadGlobalMeta();
        }

        public void OpenSaveSlots()
        {
            if (!_ready) return;
            PlayUi("ui_open");
            SetHoverCursor(false);
            Screen = IsoScreen.SaveSlots;
            Ui.ShowSaveSlots();
        }

        public void OpenNewGameConfig()
        {
            if (!_ready) return;
            PlayUi("ui_open");
            SetHoverCursor(false);
            Screen = IsoScreen.NewGameConfig;
            Ui.ShowNewGameConfig();
        }

        public void ReturnToTitleFromSubmenu()
        {
            if (!_ready) return;
            PlayUi("ui_close");
            Screen = IsoScreen.Title;
            Ui.ShowTitle();
        }

        public void ContinueLatestSave()
        {
            var latest = GetLatestPlayableSlot();
            if (latest == null)
            {
                PushToast("还没有可继续的存档。", true);
                PlaySfx("ui_error");
                return;
            }
            LoadSaveSlot(latest.SlotId);
        }

        public void StartConfiguredNewGame(string slotName, IsoRunConfig runConfig)
        {
            if (!_ready) return;
            EnsureSaveRepository();
            PlayUi("ui_open");

            var cfg = runConfig ?? IsoRunConfig.CreateDefault();
            string cleanName = string.IsNullOrWhiteSpace(slotName)
                ? $"灰港第 {ListSaveSlots().Count + 1} 号档案"
                : slotName.Trim();
            string slotId = $"slot_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N").Substring(0, 6)}";

            DisposeSession();
            var session = new IsoGameSession(_configs.Tables, cfg, titlePreview: false);
            ActiveSlotMeta = new SaveSlotMeta
            {
                SlotId = slotId,
                SlotName = cleanName,
                Difficulty = IsoWorldSaveMapper.CloneDifficulty(cfg.Difficulty),
                GameMode = cfg.EndlessMode ? GameMode.EndlessSandbox : GameMode.Story45Days
            };
            _confirmExitWithoutSave = false;

            BindSession(session, title: false);
            SaveActiveSlotInternal(createMorningBackup: false, notifySuccess: false);

            Screen = IsoScreen.Playing;
            Ui.ShowGameplay(true);
            SnapsCameraToPlayer();
            string modeDesc = cfg.EndlessMode ? "无尽寒冬" : "第 1 天，清晨";
            session.Notify($"{modeDesc}。桥洞里只有一堆没点着的火桶。", warning: false);
        }

        public bool LoadSaveSlot(string slotId)
        {
            if (!_ready || string.IsNullOrWhiteSpace(slotId)) return false;
            EnsureSaveRepository();

            SaveSlotMeta meta = FindSlotMeta(slotId);
            if (meta == null)
            {
                PushToast("未找到指定存档。", true);
                PlaySfx("ui_error");
                return false;
            }
            if (meta.IsDeadTombstone)
            {
                PushToast($"该铁人档案已封存为墓碑（{meta.DeathReason}），无法读取。", true);
                PlaySfx("ui_error");
                return false;
            }

            try
            {
                var saveData = _saveRepository.LoadWorld(slotId);
                var session = IsoWorldSaveMapper.RestoreSession(_configs.Tables, saveData);

                PlayUi("ui_confirm");
                DisposeSession();
                ActiveSlotMeta = meta;
                _confirmExitWithoutSave = false;
                BindSession(session, title: false);
                Screen = IsoScreen.Playing;
                Ui.ShowGameplay(false);
                SnapsCameraToPlayer();
                PushToast($"已读取档案：{meta.SlotName}（第 {session.Clock.Day} 天 {session.Clock.CurrentTime.Hour:00}:{session.Clock.CurrentTime.Minute:00}）。", false);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[IsoGame] Failed to load slot {slotId}: {ex}");
                PushToast("存档校验失败或文件损坏，可尝试从晨间备份恢复。", true);
                PlaySfx("ui_error");
                return false;
            }
        }

        public bool LoadBackupSlot(string slotId, string backupFileName)
        {
            if (!_ready || string.IsNullOrWhiteSpace(slotId) || string.IsNullOrWhiteSpace(backupFileName)) return false;
            EnsureSaveRepository();

            SaveSlotMeta meta = FindSlotMeta(slotId);
            if (meta == null)
            {
                PushToast("未找到对应存档槽。", true);
                PlaySfx("ui_error");
                return false;
            }
            if (meta.Difficulty != null && meta.Difficulty.SavePolicy == SavePolicy.IronmanPermadeath)
            {
                PushToast("铁人模式禁止回档。", true);
                PlaySfx("ui_error");
                return false;
            }

            try
            {
                var saveData = _saveRepository.LoadBackup(slotId, backupFileName);
                var session = IsoWorldSaveMapper.RestoreSession(_configs.Tables, saveData);

                PlayUi("ui_confirm");
                DisposeSession();
                ActiveSlotMeta = meta;
                _confirmExitWithoutSave = false;
                BindSession(session, title: false);
                SaveActiveSlotInternal(createMorningBackup: false, notifySuccess: false);
                Screen = IsoScreen.Playing;
                Ui.ShowGameplay(false);
                SnapsCameraToPlayer();
                PushToast($"已回档至晨间备份：第 {session.Clock.Day} 天。", false);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[IsoGame] Failed to load backup {backupFileName}: {ex}");
                PushToast("晨间备份读取失败。", true);
                PlaySfx("ui_error");
                return false;
            }
        }

        public void RenameSaveSlot(string slotId, string newName)
        {
            if (string.IsNullOrWhiteSpace(slotId) || string.IsNullOrWhiteSpace(newName)) return;
            EnsureSaveRepository();
            try
            {
                _saveRepository.RenameSlot(slotId, newName.Trim());
                if (ActiveSlotMeta != null && string.Equals(ActiveSlotMeta.SlotId, slotId, StringComparison.Ordinal))
                {
                    ActiveSlotMeta.SlotName = newName.Trim();
                }
                PushToast("存档已重命名。", false);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[IsoGame] Rename failed: {ex}");
                PushToast("重命名失败。", true);
            }
        }

        public void DeleteSaveSlot(string slotId)
        {
            if (string.IsNullOrWhiteSpace(slotId)) return;
            EnsureSaveRepository();
            try
            {
                _saveRepository.DeleteSlot(slotId);
                if (ActiveSlotMeta != null && string.Equals(ActiveSlotMeta.SlotId, slotId, StringComparison.Ordinal))
                {
                    ActiveSlotMeta = null;
                }
                PushToast("存档已删除。", false);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[IsoGame] Delete failed: {ex}");
                PushToast("删除存档失败。", true);
            }
        }

        public bool ManualSaveActiveSlot()
        {
            if (Session == null || Session.IsTitlePreview) return false;
            if (!Session.CanManualSaveNow(out string reason))
            {
                PushToast(reason, true);
                PlaySfx("ui_error");
                return false;
            }
            bool ok = SaveActiveSlotInternal(createMorningBackup: false, notifySuccess: true);
            PlayUi(ok ? "ui_confirm" : "ui_error");
            return ok;
        }

        public void RequestReturnToTitleFromPause()
        {
            if (Session == null || Session.IsTitlePreview)
            {
                ReturnToTitle();
                return;
            }

            if (Session.CanManualSaveNow(out _))
            {
                SaveActiveSlotInternal(createMorningBackup: false, notifySuccess: false);
                ReturnToTitle();
                PushToast("进度已自动保存。", false);
                return;
            }

            // Standard shelter-only policy while far away from shelter: require explicit confirmation.
            if (!_confirmExitWithoutSave)
            {
                _confirmExitWithoutSave = true;
                PushToast("当前不在庇护所旁无法手动保存，再点一次确认不保存返回标题。", true);
                if (Screen == IsoScreen.Pause) Ui.ShowPause();
                return;
            }

            _confirmExitWithoutSave = false;
            ReturnToTitle();
        }

        private void OnMorningArrived(int day)
        {
            if (Session == null || Session.IsTitlePreview || Session.IsDead) return;
            bool ok = SaveActiveSlotInternal(createMorningBackup: true, notifySuccess: false);
            if (!ok) return;
            bool ironman = Session.Difficulty.Current.SavePolicy == SavePolicy.IronmanPermadeath;
            PushToast(ironman
                ? $"第 {day} 天清晨 06:00 · 铁人档案已自动同步。"
                : $"第 {day} 天清晨 06:00 · 已自动存档并生成晨间备份。", false);
        }

        private void SealIronmanOnDeathIfNeeded()
        {
            if (Session == null || Session.IsTitlePreview || Session.Survival.IsAlive) return;
            EnsureActiveSlotExists();
            EnsureSaveRepository();

            IsoWorldSaveMapper.UpdateMetaFromSession(ActiveSlotMeta, Session);
            var data = IsoWorldSaveMapper.CaptureWorldData(Session);
            if (Session.Difficulty.Current.SavePolicy == SavePolicy.IronmanPermadeath)
            {
                if (!ActiveSlotMeta.IsDeadTombstone)
                {
                    _saveRepository.SealIronmanTombstone(ActiveSlotMeta, data, IsoWorldSaveMapper.SelectRelicItemIds(Session));
                    ActiveSlotMeta.IsDeadTombstone = true;
                    PushToast("铁人档案已永久封存为墓碑，遗物已记入灰港痕迹。", true);
                }
            }
            else
            {
                _saveRepository.SaveAtomic(ActiveSlotMeta, data, createMorningBackup: false);
            }
        }

        private void RecordEndingMetaIfNeeded()
        {
            if (Session == null || Session.IsTitlePreview) return;
            if (!Session.Survival.IsAlive)
            {
                SealIronmanOnDeathIfNeeded();
                return;
            }
            EnsureSaveRepository();
            var global = _saveRepository.LoadGlobalMeta();
            if (!global.EndlessModeUnlocked)
            {
                global.EndlessModeUnlocked = true;
                _saveRepository.SaveGlobalMeta(global);
            }
            SaveActiveSlotInternal(createMorningBackup: false, notifySuccess: false);
        }

        private bool SaveActiveSlotInternal(bool createMorningBackup, bool notifySuccess)
        {
            if (Session == null || Session.IsTitlePreview) return false;
            EnsureSaveRepository();
            EnsureActiveSlotExists();
            try
            {
                IsoWorldSaveMapper.UpdateMetaFromSession(ActiveSlotMeta, Session);
                var data = IsoWorldSaveMapper.CaptureWorldData(Session);
                _saveRepository.SaveAtomic(ActiveSlotMeta, data, createMorningBackup);
                if (notifySuccess)
                {
                    PushToast($"已保存：{ActiveSlotMeta.SlotName}（第 {Session.Clock.Day} 天 {Session.Clock.CurrentTime.Hour:00}:{Session.Clock.CurrentTime.Minute:00}）。", false);
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[IsoGame] Save failed: " + ex);
                PushToast("保存失败，请检查磁盘空间或权限。", true);
                return false;
            }
        }

        private void EnsureActiveSlotExists()
        {
            if (ActiveSlotMeta != null) return;
            ActiveSlotMeta = new SaveSlotMeta
            {
                SlotId = $"slot_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N").Substring(0, 6)}",
                SlotName = $"灰港第 {ListSaveSlots().Count + 1} 号档案",
                Difficulty = Session != null ? IsoWorldSaveMapper.CloneDifficulty(Session.Difficulty.Current) : new DifficultyProfile(),
                GameMode = Session != null && Session.Survival.IsEndlessMode ? GameMode.EndlessSandbox : GameMode.Story45Days
            };
        }

        private SaveSlotMeta FindSlotMeta(string slotId)
        {
            var slots = ListSaveSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                if (string.Equals(slots[i].SlotId, slotId, StringComparison.Ordinal)) return slots[i];
            }
            return null;
        }
    }
}
