using System.IO;
using UnityEditor;
using UnityEngine;

namespace ConcreteWinter.Iso.Editor
{
    /// <summary>
    /// Strict pixel-art import rules. World ground sprites use a centred pivot; walls,
    /// props and doors use a bottom-centre base anchor; character sheets stay raw
    /// readable textures so runtime slicing can address named frames. UI uses 1 px = 1
    /// logical unit with 9-slice borders derived from the authored kit.
    /// </summary>
    public static class IsoArtImportSettings
    {
        public const string WorldDir = "Assets/_Project/Art/Iso/World";
        public const string UiDir = "Assets/_Project/Art/Iso/UI";
        public const string AudioDir = "Assets/_Project/Audio/Iso";
        public const string LibraryPath = "Assets/Resources/IsoAssetLibrary.asset";

        public static void Configure(TextureImporter importer, string path)
        {
            string normalized = path.Replace('\\', '/');
            string file = Path.GetFileNameWithoutExtension(normalized);
            bool isUi = normalized.StartsWith(UiDir + "/");
            bool isWorld = normalized.StartsWith(WorldDir + "/");
            if (!isUi && !isWorld) return;

            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spriteExtrude = 0;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteGenerateFallbackPhysicsShape = false;
            s.filterMode = FilterMode.Point;
            s.mipmapEnabled = false;
            s.alphaIsTransparency = true;
            s.wrapMode = (!isUi && file.StartsWith("tile_bg_", System.StringComparison.OrdinalIgnoreCase))
                ? TextureWrapMode.Repeat
                : TextureWrapMode.Clamp;
            s.sRGBTexture = true;

            if (isUi)
            {
                s.textureType = TextureImporterType.Sprite;
                s.spritePixelsPerUnit = 1f;
                s.spriteAlignment = (int)SpriteAlignment.Center;
                s.spritePivot = new Vector2(0.5f, 0.5f);
                s.spriteBorder = new Vector4(GetUiBorder(file), GetUiBorder(file), GetUiBorder(file), GetUiBorder(file));
                s.readable = true;
            }
            else if (file.EndsWith("_sheet", System.StringComparison.OrdinalIgnoreCase))
            {
                s.textureType = TextureImporterType.Default;
                s.spriteMode = 0;
                s.readable = true;
            }
            else
            {
                s.textureType = TextureImporterType.Sprite;
                s.spritePixelsPerUnit = 32f;
                bool centerPivot = file.StartsWith("tile_", System.StringComparison.OrdinalIgnoreCase)
                                   || file.StartsWith("fx_", System.StringComparison.OrdinalIgnoreCase);
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = centerPivot ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
                s.spriteBorder = Vector4.zero;
                s.readable = file.StartsWith("tile_", System.StringComparison.OrdinalIgnoreCase)
                             || file.StartsWith("wall_", System.StringComparison.OrdinalIgnoreCase);
            }

            importer.SetTextureSettings(s);
            importer.textureType = s.textureType;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.isReadable = s.readable;
        }

        private static int GetUiBorder(string file)
        {
            if (file == "ui_panel_inset") return 8;
            if (file.StartsWith("ui_panel_", System.StringComparison.Ordinal)) return 16;
            if (file.StartsWith("ui_button_", System.StringComparison.Ordinal)) return 8;
            if (file.StartsWith("ui_tab_", System.StringComparison.Ordinal)) return 10;
            if (file.StartsWith("ui_tooltip", System.StringComparison.Ordinal)) return 8;
            if (file.StartsWith("ui_keycap", System.StringComparison.Ordinal)) return 6;
            if (file.StartsWith("ui_bar_track", System.StringComparison.Ordinal)) return 4;
            if (file == "ui_hud_plate") return 6;
            return 0;
        }
    }
}
