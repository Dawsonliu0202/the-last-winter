using System;
using System.Collections.Generic;
using System.IO;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Presentation.Rendering;
using ConcreteWinter.Presentation.UI;
using ConcreteWinter.Presentation.World;
using UnityEngine;
using VContainer.Unity;

namespace ConcreteWinter.App.Bootstrap
{
    /// <summary>
    /// Full-game session coordinator implementing IGameSessionGateway.
    /// Bridges VContainer, FileSaveRepository, SimulationEngine, 7-zone world, audio, and UGUI stack.
    /// </summary>
    public sealed class GameSessionController : IGameSessionGateway, IStartable, ITickable
    {
        private readonly IConfigRepository _configs;
        private readonly ISaveRepository _saveRepo;
        private readonly IsometricPerspectiveCameraRig _cameraRig;
        private readonly WeatherVisualPresenter _weatherPresenter;
        private readonly AudioAtmospherePresenter _audioPresenter;
        private readonly ProtagonistController _protagonist;
        private readonly GrayportWorldPresenter _worldPresenter;
        private readonly UiRootController _uiRoot;

        private IDisposable _tickSub;
        private IDisposable _endingSub;
        private int _lastMorningAutoSaveDay = -1;
        private bool _hasActiveSession;

        public SimulationEngine ActiveEngine { get; private set; }
        public SaveSlotMeta ActiveSlot { get; private set; }
        public bool HasActiveSession => _hasActiveSession;

        public bool MaskVignetteEnabled { get; set; } = true;

        public float MasterVolume
        {
            get => _audioPresenter != null ? _audioPresenter.MasterVolume : 0.7f;
            set
            {
                if (_audioPresenter != null) _audioPresenter.MasterVolume = Mathf.Clamp01(value);
            }
        }

        public string CurrentInteractionPrompt => _protagonist != null ? _protagonist.CurrentInteractionPrompt : string.Empty;
        public IWorldFeedbackSource WorldFeedback => _protagonist;

        public event Action OnSessionChanged;
        public event Action<string> OnModalRequested;

        public GameSessionController(
            IConfigRepository configs,
            ISaveRepository saveRepo,
            IsometricPerspectiveCameraRig cameraRig,
            WeatherVisualPresenter weatherPresenter,
            AudioAtmospherePresenter audioPresenter,
            ProtagonistController protagonist,
            GrayportWorldPresenter worldPresenter,
            UiRootController uiRoot)
        {
            _configs = configs;
            _saveRepo = saveRepo;
            _cameraRig = cameraRig;
            _weatherPresenter = weatherPresenter;
            _audioPresenter = audioPresenter;
            _protagonist = protagonist;
            _worldPresenter = worldPresenter;
            _uiRoot = uiRoot;
        }

        public void Start()
        {
            if (_protagonist != null)
            {
                _protagonist.OnOpenShelterModalRequested += sid => OnModalRequested?.Invoke("shelter:" + sid);
                _protagonist.OnOpenShopModalRequested += shopId => OnModalRequested?.Invoke("shop:" + shopId);
                _protagonist.OnOpenBuildModalRequested += () => OnModalRequested?.Invoke("build");
                _protagonist.OnToggleInventoryRequested += () => OnModalRequested?.Invoke("inventory");
                _protagonist.OnToggleJournalRequested += () => OnModalRequested?.Invoke("journal");
                _protagonist.OnTogglePauseRequested += () => OnModalRequested?.Invoke("pause");
            }

            // Preview background world on Title Screen
            var previewEngine = CreateFreshEngine(DifficultyPreset.Standard, new DifficultyProfile(), GameMode.Story45Days);
            BindEngineToPresenters(previewEngine, isTitlePreview: true);

            _uiRoot?.Initialize(this);
        }

        public void Tick()
        {
            if (!_hasActiveSession || ActiveEngine == null) return;
            ActiveEngine.StepRealSeconds(Time.deltaTime);
        }

        public IReadOnlyList<SaveSlotMeta> ListSlots() => _saveRepo.ListSlots();
        public IReadOnlyList<BackupSlotInfo> ListBackups(string slotId) => _saveRepo.ListBackups(slotId);
        public GlobalMetaData LoadGlobalMeta() => _saveRepo.LoadGlobalMeta();
        public void RenameSlot(string slotId, string newName) => _saveRepo.RenameSlot(slotId, newName);
        public void DeleteSlot(string slotId) => _saveRepo.DeleteSlot(slotId);

