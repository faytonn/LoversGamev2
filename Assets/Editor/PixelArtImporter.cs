using UnityEditor;
using UnityEngine;

// Keeps pixel art crisp: any texture in the Sprout Lands folder is imported with
// point filtering, no compression and no mipmaps (bilinear/compressed makes sprites blurry).
public class PixelArtImporter : AssetPostprocessor
{
    const string Folder = "Assets/Sprout Lands - Sprites - Basic pack/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var ti = (TextureImporter)assetImporter;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
    }
}
