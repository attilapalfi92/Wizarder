using UnityEditor;

internal sealed class StoneworkImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        bool tailoring=assetPath.StartsWith("Assets/Resources/Library/") &&
            (assetPath.EndsWith("_nor_gl_1k.jpg") || assetPath.EndsWith("_arm_1k.jpg"));
        if (!tailoring && !assetPath.StartsWith("Assets/Resources/Stonework/")) return;
        var texture = (TextureImporter)assetImporter;
        // Keep OpenGL normals as RGB data for the object-space shader.
        texture.sRGBTexture = assetPath.Contains("_diff_");
        texture.anisoLevel = 6;
        texture.mipmapEnabled = true;
        texture.maxTextureSize = 2048;
        texture.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
