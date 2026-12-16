using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Root UGUI stack orchestrator: manages Title -> SaveManager / NewGameConfig -> InGameHud + exclusive Modals.
    /// Zero direct mutation of simulation state; dispatches exclusively via IGameCommandDispatcher & IGameSessionGateway.
    /// </summary>
    public sealed class UiRootController : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Canvas _canvas;

        private GameObject _titleGo;
        private GameObject _saveMgrGo;
        private GameObject _newGameGo;
        private GameObject _hudGo;
        private GameObject _invGo;
        private GameObject _stoveGo;
        private GameObject _buildGo;
        private GameObject _tradeGo;
        private GameObject _journalGo;
        private GameObject _storyGo;
        private GameObject _pauseGo;
        private GameObject _endingGo;

        private TitleScreenView _titleView;
        private SaveSlotManagerView _saveMgrView;
        private NewGameConfigView _newGameView;
        private InGameHudView _hudView;
        private InventoryModalView _invView;
        private StoveModalView _stoveView;
        private ShelterBuildModalView _buildView;
        private TradeModalView _tradeView;
        private JournalModalView _journalView;
        private StoryEventModalView _storyView;
        private PauseSettingsModalView _pauseView;
        private EndingModalView _endingView;

        private readonly List<IDisposable> _engineSubs = new List<IDisposable>();
        private bool _initialized;

        public void Initialize(IGameSessionGateway gateway)
        {
            if (_initialized) return;
            _initialized = true;
            _gateway = gateway;

            EnsureCanvas();
            BuildAllViews();

            _gateway.OnSessionChanged += HandleSessionChanged;
            _gateway.OnModalRequested += HandleExternalModalRequest;

            HandleSessionChanged();
        }

        private void EnsureCanvas()
        {
            _canvas = GetComponentInChildren<Canvas>();
            if (_canvas == null)
            {
                var cgo = new GameObject("UI_MainCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                cgo.transform.SetParent(transform, false);
                _canvas = cgo.GetComponent<Canvas>();
            }
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = _canvas.GetComponent<CanvasScaler>() ?? _canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void BuildAllViews()
        {
            Transform root = _canvas.transform;

            _titleView = CreateView<TitleScreenView>("TitleViewHolder", root);
            _titleView.Build(root, _gateway,
                () => ShowOverlay(_saveMgrGo, () => _saveMgrView.Refresh()),
                () => ShowOverlay(_newGameGo, () => _newGameView.Refresh()),
                () => ShowOverlay(_pauseGo, () => _pauseView.Refresh()));
            _titleGo = root.Find("TitleScreenPanel").gameObject;

            _saveMgrView = CreateView<SaveSlotManagerView>("SaveMgrHolder", root);
            _saveMgrView.Build(root, _gateway, () => _saveMgrGo.SetActive(false));
            _saveMgrGo = root.Find("SaveSlotManagerModal").gameObject;

            _newGameView = CreateView<NewGameConfigView>("NewGameHolder", root);
            _newGameView.Build(root, _gateway, () => _newGameGo.SetActive(false));
            _newGameGo = root.Find("NewGameConfigModal").gameObject;

            _hudView = CreateView<InGameHudView>("HudHolder", root);
            _hudView.Build(root, _gateway,
                () => ToggleInGameModal(_invGo, () => _invView.Refresh()),
                () => ToggleInGameModal(_journalGo, () => _journalView.Refresh()),
                () => ToggleInGameModal(_buildGo, () => _buildView.Refresh()),
                () => ToggleInGameModal(_pauseGo, () => _pauseView.Refresh()));
            _hudGo = root.Find("InGameHudRoot").gameObject;

            var feedbackOverlay = CreateView<WorldFeedbackOverlayView>("WorldFeedbackHolder", _hudGo.transform);
            feedbackOverlay.Build(_hudGo.transform, _gateway);
            _hudGo.transform.Find("WorldFeedbackOverlay")?.SetAsFirstSibling();

            _invView = CreateView<InventoryModalView>("InvHolder", root);
            _invView.Build(root, _gateway, CloseAllInGameModals);
            _invGo = root.Find("InventoryModal").gameObject;

            _stoveView = CreateView<StoveModalView>("StoveHolder", root);
            _stoveView.Build(root, _gateway, CloseAllInGameModals);
            _stoveGo = root.Find("StoveModal").gameObject;

            _buildView = CreateView<ShelterBuildModalView>("BuildHolder", root);
            _buildView.Build(root, _gateway, CloseAllInGameModals);
            _buildGo = root.Find("ShelterBuildModal").gameObject;

            _tradeView = CreateView<TradeModalView>("TradeHolder", root);
            _tradeView.Build(root, _gateway, CloseAllInGameModals);
            _tradeGo = root.Find("TradeModal").gameObject;

            _journalView = CreateView<JournalModalView>("JournalHolder", root);
            _journalView.Build(root, _gateway, CloseAllInGameModals);
            _journalGo = root.Find("JournalModal").gameObject;

            _storyView = CreateView<StoryEventModalView>("StoryHolder", root);
            _storyView.Build(root, _gateway, CloseAllInGameModals);
            _storyGo = root.Find("StoryEventModal").gameObject;

            _pauseView = CreateView<PauseSettingsModalView>("PauseHolder", root);
            _pauseView.Build(root, _gateway, CloseAllInGameModals);
            _pauseGo = root.Find("PauseSettingsModal").gameObject;

            _endingView = CreateView<EndingModalView>("EndingHolder", root);
            _endingView.Build(root, _gateway);
            _endingGo = root.Find("EndingModal").gameObject;
        }

        private static T CreateView<T>(string holderName, Transform parent) where T : MonoBehaviour
        {
            var go = new GameObject(holderName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private void HandleSessionChanged()
        {
            ClearEngineSubs();
            HideAll();

            if (!_gateway.HasActiveSession || _gateway.ActiveEngine == null)
            {
                _titleGo.SetActive(true);
                _titleView.Refresh();
                _gateway.SetUiBlockingWorldInput(true);
                return;
            }

            var eng = _gateway.ActiveEngine;
            _hudGo.SetActive(true);
            _hudView.BindEngine(eng);
            _gateway.SetUiBlockingWorldInput(false);

            _engineSubs.Add(eng.EventBus.Subscribe<StoryEventTriggeredEvent>(evt =>
            {
                CloseAllInGameModals();
                _storyGo.SetActive(true);
                _storyView.ShowPrompt(evt.Prompt);
                _gateway.SetUiBlockingWorldInput(true);
            }));

            _engineSubs.Add(eng.EventBus.Subscribe<EndingReachedEvent>(evt =>
            {
                CloseAllInGameModals();
                _endingGo.SetActive(true);
                _endingView.ShowEnding(evt);
                _gateway.SetUiBlockingWorldInput(true);
            }));

            if (eng.Events.ActivePrompt != null)
            {
                _storyGo.SetActive(true);
                _storyView.ShowPrompt(eng.Events.ActivePrompt);
                _gateway.SetUiBlockingWorldInput(true);
            }
        }

        private void HandleExternalModalRequest(string request)
        {
            if (!_gateway.HasActiveSession) return;
            if (request == "inventory") ToggleInGameModal(_invGo, () => _invView.Refresh());
            else if (request == "journal") ToggleInGameModal(_journalGo, () => _journalView.Refresh());
            else if (request == "build") ToggleInGameModal(_buildGo, () => _buildView.Refresh());
            else if (request == "pause") ToggleInGameModal(_pauseGo, () => _pauseView.Refresh());
            else if (request.StartsWith("shelter:", StringComparison.Ordinal))
            {
                string sid = request.Substring("shelter:".Length);
                ToggleInGameModal(_stoveGo, () => _stoveView.Refresh(sid));
            }
            else if (request.StartsWith("shop:", StringComparison.Ordinal))
            {
                string shopId = request.Substring("shop:".Length);
                ToggleInGameModal(_tradeGo, () => _tradeView.Refresh(shopId));
            }
        }

        private void ShowOverlay(GameObject target, Action onRefresh)
        {
            _saveMgrGo.SetActive(false);
            _newGameGo.SetActive(false);
            _pauseGo.SetActive(false);
            target.SetActive(true);
            onRefresh?.Invoke();
        }

        private void ToggleInGameModal(GameObject modal, Action onRefresh)
        {
            if (_endingGo.activeSelf || _storyGo.activeSelf) return;
            bool wasActive = modal.activeSelf;
            CloseAllInGameModals();
            if (!wasActive)
            {
                modal.SetActive(true);
                onRefresh?.Invoke();
                _gateway.SetUiBlockingWorldInput(true);
            }
        }

        private void CloseAllInGameModals()
        {
            _invGo.SetActive(false);
            _stoveGo.SetActive(false);
            _buildGo.SetActive(false);
            _tradeGo.SetActive(false);
            _journalGo.SetActive(false);
            _storyGo.SetActive(false);
            _pauseGo.SetActive(false);
            if (_gateway != null && _gateway.HasActiveSession)
            {
                _gateway.SetUiBlockingWorldInput(_endingGo.activeSelf);
            }
        }

        private void HideAll()
        {
            _titleGo.SetActive(false);
            _saveMgrGo.SetActive(false);
            _newGameGo.SetActive(false);
            _hudGo.SetActive(false);
            _endingGo.SetActive(false);
            CloseAllInGameModals();
        }

        private void OnDestroy()
        {
            ClearEngineSubs();
            if (_gateway != null)
            {
                _gateway.OnSessionChanged -= HandleSessionChanged;
                _gateway.OnModalRequested -= HandleExternalModalRequest;
            }
        }

        private void ClearEngineSubs()
        {
            for (int i = 0; i < _engineSubs.Count; i++) _engineSubs[i].Dispose();
            _engineSubs.Clear();
        }
    }
}
