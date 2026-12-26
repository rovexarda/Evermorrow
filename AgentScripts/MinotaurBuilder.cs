using System.Linq; using TMPro; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.UI;

// Slices the Minotaur sheets, builds Minotaur.prefab from Skull.prefab, fills its sounds, the spawner and the kill counters.
// Safe to run again with SampleScene open (writes the prefab's values anew). Needs GnollCounterBuilder to have run.
public static class MinotaurBuilder
{
    const string Dir = "Assets/Sprites/Enemy Pack/Minotaur/", Hud = "Assets/Sprites/UI Elements/Hud/";

    static Sprite[] Frames(string name, int size, float pivotY)
    {
        string path = Dir + name + ".png"; AssetDatabase.ImportAsset(path);
        if (AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() < 2)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path); var from = (TextureImporter)AssetImporter.GetAtPath("Assets/Sprites/Enemy Pack/Skull/Skull_Run.png");
            var settings = new TextureImporterSettings(); from.ReadTextureSettings(settings); imp.SetTextureSettings(settings);
            var platform = from.GetDefaultPlatformTextureSettings(); platform.maxTextureSize = 8192; imp.SetPlatformTextureSettings(platform);   // Idle is 5120 wide
            imp.spriteImportMode = SpriteImportMode.Multiple; imp.SaveAndReimport();
            var fac = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories(); fac.Init();
            var dp = fac.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var rects = Enumerable.Range(0, tex.width / size).Select(i => new SpriteRect { name = name + "_" + i, rect = new Rect(i * size, 0, size, tex.height),
                alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, pivotY), spriteID = GUID.Generate() }).ToArray();
            dp.SetSpriteRects(rects);
            dp.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dp.Apply(); imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => SpriteBits.FrameIndex(s.name)).ToArray();
    }

    static void Set(SerializedObject so, string field, Sprite[] s)
    {
        var p = so.FindProperty(field); p.arraySize = s.Length;
        for (int i = 0; i < s.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = s[i];
    }
    static void Set(SerializedObject so, string field, Object value) { if (!value) throw new System.Exception("missing " + field); so.FindProperty(field).objectReferenceValue = value; }

    public static string Go()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "SampleScene") return "STOP: open SampleScene, not in play mode";
        AssetDatabase.Refresh();
        const float Feet = 120f / 320f;   // the feet stand at row 200 of 320
        var idle = Frames("Minotaur_Idle", 320, Feet); var walk = Frames("Minotaur_Walk", 320, Feet); var attack = Frames("Minotaur_Attack", 320, Feet);
        var hurt = Frames("Minotaur_Hurt", 320, Feet); var stunned = Frames("Minotaur_Stunned", 320, Feet); var bits = Frames("Particles_MinotaurHit", 16, 0.5f);

        var root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Skull.prefab"); root.name = "Minotaur";
        var skull = root.GetComponent<Skull>(); var minotaur = root.AddComponent<Minotaur>();
        var source = new SerializedObject(skull); var so = new SerializedObject(minotaur);
        var it = source.GetIterator(); it.NextVisible(true); while (it.NextVisible(false)) so.CopyFromSerializedProperty(it);
        Set(so, "idleFrames", idle); Set(so, "runFrames", walk); Set(so, "attackFrames", attack); Set(so, "hurtFrames", hurt); Set(so, "stunFrames", stunned); Set(so, "hitBits", bits);
        so.FindProperty("health").intValue = 480; so.FindProperty("moveSpeed").floatValue = 1.5f; so.FindProperty("attackRange").floatValue = 5f;
        so.FindProperty("attackDamage").intValue = 42; so.FindProperty("attackCooldown").floatValue = 2.5f;
        so.FindProperty("minXp").intValue = 40; so.FindProperty("maxXp").intValue = 60;
        so.ApplyModifiedPropertiesWithoutUndo(); Object.DestroyImmediate(skull);
        root.GetComponent<SpriteRenderer>().sprite = idle[0]; root.GetComponent<Rigidbody2D>().mass = 6f;
        var shape = root.GetComponent<CapsuleCollider2D>(); shape.direction = CapsuleDirection2D.Horizontal; shape.size = new Vector2(0.85f, 0.62f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Minotaur.prefab").GetComponent<Minotaur>(); PrefabUtility.UnloadPrefabContents(root);

        var spawner = Object.FindFirstObjectByType<EnemySpawner>(); var sso = new SerializedObject(spawner); Set(sso, "minotaurPrefab", prefab); sso.ApplyModifiedProperties();
        var audio = new SerializedObject(Object.FindFirstObjectByType<GameAudio>()); Sound(audio, "minotaurGrowl", "minotaur_growl", 0.5f); Sound(audio, "hammerSlam", "hammer_slam", 0.6f); audio.ApplyModifiedProperties();

        string icon = Hud + "HudMinotaur.png"; AssetDatabase.ImportAsset(icon);
        var ii = (TextureImporter)AssetImporter.GetAtPath(icon); var hs = (TextureImporter)AssetImporter.GetAtPath(Hud + "HudSkull.png");
        var st = new TextureImporterSettings(); hs.ReadTextureSettings(st); ii.SetTextureSettings(st); ii.SetPlatformTextureSettings(hs.GetDefaultPlatformTextureSettings()); ii.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(icon);
        var hud = new SerializedObject(Object.FindFirstObjectByType<GameHud>(FindObjectsInactive.Include));
        var a = Counter(((GameObject)hud.FindProperty("gnolls").objectReferenceValue).transform, sprite, -146);
        Set(hud, "minotaurs", a.gameObject); Set(hud, "minotaursText", a.Find("Count").GetComponent<TMP_Text>()); hud.ApplyModifiedProperties();
        var sun = new SerializedObject(Object.FindFirstObjectByType<SunriseScreen>(FindObjectsInactive.Include));
        var b = Counter((RectTransform)sun.FindProperty("gnolls").objectReferenceValue, sprite, 40);   // the Gnolls move left when it shows
        Set(sun, "minotaurs", b); Set(sun, "minotaurIcon", b.Find("Icon")); Set(sun, "minotaursText", b.Find("Count").GetComponent<TMP_Text>()); sun.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        return $"saved {EditorSceneManager.SaveScene(scene)} idle {idle.Length} walk {walk.Length} attack {attack.Length} hurt {hurt.Length} stunned {stunned.Length} bits {bits.Length} tex {idle[0].texture.width} pivot {idle[0].pivot} scripts {prefab.GetComponents<MonoBehaviour>().Length}";
    }

    static void Sound(SerializedObject audio, string field, string file, float volume)
    {
        var s = audio.FindProperty(field); var clips = s.FindPropertyRelative("clips"); clips.arraySize = 2;
        for (int i = 0; i < 2; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{file}_{i + 1}.wav");
        s.FindPropertyRelative("volume").floatValue = volume; s.FindPropertyRelative("pitchChange").floatValue = 0.06f;
    }

    static RectTransform Counter(Transform gnolls, Sprite sprite, float right)
    {
        var old = gnolls.parent.Find("Minotaurs"); if (old) Object.DestroyImmediate(old.gameObject);
        var copy = (RectTransform)Object.Instantiate(gnolls, gnolls.parent, false); copy.name = "Minotaurs"; copy.SetSiblingIndex(gnolls.GetSiblingIndex() + 1); copy.anchoredPosition += new Vector2(right, 0);
        var icon = (RectTransform)copy.Find("Icon"); icon.GetComponent<Image>().sprite = sprite; copy.Find("Count").GetComponent<TMP_Text>().text = "1";
        Vector2 size = new Vector2(53, 60), grow = size - icon.sizeDelta; icon.anchoredPosition += Vector2.Scale(grow, icon.pivot - Vector2.one * 0.5f); icon.sizeDelta = size;
        return copy;
    }
}
