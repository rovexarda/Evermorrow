using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;

// Places map objects (trees, buildings, resources, decor) into the scene.
// 1) unity command script run --file AgentScripts/ObjectPlacer.cs --entry ObjectPlacer.PrepareSprites
// 2) unity command script run --file AgentScripts/ObjectPlacer.cs --entry ObjectPlacer.Place
// Other layouts: --args '["AgentScripts/objects-02.txt"]' for PrepareSprites, '["AgentScripts/map-02.txt", "AgentScripts/objects-02.txt"]' for Place
public static class ObjectPlacer
{
    const string SpriteRoot = "Assets/Sprites/";
    const string MapFile = "AgentScripts/map-01.txt";
    const string ObjectFile = "AgentScripts/objects-01.txt";
    const string RootName = "Objects";

    // Not placed yet (they have no AI)
    static bool Skip(string path) =>
        path.StartsWith("Units\\") || path.StartsWith("Enemy Pack\\Skull\\") ||
        path.StartsWith("Enemy Pack\\Gnome\\") || path.StartsWith("Enemy Pack\\Minotaur\\");

    // Foot (base) point of the sprite: 0 = bottom, 1 = top
    static float FootPivot(string path)
    {
        if (path.Contains("Trees")) return 20f / 256f;
        if (path.Contains("Bushes")) return 0.22f;
        if (path.Contains("Sheep")) return 0.28f;
        if (path.Contains("Rocks in the Water") || path.Contains("Rubber Duck")) return 0.5f;
        if (path.Contains("Gold Stones")) return 0.12f;
        if (path.Contains("Wood Resource")) return 0.15f;
        if (path.Contains("Gold Resource")) return 0.2f;
        if (path.Contains("Rocks\\")) return 0.15f;
        if (path.Contains("Bones")) return 0.25f;
        return 0f; // buildings, spikes: base at the very bottom
    }

    class Entry { public string path; public int frame; public int x, y; }

    static List<Entry> ReadEntries(string file) =>
        File.ReadAllLines(file).Select(l => l.Trim().TrimStart('﻿'))
            .Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => l.Split('|'))
            .Select(p => new Entry { path = p[0], frame = int.Parse(p[1]), x = int.Parse(p[2]), y = int.Parse(p[3]) })
            .Where(e => !Skip(e.path)).ToList();

    static string AssetPath(string path) => SpriteRoot + path.Replace('\\', '/');

    // Slices sprite sheets into frames, moves single-sprite pivots to the base, enables Y sorting
    public static string PrepareSprites(string objectFile = ObjectFile)
    {
        var report = new List<string>();
        foreach (var group in ReadEntries(objectFile).GroupBy(e => e.path))
        {
            string p = AssetPath(group.Key);
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            if (imp == null) { report.Add("MISSING: " + p); continue; }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            int frame = group.First().frame;
            var pivot = new Vector2(0.5f, FootPivot(group.Key));
            int count = tex.width / frame;

            if (count > 1 && tex.width != tex.height)
            {
                imp.spriteImportMode = SpriteImportMode.Multiple;
                imp.SaveAndReimport();
                var fac = new SpriteDataProviderFactories(); fac.Init();
                var dp = fac.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
                string name = Path.GetFileNameWithoutExtension(p);
                var rects = Enumerable.Range(0, count).Select(i => new SpriteRect
                {
                    name = name + "_" + i, rect = new Rect(i * frame, 0, frame, tex.height),
                    alignment = SpriteAlignment.Custom, pivot = pivot, spriteID = GUID.Generate()
                }).ToArray();
                dp.SetSpriteRects(rects);
                var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
                names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                dp.Apply();
                imp.SaveAndReimport();
                report.Add($"{name}: sliced into {count} frames");
            }
            else
            {
                var s = new TextureImporterSettings(); imp.ReadTextureSettings(s);
                s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = pivot;
                imp.SetTextureSettings(s); imp.SaveAndReimport();
                report.Add($"{Path.GetFileNameWithoutExtension(p)}: pivot {pivot}");
            }
        }
        // Top-down view: objects lower on screen are drawn in front (sort along Y)
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = new Vector3(0, 1, 0);
        AssetDatabase.SaveAssets();
        report.Add("Graphics: transparency sort along Y enabled");
        return string.Join("\n", report);
    }

    // Collision box: (width, height, upward offset) in units; null = no collision
    static Vector3? Box(string path)
    {
        if (path.Contains("Castle")) return new Vector3(4.4f, 2.0f, 1.0f);
        if (path.Contains("Tower")) return new Vector3(1.5f, 1.2f, 0.6f);
        if (path.Contains("House")) return new Vector3(1.7f, 1.2f, 0.6f);
        if (path.Contains("Trees")) return new Vector3(0.5f, 0.35f, 0.25f);
        if (path.Contains("Gold Stones")) return new Vector3(1.1f, 0.6f, 0.35f);
        if (path.Contains("Rocks\\")) return new Vector3(0.6f, 0.4f, 0.2f);
        if (path.Contains("Skull Spike")) return new Vector3(0.4f, 0.3f, 0.15f);
        return null; // bushes, logs, sheep, bones, rocks in water: walk-through
    }

    static string GroupName(string path)
    {
        if (path.StartsWith("Buildings")) return "Buildings";
        if (path.Contains("Trees")) return "Trees";
        if (path.Contains("Resources")) return "Resources";
        if (path.StartsWith("Enemy Pack")) return "EnemyCamp";
        return "Decor";
    }

    public static string Place(string mapFile = MapFile, string objectFile = ObjectFile)
    {
        var map = File.ReadAllLines(mapFile).Where(l => l.Length > 0).ToArray();
        int h = map.Length, w = map.Max(l => l.Length);

        foreach (var oldName in new[] { RootName })
        {
            var old = GameObject.Find(oldName);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, RootName);
        var groups = new Dictionary<string, Transform>();

        int count = 0, colliders = 0;
        foreach (var e in ReadEntries(objectFile))
        {
            var p = AssetPath(e.path);
            var sprite = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().OrderBy(s => s.name.Length).ThenBy(s => s.name).FirstOrDefault();
            if (sprite == null) continue;
            string gName = GroupName(e.path);
            if (!groups.TryGetValue(gName, out var g))
            {
                g = new GameObject(gName).transform; g.SetParent(root.transform); groups[gName] = g;
            }
            var go = new GameObject(Path.GetFileNameWithoutExtension(p).Replace(" ", ""));
            go.transform.SetParent(g);
            // Bottom-centre of the cell (rocks in water: cell centre)
            bool inWater = e.path.Contains("Rocks in the Water") || e.path.Contains("Rubber Duck");
            float baseY = (h / 2 - 1 - e.y) + (inWater ? 0.5f : 0f);
            go.transform.position = new Vector3(e.x - w / 2 + 0.5f, baseY, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = 1; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var box = Box(e.path);
            if (box.HasValue)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(box.Value.x, box.Value.y);
                bc.offset = new Vector2(0, box.Value.z);
                colliders++;
            }
            count++;
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        return $"Placed {count} objects ({colliders} with colliders). Groups: " +
               string.Join(", ", groups.Select(x => x.Key + "=" + x.Value.childCount)) + ". Scene saved.";
    }
}