        public void StartNewGame(string slotName, GameMode mode, DifficultyProfile profile)
        {
            string slotId = "slot_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            var engine = CreateFreshEngine(profile.Preset, profile, mode);

            ActiveSlot = new SaveSlotMeta
            {
                SlotId = slotId,
                SlotName = slotName,
                GameMode = mode,
                Difficulty = profile,
                DayCount = engine.Clock.Day,
                ClockMinutes = engine.Clock.MinuteOfDay,
                CurrentZoneId = engine.Survival.CurrentZone.ToString(),
                BodyTemp = engine.Player.BodyTempC,
                CashYuan = engine.Survival.CashYuan
            };
            _lastMorningAutoSaveDay = engine.Clock.Day;

            var worldData = WorldStateSnapshotMapper.CaptureWorldData(engine, mode);
            _saveRepo.SaveAtomic(ActiveSlot, worldData, createMorningBackup: false);

            _hasActiveSession = true;
            BindEngineToPresenters(engine, isTitlePreview: false);
            OnSessionChanged?.Invoke();
        }

        public bool LoadSlot(string slotId, string backupFileName = null)
        {
            try
            {
                SaveSlotMeta targetMeta = null;
                foreach (var s in _saveRepo.ListSlots())
                {
                    if (string.Equals(s.SlotId, slotId, StringComparison.Ordinal))
                    {
                        targetMeta = s;
                        break;
                    }
                }
                if (targetMeta == null || targetMeta.IsDeadTombstone) return false;

                WorldSaveData save = string.IsNullOrEmpty(backupFileName)
                    ? _saveRepo.LoadWorld(slotId)
                    : _saveRepo.LoadBackup(slotId, backupFileName);

                var legacySeeds = BuildLegacyCorpseSeeds();
                var engine = WorldStateSnapshotMapper.RestoreEngine(
                    _configs, save, new InMemoryEventBus(), new GameCommandDispatcher(), legacySeeds);

                ActiveSlot = targetMeta;
                _lastMorningAutoSaveDay = engine.Clock.Day;
                _hasActiveSession = true;
                BindEngineToPresenters(engine, isTitlePreview: false);
                OnSessionChanged?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ConcreteWinter] Failed to load slot {slotId}: {ex}");
                return false;
            }
        }

        public bool ContinueMostRecentSlot()
        {
            foreach (var s in _saveRepo.ListSlots())
            {
                if (!s.IsDeadTombstone)
                {
                    return LoadSlot(s.SlotId);
                }
            }
            return false;
        }

        public bool SaveCurrentSlot(bool isManual)
        {
            if (!_hasActiveSession || ActiveEngine == null || ActiveSlot == null) return false;

            var policy = ActiveEngine.Difficulty.Current.SavePolicy;
            if (isManual && policy == SavePolicy.ShelterManualAndAuto && ActiveEngine.FindNearestShelter(5.0f) == null)
            {
                ActiveEngine.EventBus.Publish(new ToastNotificationEvent("标准模式下仅可在庇护所旁手动存档（或等待清晨自动档）。", isWarning: true));
                return false;
            }
            if (isManual && policy == SavePolicy.IronmanPermadeath)
            {
                ActiveEngine.EventBus.Publish(new ToastNotificationEvent("铁人模式禁止手动读/存档，仅支持退出自动保存。", isWarning: true));
                return false;
            }

            WorldStateSnapshotMapper.UpdateMetaFromEngine(ActiveSlot, ActiveEngine);
            var data = WorldStateSnapshotMapper.CaptureWorldData(ActiveEngine, ActiveSlot.GameMode);
            _saveRepo.SaveAtomic(ActiveSlot, data, createMorningBackup: false);
            return true;
        }

        public void RewindToMorningIfAllowed()
        {
            if (ActiveSlot == null || !ActiveSlot.Difficulty.AllowDeathRewindToMorning) return;
            var backups = _saveRepo.ListBackups(ActiveSlot.SlotId);
            if (backups.Count > 0)
            {
                LoadSlot(ActiveSlot.SlotId, backups[0].FileName);
            }
            else
            {
                LoadSlot(ActiveSlot.SlotId);
            }
        }

        public void EnterEndlessFromEnding()
        {
            if (ActiveEngine == null || ActiveSlot == null) return;
            ActiveEngine.EnterEndlessSandboxMode();
            ActiveSlot.GameMode = GameMode.EndlessSandbox;

            var global = _saveRepo.LoadGlobalMeta();
            global.EndlessModeUnlocked = true;
            _saveRepo.SaveGlobalMeta(global);

            SaveCurrentSlot(false);
            OnSessionChanged?.Invoke();
        }

        public void ReturnToTitle()
        {
            _hasActiveSession = false;
            _cameraRig?.SetTitleOrbitMode(true);
            OnSessionChanged?.Invoke();
        }

