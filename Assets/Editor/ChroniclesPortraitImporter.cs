#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MythicChronicles.Editor
{
    // Portraits are Texture2D resources drawn by the portrait renderer, not UI atlases.
    public sealed class ChroniclesPortraitImporter : AssetPostprocessor
    {
        // Raise this when the rules below change, so Unity imports the pictures again.
        public override uint GetVersion() { return 2; }

        private void OnPreprocessTexture()
        {
            bool screenArt = assetPath.StartsWith("Assets/Resources/Chronicles/UI/") ||
                assetPath.StartsWith("Assets/Resources/Chronicles/Backgrounds/");
            if (screenArt) { ImportScreenArt(); return; }
            if (!assetPath.StartsWith("Assets/Resources/Chronicles/Portraits/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
        }

        // Without these settings Unity squeezes each picture to a power of two size,
        // which changes its proportions and roughens soft edges.
        private void ImportScreenArt()
        {
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 2048;
            android.format = assetPath.Contains("/Backgrounds/") || assetPath.Contains("/bg_") ?
                TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
            importer.SetPlatformTextureSettings(android);
        }
    }
}
#endif
