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

// Removes the castle and sets up the fox trader: sheets, prefab, spawner with five random spots. Needs SampleScene open and saved.
public static class FoxBuilder
{
    const string Art = "Assets/Sprites/Units/NPC/Fox/", PrefabPath = "Assets/Prefabs/FoxTrader.prefab";
    const int Seed = 20261225, SpotCount = 5;
    const float SpotDistance = 20f;

    public static string Build()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty || Application.isPlaying) return "open SampleScene, saved, not playing";
        string json = System.IO.File.ReadAllText("ArtSource/NPC/Fox_Timing.json");
int[] Ticks(string clip) => System.Array.ConvertAll(
            System.Text.RegularExpressions.Regex.Match(json, "\"" + clip + "\": \\[([^\\]]*)\\]").Groups[1].Value.Split(','), int.Parse);

        var root = new GameObject("FoxTrader");
        var look = root.AddComponent<SpriteRenderer>();
        var player = GameObject.Find("Player").GetComponent<SpriteRenderer>();
        look.sharedMaterial = player.sharedMaterial;
        look.sortingLayerID = player.sortingLayerID;
        look.sortingOrder = player.sortingOrder;
        look.spriteSortPoint = player.spriteSortPoint;
        var body = root.AddComponent<CapsuleCollider2D>();
        body.direction = CapsuleDirection2D.Horizontal;
        body.offset = new Vector2(0f, 0.17f);
        body.size = new Vector2(0.8f, 0.45f);
        var data = new SerializedObject(root.AddComponent<FoxTrader>());
        string log = "";
        foreach (string name in new[] { "Idle", "Blink", "Ear", "Coin", "Purse" })
        {
            int[] ticks = Ticks(name);
            string path = Art + "Fox_" + name + ".png";
            log += SpriteSheetImport.Import(path, "Assets/Sprites/Units/Blue Units/Pawn/Pawn_Idle.png", 192, ticks.Length) + "\n";
            var frames = new Dictionary<string, Sprite>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite s) frames[s.name] = s;
            var clip = data.FindProperty(name.ToLowerInvariant());
            SerializedProperty f = clip.FindPropertyRelative("frames"), t = clip.FindPropertyRelative("seconds");
            f.arraySize = t.arraySize = ticks.Length;
            for (int i = 0; i < ticks.Length; i++)
            {
                f.GetArrayElementAtIndex(i).objectReferenceValue = frames[$"Fox_{name}_{i}"];
                t.GetArrayElementAtIndex(i).floatValue = ticks[i] / 24f;
            }
            if (name == "Idle") look.sprite = frames["Fox_Idle_0"];
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        var castle = GameObject.Find("Castle");
        if (castle != null) Object.DestroyImmediate(castle);
        var old = GameObject.Find("FoxSpawner");
        if (old != null) Object.DestroyImmediate(old);
        Physics2D.SyncTransforms();

        var spawner = new GameObject("FoxSpawner").AddComponent<FoxSpawner>();
        var link = new SerializedObject(spawner);
        link.FindProperty("cycle").objectReferenceValue = Object.FindFirstObjectByType<DayNightCycle>();
        link.FindProperty("foxPrefab").objectReferenceValue = prefab.GetComponent<FoxTrader>();
        link.ApplyModifiedPropertiesWithoutUndo();
        var spots = FindSpots(player.transform.position, out int candidates);
        for (int i = 0; i < spots.Count; i++)
        {
            var spot = new GameObject("Spot_" + (i + 1)).transform;
            spot.SetParent(spawner.transform, false);
            spot.position = spots[i];
            log += $"spot {i + 1}: {spots[i]}\n";
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        return log + $"{candidates} possible places, {spots.Count} chosen, castle gone: {GameObject.Find("Castle") == null}";
    }

    // Random places the player can walk to, on open grass, not behind or on top of scenery, far from each other
    static List<Vector2> FindSpots(Vector2 start, out int candidates)
    {
        UnityEngine.Tilemaps.Tilemap ground = null, high = null;
        foreach (var map in Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None))
            if (map.name == "Ground") ground = map; else if (map.name == "Elevation") high = map;
        var scenery = new List<Bounds>();
        foreach (var r in GameObject.Find("Objects").GetComponentsInChildren<SpriteRenderer>())
            if (r.GetComponent<Sheep>() == null) { var b = r.bounds; b.Expand(new Vector3(-0.3f, -0.3f, 10f)); scenery.Add(b); }

        bool Walkable(Vector2 p)
        {
            foreach (var hit in Physics2D.OverlapCircleAll(p, 0.35f))
                if (!hit.isTrigger && hit.GetComponent<Sheep>() == null && hit.GetComponent<PlayerController>() == null) return false;
            return ground.HasTile(ground.WorldToCell(p));
        }
        var seen = new HashSet<Vector2Int> { Vector2Int.zero };
        var queue = new Queue<Vector2Int>(seen);
        var open = new List<Vector2>();
        while (queue.Count > 0)
        {
            var c = queue.Dequeue();
            Vector2 p = start + (Vector2)c * 0.5f;
            bool good = (p - start).magnitude > 10f;
            for (int y = -1; y <= 2 && good; y++)
                for (int x = -2; x <= 2 && good; x++)
                {
                    var cell = ground.WorldToCell(p + new Vector2(x, y));
                    good = ground.HasTile(cell) && !high.HasTile(cell);
                }
            var figure = new Bounds(p + new Vector2(0f, 0.45f), new Vector3(1.6f, 1.6f, 1f));
            foreach (var b in scenery) if (good && b.Intersects(figure)) good = false;
            if (good) open.Add(p);
            foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (!seen.Contains(c + step) && Walkable(start + (Vector2)(c + step) * 0.5f)) { seen.Add(c + step); queue.Enqueue(c + step); }
        }
        candidates = open.Count;
        var random = new System.Random(Seed);
        for (int attempt = 0; attempt < 500; attempt++)
        {
            var chosen = new List<Vector2>();
            for (int tries = 0; tries < 200 && chosen.Count < SpotCount; tries++)
            {
                var p = open[random.Next(open.Count)];
                if (chosen.TrueForAll(q => (q - p).magnitude >= SpotDistance)) chosen.Add(p);
            }
            if (chosen.Count == SpotCount) return chosen;
        }
        return new List<Vector2>();
    }
}