        public void QuitGame()
        {
            if (_hasActiveSession) SaveCurrentSlot(false);
            Application.Quit();
        }

        public void SetUiBlockingWorldInput(bool blocked)
        {
            if (_protagonist != null)
            {
                _protagonist.IsInputBlockedByUi = blocked;
            }
        }

        public void RefreshShelterNavMesh()
        {
            _worldPresenter?.RefreshLocalNavMeshIncremental();
        }

        private SimulationEngine CreateFreshEngine(DifficultyPreset preset, DifficultyProfile profile, GameMode mode)
        {
            int seed = Environment.TickCount ^ 0x5A17C0DE;
            var legacySeeds = BuildLegacyCorpseSeeds();
            int startDay = mode == GameMode.EndlessSandbox ? 46 : 1;
            return new SimulationEngine(
                _configs,
                new StaticDifficultyProvider(profile),
                new InMemoryEventBus(),
                new GameCommandDispatcher(),
                startDay: startDay,
                startMinuteOfDay: 390,
                worldSeed: seed,
                legacyCorpses: legacySeeds,
                startInEndlessMode: mode == GameMode.EndlessSandbox);
        }

        private IReadOnlyList<LegacyCorpseSeed> BuildLegacyCorpseSeeds()
        {
            var global = _saveRepo.LoadGlobalMeta();
            var list = new List<LegacyCorpseSeed>();
            foreach (var rec in global.LegacyCorpseSites)
            {
                list.Add(new LegacyCorpseSeed
                {
                    Zone = rec.Zone,
                    X = rec.X,
                    Z = rec.Z,
                    Epitaph = rec.Epitaph,
                    RelicItemIds = rec.RelicItemIds
                });
            }
            return list;
        }

        private void BindEngineToPresenters(SimulationEngine engine, bool isTitlePreview)
        {
            _tickSub?.Dispose();
            _endingSub?.Dispose();

            ActiveEngine = engine;
            _weatherPresenter?.Bind(engine.EventBus, engine.Weather.Current);
            _audioPresenter?.Bind(engine.EventBus);
            _worldPresenter?.Bind(engine, _cameraRig);
            _protagonist?.Bind(engine, _cameraRig, _weatherPresenter, _worldPresenter);

            if (_cameraRig != null)
            {
                if (_protagonist != null) _cameraRig.SetTarget(_protagonist.transform);
                _cameraRig.SetTitleOrbitMode(isTitlePreview);
            }

            if (isTitlePreview) return;

            _tickSub = engine.EventBus.Subscribe<TickAdvancedEvent>(evt =>
            {
                // Morning 06:00 (360 min) rolling auto-backup
                if (evt.Time.MinuteOfDay == 360 && evt.Time.Day != _lastMorningAutoSaveDay && ActiveSlot != null)
                {
                    _lastMorningAutoSaveDay = evt.Time.Day;
                    WorldStateSnapshotMapper.UpdateMetaFromEngine(ActiveSlot, ActiveEngine);
                    var data = WorldStateSnapshotMapper.CaptureWorldData(ActiveEngine, ActiveSlot.GameMode);
                    _saveRepo.SaveAtomic(ActiveSlot, data, createMorningBackup: true);
                }
            });

            _endingSub = engine.EventBus.Subscribe<EndingReachedEvent>(evt =>
            {
                if (ActiveSlot == null) return;
                WorldStateSnapshotMapper.UpdateMetaFromEngine(ActiveSlot, ActiveEngine);
                var data = WorldStateSnapshotMapper.CaptureWorldData(ActiveEngine, ActiveSlot.GameMode);

                var global = _saveRepo.LoadGlobalMeta();
                if (evt.Ending == EndingType.ConcreteGhost || evt.Ending == EndingType.WalkTheRoadAgain)
                {
                    global.EndlessModeUnlocked = true;
                }
                string achId = $"ENDING_{evt.Ending}";
                if (!global.UnlockedAchievements.Contains(achId)) global.UnlockedAchievements.Add(achId);
                _saveRepo.SaveGlobalMeta(global);

                if (evt.Ending == EndingType.NamelessNight && ActiveSlot.Difficulty.SavePolicy == SavePolicy.IronmanPermadeath)
                {
                    var relics = new List<string>();
                    foreach (var item in ActiveEngine.Inventory.Entries)
                    {
                        if (relics.Count < 3) relics.Add(item.ItemId);
                    }
                    _saveRepo.SealIronmanTombstone(ActiveSlot, data, relics);
                }
                else
                {
                    _saveRepo.SaveAtomic(ActiveSlot, data, createMorningBackup: false);
                }
            });
        }
    }
}
