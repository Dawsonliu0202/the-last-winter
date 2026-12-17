using ConcreteWinter.Iso.Core;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// One authored sprite representing an interactive/decor entity. Visual state
    /// (door transparency, searched containers, stove flame, hover light) is reflected
    /// here; rules live in the pure C# session.
    /// </summary>
    public sealed class IsoEntityView : MonoBehaviour
    {
        public IsoEntity Entity { get; private set; }
        public SpriteRenderer Renderer { get; private set; }
        public BoxCollider2D HitCollider { get; private set; }
        public bool IsCharacter { get; private set; }

        private IsoAssetLibrary _library;
        private Sprite[,] _charFrames;
        private int _charIdleCol = 6;
        private int _charWalkFrames = 6;
        private int _facingRow;
        private float _walkAnimTimer;
        private float _lastEntityX;
        private float _lastEntityY;
        private Vector3 _visualPos;
        private SpriteRenderer _flame;
        private Sprite[] _flameFrames;
        private int _flameFrame;
        private float _flameTimer;
        private float _pulseTimer;
        private bool _highlighted;
        private Color _baseColor = Color.white;

        public void Initialize(IsoEntity entity, IsoAssetLibrary library, int sortingOrder)
        {
            Entity = entity;
            _library = library;
            name = "Entity_" + entity.Id;

            Renderer = gameObject.AddComponent<SpriteRenderer>();
            Renderer.sprite = ResolveSprite(entity, library);
            Renderer.sortingOrder = sortingOrder;
            Renderer.color = Color.white;
            _lastEntityX = entity.X;
            _lastEntityY = entity.Y;
            _visualPos = IsoWorldView.EntityBasePosition(entity);
            transform.position = _visualPos;

            if (entity.IsInteractive)
            {
                HitCollider = gameObject.AddComponent<BoxCollider2D>();
                HitCollider.isTrigger = true;
                if (IsCharacter)
                {
                    HitCollider.size = new Vector2(0.8f, 1.45f);
                    HitCollider.offset = new Vector2(0f, 0.72f);
                }
                else
                {
                    var bounds = Renderer.sprite != null ? Renderer.sprite.bounds : new Bounds(Vector3.zero, Vector3.one);
                    HitCollider.size = new Vector2(Mathf.Max(0.55f, bounds.size.x * 0.92f), Mathf.Max(0.55f, bounds.size.y * 0.9f));
                    HitCollider.offset = bounds.center;
                }
            }

            if (entity.Stove != null)
            {
                _flameFrames = new Sprite[4];
                for (int i = 0; i < 4; i++)
                {
                    _flameFrames[i] = library.World("prop_fire_flame_" + i);
                }
                var flameGo = new GameObject("Flame");
                flameGo.transform.SetParent(transform, false);
                // Authored overlay anchor: flame bottom-centre at (32, 60) of the
                // 64x96 barrel, i.e. 60 px = 1.875 world units above the barrel base.
                flameGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);
                _flame = flameGo.AddComponent<SpriteRenderer>();
                _flame.sprite = _flameFrames[0];
                _flame.sortingOrder = sortingOrder + 1;
                _flame.enabled = entity.Stove.IsLit;
            }
        }

        private Sprite ResolveSprite(IsoEntity entity, IsoAssetLibrary library)
        {
            if (entity.Kind == IsoEntityKind.Npc)
            {
                IsCharacter = true;
                string sheetKey = ResolveNpcSheetKey(entity.ArtKey);
                var tex = library.Sheet(sheetKey);
                if (tex != null)
                {
                    _charFrames = IsoSpriteSheets.Slice(sheetKey, tex, 8, 8, 64, 80, new Vector2(0.5f, 0f));
                    _charIdleCol = 6;
                    _charWalkFrames = 6;
                    if (_charFrames != null) return _charFrames[0, _charIdleCol];
                }
                if (!string.IsNullOrEmpty(entity.ArtKey) && library.HasWorld(entity.ArtKey))
                {
                    return library.World(entity.ArtKey);
                }
            }
            if (entity.Kind == IsoEntityKind.Dog)
            {
                IsCharacter = true;
                var tex = library.Sheet("dog_sheet");
                _charFrames = IsoSpriteSheets.Slice("dog", tex, 8, 8, 48, 40, new Vector2(0.5f, 0f));
                _charIdleCol = 4;
                _charWalkFrames = 4;
                if (_charFrames != null) return _charFrames[0, _charIdleCol];
            }
            if (entity.Kind == IsoEntityKind.Pickup && entity.Pickup != null)
            {
                return library.ItemWorldSprite(entity.Pickup.ItemId);
            }
            return library.World(entity.ArtKey);
        }

        private static string ResolveNpcSheetKey(string artKey)
        {
            switch (artKey)
            {
                case "prop_guard":
                case "char_guard":
                    return "guard_sheet";
                case "prop_thug":
                case "char_thug":
                    return "thug_sheet";
                case "prop_passerby_a":
                case "char_passerby_a":
                    return "passerby_a_sheet";
                case "prop_passerby_b":
                case "char_passerby_b":
                    return "passerby_b_sheet";
                case "prop_passerby_c":
                case "char_passerby_c":
                    return "passerby_c_sheet";
                case "prop_laolang":
                case "char_laolang":
                    return "laolang_sheet";
                default:
                    return "laozhou_sheet";
            }
        }

        /// <summary>AI actors move inside the session; smoothly interpolate position and animate facing.</summary>
        public void SyncPosition()
        {
            if (Entity == null) return;
            Vector3 targetPos = IsoWorldView.EntityBasePosition(Entity);
            if (IsCharacter)
            {
                float dGridX = Entity.X - _lastEntityX;
                float dGridY = Entity.Y - _lastEntityY;
                if (dGridX * dGridX + dGridY * dGridY > 0.0004f)
                {
                    Vector2 screenDir = IsoMath.ScreenDirectionFromGrid(dGridX, dGridY);
                    _facingRow = IsoMath.FacingRow(screenDir);
                    _lastEntityX = Entity.X;
                    _lastEntityY = Entity.Y;
                }

                float dist = Vector3.Distance(_visualPos, targetPos);
                if (dist > 4f)
                {
                    _visualPos = targetPos;
                }
                else if (dist > 0.01f)
                {
                    _visualPos = Vector3.MoveTowards(_visualPos, targetPos, Mathf.Max(2.2f, dist * 3.5f) * Time.deltaTime);
                    _walkAnimTimer += Time.deltaTime * 8f;
                    if (_charFrames != null && Renderer != null)
                    {
                        Renderer.sprite = _charFrames[_facingRow, ((int)_walkAnimTimer) % _charWalkFrames];
                    }
                }
                else
                {
                    _visualPos = targetPos;
                    if (_charFrames != null && Renderer != null)
                    {
                        Renderer.sprite = _charFrames[_facingRow, _charIdleCol];
                    }
                }
                transform.position = _visualPos;
            }
            else
            {
                transform.position = targetPos;
            }
            if (Renderer != null) Renderer.sortingOrder = IsoWorldView.EntitySortOrder(Entity);
        }

        public void TickVisuals(bool highlighted)
        {
            if (Renderer == null) return;

            if (Entity.Stove != null)
            {
                bool lit = Entity.Stove.IsLit;
                if (_flame != null)
                {
                    _flame.enabled = lit;
                    if (lit)
                    {
                        _flameTimer += Time.unscaledDeltaTime;
                        if (_flameTimer >= 0.11f)
                        {
                            _flameTimer = 0f;
                            _flameFrame = (_flameFrame + 1) % 4;
                            _flame.sprite = _flameFrames[_flameFrame];
                        }
                    }
                }
            }

            if (highlighted != _highlighted)
            {
                _highlighted = highlighted;
                _pulseTimer = 0f;
            }

            Color target = _baseColor;
            if (Entity.Door != null && Entity.Door.IsOpen)
            {
                target.a = 0.26f;
            }
            else if (Entity.Container != null && Entity.Container.Searched)
            {
                // Slightly desaturated once rummaged through.
                target = new Color(0.84f, 0.86f, 0.86f, 1f);
            }
            else if (Entity.Node != null && Entity.Node.IsDepleted)
            {
                // Depleted resources stay visible so respawn is legible, but dim down.
                target = new Color(0.54f, 0.56f, 0.55f, 0.42f);
            }

            if (_highlighted)
            {
                _pulseTimer += Time.unscaledDeltaTime;
                float pulse = 0.5f + 0.5f * Mathf.Sin(_pulseTimer * 6f);
                target = Color.Lerp(target, new Color(1f, 0.83f, 0.50f, target.a), 0.22f + 0.18f * pulse);
            }

            if (Entity.Stove != null && Entity.Stove.IsLit && _flame != null)
            {
                // Keep the flame point a touch brighter than the barrel.
                _flame.color = Color.Lerp(new Color(1f, 0.82f, 0.55f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f));
            }

            Renderer.color = target;
        }
    }
}
