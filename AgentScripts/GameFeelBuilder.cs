using System.Linq; using TMPro; using UnityEditor; using UnityEditor.U2D.Sprites; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.UI;

// Day length, red screen edges at low health, hidden mouse pointer and the run progress beside the pause menu.
// Safe to run again with SampleScene open and saved.
public static class GameFeelBuilder
{
    static readonly Vector2 Middle = Vector2.one * 0.5f;

    // Cuts a strip into square frames; frames that are cut already are kept
    static Sprite[] Slice(string path, int size)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp.spriteImportMode != SpriteImportMode.Multiple || AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() != 5)
        {
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Multiple; imp.spritePixelsPerUnit = 64; imp.filterMode = FilterMode.Point; imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
            var factory = new SpriteDataProviderFactories(); factory.Init(); var data = factory.GetSpriteEditorDataProviderFromObject(imp); data.InitSpriteEditorDataProvider();
            var rects = Enumerable.Range(0, 5).Select(i => new SpriteRect { name = "Hit_Flash_" + i, rect = new Rect(i * size, 0, size, size), alignment = SpriteAlignment.Center, pivot = Middle, spriteID = GUID.Generate() }).ToArray();
            data.SetSpriteRects(rects); data.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID))); data.Apply(); imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
    }

    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        AssetDatabase.Refresh();
        var canvas = GameObject.Find("Canvas").transform;
        var cycle = Object.FindFirstObjectByType<DayNightCycle>();

        var day = new SerializedObject(cycle); day.FindProperty("dayLength").floatValue = 140f; day.ApplyModifiedProperties();

        // camera shake of the three sword hits and of a hit taken
        var player = new SerializedObject(Object.FindFirstObjectByType<PlayerController>()); var shake = player.FindProperty("hitShake"); shake.arraySize = 3;
        for (int i = 0; i < 3; i++) shake.GetArrayElementAtIndex(i).floatValue = new[] { 0.09f, 0.15f, 0.22f }[i];
        // steady hits keep the Minotaur from finishing its wind-up
        const string bull = "Assets/Prefabs/Minotaur.prefab"; var minotaur = new SerializedObject(AssetDatabase.LoadAssetAtPath<Minotaur>(bull)); minotaur.FindProperty("hitDelay").floatValue = 0.5f; minotaur.ApplyModifiedProperties(); AssetDatabase.SaveAssetIfDirty(minotaur.targetObject);

        // the flash where the sword lands
        var flash = Slice("Assets/Sprites/Units/Blue Units/Warrior/Hit_Flash.png", 80); var flashes = player.FindProperty("hitFlash"); flashes.arraySize = flash.Length;
        for (int i = 0; i < flash.Length; i++) flashes.GetArrayElementAtIndex(i).objectReferenceValue = flash[i];
        player.FindProperty("hurtShake").floatValue = 0.25f; player.ApplyModifiedProperties();

        // the thud of a hit and the heartbeat
        var audio = new SerializedObject(Object.FindFirstObjectByType<GameAudio>());
        var thud = audio.FindProperty("hitThud"); var thuds = thud.FindPropertyRelative("clips"); thuds.arraySize = 2;
        for (int i = 0; i < 2; i++) thuds.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/hit_thud_" + (i + 1) + ".wav");
        thud.FindPropertyRelative("volume").floatValue = 0.45f; thud.FindPropertyRelative("pitchChange").floatValue = 0.08f;
        var beat = audio.FindProperty("heartbeat");
        beat.FindPropertyRelative("clips").arraySize = 1; beat.FindPropertyRelative("clips").GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/heartbeat_1.wav");
        beat.FindPropertyRelative("volume").floatValue = 0.55f; beat.FindPropertyRelative("pitchChange").floatValue = 0f; audio.ApplyModifiedProperties();

        // red edges, behind every other part of the canvas
        const string path = "Assets/Sprites/UI Elements/Hud/LowHealthEdges.png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(path); var from = (TextureImporter)AssetImporter.GetAtPath("Assets/Sprites/UI Elements/Hud/HudSkull.png");
        var settings = new TextureImporterSettings(); from.ReadTextureSettings(settings); imp.SetTextureSettings(settings); imp.SetPlatformTextureSettings(from.GetDefaultPlatformTextureSettings()); imp.SaveAndReimport();
        Remove(canvas, "LowHealthWarning");
        var edges = Rect("LowHealthWarning", canvas, Vector2.zero, Vector2.zero); edges.anchorMin = Vector2.zero; edges.anchorMax = Vector2.one; edges.SetSiblingIndex(0);
        var image = edges.gameObject.AddComponent<Image>(); image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path); image.raycastTarget = false; image.color = new Color(1, 1, 1, 0);
        var warning = new SerializedObject(edges.gameObject.AddComponent<LowHealthWarning>()); Set(warning, "cycle", cycle); Set(warning, "edges", image); warning.ApplyModifiedProperties();

        var manager = GameObject.Find("GameManager"); if (!manager.GetComponent<CursorHider>()) manager.AddComponent<CursorHider>();

        // the paper with the run progress
        var panel = canvas.Find("PauseMenu/Panel"); Remove(panel, "RunProgress");
        var paper = Rect("RunProgress", panel, new Vector2(255, -75), new Vector2(1350, 870));
        var paperImage = paper.gameObject.AddComponent<Image>(); var like = canvas.Find("SettingsWindow/Paper").GetComponent<Image>(); paperImage.sprite = like.sprite; paperImage.type = like.type; paperImage.pixelsPerUnitMultiplier = like.pixelsPerUnitMultiplier;
        var sunrise = canvas.Find("SunriseScreen/Panel/Level"); var header = canvas.Find("SettingsWindow/Paper/Header").GetComponent<TMP_Text>();
        TMP_Text Text(string name, string text, float x, float y, float w, float size, TextAlignmentOptions align)
        {
            var t = Object.Instantiate(header, paper); t.name = name; t.text = text; t.fontSize = size; t.alignment = align; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
            var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = Middle; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, 70); return t;
        }
        var level = Text("Level", "Level 1", -490, 345, 250, 64, TextAlignmentOptions.Left);
        var bar = (RectTransform)Object.Instantiate(sunrise.Find("Bar"), paper); bar.name = "XpBar"; bar.anchorMin = bar.anchorMax = bar.pivot = Middle; bar.anchoredPosition = new Vector2(0, 345);
        var xp = Text("Xp", "30/150", 465, 345, 200, 48, TextAlignmentOptions.Left);
        var night = Text("NightXp", "", 0, 292, 700, 32, TextAlignmentOptions.Center);
        Text("CardsHeader", "Your Cards", 0, 238, 700, 56, TextAlignmentOptions.Center);
        var area = Rect("Cards", paper, new Vector2(0, -52), new Vector2(1250, 490));
        var info = Text("CardText", "", 0, -350, 1240, 40, TextAlignmentOptions.Center); info.rectTransform.sizeDelta = new Vector2(1240, 90); info.textWrappingMode = TextWrappingModes.Normal;

        var so = new SerializedObject(paper.gameObject.AddComponent<RunProgress>());
        Set(so, "cycle", cycle); Set(so, "levelText", level); Set(so, "xpFill", bar.Find("Fill").GetComponent<Image>()); Set(so, "xpText", xp); Set(so, "nightXpText", night); Set(so, "cardArea", area); Set(so, "cardText", info); so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        return "saved " + EditorSceneManager.SaveScene(scene) + " bar " + bar.sizeDelta + " header " + ColorUtility.ToHtmlStringRGB(header.color);
    }

    static void Remove(Transform parent, string name) { var old = parent.Find(name); if (old) Object.DestroyImmediate(old.gameObject); }
    static void Set(SerializedObject so, string field, Object value) { var p = so.FindProperty(field); if (p == null || !value) throw new System.Exception("missing " + field); p.objectReferenceValue = value; }
    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; r.SetParent(parent, false); r.gameObject.layer = parent.gameObject.layer; r.anchoredPosition = position; r.sizeDelta = size; return r;
    }
}
