using UnityEditor;
using UnityEngine;

// The iOS build was 1.6 GB installed (build report 2026-12-09: textures 1.5 GB, almost all of it uncompressed 2048x2048 RGBA32 pictures of 15.6 MB each).
// Android compresses the same pictures (69 MB). This gives every Resources picture an ASTC override for iPhone only:
// compressed (5x5), and at most 1024 px, except the full-screen backgrounds. It never changes the .meta files and never touches Android.
public sealed class IosTextureBudget : AssetPostprocessor
{
    public override uint GetVersion() { return 2; }   // raise to reimport every picture once

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/")) return;
        var importer = (TextureImporter)assetImporter;
        var ios = importer.GetPlatformTextureSettings("iPhone");
        if (ios.overridden) return;   // a hand-made override wins
        bool background = assetPath.Contains("Background");
        ios.overridden = true;
        ios.maxTextureSize = Mathf.Min(importer.maxTextureSize, background ? 2048 : 1024);
        ios.format = TextureImporterFormat.ASTC_5x5;
        ios.textureCompression = TextureImporterCompression.Compressed;
        ios.compressionQuality = 50;
        importer.SetPlatformTextureSettings(ios);
    }
}
