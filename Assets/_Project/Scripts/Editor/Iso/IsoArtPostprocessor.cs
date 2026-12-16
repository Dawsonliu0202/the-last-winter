using UnityEditor;
using UnityEngine;

namespace ConcreteWinter.Iso.Editor
{
    /// <summary>Applies the pixel-art import contract automatically to new/changed assets.</summary>
    public sealed class IsoArtPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(IsoArtImportSettings.WorldDir + "/") &&
                !path.StartsWith(IsoArtImportSettings.UiDir + "/"))
            {
                return;
            }
            var importer = (TextureImporter)assetImporter;
            IsoArtImportSettings.Configure(importer, path);
        }
    }
}
