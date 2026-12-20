using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class MakePixelFont
{
    public static async Task<string> Run()
    {
        const string ttfPath = "Assets/Fonts/m5x7.ttf";
        const string assetPath = "Assets/Fonts/m5x7 SDF.asset";
        AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceUpdate);
        await Task.Yield();
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null) return "font not loaded";

        var fa = TMP_FontAsset.CreateFontAsset(font, 16, 1, GlyphRenderMode.RASTER_HINTED, 256, 256,
            AtlasPopulationMode.Dynamic, true);
        fa.name = "m5x7 SDF";
        fa.atlasTextures[0].name = "m5x7 Atlas";
        fa.atlasTextures[0].filterMode = FilterMode.Point;
        fa.material.name = "m5x7 Material";

        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(fa, assetPath);
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~", out string missing);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return $"ok shader={fa.material.shader.name} glyphs={fa.glyphTable.Count} missing='{missing}' lineHeight={fa.faceInfo.lineHeight}";
    }
}
