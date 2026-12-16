using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Cached loader for crisp pixel-art item icons (Icons/ico_*) and HUD/portrait sprites (Icons/ui_*).
    /// </summary>
    public static class UiIconRegistry
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Sprite _fallbackSprite;

        public static Sprite GetItemIcon(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return GetFallback();
            return LoadCached("Icons/ico_" + itemId) ?? GetFallback();
        }

        public static Sprite GetUiIcon(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return GetFallback();
            string path = iconName.StartsWith("Icons/") ? iconName : "Icons/" + iconName;
            return LoadCached(path) ?? GetFallback();
        }

        public static Sprite GetPortrait() => GetUiIcon("ui_hero_portrait");

        public static void ApplyToImage(Image img, Sprite sprite, Color? tint = null)
        {
            if (img == null) return;
            img.sprite = sprite ?? GetFallback();
            img.preserveAspect = true;
            if (tint.HasValue) img.color = tint.Value;
        }

        private static Sprite LoadCached(string resourcePath)
        {
            if (Cache.TryGetValue(resourcePath, out var cached)) return cached;

            var sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>(resourcePath);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
                }
            }
            if (sp != null)
            {
                if (sp.texture != null) sp.texture.filterMode = FilterMode.Point;
                Cache[resourcePath] = sp;
            }
            return sp;
        }

        private static Sprite GetFallback()
        {
            if (_fallbackSprite != null) return _fallbackSprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.75f, 0.80f, 0.86f, 0.9f);
            tex.SetPixels(px);
            tex.Apply(false, true);
            _fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            return _fallbackSprite;
        }
    }
}
