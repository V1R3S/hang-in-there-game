using UnityEditor;
using UnityEngine;

namespace Slap.EditorTools
{
    /// Right import settings for everything the tools make. No clicking needed.
    public class ArtImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var t = (TextureImporter)assetImporter; bool atlas = assetPath.Contains("atlas-"), noise = assetPath.Contains("noise");
            t.textureType = TextureImporterType.Default; t.sRGBTexture = true; t.alphaSource = atlas ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; t.alphaIsTransparency = false; t.mipmapEnabled = atlas; t.npotScale = TextureImporterNPOTScale.None;
            t.wrapMode = atlas ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.filterMode = atlas ? FilterMode.Trilinear : FilterMode.Bilinear; t.isReadable = false; t.maxTextureSize = 2048;
            // 4 bits per layer: half the memory, works on every phone, and packs very small. The drawings are saved with exactly these 16 steps.
            var p = new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 2048, format = atlas ? TextureImporterFormat.RGBA16 : noise ? TextureImporterFormat.R8 : TextureImporterFormat.RGB24, textureCompression = TextureImporterCompression.Uncompressed };
            t.SetPlatformTextureSettings(p); p.name = "Standalone"; t.SetPlatformTextureSettings(p);
        }
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/")) return;
            var a = (AudioImporter)assetImporter; a.forceToMono = true; a.loadInBackground = false; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.DecompressOnLoad; s.quality = .7f; a.defaultSampleSettings = s;
        }
    }
}
