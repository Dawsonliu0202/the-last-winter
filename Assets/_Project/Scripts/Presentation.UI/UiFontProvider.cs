using UnityEngine;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Provides a guaranteed Chinese-capable dynamic OS font for Windows standalone builds
    /// with fallback to Unity's built-in font when running headless/off-Windows.
    /// </summary>
    public static class UiFontProvider
    {
        private static Font _cachedFont;

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont != null) return _cachedFont;

                string[] candidates = { "Microsoft YaHei", "SimHei", "DengXian", "NSimSun", "Arial" };
                try
                {
                    _cachedFont = Font.CreateDynamicFontFromOSFont(candidates, 18);
                }
                catch
                {
                    _cachedFont = null;
                }

                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return _cachedFont;
            }
        }
    }
}
