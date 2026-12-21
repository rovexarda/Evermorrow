using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class SetGameIcon
{
    const string Dir = "Assets/Sprites/Menu/Icon/";

    static Texture2D Load(int size)
    {
        string path = Dir + "GameIcon_" + size + ".png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.alphaIsTransparency = true;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = 2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static string Apply()
    {
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Load(1024) }, IconKind.Any);
        var target = NamedBuildTarget.Standalone;
        int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
        var icons = sizes.Select(s => Load(new[] { 1024, 512, 256, 128, 64, 48, 32, 24, 16 }.OrderBy(k => Mathf.Abs(k - s)).First())).ToArray();
        PlayerSettings.SetIcons(target, icons, IconKind.Any);
        AssetDatabase.SaveAssets();
        return "sizes " + string.Join(",", sizes) + " -> " + string.Join(",", icons.Select(t => t.name));
    }
}
