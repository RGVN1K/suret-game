using UnityEditor;
using UnityEngine;

namespace Suret.Editor
{
    /// <summary>A song of three minutes is thirty megabytes when it is unpacked, so recordings stay packed until they are heard.</summary>
    public sealed class MusicImporter : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Music/")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            importer.defaultSampleSettings = settings;
        }
    }
}
