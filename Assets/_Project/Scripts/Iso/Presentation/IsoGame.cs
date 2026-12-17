using System;
using System.Collections;
using System.IO;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Iso.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace ConcreteWinter.Iso.Presentation
{
    public enum IsoScreen
    {
        Title,
        Playing,
        Pause,
        Settings,
        Inventory,
        Container,
        Map,
        RestPicker,
        ItemPicker,
        Dialogue,
        Resting,
        Death,
        Craft,
        Trade,
        Journal,
        StoryEvent,
        Ending,
        Shelter,
        SaveSlots,
        NewGameConfig
    }

    /// <summary>
    /// Scene controller for the new 2D isometric game: owns the pure-C# session,
    /// screen/input state machine, camera framing and the thin presentation adapters.
    /// </summary>
    public sealed partial class IsoGame : MonoBehaviour
    {
        public enum PickerMode
        {
            Fuel,
            Cook,
            Feed
        }

        public IsoScreen Screen { get; private set; } = IsoScreen.Title;
        public IsoGameSession Session { get; private set; }
        public IsoAssetLibrary Library { get; private set; }
        public IsoWorldView WorldView { get; private set; }
        public IsoPlayerController PlayerController { get; private set; }
        public IsoUi Ui { get; private set; }
        public IsoAudioDirector Audio { get; private set; }
        public Camera MainCamera { get; private set; }
        public IConfigRepository Configs => _configs;
        public bool HandLightOn { get; private set; }
        public bool WorldInputEnabled => Screen == IsoScreen.Playing && Ui != null && !Ui.ContextMenuOpen;

        private IConfigRepository _configs;
        private IsoEntity _activeContainer;
        private IsoEntity _restBed;
        private IsoEntity _pickerSource;
        private PickerMode _pickerMode;
        private IsoScreen _settingsReturnScreen = IsoScreen.Title;
        private Vector3 _cameraVelocity;
        private Vector3 _cameraPosition;
        private Texture2D _cursorArrow;
        private Texture2D _cursorHand;
        private bool _cursorIsHand;
        private bool _ready;

        private void Awake()
        {
            Library = Resources.Load<IsoAssetLibrary>("IsoAssetLibrary");
            if (Library == null)
            {
                Debug.LogError("[IsoGame] Missing Resources/IsoAssetLibrary.asset. Run ConcreteWinter/Build/2D Slice Assets & Scene first.");
                enabled = false;
                return;
            }

            try
            {
                _configs = LoadConfigs();
            }
            catch (Exception ex)
            {
                Debug.LogError("[IsoGame] Failed to load configs: " + ex);
                enabled = false;
                return;
            }

            string qaDir = null;
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                if (arg.StartsWith("-isoqa=", StringComparison.OrdinalIgnoreCase))
                {
                    qaDir = arg.Substring("-isoqa=".Length);
                    break;
                }
            }

            EnsureCamera();
            EnsureEventSystem();
            InitializePersistence(qaDir);
            _ready = true;
            BuildPresentationObjects();
            EnterTitle();

            if (!string.IsNullOrEmpty(qaDir))
            {
                gameObject.AddComponent<IsoQaDriver>().Begin(this, qaDir);
            }
        }

        private IConfigRepository LoadConfigs()
        {
            string streaming = Path.Combine(Application.streamingAssetsPath, "ConfigData");
            string editor = Path.Combine(Application.dataPath, "_Project", "ConfigData");
            string dir = Directory.Exists(streaming) ? streaming : editor;
            return JsonConfigLoader.LoadFromDirectory(dir);
        }

        private void EnsureCamera()
        {
            MainCamera = Camera.main;
            if (MainCamera == null)
            {
                var go = new GameObject("Iso Camera");
                go.tag = "MainCamera";
                MainCamera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            MainCamera.orthographic = true;
            MainCamera.orthographicSize = 540f / (2f * IsoMath.PixelsPerUnit);
            MainCamera.transform.rotation = Quaternion.identity;
            MainCamera.transform.position = new Vector3(0f, 0f, -10f);
            MainCamera.clearFlags = CameraClearFlags.SolidColor;
            MainCamera.backgroundColor = new Color(0.035f, 0.05f, 0.07f, 1f);
            MainCamera.nearClipPlane = 0.1f;
            MainCamera.farClipPlane = 50f;
            MainCamera.allowHDR = false;
            MainCamera.allowMSAA = false;
            if (MainCamera.GetComponent<AudioListener>() == null) MainCamera.gameObject.AddComponent<AudioListener>();
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildPresentationObjects()
        {
            var worldGo = new GameObject("WorldView");
            worldGo.transform.SetParent(transform, false);
            WorldView = worldGo.AddComponent<IsoWorldView>();

            var audioGo = new GameObject("AudioDirector");
            audioGo.transform.SetParent(transform, false);
            Audio = audioGo.AddComponent<IsoAudioDirector>();
            Audio.Initialize(Library);

            var uiGo = new GameObject("Iso_UI", typeof(RectTransform));
            uiGo.transform.SetParent(transform, false);
            Ui = uiGo.AddComponent<IsoUi>();
            Ui.Initialize(this, Library);

            _cursorArrow = GetCursorTexture("cursor_arrow");
            _cursorHand = GetCursorTexture("cursor_hand");
            _cursorIsHand = true;
            SetHoverCursor(false);
        }

        private Texture2D GetCursorTexture(string key)
        {
            var sprite = Library.Ui(key);
            return sprite != null ? sprite.texture : null;
        }

        public void SetHoverCursor(bool hand)
        {
            if (!_ready) return;
            if (_cursorIsHand == hand) return;
            _cursorIsHand = hand;
            Texture2D tex = hand ? _cursorHand : _cursorArrow;
            if (tex != null)
            {
                Cursor.SetCursor(tex, new Vector2(1f, 1f), CursorMode.Auto);
            }
        }

        private void EnterTitle()
        {
            DisposeSession();
            var preview = new IsoGameSession(_configs.Tables, titlePreview: true);
            BindSession(preview, title: true);
            Screen = IsoScreen.Title;
            Ui.ShowTitle();
            SnapsCameraToTitle();
        }

        private void BindSession(IsoGameSession session, bool title)
        {
            Session = session;
            Session.Toast += OnSessionToast;
            Session.StoryEventTriggered += OnStoryEventTriggered;
            Session.EndingReached += OnEndingReached;
            Session.FloorChanged += OnFloorChanged;
            Session.MorningArrived += OnMorningArrived;
            _pendingStoryPrompt = null;
            _pendingEnding = null;
            _tradeEntity = null;
            _shelterBed = null;
            HandLightOn = false;
            _activeContainer = null;
            _restBed = null;
            _pickerSource = null;
            SetHoverCursor(false);
            WorldView.Bind(session, Library);
            RecreateHero(session);
            Audio.BindSession(session, title);
            Ui.OnSessionBound(session, title);
            Ui.SetFade(0f);
        }

        /// <summary>
        /// Rebuild the hero with each session. The title vignette, a new run and a
        /// restarted run therefore can never share or leak a character renderer; this
        /// also guarantees there is exactly one controllable hero in the scene.
        /// </summary>
        private void RecreateHero(IsoGameSession session)
        {
            // Remove any hero controller that is not the one we are replacing (guards
            // against accidentally duplicated bootstrap objects).
            var existing = FindObjectsByType<IsoPlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null) continue;
                existing[i].gameObject.SetActive(false);
                Destroy(existing[i].gameObject);
            }
            PlayerController = null;

            var heroGo = new GameObject("Hero");
            heroGo.transform.SetParent(transform, false);
            PlayerController = heroGo.AddComponent<IsoPlayerController>();
            PlayerController.Bind(session, this, WorldView, Library, MainCamera);
        }

        private void DisposeSession()
        {
            if (Session == null) return;
            Session.Toast -= OnSessionToast;
            Session.StoryEventTriggered -= OnStoryEventTriggered;
            Session.EndingReached -= OnEndingReached;
            Session.FloorChanged -= OnFloorChanged;
            Session.MorningArrived -= OnMorningArrived;
            Session.Dispose();
            Session = null;
        }

        private void OnSessionToast(string message, bool warning)
        {
            Ui?.PushToast(message, warning);
        }

        private void Update()
        {
            if (!_ready) return;

            HandleGlobalInput();

            if (Screen == IsoScreen.Playing && Session != null)
            {
                Session.Tick(Time.deltaTime);
                HandLightOn = Session.Survival.LightActive;
                if (!Session.Survival.IsAlive)
                {
                    if (Session.HasReachedEnding) ShowEnding();
                    else EnterDeath();
                }
                else
                {
                    TryShowPendingStoryOrEnding();
                }
            }

            if (Audio != null) Audio.Tick(Time.unscaledDeltaTime, Screen != IsoScreen.Playing);
            if (Ui != null) Ui.Tick(Time.deltaTime);
        }

        private void HandleGlobalInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (Ui.ContextMenuOpen)
                {
                    Ui.CloseContextMenu();
                    PlayUi("ui_close");
                    return;
                }
                switch (Screen)
                {
                    case IsoScreen.Playing: OpenPauseFromPlaying(); return;
                    case IsoScreen.Pause: ResumeGame(); return;
                    case IsoScreen.Settings: CloseSettings(); return;
                    case IsoScreen.SaveSlots:
                    case IsoScreen.NewGameConfig:
                        ReturnToTitleFromSubmenu();
                        return;
                    case IsoScreen.Inventory:
                    case IsoScreen.Container:
                    case IsoScreen.Map:
                    case IsoScreen.RestPicker:
                    case IsoScreen.ItemPicker:
                    case IsoScreen.Dialogue:
                    case IsoScreen.Craft:
                    case IsoScreen.Trade:
                    case IsoScreen.Journal:
                    case IsoScreen.Shelter:
                        ResumeGame();
                        return;
                    case IsoScreen.StoryEvent:
                    case IsoScreen.Ending:
                    case IsoScreen.Death:
                        return;
                }
                return;
            }

            if (Ui.ContextMenuOpen) return;

            if (kb.tabKey.wasPressedThisFrame)
            {
                if (Screen == IsoScreen.Playing) OpenInventory();
                else if (Screen == IsoScreen.Inventory || Screen == IsoScreen.Container) ResumeGame();
            }

            if (kb.mKey.wasPressedThisFrame)
            {
                if (Screen == IsoScreen.Playing) OpenMap();
                else if (Screen == IsoScreen.Map) ResumeGame();
            }

            if (kb.fKey.wasPressedThisFrame && Screen == IsoScreen.Playing)
            {
                ToggleHandLight();
            }

            if (kb.qKey.wasPressedThisFrame && Screen == IsoScreen.Playing)
            {
                var result = Session.ToggleMask();
                PlaySfx("cloth");
                if (!result.Success) PushToast(result.Message, true);
            }

            if (kb.cKey.wasPressedThisFrame && Screen == IsoScreen.Playing)
            {
                Session.ToggleCrouch();
            }

            if (kb.xKey.wasPressedThisFrame && Screen == IsoScreen.Playing)
            {
                var swing = Session.SwingAxe(kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
                PlaySfx(swing.Success ? "chop_wood" : "ui_error");
                if (!swing.Success) PushToast(swing.Message, true);
            }

            if (kb.jKey.wasPressedThisFrame)
            {
                if (Screen == IsoScreen.Playing) OpenJournal();
                else if (Screen == IsoScreen.Journal) ResumeGame();
            }

            if (kb.bKey.wasPressedThisFrame)
            {
                if (Screen == IsoScreen.Playing) OpenCraft();
                else if (Screen == IsoScreen.Craft) ResumeGame();
            }

            if (kb.gKey.wasPressedThisFrame && Screen == IsoScreen.Playing)
            {
                var result = Session.ToggleBegging();
                if (!result.Success) PushToast(result.Message, true);
            }
        }

        // ------------------------------------------------------------------ screen transitions

        public void StartNewGame()
        {
            if (!_ready) return;
            var cfg = IsoRunConfig.Create(_configs?.Tables?.DifficultyPresets, DifficultyPreset.Standard,
                UnityEngine.Random.Range(100000, 9999999), endless: false, ironman: false);
            StartConfiguredNewGame($"灰港第 {ListSaveSlots().Count + 1} 号档案", cfg);
        }

        public void ReturnToTitle()
        {
            if (!_ready) return;
            PlayUi("ui_close");
            ActiveSlotMeta = null;
            _confirmExitWithoutSave = false;
            DisposeSession();
            var preview = new IsoGameSession(_configs.Tables, titlePreview: true);
            BindSession(preview, title: true);
            Screen = IsoScreen.Title;
            Ui.ShowTitle();
            SnapsCameraToTitle();
        }

        public void QuitGame()
        {
            if (Application.isEditor)
            {
                Debug.Log("[IsoGame] Quit requested.");
                return;
            }
            Application.Quit();
        }

        public void OpenPauseFromPlaying()
        {
            if (Screen != IsoScreen.Playing) return;
            PlayUi("ui_open");
            SetHoverCursor(false);
            _confirmExitWithoutSave = false;
            Screen = IsoScreen.Pause;
            Ui.ShowPause();
        }

        public void ResumeGame()
        {
            if (Screen == IsoScreen.Title || Screen == IsoScreen.Death || Screen == IsoScreen.Resting) return;
            PlayUi("ui_close");
            Screen = IsoScreen.Playing;
            Ui.ShowGameplay(false);
            SetHoverCursor(false);
            TryShowPendingStoryOrEnding();
        }

        public void OpenInventory()
        {
            if (Screen != IsoScreen.Playing) return;
            PlayUi("ui_open");
            SetHoverCursor(false);
            _activeContainer = null;
            Screen = IsoScreen.Inventory;
            Ui.ShowInventory(null);
        }

        public void OpenMap()
        {
            if (Screen != IsoScreen.Playing) return;
            PlayUi("ui_open");
            SetHoverCursor(false);
            Screen = IsoScreen.Map;
            Ui.ShowMap();
        }

        public void OpenSettingsFromTitle()
        {
            if (Screen != IsoScreen.Title) return;
            PlayUi("ui_open");
            _settingsReturnScreen = IsoScreen.Title;
            Screen = IsoScreen.Settings;
            Ui.ShowSettings(true);
        }

        public void OpenSettingsFromPause()
        {
            if (Screen != IsoScreen.Pause) return;
            PlayUi("ui_open");
            _settingsReturnScreen = IsoScreen.Pause;
            Screen = IsoScreen.Settings;
            Ui.ShowSettings(false);
        }

        public void CloseSettings()
        {
            if (Screen != IsoScreen.Settings) return;
            PlayUi("ui_close");
            if (_settingsReturnScreen == IsoScreen.Title)
            {
                Screen = IsoScreen.Title;
                Ui.ShowTitle();
            }
            else
            {
                Screen = IsoScreen.Pause;
                Ui.ShowPause();
            }
        }

        public void OpenContainer(IsoEntity entity)
        {
            if (Screen != IsoScreen.Playing || entity?.Container == null) return;
            _activeContainer = entity;
            Screen = IsoScreen.Container;
            Ui.ShowInventory(entity);
        }

        public void OpenRestPicker(IsoEntity bed)
        {
            if (Screen != IsoScreen.Playing || bed == null) return;
            _restBed = bed;
            Screen = IsoScreen.RestPicker;
            Ui.ShowRestPicker(bed);
        }

        public void OpenItemPicker(IsoEntity source, PickerMode mode)
        {
            if (Screen != IsoScreen.Playing || source == null) return;
            _pickerSource = source;
            _pickerMode = mode;
            Screen = IsoScreen.ItemPicker;
            Ui.ShowItemPicker(source, mode);
        }

        public void OpenDialogue(IsoEntity npc)
        {
            if (Screen != IsoScreen.Playing || npc == null) return;
            Screen = IsoScreen.Dialogue;
            Ui.ShowDialogue(npc);
        }

        private void EnterDeath()
        {
            if (Screen == IsoScreen.Death) return;
            SealIronmanOnDeathIfNeeded();
            Screen = IsoScreen.Death;
            SetHoverCursor(false);
            Ui.ShowDeath();
        }

        // ------------------------------------------------------------------ world action routing

        public void HandleWorldAction(IsoEntity entity, IsoActionOption action)
        {
            if (Screen != IsoScreen.Playing || entity == null || action == null) return;
            if (!action.Enabled)
            {
                PushToast(string.IsNullOrEmpty(action.DisabledReason) ? "现在做不了这件事。" : action.DisabledReason, true);
                PlaySfx("ui_error");
                return;
            }

            switch (action.Type)
            {
                case IsoActionType.Immediate:
                {
                    var result = Session.ExecuteAction(entity, action.Id);
                    PlaySfx(string.IsNullOrEmpty(result.SoundKey) ? action.SfxKey : result.SoundKey);
                    if (!result.Success)
                    {
                        PushToast(result.Message, true);
                        PlaySfx("ui_error");
                    }
                    else if (!string.IsNullOrEmpty(result.Message) && action.Id != IsoActionIds.Open && action.Id != IsoActionIds.Close && action.Id != IsoActionIds.Breach)
                    {
                        PushToast(result.Message, false);
                    }
                    if (!Session.Survival.IsAlive) EnterDeath();
                    break;
                }
                case IsoActionType.OpenContainer:
                {
                    Session.ExecuteAction(entity, IsoActionIds.Search);
                    PlaySfx("search_cloth");
                    OpenContainer(entity);
                    break;
                }
                case IsoActionType.OpenFuelPicker:
                    PlayUi("ui_open");
                    OpenItemPicker(entity, PickerMode.Fuel);
                    break;
                case IsoActionType.OpenCookPicker:
                    PlayUi("ui_open");
                    OpenItemPicker(entity, PickerMode.Cook);
                    break;
                case IsoActionType.OpenRestPicker:
                    PlayUi("ui_open");
                    OpenRestPicker(entity);
                    break;
                case IsoActionType.Dialogue:
                    OpenDialogue(entity);
                    break;
                case IsoActionType.OpenFeedPicker:
                    PlayUi("ui_open");
                    OpenItemPicker(entity, PickerMode.Feed);
                    break;
                case IsoActionType.OpenTrade:
                    PlayUi("ui_open");
                    OpenTrade(entity);
                    break;
                case IsoActionType.OpenShelter:
                    PlayUi("ui_open");
                    OpenShelter(entity);
                    break;
            }
        }

        public void OpenContextMenu(IsoEntity entity)
        {
            if (Screen != IsoScreen.Playing || entity == null) return;
            Ui.ShowContextMenu(entity);
            PlayUi("ui_tab");
        }

        public void ConfirmRest(int hours)
        {
            if (Screen != IsoScreen.RestPicker || _restBed == null) return;
            StartCoroutine(CoRest(_restBed, hours));
        }

        private IEnumerator CoRest(IsoEntity bed, int hours)
        {
            PlayUi("ui_confirm");
            Screen = IsoScreen.Resting;
            Ui.ShowGameplay(false);
            Ui.SetHudVisible(false);
            yield return FadeTo(1f, 0.35f);
            var result = Session.RestAtBed(bed, hours);
            yield return new WaitForSecondsRealtime(0.35f);
            yield return FadeTo(0f, 0.5f);
            Ui.SetHudVisible(true);
            if (!Session.Survival.IsAlive)
            {
                if (Session.HasReachedEnding) ShowEnding();
                else EnterDeath();
                yield break;
            }
            // If the cold woke the player early there is no silent success; the toast is
            // already queued by the session and the HUD is visible again.
            Screen = IsoScreen.Playing;
            Ui.ShowGameplay(false);
            TryShowPendingStoryOrEnding();
        }

        private IEnumerator FadeTo(float target, float duration)
        {
            float from = target > 0.5f ? 0f : 1f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                Ui.SetFade(Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }
            Ui.SetFade(target);
        }

        public void ChoosePickerItem(int inventorySlot)
        {
            if (Screen != IsoScreen.ItemPicker || _pickerSource == null) return;
            IsoActionResult result;
            switch (_pickerMode)
            {
                case PickerMode.Fuel:
                    result = Session.AddFuel(_pickerSource, inventorySlot);
                    break;
                case PickerMode.Cook:
                    result = Session.CookAtStove(_pickerSource, inventorySlot);
                    break;
                default:
                    result = Session.FeedDog(_pickerSource, inventorySlot);
                    break;
            }
            if (!result.Success)
            {
                PushToast(result.Message, true);
                PlaySfx("ui_error");
                return;
            }
            PlaySfx(result.SoundKey);
            ResumeGame();
        }

        public void ToggleHandLight()
        {
            if (Screen != IsoScreen.Playing || Session == null) return;
            var result = Session.ToggleLight();
            HandLightOn = Session.Survival.LightActive;
            if (!result.Success)
            {
                PlaySfx("ui_error");
                return;
            }
            PlayUi("ui_confirm");
        }

        // ------------------------------------------------------------------ inventory bridge methods

        public void UiTakeFromContainer(IsoEntity container, int index, bool all)
        {
            if (container?.Container == null) return;
            if (all)
            {
                int moved = 0;
                for (int guard = 0; guard < 64 && container.Container.Items.Count > 0; guard++)
                {
                    var stack = container.Container.Items[0];
                    var result = Session.TakeFromContainer(container, 0, stack.Count);
                    if (!result.Success) { PushToast(result.Message, true); break; }
                    moved++;
                }
                if (moved > 0) PushToast("能拿的都塞进包里了。", false);
            }
            else
            {
                var result = Session.TakeFromContainer(container, index, 99);
                PushToast(result.Message, !result.Success);
                if (result.Success) PlaySfx(result.SoundKey);
            }
            _inventorySelectedIndexForUiReset();
            Ui.RefreshInventoryScreen();
        }

        public void UiStoreToContainer(IsoEntity container, int inventorySlot)
        {
            if (container?.Container == null) return;
            var slot = Session.Inventory.GetSlot(inventorySlot);
            if (slot == null) return;
            var result = Session.StoreToContainer(container, inventorySlot, slot.Count);
            PushToast(result.Message, !result.Success);
            if (result.Success) PlaySfx(result.SoundKey);
            _inventorySelectedIndexForUiReset();
            Ui.RefreshInventoryScreen();
        }

        public void UiConsumeSlot(int inventorySlot)
        {
            var entry = Session.Inventory.GetSlot(inventorySlot);
            if (entry == null) return;
            var result = Session.ConsumeInventoryItem(inventorySlot);
            if (!result.Success) { PushToast(result.Message, true); PlaySfx("ui_error"); }
            else PlaySfx(result.SoundKey);
            _inventorySelectedIndexForUiReset();
            Ui.RefreshInventoryScreen();
        }

        public void UiDropSlot(int inventorySlot)
        {
            var entry = Session.Inventory.GetSlot(inventorySlot);
            if (entry == null) return;
            var result = Session.DropInventoryItem(inventorySlot, 1);
            if (!result.Success) { PushToast(result.Message, true); PlaySfx("ui_error"); }
            else PlaySfx(result.SoundKey);
            _inventorySelectedIndexForUiReset();
            Ui.RefreshInventoryScreen();
        }

        private void _inventorySelectedIndexForUiReset()
        {
            // The panel selection is managed by IsoUi; resetting it keeps the next
            // refreshed list from pointing at an item that just moved away.
            Ui?.ResetInventorySelection();
        }

        // ------------------------------------------------------------------ feedback helpers

        public void PushToast(string message, bool warning)
        {
            Ui?.PushToast(message, warning);
        }

        public void PlayUi(string key) => Audio?.PlayUi(key);
        public void PlaySfx(string key) => Audio?.PlaySfx(key);
        public void PlayFootstep(IsoTileKind surface) => Audio?.PlayFootstep(surface);

        // ------------------------------------------------------------------ camera

        private void SnapsCameraToTitle()
        {
            _cameraPosition = ClampCamera(TitleCameraTarget());
            if (MainCamera != null) MainCamera.transform.position = _cameraPosition;
        }

        private void SnapsCameraToPlayer()
        {
            _cameraPosition = ClampCamera(PlayerCameraTarget());
            if (MainCamera != null) MainCamera.transform.position = _cameraPosition;
        }

        /// <summary>QA hook: after a scripted teleport, snap the camera instead of waiting for SmoothDamp to cross the whole map.</summary>
        public void QaSnapCameraToPlayer()
        {
            if (!_ready || MainCamera == null || Session == null) return;
            _cameraVelocity = Vector3.zero;
            _cameraPosition = ClampCamera(PlayerCameraTarget());
            MainCamera.transform.position = _cameraPosition;
        }

        private Vector3 TitleCameraTarget()
        {
            // Place the lit overpass fire barrel (StartGridX+2, StartGridY-2) cleanly in the right half,
            // unobstructed by the left-aligned title menu panel.
            var p = IsoMath.GridToWorld(IsoSliceWorldBuilder.StartGridX - 2.5f, IsoSliceWorldBuilder.StartGridY + 1.5f);
            return new Vector3(p.x, p.y + 0.6f, -10f);
        }

        private Vector3 PlayerCameraTarget()
        {
            if (Session == null) return new Vector3(0f, 0f, -10f);
            var p = IsoMath.GridToWorld(Session.PlayerGridX, Session.PlayerGridY);
            return new Vector3(p.x, p.y + 0.45f, -10f);
        }

        private Vector3 ClampCamera(Vector3 pos)
        {
            if (MainCamera == null) return pos;
            float halfH = MainCamera.orthographicSize;
            float halfW = halfH * MainCamera.aspect;
            // World extents of all tile centres (the visual map is one tile larger on
            // each side because sprites have extent around their centres).
            int worldW = Session != null ? Session.World.Width : IsoSliceWorldBuilder.Width;
            int worldH = Session != null ? Session.World.Height : IsoSliceWorldBuilder.Height;
            float minX = -(worldH - 1) - 1f;
            float maxX = (worldW - 1) + 1f;
            float minY = -((worldW - 1) + (worldH - 1)) * 0.5f - 1f;
            float maxY = 1f;
            float x = maxX - minX > halfW * 2f ? Mathf.Clamp(pos.x, minX + halfW, maxX - halfW) : (minX + maxX) * 0.5f;
            float y = maxY - minY > halfH * 2f ? Mathf.Clamp(pos.y, minY + halfH, maxY - halfH) : (minY + maxY) * 0.5f;
            return new Vector3(x, y, -10f);
        }

        private void LateUpdate()
        {
            if (!_ready || MainCamera == null) return;
            Vector3 target;
            if (Screen == IsoScreen.Title || Screen == IsoScreen.Settings && _settingsReturnScreen == IsoScreen.Title)
            {
                target = TitleCameraTarget();
                target.x += Mathf.Sin(Time.unscaledTime * 0.17f) * 0.35f;
                target.y += Mathf.Sin(Time.unscaledTime * 0.23f + 1f) * 0.18f;
            }
            else
            {
                target = PlayerCameraTarget();
            }
            target = ClampCamera(target);
            _cameraPosition = Vector3.SmoothDamp(_cameraPosition, target, ref _cameraVelocity, 0.17f, 40f, Time.unscaledDeltaTime);
            MainCamera.transform.position = _cameraPosition;
        }
    }
}

