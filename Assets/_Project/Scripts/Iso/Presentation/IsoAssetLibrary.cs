using System.Collections.Generic;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Authored asset registry built by the editor pipeline. Runtime code never scans
    /// folders; it asks the library for explicit, art-directed sprites/clips. Missing
    /// entries fall back to a loud placeholder so art holes are caught in review.
    /// </summary>
    public sealed class IsoAssetLibrary : ScriptableObject
    {
        [SerializeField] private Sprite[] _worldSprites = new Sprite[0];
        [SerializeField] private Sprite[] _uiSprites = new Sprite[0];
        [SerializeField] private Texture2D[] _sheetTextures = new Texture2D[0];
        [SerializeField] private AudioClip[] _audioClips = new AudioClip[0];

        private Dictionary<string, Sprite> _world;
        private Dictionary<string, Sprite> _ui;
        private Dictionary<string, Texture2D> _sheets;
        private Dictionary<string, AudioClip> _audio;
        private readonly Dictionary<string, Sprite> _pickupSprites = new Dictionary<string, Sprite>();
        private Sprite _fallback;

        public void SetContent(Sprite[] worldSprites, Sprite[] uiSprites, Texture2D[] sheetTextures, AudioClip[] audioClips)
        {
            _worldSprites = worldSprites ?? new Sprite[0];
            _uiSprites = uiSprites ?? new Sprite[0];
            _sheetTextures = sheetTextures ?? new Texture2D[0];
            _audioClips = audioClips ?? new AudioClip[0];
            _world = null;
            _ui = null;
            _sheets = null;
            _audio = null;
        }

        private void EnsureCaches()
        {
            if (_world != null) return;
            _world = new Dictionary<string, Sprite>();
            _ui = new Dictionary<string, Sprite>();
            _sheets = new Dictionary<string, Texture2D>();
            _audio = new Dictionary<string, AudioClip>();

            for (int i = 0; i < _worldSprites.Length; i++)
            {
                var s = _worldSprites[i];
                if (s != null) _world[s.name] = s;
            }
            for (int i = 0; i < _uiSprites.Length; i++)
            {
                var s = _uiSprites[i];
                if (s != null) _ui[s.name] = s;
            }
            for (int i = 0; i < _sheetTextures.Length; i++)
            {
                var t = _sheetTextures[i];
                if (t != null) _sheets[t.name] = t;
            }
            for (int i = 0; i < _audioClips.Length; i++)
            {
                var c = _audioClips[i];
                if (c != null) _audio[c.name] = c;
            }
        }

        public Sprite World(string key)
        {
            EnsureCaches();
            if (!string.IsNullOrEmpty(key) && _world.TryGetValue(key, out var s)) return s;
            return Fallback;
        }

        public bool HasWorld(string key)
        {
            EnsureCaches();
            return !string.IsNullOrEmpty(key) && _world.ContainsKey(key);
        }

        public Sprite Ui(string key)
        {
            EnsureCaches();
            if (!string.IsNullOrEmpty(key) && _ui.TryGetValue(key, out var s)) return s;
            return Fallback;
        }

        public bool HasUi(string key)
        {
            EnsureCaches();
            return !string.IsNullOrEmpty(key) && _ui.ContainsKey(key);
        }

        public Texture2D Sheet(string key)
        {
            EnsureCaches();
            if (!string.IsNullOrEmpty(key) && _sheets.TryGetValue(key, out var t)) return t;
            return null;
        }

        public AudioClip Clip(string key)
        {
            EnsureCaches();
            if (!string.IsNullOrEmpty(key) && _audio.TryGetValue(key, out var c)) return c;
            return null;
        }

        public bool HasClip(string key)
        {
            EnsureCaches();
            return !string.IsNullOrEmpty(key) && _audio.ContainsKey(key);
        }

        public Sprite ItemIcon(string itemId)
        {
            return Ui("ico_" + itemId);
        }

        /// <summary>
        /// World-sized version of an item icon. Item icons are 32 px sprites designed at
        /// UI PPU 1; for a dropped item we need a 1 m sprite at PPU 32.
        /// </summary>
        public Sprite ItemWorldSprite(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return Fallback;
            if (_pickupSprites.TryGetValue(itemId, out var cached)) return cached;

            var icon = ItemIcon(itemId);
            if (icon == null || icon.texture == null)
            {
                return Fallback;
            }

            var tex = icon.texture;
            if (!tex.isReadable)
            {
                return Fallback;
            }

            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.15f),
                32f,
                0,
                SpriteMeshType.FullRect);
            sprite.name = "world_" + itemId;
            _pickupSprites[itemId] = sprite;
            return sprite;
        }

        public Sprite Fallback
        {
            get
            {
                if (_fallback != null) return _fallback;
                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "missing_sprite" };
                var colors = new Color[64];
                for (int y = 0; y < 8; y++)
                {
                    for (int x = 0; x < 8; x++)
                    {
                        colors[y * 8 + x] = ((x + y) & 1) == 0 ? Color.magenta : Color.black;
                    }
                }
                tex.SetPixels(colors);
                tex.Apply(false, true);
                _fallback = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 32f);
                return _fallback;
            }
        }
    }
}
