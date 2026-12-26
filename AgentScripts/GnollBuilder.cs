using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;

// Slices the Gnoll sheets, builds ThrownBone.prefab and Gnoll.prefab (from Skull.prefab) and gives the Gnoll to the spawner. Safe to run again.
public static class GnollBuilder
{
    const string Dir = "Assets/Sprites/Enemy Pack/";
    const string Reference = Dir + "Skull/Skull_Run.png";

    static Sprite[] Frames(string path, int size, float pivotY)
    {
        if (AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() < 2) Slice(path, size, pivotY);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => SpriteBits.FrameIndex(s.name)).ToArray();
    }

    static void Slice(string path, int size, float pivotY)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        var from = (TextureImporter)AssetImporter.GetAtPath(Reference);
        var settings = new TextureImporterSettings(); from.ReadTextureSettings(settings); imp.SetTextureSettings(settings);
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.SetPlatformTextureSettings(from.GetDefaultPlatformTextureSettings());
        imp.SaveAndReimport();
        var fac = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories(); fac.Init();
        var dp = fac.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        var rects = Enumerable.Range(0, tex.width / size).Select(i => new SpriteRect {
            name = name + "_" + i, rect = new Rect(i * size, 0, size, tex.height),
            alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, pivotY), spriteID = GUID.Generate() }).ToArray();
        dp.SetSpriteRects(rects);
        dp.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>()
          .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        dp.Apply(); imp.SaveAndReimport();
    }

    static void Set(SerializedObject so, string field, Sprite[] s)
    {
        var p = so.FindProperty(field); p.arraySize = s.Length;
        for (int i = 0; i < s.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = s[i];
    }

    // Only the hurt drawings (ArtSource/GnollHurt) and the throw sound (make_bone_throw.py); keeps every other value of the prefab
    public static string AddHurtAndSound()
    {
        AssetDatabase.Refresh();
        var hurt = Frames(Dir + "Gnoll/Gnoll_Hurt.png", 192, 0.3125f);
        var bits = Frames(Dir + "Gnoll/Particles_GnollHit.png", 16, 0.5f);
        var root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Gnoll.prefab");
        var so = new SerializedObject(root.GetComponent<Gnoll>());
        Set(so, "hurtFrames", hurt); Set(so, "hitBits", bits); so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Gnoll.prefab"); PrefabUtility.UnloadPrefabContents(root);

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") return "open SampleScene first";
        var audio = new SerializedObject(Object.FindFirstObjectByType<GameAudio>());
        var sound = audio.FindProperty("boneThrow"); var clips = sound.FindPropertyRelative("clips"); clips.arraySize = 3;
        for (int i = 0; i < 3; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/bone_throw_{i + 1}.wav");
        sound.FindPropertyRelative("volume").floatValue = 0.4f; sound.FindPropertyRelative("pitchChange").floatValue = 0.06f;
        audio.ApplyModifiedProperties();
        foreach (var t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.text == "Skulls defeated: 0") { t.text = "Enemies defeated: 0"; EditorUtility.SetDirty(t); }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return $"hurt {hurt.Length} bits {bits.Length} first {hurt[0].name} pivot {hurt[0].pivot} ppu {hurt[0].pixelsPerUnit} clip {clips.GetArrayElementAtIndex(2).objectReferenceValue}";
    }

    public static string Go()
    {
        var idle = Frames(Dir + "Gnoll/Gnoll_Idle.png", 192, 0.3125f);
        var walk = Frames(Dir + "Gnoll/Gnoll_Walk.png", 192, 0.3125f);
        var toss = Frames(Dir + "Gnoll/Gnoll_Throw.png", 192, 0.3125f);
        var bones = Frames(Dir + "Gnoll/Gnoll_Bone.png", 64, 0.5f);

        var arrow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arrow.prefab").GetComponentInChildren<SpriteRenderer>();
        var boneGo = new GameObject("ThrownBone");
        var sr = boneGo.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = arrow.sharedMaterial; sr.sortingLayerID = arrow.sortingLayerID; sr.sortingOrder = arrow.sortingOrder; sr.sprite = bones[0];
        var bso = new SerializedObject(boneGo.AddComponent<ThrownBone>());
        Set(bso, "frames", bones); bso.ApplyModifiedPropertiesWithoutUndo();
        var bone = PrefabUtility.SaveAsPrefabAsset(boneGo, "Assets/Prefabs/ThrownBone.prefab").GetComponent<ThrownBone>();
        Object.DestroyImmediate(boneGo);

        var root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Skull.prefab");
        root.name = "Gnoll";
        var skull = root.GetComponent<Skull>();
        var gnoll = root.AddComponent<Gnoll>();
        var source = new SerializedObject(skull); var so = new SerializedObject(gnoll);
        var it = source.GetIterator(); it.NextVisible(true);
        while (it.NextVisible(false)) so.CopyFromSerializedProperty(it);
        Set(so, "idleFrames", idle); Set(so, "runFrames", walk); Set(so, "attackFrames", toss);
        so.FindProperty("health").intValue = 72;
        so.FindProperty("moveSpeed").floatValue = 1.75f;
        so.FindProperty("attackRange").floatValue = 4.5f;
        so.FindProperty("attackDamage").intValue = 14;
        so.FindProperty("attackCooldown").floatValue = 2.2f;
        so.FindProperty("attackImpactFrame").intValue = 5;
        so.FindProperty("minXp").intValue = 12;
        so.FindProperty("maxXp").intValue = 20;
        so.FindProperty("bonePrefab").objectReferenceValue = bone;
        so.ApplyModifiedPropertiesWithoutUndo();
        Object.DestroyImmediate(skull);
        root.GetComponent<SpriteRenderer>().sprite = idle[0];
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Gnoll.prefab").GetComponent<Gnoll>();
        PrefabUtility.UnloadPrefabContents(root);

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") return "open SampleScene first";
        var sso = new SerializedObject(Object.FindFirstObjectByType<EnemySpawner>());
        sso.FindProperty("gnollPrefab").objectReferenceValue = prefab;
        sso.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        AddHurtAndSound();
        return $"idle {idle.Length} walk {walk.Length} throw {toss.Length} bone {bones.Length} scripts {prefab.GetComponents<MonoBehaviour>().Length} pivot {idle[0].pivot}";
    }
}
