using UnityEditor;
using UnityEngine;
using System.IO;

// RockNormal stores tangentially encoded slopes, not painted colour. Keep it
// linear so _RockNormal.rg decodes to the same slopes that were authored.
public sealed class ValleyTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith("Assets/Valley/Resources/Valley/")) return;
        if (Path.GetFileNameWithoutExtension(path) != "RockNormal") return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = false;
        importer.alphaSource = TextureImporterAlphaSource.None;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 4;
        importer.maxTextureSize = 1024;
    }
}
