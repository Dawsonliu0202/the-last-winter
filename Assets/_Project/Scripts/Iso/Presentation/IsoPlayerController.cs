using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Iso.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// PZ-like fixed-camera control: WASD direct movement and left-click move/interact,
    /// right-click context actions, A* pathing to distant targets. The hero sprite is
    /// animated from the authored 8-direction sheet in the shared asset library.
    /// </summary>
    public sealed class IsoPlayerController : MonoBehaviour
    {
        private IsoGameSession _session;
        private IsoGame _game;
        private IsoWorldView _worldView;
        private IsoAssetLibrary _library;
        private Camera _camera;
        private SpriteRenderer _renderer;
        private Sprite[,] _frames;

        private readonly List<IsoCell> _path = new List<IsoCell>();
        private int _pathIndex;
        private IsoEntity _pendingEntity;
        private IsoActionOption _pendingAction;

        private float _gridX;
        private float _gridY;
        private int _facingRow;
        private float _walkTimer;
        private float _usePoseTimer;
        private float _footstepTimer;
        private bool _moving;
        private IsoEntity _hovered;

        public float GridX => _gridX;
        public float GridY => _gridY;
        public IsoEntity HoveredEntity => _hovered;

        public void Bind(IsoGameSession session, IsoGame game, IsoWorldView worldView, IsoAssetLibrary library, Camera camera)
        {
            _session = session;
            _game = game;
            _worldView = worldView;
            _library = library;
            _camera = camera;

            if (_renderer == null)
            {
                _renderer = gameObject.AddComponent<SpriteRenderer>();
                name = "Hero";
            }

            var tex = library.Sheet("hero_sheet");
            _frames = IsoSpriteSheets.Slice("hero", tex, 8, 8, 64, 80, new Vector2(0.5f, 0f));
            if (_frames != null)
            {
                _renderer.sprite = _frames[0, 6];
            }
            else
            {
                _renderer.sprite = library.World("prop_bedroll");
            }

            _path.Clear();
            _pendingEntity = null;
            _pendingAction = null;
            _hovered = null;
            _worldView?.SetHovered(null);
            _gridX = session.PlayerGridX;
            _gridY = session.PlayerGridY;
            _facingRow = 0;
            _walkTimer = 0f;
            _usePoseTimer = 0f;
            ApplyTransform();
        }

        public void Teleport(float x, float y)
        {
            _gridX = x;
            _gridY = y;
            _path.Clear();
            _pathIndex = 0;
            _pendingEntity = null;
            _pendingAction = null;
            _session?.UpdatePlayerPosition(x, y);
            ApplyTransform();
        }

        /// <summary>QA hook: goes through the same A* move path as a left-click on the ground.</summary>
        public void QaWalkTo(int x, int y)
        {
            if (_session == null || _session.IsDead) return;
            MoveTo(new IsoCell(x, y));
        }

        public void RequestAction(IsoEntity entity, IsoActionOption action)
        {
            if (entity == null || action == null || _session == null) return;
            if (_session.IsDead) return;
            if (!action.Enabled)
            {
                _game.PushToast(string.IsNullOrEmpty(action.DisabledReason) ? "现在做不了这件事。" : action.DisabledReason, true);
                _game.PlaySfx("ui_error");
                return;
            }

            if (IsoPathfinder.IsInInteractionRange(entity, _gridX, _gridY))
            {
                _path.Clear();
                _pendingEntity = null;
                _pendingAction = null;
                ExecuteNow(entity, action);
                return;
            }

            var start = new IsoCell(IsoWorld.RoundToCell(_gridX), IsoWorld.RoundToCell(_gridY));
            var path = IsoPathfinder.FindPathToEntity(_session.World, start, entity, out _);
            if (path == null)
            {
                _game.PushToast("那边过不去。", true);
                _game.PlaySfx("ui_error");
                return;
            }
            _path.Clear();
            _path.AddRange(path);
            _pathIndex = 0;
            _pendingEntity = entity;
            _pendingAction = action;
            _moving = _path.Count > 0;
        }

        private void ExecuteNow(IsoEntity entity, IsoActionOption action)
        {
            if (entity == null || entity.Removed) return;
            var target = IsoMath.GridToWorld(entity.X, entity.Y);
            var from = IsoMath.GridToWorld(_gridX, _gridY);
            var dir = from - target;
            _facingRow = IsoMath.FacingRow(dir);
            _usePoseTimer = 0.3f;
            _game.HandleWorldAction(entity, action);
        }

        private void Update()
        {
            if (_session == null) return;

            UpdateVisuals(Time.deltaTime);

            if (!_game.WorldInputEnabled)
            {
                if (_hovered != null)
                {
                    _hovered = null;
                    _worldView?.SetHovered(null);
                }
                _moving = false;
                _session.Survival.IsMovingThisMinute = false;
                return;
            }

            var mouse = Mouse.current;
            var kb = Keyboard.current;
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            UpdateHover(mouse, pointerOverUi);
            HandlePointer(mouse, pointerOverUi);
            HandleKeyboard(kb);
            UpdateMovement(kb, Time.deltaTime);
        }

        private void UpdateHover(Mouse mouse, bool pointerOverUi)
        {
            if (mouse == null || _camera == null || pointerOverUi)
            {
                if (_hovered != null)
                {
                    _hovered = null;
                    _worldView?.SetHovered(null);
                    _game.SetHoverCursor(false);
                }
                return;
            }

            Vector2 world = ScreenToWorld(mouse.position.ReadValue());
            var entity = _worldView.FindEntityAtWorldPoint(world);
            if (entity != _hovered)
            {
                _hovered = entity;
                _worldView.SetHovered(entity);
                _game.SetHoverCursor(entity != null);
            }
        }

        private void HandlePointer(Mouse mouse, bool pointerOverUi)
        {
            if (mouse == null || pointerOverUi) return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (_hovered != null)
                {
                    var action = _session.GetDefaultAction(_hovered);
                    if (action != null) RequestAction(_hovered, action);
                }
                else
                {
                    var clicked = GroundCellUnderMouse(mouse);
                    if (clicked.HasValue) MoveTo(clicked.Value);
                }
            }

            if (mouse.rightButton.wasPressedThisFrame && _hovered != null)
            {
                _game.OpenContextMenu(_hovered);
            }
        }

        private void HandleKeyboard(Keyboard kb)
        {
            if (kb == null) return;
            if (kb.eKey.wasPressedThisFrame && _hovered != null)
            {
                var action = _session.GetDefaultAction(_hovered);
                if (action != null) RequestAction(_hovered, action);
            }
        }

        private void MoveTo(IsoCell clicked)
        {
            var world = _session.World;
            var start = new IsoCell(IsoWorld.RoundToCell(_gridX), IsoWorld.RoundToCell(_gridY));
            var goal = world.IsBlocked(clicked) ? world.NearestWalkableCell(clicked, 5) : clicked;
            var path = IsoPathfinder.FindPath(world, start, goal);
            if (path == null)
            {
                _game.PushToast("那边过不去。", true);
                _game.PlaySfx("ui_error");
                return;
            }
            _path.Clear();
            _path.AddRange(path);
            _pathIndex = 0;
            _pendingEntity = null;
            _pendingAction = null;
            _moving = _path.Count > 0;
        }

        private void UpdateMovement(Keyboard kb, float dt)
        {
            if (kb != null)
            {
                Vector2 input = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;

                if (input.sqrMagnitude > 0.001f)
                {
                    _path.Clear();
                    _pathIndex = 0;
                    _pendingEntity = null;
                    _pendingAction = null;
                    _moving = true;

                    // Screen-space input mapped into isometric grid space. W is screen-up,
                    // D is screen-right, so WASD always matches what the player sees.
                    Vector2 grid = new Vector2((input.x - 2f * input.y) * 0.5f, (-input.x - 2f * input.y) * 0.5f).normalized;
                    float speed = 3.25f;
                    bool running = (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) &&
                                   _session.Survival.Stamina > 5f &&
                                   _session.Thermal.Current.Stage < HypothermiaStage.HypothermiaII;
                    if (running) speed *= 1.35f;
                    _session.Survival.IsRunning = running;

                    float step = speed * dt;
                    var world = _session.World;
                    float nx = _gridX + grid.x * step;
                    if (world.CanOccupy(nx, _gridY)) _gridX = nx;
                    float ny = _gridY + grid.y * step;
                    if (world.CanOccupy(_gridX, ny)) _gridY = ny;

                    Vector2 screenDir = IsoMath.ScreenDirectionFromGrid(grid.x, grid.y);
                    _facingRow = IsoMath.FacingRow(screenDir);
                    _session.UpdatePlayerPosition(_gridX, _gridY);
                    _session.Survival.IsMovingThisMinute = true;
                    PlayFootsteps(dt);
                    ApplyTransform();
                    return;
                }
            }

            if (_path.Count > 0 && _pathIndex < _path.Count)
            {
                var target = _path[_pathIndex];
                Vector2 targetWorld = IsoMath.GridToWorld(target.X, target.Y);
                Vector2 currentWorld = IsoMath.GridToWorld(_gridX, _gridY);
                Vector2 to = targetWorld - currentWorld;
                float dist = to.magnitude;
                float speed = 3.25f;
                bool running = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) &&
                               _session.Survival.Stamina > 5f &&
                               _session.Thermal.Current.Stage < HypothermiaStage.HypothermiaII;
                if (running) speed *= 1.35f;
                _session.Survival.IsRunning = running;
                float stepWorld = speed * dt;
                if (dist <= stepWorld || dist < 0.001f)
                {
                    _gridX = target.X;
                    _gridY = target.Y;
                    _pathIndex++;
                }
                else
                {
                    Vector2 dirWorld = to / dist;
                    Vector2 nextWorld = currentWorld + dirWorld * stepWorld;
                    Vector2 grid = IsoMath.WorldToGrid(nextWorld);
                    _gridX = grid.x;
                    _gridY = grid.y;
                    var screenDir = IsoMath.ScreenDirectionFromGrid(dirWorld.x, dirWorld.y);
                    // Screen direction is already in screen space; convert back to a row.
                    _facingRow = IsoMath.FacingRow(new Vector2(to.x, to.y));
                }

                _moving = true;
                _session.UpdatePlayerPosition(_gridX, _gridY);
                _session.Survival.IsMovingThisMinute = true;
                PlayFootsteps(dt);
                ApplyTransform();

                if (_pathIndex >= _path.Count)
                {
                    _path.Clear();
                    _pathIndex = 0;
                    _moving = false;
                    if (_pendingEntity != null && _pendingAction != null)
                    {
                        var entity = _pendingEntity;
                        var action = _pendingAction;
                        _pendingEntity = null;
                        _pendingAction = null;
                        if (!entity.Removed && IsoPathfinder.IsInInteractionRange(entity, _gridX, _gridY))
                        {
                            ExecuteNow(entity, action);
                        }
                    }
                }
            }
            else
            {
                _moving = false;
            }

            _session.Survival.IsMovingThisMinute = _moving;
        }

        private void PlayFootsteps(float dt)
        {
            _footstepTimer -= dt;
            if (_footstepTimer > 0f) return;
            _footstepTimer = _session.Survival.IsRunning ? 0.28f : 0.42f;
            var cell = new IsoCell(IsoWorld.RoundToCell(_gridX), IsoWorld.RoundToCell(_gridY));
            var tile = _session.World.GetTile(cell);
            _game.PlayFootstep(tile.Kind);
        }

        private void UpdateVisuals(float dt)
        {
            if (_renderer == null || _frames == null) return;
            if (_usePoseTimer > 0f)
            {
                _usePoseTimer -= dt;
                _renderer.sprite = _frames[_facingRow, 7];
                return;
            }
            if (_moving)
            {
                _walkTimer += dt * 10f;
                int frame = ((int)_walkTimer) % 6;
                _renderer.sprite = _frames[_facingRow, frame];
            }
            else
            {
                _renderer.sprite = _frames[_facingRow, 6];
            }
        }

        private void ApplyTransform()
        {
            Vector2 center = IsoMath.GridToWorld(_gridX, _gridY);
            transform.position = new Vector3(center.x, center.y - 0.12f, 0f);
            _renderer.sortingOrder = 1005 + Mathf.RoundToInt((_gridX + _gridY) * 20f);
            if (_session != null) _session.UpdatePlayerPosition(_gridX, _gridY);
        }

        private Vector2 ScreenToWorld(Vector2 screen)
        {
            var cam = _camera;
            float z = Mathf.Abs(cam.transform.position.z);
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, z));
        }

        private IsoCell? GroundCellUnderMouse(Mouse mouse)
        {
            if (_camera == null || mouse == null) return null;
            Vector2 world = ScreenToWorld(mouse.position.ReadValue());
            Vector2 grid = IsoMath.WorldToGrid(world);
            int cx = IsoWorld.RoundToCell(grid.x);
            int cy = IsoWorld.RoundToCell(grid.y);
            if (!_session.World.InBounds(cx, cy)) return null;
            return new IsoCell(cx, cy);
        }
    }
}
