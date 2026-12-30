using UnityEditor;
using UnityEngine;

namespace Suret.Editor
{
    /// <summary>
    /// Every picture under Assets/Art is pixel art: no smoothing, no compression, no shrinking.
    /// Only the painted scenes in Meet are smoothed, because they are shown smaller than they are.
    /// Set here once, so nobody has to remember six check boxes for each new file.
    /// </summary>
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = assetPath.Contains("/Meet/") ? FilterMode.Bilinear : FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 4096;
            importer.isReadable = true;   // Sheet makes a white copy of the frames for the flash when something is hit
        }
    }
}
