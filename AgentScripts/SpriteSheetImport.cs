using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Imports a horizontal sprite sheet with the same settings as a reference sheet
// (PPU, filter, compression, pivot) and slices it into equal frames.
public static class SpriteSheetImport
{
    public static string Import(string path, string referencePath, int frameSize, int gridFrames = 0)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        var refImp = (TextureImporter)AssetImporter.GetAtPath(referencePath);

        var settings = new TextureImporterSettings();
        refImp.ReadTextureSettings(settings);
        imp.SetTextureSettings(settings);
        imp.SetPlatformTextureSettings(refImp.GetDefaultPlatformTextureSettings());
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.SaveAndReimport();

        // Pivot taken from the reference sheet's first frame
        var fac = new SpriteDataProviderFactories(); fac.Init();
        var refDp = fac.GetSpriteEditorDataProviderFromObject(refImp); refDp.InitSpriteEditorDataProvider();
        var refRect = refDp.GetSpriteRects()[0];

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        // gridFrames: number of frames of a sheet with several rows (left to right, top to bottom); 0 = one row
        int columns = tex.width / frameSize, count = gridFrames > 0 ? gridFrames : columns;
        int rowHeight = gridFrames > 0 ? frameSize : tex.height;
        string baseName = System.IO.Path.GetFileNameWithoutExtension(path);
        var rects = new List<SpriteRect>();
        for (int i = 0; i < count; i++)
            rects.Add(new SpriteRect
            {
                name = $"{baseName}_{i}",
                rect = new Rect(i % columns * frameSize, tex.height - (i / columns + 1) * rowHeight, frameSize, rowHeight),
                alignment = refRect.alignment,
                pivot = refRect.pivot,
                spriteID = GUID.Generate()
            });

        var dp = fac.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
        dp.SetSpriteRects(rects.ToArray());
        var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null)
        {
            var pairs = new List<SpriteNameFileIdPair>();
            foreach (var r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            names.SetNameFileIdPairs(pairs);
        }
        dp.Apply();
        imp.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(path);
        int n = 0; string first = "";
        foreach (var o in sprites) if (o is Sprite s) { n++; if (first == "") first = $"{s.name} rect {s.rect} pivot {s.pivot} ppu {s.pixelsPerUnit}"; }
        return $"{path}: {tex.width}x{tex.height}, {n} sprites, filter {imp.filterMode}, compression {imp.textureCompression}, first: {first}";
    }
}
