using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Presentation.Rendering;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ConcreteWinter.Presentation.World
{
    /// <summary>
    /// Full protagonist controller with CharacterController wall sliding, mouse hover/click interaction,
    /// 0.5s heavy axe hold channel, directional walk/crouch/sit/chop animation, and world-space UI feedback.
    /// </summary>
    public sealed class ProtagonistController : MonoBehaviour, IWorldFeedbackSource
    {
        [SerializeField] private float _walkSpeedMetersPerSec = 3.6f;
        [SerializeField] private float _zoneBoundaryMeters = 14.1f;
        [SerializeField] private IsometricPerspectiveCameraRig _cameraRig;
        [SerializeField] private PixelBillboardAnimator _animator;
        [SerializeField] private Light _handLight;

        private CharacterController _charController;
        private SimulationEngine _simulation;
        private WeatherVisualPresenter _weatherVisuals;
        private GrayportWorldPresenter _worldPresenter;
        private readonly List<IDisposable> _subs = new List<IDisposable>();

        private readonly List<WorldFloatingNotice> _floatingNotices = new List<WorldFloatingNotice>();
        private readonly List<WorldNpcBadge> _npcBadges = new List<WorldNpcBadge>();
        private int _nextNoticeId = 1;
        private Vector3 _lastActionAnchor;

        private float _holdTimer;
        private bool _holdingInteract;
        private bool _holdingMouse;
        private float _footstepSoundTimer;
        private float _hitStopTimer;

        public bool IsInputBlockedByUi { get; set; }
        public string CurrentInteractionPrompt { get; private set; } = string.Empty;
        public WorldNodeState NearestNode { get; private set; }
        public ShelterState NearestShelter { get; private set; }
        public NpcEntityState NearestNpc { get; private set; }

        public WorldHoverInfo HoverInfo { get; private set; }
        public WorldActionProgress ActionProgress { get; private set; }
        public IReadOnlyList<WorldFloatingNotice> FloatingNotices => _floatingNotices;
        public IReadOnlyList<WorldNpcBadge> NpcBadges => _npcBadges;

        public event Action<string> OnOpenShelterModalRequested;
        public event Action<string> OnOpenShopModalRequested;
        public event Action OnOpenBuildModalRequested;
        public event Action OnToggleInventoryRequested;
        public event Action OnToggleJournalRequested;
        public event Action OnTogglePauseRequested;

        public void Bind(
            SimulationEngine simulation,
            IsometricPerspectiveCameraRig cameraRig,
            WeatherVisualPresenter weatherVisuals = null,
            GrayportWorldPresenter worldPresenter = null)
        {
            DisposeSubs();
            _floatingNotices.Clear();
            _npcBadges.Clear();
            _simulation = simulation;
            _cameraRig = cameraRig;
            _weatherVisuals = weatherVisuals;
            _worldPresenter = worldPresenter;

            if (_simulation != null)
            {
                TeleportTo(new Vector3(_simulation.Player.Position.X, 0f, _simulation.Player.Position.Z));
                _animator?.SetMaskState(_simulation.Player.IsWearingMask);
                _subs.Add(_simulation.EventBus.Subscribe<MaskToggledEvent>(e => _animator?.SetMaskState(e.IsWearingMask)));
                _subs.Add(_simulation.EventBus.Subscribe<ZoneChangedEvent>(_ =>
                {
                    TeleportTo(new Vector3(_simulation.Player.Position.X, 0f, _simulation.Player.Position.Z));
                }));
                _subs.Add(_simulation.EventBus.Subscribe<ToastNotificationEvent>(e =>
                {
                    Vector3 anchor = _lastActionAnchor.sqrMagnitude > 0.01f
                        ? _lastActionAnchor
                        : transform.position + Vector3.up * 1.6f;
                    AddFloatingNotice(e.Message, anchor, !e.IsWarning);
                    _lastActionAnchor = Vector3.zero;
                }));
            }
        }

        public void BindActionSprites(
            Texture2D frontWalk1,
            Texture2D frontWalk2,
            Texture2D backWalk1,
            Texture2D backWalk2,
            Texture2D sideWalk1,
            Texture2D sideWalk2,
            Texture2D chopTex,
            Texture2D crouchTex,
            Texture2D sitTex)
        {
            if (_animator == null) _animator = GetComponentInChildren<PixelBillboardAnimator>();
            _animator?.SetActionSprites(
                frontWalk1, frontWalk2,
                backWalk1, backWalk2,
                sideWalk1, sideWalk2,
                chopTex, crouchTex, sitTex);
        }

        public bool UseQuickConsumableFromHotbar()
        {
            if (_simulation == null || _simulation.Inventory == null) return false;
            int bestSlot = -1;
            int bestPriority = -1;
            var entries = _simulation.Inventory.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (!_simulation.Configs.Tables.Items.TryGetValue(entries[i].ItemId, out var cfg)) continue;
                int prio = cfg.Category switch
                {
                    ItemCategory.Med => 3,
                    ItemCategory.Food => 2,
                    _ => -1
                };
                if (prio > bestPriority)
                {
                    bestPriority = prio;
                    bestSlot = i;
                }
            }

            if (bestSlot < 0)
            {
                AddFloatingNotice("随身没有食物或药品", transform.position + Vector3.up * 1.8f, false);
                return false;
            }

            _lastActionAnchor = transform.position + Vector3.up * 1.8f;
            _simulation.Commands.Dispatch(new ConsumeItemCommand(bestSlot));
            return true;
        }

        private void Awake()
        {
            if (_animator == null) _animator = GetComponentInChildren<PixelBillboardAnimator>();
            EnsureCharacterController();
            EnsureHandLight();
        }

        private void OnDestroy() => DisposeSubs();

        private void DisposeSubs()
        {
            for (int i = 0; i < _subs.Count; i++) _subs[i].Dispose();
            _subs.Clear();
        }

        private void Update()
        {
            TickFloatingNotices(Time.deltaTime);

            var kb = Keyboard.current;
            if (_simulation == null) return;

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                OnTogglePauseRequested?.Invoke();
                return;
            }

            if (IsInputBlockedByUi || !_simulation.Survival.IsAlive || _simulation.Events.ActivePrompt != null)
            {
                HoverInfo = default;
                ActionProgress = default;
                _holdingInteract = false;
                _holdingMouse = false;
                _animator?.SetMovementState(false, _simulation.Survival.IsCrouching, _simulation.Survival.IsBegging || _simulation.Player.IsSleeping);
                return;
            }

            if (_hitStopTimer > 0f)
            {
                _hitStopTimer = Mathf.Max(0f, _hitStopTimer - Time.deltaTime);
            }

            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame)
                {
                    OnToggleInventoryRequested?.Invoke();
                    return;
                }
                if (kb.jKey.wasPressedThisFrame)
                {
                    OnToggleJournalRequested?.Invoke();
                    return;
                }
                if (kb.gKey.wasPressedThisFrame)
                {
                    OnOpenBuildModalRequested?.Invoke();
                    return;
                }

                if (kb.qKey.wasPressedThisFrame && _cameraRig != null) _cameraRig.RotateStep(-1);
                if (kb.eKey.wasPressedThisFrame && _cameraRig != null) _cameraRig.RotateStep(1);
                if (kb.mKey.wasPressedThisFrame || kb.digit4Key.wasPressedThisFrame)
                    _simulation.Commands.Dispatch(new ToggleMaskCommand());
                if (kb.fKey.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame)
                    _simulation.Commands.Dispatch(new ToggleLightCommand());
                if (kb.digit3Key.wasPressedThisFrame)
                    UseQuickConsumableFromHotbar();
                if (kb.digit1Key.wasPressedThisFrame)
                    ExecutePrimaryInteraction(heavy: true);
                if (kb.kKey.wasPressedThisFrame)
                {
                    var bZone = _simulation.Survival.CurrentZone == ZoneId.CommercialStreet
                        ? BeggingZoneType.CommercialEntrance
                        : BeggingZoneType.SubwayExit;
                    _simulation.Commands.Dispatch(new ToggleBeggingCommand(zoneType: bZone));
                }
                if (kb.cKey.wasPressedThisFrame)
                {
                    _simulation.Commands.Dispatch(new SetCrouchCommand(!_simulation.Survival.IsCrouching));
                }
                if (kb.tKey.wasPressedThisFrame)
                {
                    float next = _simulation.Clock.TimeScale > 2f ? 1f : 6f;
                    _simulation.Commands.Dispatch(new SetTimeScaleCommand(next));
                }
                if (kb.digit6Key.wasPressedThisFrame) _simulation.Commands.Dispatch(new SetTimeScaleCommand(6f));
                if (kb.backquoteKey.wasPressedThisFrame) _simulation.Commands.Dispatch(new SetTimeScaleCommand(1f));
            }

            if (_handLight != null)
            {
                _handLight.enabled = _simulation.Survival.LightActive;
                _handLight.color = _simulation.Inventory.HasItem("tool_flashlight", 1)
                    ? new Color(0.88f, 0.94f, 1.0f, 1f)
                    : new Color(1.0f, 0.68f, 0.28f, 1f);
            }

            UpdateTargetAndHover();
            UpdateNpcBadges();
            HandleInteractInputs(kb);
            HandleMovement(kb);
        }

        private void UpdateTargetAndHover()
        {
            if (_worldPresenter == null)
            {
                HoverInfo = default;
                CurrentInteractionPrompt = string.Empty;
                return;
            }

            Ray? mouseRay = null;
            var mouse = Mouse.current;
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse != null && !pointerOverUi && Camera.main != null)
            {
                mouseRay = Camera.main.ScreenPointToRay(mouse.position.ReadValue());
            }

            var target = _worldPresenter.FindInteractionTarget(mouseRay, 3.6f);
            NearestNode = target.Node;
            NearestShelter = target.Shelter;
            NearestNpc = target.Npc;
            CurrentInteractionPrompt = target.VerbLabel ?? string.Empty;

            if (target.Node != null || target.Shelter != null || target.Npc != null)
            {
                bool holdCapable = target.Node != null &&
                    (target.Node.Kind == WorldNodeKind.TreeStump ||
                     target.Node.Kind == WorldNodeKind.WoodFurniture ||
                     target.Node.Kind == WorldNodeKind.RollingShutter ||
                     target.Node.Kind == WorldNodeKind.ZooIronGate);
                HoverInfo = new WorldHoverInfo
                {
                    Active = true,
                    Label = target.VerbLabel,
                    SubLabel = holdCapable ? "长按左键/Space 蓄力破拆" : "左键 / Space",
                    WorldPosition = new Vector2D(target.WorldAnchor.x, target.WorldAnchor.z),
                    HeightOffset = Mathf.Max(1.2f, target.WorldAnchor.y),
                    RequiresHold = holdCapable
                };
            }
            else
            {
                HoverInfo = default;
            }
        }

        private void HandleInteractInputs(Keyboard kb)
        {
            var mouse = Mouse.current;
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool hasTarget = NearestNode != null || NearestShelter != null || NearestNpc != null;

            if (kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                _holdingInteract = true;
                _holdTimer = 0f;
            }
            if (mouse != null && !pointerOverUi && mouse.leftButton.wasPressedThisFrame && hasTarget)
            {
                _holdingMouse = true;
                _holdTimer = 0f;
            }

            bool spaceHeld = _holdingInteract && kb != null && kb.spaceKey.isPressed;
            bool mouseHeld = _holdingMouse && mouse != null && mouse.leftButton.isPressed && !pointerOverUi;

            if (spaceHeld || mouseHeld)
            {
                _holdTimer += Time.deltaTime;
                if (_holdTimer >= 0.12f)
                {
                    Vector2D pos = HoverInfo.Active
                        ? HoverInfo.WorldPosition
                        : new Vector2D(transform.position.x, transform.position.z);
                    ActionProgress = new WorldActionProgress
                    {
                        Active = true,
                        Progress01 = Mathf.Clamp01(_holdTimer / 0.50f),
                        Label = "蓄力",
                        WorldPosition = pos,
                        HeightOffset = HoverInfo.Active ? HoverInfo.HeightOffset + 0.35f : 2.1f
                    };
                }

                if (_holdTimer >= 0.50f)
                {
                    _holdingInteract = false;
                    _holdingMouse = false;
                    ActionProgress = default;
                    ExecutePrimaryInteraction(heavy: true);
                }
            }
            else if ((_holdingInteract && (kb == null || kb.spaceKey.wasReleasedThisFrame)) ||
                     (_holdingMouse && (mouse == null || mouse.leftButton.wasReleasedThisFrame)))
            {
                _holdingInteract = false;
                _holdingMouse = false;
                ActionProgress = default;
                ExecutePrimaryInteraction(heavy: false);
            }
            else
            {
                ActionProgress = default;
            }
        }

        private void HandleMovement(Keyboard kb)
        {
            bool moving = false;
            bool sitting = _simulation.Player.IsSleeping || _simulation.Survival.IsBegging;
            bool crouching = _simulation.Survival.IsCrouching;

            if (!sitting && kb != null)
            {
                _simulation.Survival.IsRunning = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                Vector2 moveInput = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;

                if (moveInput.sqrMagnitude > 0.001f)
                {
                    moving = true;
                    moveInput.Normalize();
                    float yaw = _cameraRig != null ? _cameraRig.CurrentYawDegrees : 0f;
                    Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 forward = yawRot * Vector3.forward;
                    Vector3 right = yawRot * Vector3.right;
                    Vector3 moveWorld = (forward * moveInput.y + right * moveInput.x).normalized;

                    float speedMult = MetabolismAndSanitySimulator.ComputeMoveSpeedMultiplier(
                        _simulation.Survival, _simulation.Thermal.Current, _simulation.Inventory, _simulation.Weather.Current);
                    Vector3 delta = moveWorld * (_walkSpeedMetersPerSec * speedMult * Time.deltaTime);

                    if (_charController != null && _charController.enabled)
                    {
                        _charController.Move(delta);
                        Vector3 pos = transform.position;
                        pos.y = 0f;
                        pos.x = Mathf.Clamp(pos.x, -_zoneBoundaryMeters, _zoneBoundaryMeters);
                        pos.z = Mathf.Clamp(pos.z, -_zoneBoundaryMeters, _zoneBoundaryMeters);
                        if ((pos - transform.position).sqrMagnitude > 0.0001f)
                        {
                            TeleportTo(pos);
                        }
                    }
                    else
                    {
                        Vector3 nextPos = transform.position + delta;
                        nextPos.x = Mathf.Clamp(nextPos.x, -_zoneBoundaryMeters, _zoneBoundaryMeters);
                        nextPos.z = Mathf.Clamp(nextPos.z, -_zoneBoundaryMeters, _zoneBoundaryMeters);
                        transform.position = nextPos;
                    }

                    _animator?.SetFacingDirection(moveWorld);
                    _simulation.Player.Position = new Vector2D(transform.position.x, transform.position.z);
                    _simulation.Survival.IsMovingThisMinute = true;
                    _weatherVisuals?.RecordProtagonistStep(transform.position, moveWorld);

                    _footstepSoundTimer -= Time.deltaTime;
                    if (_footstepSoundTimer <= 0f)
                    {
                        _footstepSoundTimer = _simulation.Survival.IsRunning ? 0.30f : 0.48f;
                        _simulation.EventBus.Publish(new AudioCueEvent(AudioCueId.FootstepSnow, 0.35f));
                    }
                }
            }

            _animator?.SetMovementState(moving, crouching, sitting);
        }

        private void ExecutePrimaryInteraction(bool heavy)
        {
            if (NearestNode != null)
            {
                if (NearestNode.Kind == WorldNodeKind.LaoZhouShop ||
                    NearestNode.Kind == WorldNodeKind.ConvenienceStore ||
                    NearestNode.Kind == WorldNodeKind.Pharmacy)
                {
                    OnOpenShopModalRequested?.Invoke(NearestNode.NodeId);
                    return;
                }

                _lastActionAnchor = new Vector3(NearestNode.Position.X, 1.4f, NearestNode.Position.Z);
                if (heavy)
                {
                    _animator?.TriggerChopPose(0.26f);
                    _worldPresenter?.TriggerNodeHitEffect(NearestNode.NodeId);
                    _cameraRig?.TriggerShake(0.18f, 0.16f);
                    _hitStopTimer = 0.045f;
                }
                _simulation.Commands.Dispatch(new InteractNodeCommand(NearestNode.NodeId, heavy));
                return;
            }

            if (NearestNpc != null)
            {
                _lastActionAnchor = new Vector3(NearestNpc.Position.X, 1.5f, NearestNpc.Position.Z);
                if (NearestNpc.Kind == NpcKind.StrayDog)
                {
                    if (heavy)
                    {
                        _animator?.TriggerChopPose(0.24f);
                        _simulation.Commands.Dispatch(new SwingAxeCombatCommand(true));
                        _cameraRig?.TriggerShake(0.16f, 0.15f);
                    }
                    else
                    {
                        _simulation.Commands.Dispatch(new FeedStrayDogCommand(NearestNpc.NpcId));
                    }
                }
                else if (NearestNpc.Kind == NpcKind.LaoLang)
                {
                    _simulation.Commands.Dispatch(new FeedLaoLangCommand());
                }
                else if (NearestNpc.Kind == NpcKind.Thug && heavy)
                {
                    _animator?.TriggerChopPose(0.26f);
                    _simulation.Commands.Dispatch(new SwingAxeCombatCommand(true));
                    _cameraRig?.TriggerShake(0.16f, 0.15f);
                }
                return;
            }

            if (NearestShelter != null)
            {
                OnOpenShelterModalRequested?.Invoke(NearestShelter.ShelterId);
                return;
            }

            if (heavy)
            {
                _animator?.TriggerChopPose(0.24f);
                _lastActionAnchor = transform.position + Vector3.up * 1.6f;
                _simulation.Commands.Dispatch(new SwingAxeCombatCommand(true));
                _cameraRig?.TriggerShake(0.14f, 0.14f);
            }
        }

        private void UpdateNpcBadges()
        {
            _npcBadges.Clear();
            if (_worldPresenter == null || _worldPresenter.AiViews == null || _simulation == null) return;

            var views = _worldPresenter.AiViews;
            for (int i = 0; i < views.Count; i++)
            {
                var av = views[i];
                if (av == null || !av.gameObject.activeInHierarchy || av.State == null) continue;
                var st = av.State;
                float dist = Vector2D.Distance(_simulation.Player.Position, st.Position);
                if (dist > 14f) continue;

                string symbol = string.Empty;
                string bark = string.Empty;
                bool alert = false;

                switch (st.Kind)
                {
                    case NpcKind.StrayDog:
                        if (st.DogState == StrayDogState.Hostile) { symbol = "!"; bark = "低吼..."; alert = true; }
                        else if (st.DogState == StrayDogState.Watchful || st.DogState == StrayDogState.Foraging) { symbol = "?"; }
                        else if (st.DogState == StrayDogState.Calm || st.DogState == StrayDogState.Trusted) { symbol = "♥"; }
                        break;
                    case NpcKind.Thug:
                        symbol = "!";
                        bark = dist < 5.5f ? "少管闲事。" : string.Empty;
                        alert = true;
                        break;
                    case NpcKind.LaoZhou:
                        symbol = "货";
                        break;
                    case NpcKind.LaoLang:
                        symbol = "!";
                        bark = _simulation.AiEcosystem.LaoLangStatus == LaoLangState.Dependent ? "冷……" : string.Empty;
                        break;
                    case NpcKind.SecurityGuard:
                        if (dist < 6f) { symbol = "!"; bark = "不准逗留！"; alert = true; }
                        break;
                    case NpcKind.Passerby:
                        if (_simulation.Survival.IsBegging && dist < 4.5f)
                        {
                            bark = st.NpcId.GetHashCode() % 2 == 0 ? "……" : "天太冷了";
                        }
                        break;
                }

                if (string.IsNullOrEmpty(symbol) && string.IsNullOrEmpty(bark)) continue;
                _npcBadges.Add(new WorldNpcBadge
                {
                    NpcId = st.NpcId,
                    BadgeSymbol = symbol,
                    BarkText = bark,
                    WorldPosition = st.Position,
                    HeightOffset = st.Kind == NpcKind.StrayDog ? 1.25f : 2.35f,
                    IsAlert = alert
                });
            }
        }

        private void AddFloatingNotice(string text, Vector3 worldPos, bool positive)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_floatingNotices.Count >= 6) _floatingNotices.RemoveAt(0);

            // Bump older active notices higher so simultaneous popups stack cleanly instead of overlapping
            for (int i = 0; i < _floatingNotices.Count; i++)
            {
                var prev = _floatingNotices[i];
                prev.HeightOffset += 0.65f;
                _floatingNotices[i] = prev;
            }

            _floatingNotices.Add(new WorldFloatingNotice
            {
                Id = _nextNoticeId++,
                Text = text,
                WorldPosition = new Vector2D(worldPos.x, worldPos.z),
                HeightOffset = Mathf.Max(1.65f, worldPos.y),
                AgeSeconds = 0f,
                LifetimeSeconds = 2.0f,
                IsPositive = positive
            });
        }

        private void TickFloatingNotices(float dt)
        {
            for (int i = _floatingNotices.Count - 1; i >= 0; i--)
            {
                var n = _floatingNotices[i];
                n.AgeSeconds += dt;
                n.HeightOffset += dt * 0.55f;
                if (n.AgeSeconds >= n.LifetimeSeconds)
                    _floatingNotices.RemoveAt(i);
                else
                    _floatingNotices[i] = n;
            }
        }

        private void TeleportTo(Vector3 pos)
        {
            if (_charController != null)
            {
                bool wasEnabled = _charController.enabled;
                _charController.enabled = false;
                transform.position = pos;
                _charController.enabled = wasEnabled;
            }
            else
            {
                transform.position = pos;
            }
        }

        private void EnsureCharacterController()
        {
            _charController = GetComponent<CharacterController>();
            if (_charController == null)
            {
                _charController = gameObject.AddComponent<CharacterController>();
            }
            _charController.radius = 0.36f;
            _charController.height = 1.85f;
            _charController.center = new Vector3(0f, 0.925f, 0f);
            _charController.stepOffset = 0.25f;
            _charController.slopeLimit = 45f;
            _charController.skinWidth = 0.04f;
        }

        private void EnsureHandLight()
        {
            if (_handLight != null) return;
            var go = new GameObject("Protagonist_HandLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            _handLight = go.AddComponent<Light>();
            _handLight.type = LightType.Point;
            _handLight.range = 13.0f;
            _handLight.intensity = 11.5f;
            _handLight.shadows = LightShadows.Hard;
            _handLight.enabled = false;
        }
    }
}
