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
            transform.position = IsoWorldView.EntityBasePosition(entity);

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
                var tex = library.Sheet("laozhou_sheet");
                var frames = IsoSpriteSheets.Slice("laozhou", tex, 8, 8, 64, 80, new Vector2(0.5f, 0f));
                if (frames != null) return frames[0, 6];
            }
            if (entity.Kind == IsoEntityKind.Dog)
            {
                IsCharacter = true;
                var tex = library.Sheet("dog_sheet");
                var frames = IsoSpriteSheets.Slice("dog", tex, 8, 8, 48, 40, new Vector2(0.5f, 0f));
                if (frames != null) return frames[0, 4];
            }
            if (entity.Kind == IsoEntityKind.Pickup && entity.Pickup != null)
            {
                return library.ItemWorldSprite(entity.Pickup.ItemId);
            }
            return library.World(entity.ArtKey);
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
