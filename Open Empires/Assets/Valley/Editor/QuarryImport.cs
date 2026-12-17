using UnityEditor;
public class QuarryImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if(!assetPath.Contains("/Resources/Talus/Bed")) return;
        var m=(ModelImporter)assetImporter;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
        m.importNormals=ModelImporterNormals.Calculate;
        m.normalSmoothingAngle=37;
        m.importTangents=ModelImporterTangents.None;
        m.importAnimation=false;
        m.isReadable=false;
    }
    void OnPreprocessTexture()
    {
        if(!assetPath.Contains("/Resources/Talus/")) return;
        var t=(TextureImporter)assetImporter;
        t.sRGBTexture=assetPath.EndsWith("Ochre.png");
        t.mipmapEnabled=true;
        t.anisoLevel=4;
        var a=t.GetPlatformTextureSettings("Android");
        a.overridden=true;
        a.format=TextureImporterFormat.ASTC_6x6;
        t.SetPlatformTextureSettings(a);
    }
}
