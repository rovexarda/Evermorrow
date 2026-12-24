using System.Linq; using TMPro; using UnityEditor; using UnityEngine; using UnityEngine.TextCore.LowLevel;

// Builds the two Japanese font assets and hangs them behind the game's own fonts as fallbacks, so Latin letters and numbers
// stay as they are. Run after ArtSource/Fonts/make_japanese.py; safe to run again.
public static class JapaneseFontBuilder
{
    public static string Go()
    {
        if (EditorApplication.isPlaying) return "STOP: in play mode";
        AssetDatabase.Refresh();
        // one font pixel is as big as in the font it stands behind: m5x7 has 16 per em, this one 10
        return Make("EvermorrowJapanese", "Assets/Fonts/m5x7 Pixel.asset", 10, 1, GlyphRenderMode.RASTER_HINTED, 10f / 16f, 512)
             + Make("EvermorrowJapaneseTitle", "Assets/Fonts/Righteous SDF.asset", 90, 9, GlyphRenderMode.SDFAA, 1.35f, 512);
    }

    static string Make(string name, string behind, int size, int padding, GlyphRenderMode mode, float scale, int atlas)
    {
        string ttf = $"Assets/Fonts/{name}.ttf", path = $"Assets/Fonts/{name}.asset";
        AssetDatabase.ImportAsset(ttf, ImportAssetOptions.ForceUpdate);
        var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(ttf);
        if (!importer.includeFontData) { importer.includeFontData = true; importer.SaveAndReimport(); }
        var source = AssetDatabase.LoadAssetAtPath<Font>(ttf);
        var main = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(behind);
        var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        main.fallbackFontAssetTable.RemoveAll(f => f == null || f == old);
        if (old) AssetDatabase.DeleteAsset(path);

        var font = TMP_FontAsset.CreateFontAsset(source, size, padding, mode, atlas, atlas, AtlasPopulationMode.Dynamic, false);
        font.name = name;
        string all = "";
        foreach (string line in System.IO.File.ReadAllLines("Assets/Resources/Localization/Japanese.txt")) if (!line.StartsWith("#")) all += line;
        for (int c = 0x3000; c < 0x3100; c++) all += (char)c;
        all += "「」『』・ー！？：；（）％＋";
        string wanted = new string(all.Where(c => c > 127).Distinct().Where(c => source.HasCharacter(c)).ToArray());
        font.TryAddCharacters(wanted, out string missing);
        var face = font.faceInfo; face.scale = scale; font.faceInfo = face;
        font.atlasPopulationMode = AtlasPopulationMode.Static;   // all characters are in the picture, the game never draws new ones

        AssetDatabase.CreateAsset(font, path);
        font.atlasTexture.name = name + " Atlas"; font.material.name = name + " Material";
        if (mode == GlyphRenderMode.RASTER_HINTED) font.atlasTexture.filterMode = FilterMode.Point;
        AssetDatabase.AddObjectToAsset(font.atlasTexture, font); AssetDatabase.AddObjectToAsset(font.material, font);
        main.fallbackFontAssetTable.Add(font);
        EditorUtility.SetDirty(font); EditorUtility.SetDirty(main); AssetDatabase.SaveAssetIfDirty(font); AssetDatabase.SaveAssetIfDirty(main);
        return $"{name}: {font.characterTable.Count} of {wanted.Length} characters, missing '{missing}', fallbacks of {main.name}: {main.fallbackFontAssetTable.Count}. ";
    }
}
