using System.Collections.Generic; using UnityEditor; using UnityEditor.U2D.Sprites; using UnityEngine;
public static class ImportTreeFall {
  const string Dir = "Assets/Sprites/Terrain/Resources/Wood/Trees/Fall/";
  const string GoldDir = "Assets/Sprites/Terrain/Resources/Gold/Break/";
  const string SkullDir = "Assets/Sprites/Enemy Pack/Skull/";
  public static string Go() {
    AssetDatabase.Refresh(); string log = "";
    // trunk base stays where it is in the 192-wide source frames: 96 px from the left edge, same bottom pivot as the source (0.078125)
    log += Slice("Tree1_Fall", 320, 256, new Vector2(96f / 320f, 0.078125f));
    log += Slice("Tree2_Fall", 384, 256, new Vector2(96f / 384f, 0.078125f));
    log += Slice("Tree3_Fall", 256, 192, new Vector2(96f / 256f, 0.078125f));
    log += Slice("Tree4_Fall", 256, 192, new Vector2(96f / 256f, 0.078125f));
    log += Slice("Particles_TreeFall", 16, 16, new Vector2(0.5f, 0.5f));
    // gold stones keep their own pivot (0.5, 0.12); skull frames stand on their feet (0.5, 0.3125)
    for (int n = 1; n <= 6; n++) log += Slice("GoldStone" + n + "_Break", 128, 128, new Vector2(0.5f, 0.12f), GoldDir);
    log += Slice("Particles_GoldBreak", 16, 16, new Vector2(0.5f, 0.5f), GoldDir);
    log += Slice("Skull_Hurt", 192, 192, new Vector2(0.5f, 0.3125f), SkullDir);
    log += Slice("Particles_SkullHit", 16, 16, new Vector2(0.5f, 0.5f), SkullDir);
    return log; }
  static string Slice(string name, int w, int h, Vector2 pivot, string dir = Dir) {
    string path = dir + name + ".png";
    var imp = (TextureImporter)AssetImporter.GetAtPath(path);
    imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Multiple;
    imp.spritePixelsPerUnit = 64; imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed;
    imp.mipmapEnabled = false; imp.maxTextureSize = 4096; imp.npotScale = TextureImporterNPOTScale.None; imp.alphaIsTransparency = true;
    imp.SaveAndReimport();
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    var factory = new SpriteDataProviderFactories(); factory.Init();
    var provider = factory.GetSpriteEditorDataProviderFromObject(imp); provider.InitSpriteEditorDataProvider();
    var rects = new List<SpriteRect>(); int n = 0; imp.GetSourceTextureWidthAndHeight(out int srcW, out int srcH); n = srcW / w;
    for (int i = 0; i < n; i++) rects.Add(new SpriteRect { name = name + "_" + i, rect = new Rect(i * w, 0, w, h), alignment = SpriteAlignment.Custom, pivot = pivot, spriteID = GUID.Generate() });
    provider.SetSpriteRects(rects.ToArray());
    var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
    var pairs = new List<SpriteNameFileIdPair>(); foreach (var r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
    names.SetNameFileIdPairs(pairs);
    provider.Apply(); imp.SaveAndReimport();
    int count = 0; foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite) count++;
    return $"{name}: {count} sprites of {w}x{h}\n"; } }
