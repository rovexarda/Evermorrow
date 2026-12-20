using System.Collections.Generic; using System.Linq; using TMPro; using UnityEditor; using UnityEditor.Events; using UnityEditor.SceneManagement; using UnityEditor.U2D.Sprites;
using UnityEngine; using UnityEngine.Events; using UnityEngine.EventSystems; using UnityEngine.Rendering.Universal; using UnityEngine.SceneManagement; using UnityEngine.Tilemaps; using UnityEngine.UI;

// Builds Assets/Scenes/MainMenu.unity from the art of the game scene. Run it with SampleScene open. Safe to run again.
public static class MainMenuBuilder
{
    const string Path = "Assets/Scenes/MainMenu.unity", Game = "Assets/Scenes/SampleScene.unity", A = "Assets/Sprites/", UI = A + "UI Elements/";
    static Transform world; static Scene menuScene;

    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "in play mode";
        var game = SceneManager.GetActiveScene(); if (game.path != Game || game.isDirty) return "open and save SampleScene first";
        AssetDatabase.Refresh(); SlicePawn(); ImportShade();
        var srcCanvas = GameObject.Find("Canvas"); var dusk = srcCanvas.transform.Find("DuskMenu/DuskPanel"); var window = dusk.Find("Window");
        var srcFlies = Object.FindFirstObjectByType<FireflySpawner>(FindObjectsInactive.Include); var srcAudio = Object.FindFirstObjectByType<GameAudio>(); var srcEvents = GameObject.Find("EventSystem");

        menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(menuScene);
            // camera: one world unit is 128 screen pixels, so the sprites are exactly twice their size
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }; cam.transform.position = new Vector3(0, 0, -10);
            var c = cam.GetComponent<Camera>(); c.orthographic = true; c.orthographicSize = 4.21875f; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.GetUniversalAdditionalCameraData();
            BuildWorld(srcFlies);
            var events = Clone(srcEvents, null, "EventSystem");
            var audio = Clone(srcAudio.gameObject, null, "GameAudio"); var aso = new SerializedObject(audio.GetComponent<GameAudio>()); aso.FindProperty("cycle").objectReferenceValue = null; aso.ApplyModifiedPropertiesWithoutUndo();
            BuildUI(dusk, window);
            if (!EditorSceneManager.SaveScene(menuScene, Path)) throw new System.Exception("not saved");
        }
        finally { SceneManager.SetActiveScene(game); EditorSceneManager.CloseScene(menuScene, true); }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Path, true), new EditorBuildSettingsScene(Game, true) };
        AssetDatabase.SaveAssets();
        return "built, game scene dirty=" + game.isDirty;
    }

    static void BuildWorld(FireflySpawner flies)
    {
        world = new GameObject("World").transform;
        var grid = new GameObject("Grid", typeof(Grid)).transform; grid.SetParent(world, false);
        var ground = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer)); ground.transform.SetParent(grid, false);
        var tile = AssetDatabase.LoadAssetAtPath<TileBase>(A + "Terrain/Tileset/Tilemap_color4_9.asset");
        var map = ground.GetComponent<Tilemap>(); for (int x = -11; x < 11; x++) for (int y = -5; y < 5; y++) map.SetTile(new Vector3Int(x, y, 0), tile);

        // positions are the feet, in 1920x1080 pixels from the top left
        Add("Castle", "Buildings/Blue Buildings/Castle", 960, 660);
        Decor();
        Add("Tree", "Terrain/Resources/Wood/Trees/Tree3", 150, 594, 8);
        Add("PineTree", "Terrain/Resources/Wood/Trees/Tree1", 1820, 560, 8);
        Add("GoldStone", "Terrain/Resources/Gold/Gold Stones/Gold Stone 5", 250, 725, 12, "Terrain/Resources/Gold/Gold Stones/Gold Stone 5_Highlight", 3f);
        Add("Pawn", "Units/Blue Units/Pawn/Pawn_Idle Axe", 400, 790, 10);
        Add("Sheep", "Terrain/Resources/Meat/Sheep/Sheep_Idle", 560, 900, 8);
        Add("SheepEating", "Terrain/Resources/Meat/Sheep/Sheep_Grass", 190, 915, 8);
        Add("Warrior", "Units/Blue Units/Warrior/Warrior_Idle", 1440, 790, 10);
        Add("Skull", "Enemy Pack/Skull/Skull_Idle", 1690, 750, 10);
        Add("Skull", "Enemy Pack/Skull/Skull_Idle", 1740, 940, 10);

        var shade = new GameObject("DayToNightShade").AddComponent<SpriteRenderer>(); shade.transform.SetParent(world, false);
        shade.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(A + "Menu/MenuShade.png"); shade.sortingOrder = 2000;
        const string mp = "Assets/Materials/MultiplyOverlay.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (!mat) { mat = new Material(Shader.Find("Custom/MultiplyOverlay")); AssetDatabase.CreateAsset(mat, mp); }
        shade.sharedMaterial = mat;

        // invisible tiles: the fireflies stay on the night side, away from the characters
        var area = new GameObject("FireflyArea", typeof(Tilemap)); area.transform.SetParent(grid, false);
        for (int x = 3; x < 6; x++) for (int y = 0; y < 3; y++) area.GetComponent<Tilemap>().SetTile(new Vector3Int(x, y, 0), tile);
        for (int x = 2; x < 5; x++) area.GetComponent<Tilemap>().SetTile(new Vector3Int(x, -4, 0), tile);
        var f = Clone(flies.gameObject, world, "Fireflies").GetComponent<FireflySpawner>(); f.gameObject.SetActive(true); f.ground = area.GetComponent<Tilemap>(); f.count = 4; f.sortingOrder = 2100;
        f.transform.localScale = Vector3.one * 0.45f;   // the camera is closer than in the game
        f.coreMaterial = SoftGlow(f.coreMaterial, "MenuFirefly", new Color(1f, 0.95f, 0.6f)); f.haloMaterial = SoftGlow(f.haloMaterial, "MenuFireflyHalo", new Color(0.75f, 0.6f, 0.2f));
    }

    // same glow without the very bright HDR colour, because the menu has no bloom
    static Material SoftGlow(Material src, string name, Color color)
    {
        string p = $"Assets/Materials/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(src); AssetDatabase.CreateAsset(m, p); }
        m.SetColor("_BaseColor", color); EditorUtility.SetDirty(m); return m;
    }

    static void Decor()
    {
        const string D = "Terrain/Decorations/", W = "Terrain/Resources/Wood/Trees/";
        Add("Bush", D + "Bushes/Bushe1", 60, 330, 8); Add("Bush", D + "Bushes/Bushe2", 380, 150, 8); Add("Bush", D + "Bushes/Bushe1", 600, 1040, 8); Add("Bush", D + "Bushes/Bushe2", 40, 800, 8);
        Add("Bush", D + "Bushes/Bushe1", 1560, 160, 8); Add("Bush", D + "Bushes/Bushe2", 1880, 1010, 8); Add("Bush", D + "Bushes/Bushe1", 1290, 1020, 8);
        Add("Rock", D + "Rocks/Rock1", 560, 620); Add("Rock", D + "Rocks/Rock2", 230, 130); Add("Rock", D + "Rocks/Rock3", 1590, 1010); Add("Rock", D + "Rocks/Rock1", 1840, 160); Add("Rock", D + "Rocks/Rock2", 1330, 560);
        Add("Stump", W + "Stump 3", 330, 520); Add("Stump", W + "Stump 1", 1600, 440);
    }

    static void Add(string name, string sheet, float x, float y, float fps = 0, string anim = null, float pause = 0)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>(); r.transform.SetParent(world, false);
        r.transform.position = new Vector3((x - 960) / 128f, (540 - y) / 128f, 0); r.sprite = Frames(sheet)[0]; r.sortingOrder = (int)y;
        if (fps <= 0) return;
        var so = new SerializedObject(r.gameObject.AddComponent<SpriteFrameAnimator>()); var fr = Frames(anim ?? sheet); if (fr.Length < 2) throw new System.Exception("one frame: " + sheet);
        var p = so.FindProperty("frames"); p.arraySize = fr.Length; for (int i = 0; i < fr.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = fr[i];
        so.FindProperty("framesPerSecond").floatValue = fps; so.FindProperty("pauseBetweenLoops").floatValue = pause; so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildUI(Transform dusk, Transform window)
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 }; var root = go.transform;
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1;   // follows the camera, which fits the height
        var menu = go.AddComponent<MainMenu>(); var settings = go.AddComponent<SettingsMenu>();

        var ribbon = Copy(window.Find("TitleRibbon"), root, "TitleRibbon", new Vector2(0, 424), new Vector2(900, 206));
        var title = ribbon.Find("Title").GetComponent<TMP_Text>(); title.text = "EVERMORROW"; title.fontSize = 128; title.rectTransform.sizeDelta = new Vector2(640, 150); Outline(title, 6);

        var src = window.Find("StartNightButton");
        MenuButton(src, root, "PlayButton", "Play", "Red", 7, 0, 430, menu.Play);
        MenuButton(src, root, "ControlsButton", "Controls", "Blue", 11, 1, 430, menu.OpenControls);
        MenuButton(src, root, "SettingsButton", "Settings", "Blue", 10, 2, 430, settings.OpenSettings);
        MenuButton(src, root, "QuitButton", "Quit", "Blue", 9, 3, 340, menu.Quit);

        var sound = Copy(window.Find("Content/SoundButton"), root, "SoundButton", Vector2.zero, Vector2.one * 192);
        sound.anchorMin = sound.anchorMax = Vector2.zero; sound.anchoredPosition = new Vector2(100, 92); sound.localScale = Vector3.one * 0.8f; Click(sound, settings.ToggleSound);
        var mark = sound.Find("MutedMark").gameObject; mark.SetActive(false);

        var win = Window(dusk, root, "SettingsWindow", settings.CloseSettings); var paper = win.Find("Paper");
        var so = new SerializedObject(settings);
        so.FindProperty("settingsWindow").objectReferenceValue = win.gameObject; so.FindProperty("mutedMark").objectReferenceValue = mark;
        so.FindProperty("volumeSlider").objectReferenceValue = paper.Find("VolumeSlider").GetComponent<Slider>(); so.FindProperty("volumeText").objectReferenceValue = paper.Find("VolumeText").GetComponent<TMP_Text>();
        so.ApplyModifiedPropertiesWithoutUndo();

        var keys = Window(dusk, root, "ControlsWindow", menu.CloseControls); paper = keys.Find("Paper"); ((RectTransform)paper).sizeDelta = new Vector2(1100, 720);
        foreach (var n in new[] { "VolumeLabel", "VolumeSlider", "CreditsText" }) Object.DestroyImmediate(paper.Find(n).gameObject);
        var header = paper.Find("Header").GetComponent<TMP_Text>(); header.text = "Controls"; header.rectTransform.anchoredPosition = new Vector2(0, 240);
        ((RectTransform)paper.Find("CloseButton")).anchoredPosition = new Vector2(470, 282);
        var cell = paper.Find("VolumeText").GetComponent<TMP_Text>();
        string[,] rows = { { "WASD", "Move" }, { "Space (hold)", "Chop trees, mine gold" }, { "Left click", "Knife by day, sword by night" }, { "Right click (hold)", "Shield at night" }, { "B", "Build a tower from the shop" }, { "Esc", "Pause" } };
        for (int i = 0; i < 6; i++) for (int k = 0; k < 2; k++)
        {
            var t = Object.Instantiate(cell, paper); t.name = (k == 0 ? "Key" : "Action") + (i + 1); t.text = rows[i, k]; t.fontSize = 48; t.alignment = TextAlignmentOptions.Left; t.textWrappingMode = TextWrappingModes.NoWrap;
            if (k == 0) t.color = new Color32(0xA8, 0x32, 0x2E, 255);
            t.rectTransform.sizeDelta = new Vector2(k == 0 ? 360 : 560, 70); t.rectTransform.anchoredPosition = new Vector2(k == 0 ? -290 : 190, 135 - i * 72);
        }
        Object.DestroyImmediate(cell.gameObject);

        var cover = new GameObject("BlackCover", typeof(RectTransform), typeof(Image), typeof(CanvasGroup)) { layer = 5 }; var cr = (RectTransform)cover.transform; cr.SetParent(root, false);
        cr.anchorMin = Vector2.zero; cr.anchorMax = Vector2.one; cr.offsetMin = cr.offsetMax = Vector2.zero; cover.GetComponent<Image>().color = Color.black;
        cover.GetComponent<CanvasGroup>().alpha = 0; cover.GetComponent<CanvasGroup>().blocksRaycasts = false;   // invisible while editing, Start() turns it black
        so = new SerializedObject(menu); so.FindProperty("controlsWindow").objectReferenceValue = keys.gameObject; so.FindProperty("blackCover").objectReferenceValue = cover.GetComponent<CanvasGroup>(); so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Outline(TMP_Text title, float d)
    {
        var box = new GameObject("TitleOutline", typeof(RectTransform)) { layer = 5 }.transform; box.SetParent(title.transform.parent, false); box.SetSiblingIndex(title.transform.GetSiblingIndex());
        ((RectTransform)box).anchoredPosition = title.rectTransform.anchoredPosition;
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
        {
            if (x == 0 && y == 0) continue;
            var c = Object.Instantiate(title, box); c.name = "Copy"; c.color = new Color32(0x2B, 0x10, 0x18, 255); c.raycastTarget = false; c.rectTransform.anchoredPosition = new Vector2(x * d, y * d);
        }
        var so = new SerializedObject(box.gameObject.AddComponent<TextOutline>()); so.FindProperty("source").objectReferenceValue = title; so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void MenuButton(Transform src, Transform root, string name, string label, string color, int icon, int row, float width, UnityAction click)
    {
        var r = Copy(src, root, name, new Vector2(0, -130 - row * 100), new Vector2(width, 128));
        var img = r.GetComponent<Image>(); img.sprite = Spr(UI + $"Sliced/Big{color}Button_Regular_Sliced.png"); img.pixelsPerUnitMultiplier = 1; img.raycastPadding = new Vector4(20, 14, 20, 14);
        var b = r.GetComponent<Button>(); var st = b.spriteState; st.pressedSprite = Spr(UI + $"Sliced/Big{color}Button_Pressed_Sliced.png"); b.spriteState = st; Click(r, click);
        var i = (RectTransform)r.Find("Arrow"); i.name = "Icon"; i.GetComponent<Image>().sprite = Spr(UI + $"UI Elements/Icons/Icon_{icon:00}.png"); i.GetComponent<Image>().raycastTarget = false;
        i.anchorMin = i.anchorMax = new Vector2(0, 0.5f); i.pivot = Vector2.one * 0.5f; i.sizeDelta = Vector2.one * 64; i.anchoredPosition = new Vector2(72, 8);
        var t = r.GetComponentInChildren<TMP_Text>(); t.name = "Label"; t.text = label; t.fontSize = 64; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        // icon and label are centered together
        float text = t.GetPreferredValues(label).x, left = (width - 64 - 18 - text) / 2; i.anchoredPosition = new Vector2(left + 32, 8);
        var tr = t.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(0, 0.5f); tr.pivot = Vector2.one * 0.5f; tr.sizeDelta = new Vector2(text + 8, 90); tr.anchoredPosition = new Vector2(left + 64 + 18 + text / 2, 8);
    }

    static RectTransform Window(Transform dusk, Transform root, string name, UnityAction close)
    {
        var r = (RectTransform)Clone((dusk.Find("SettingsWindow") ?? dusk.root.Find("SettingsWindow")).gameObject, root, name).transform; r.offsetMin = r.offsetMax = Vector2.zero; ((RectTransform)r.Find("Paper")).anchoredPosition = Vector2.zero;
        Click((RectTransform)r.Find("Paper/CloseButton"), close); r.gameObject.SetActive(false); return r;
    }
    static void Click(RectTransform r, UnityAction a) { var b = r.GetComponent<Button>(); while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0); UnityEventTools.AddPersistentListener(b.onClick, a); }
    static GameObject Clone(GameObject src, Transform parent, string name) { var g = Object.Instantiate(src); if (parent) g.transform.SetParent(parent, false); else SceneManager.MoveGameObjectToScene(g, menuScene); g.name = name; return g; }
    static RectTransform Copy(Transform src, Transform p, string n, Vector2 pos, Vector2 size) { var r = (RectTransform)Clone(src.gameObject, p, n).transform; r.gameObject.SetActive(true); r.localScale = Vector3.one; r.anchorMin = r.anchorMax = r.pivot = Vector2.one * 0.5f; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
    static Sprite Spr(string p) => AssetDatabase.LoadAssetAtPath<Sprite>(p) ?? throw new System.Exception("missing " + p);
    static Sprite[] Frames(string p) { var a = AssetDatabase.LoadAllAssetsAtPath(A + p + ".png").OfType<Sprite>().OrderBy(s => s.rect.x).ToArray(); if (a.Length == 0) throw new System.Exception("missing " + p); return a; }

    static void ImportShade()
    {
        var i = (TextureImporter)AssetImporter.GetAtPath(A + "Menu/MenuShade.png"); i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single; i.spritePixelsPerUnit = 32; i.filterMode = FilterMode.Bilinear;
        i.wrapMode = TextureWrapMode.Clamp; i.mipmapEnabled = false; i.textureCompression = TextureImporterCompression.Uncompressed;
        var s = new TextureImporterSettings(); i.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; i.SetTextureSettings(s); i.SaveAndReimport();
    }
    // the axe idle sheet came unsliced: 8 frames with the feet pivot of the other Pawn sheets
    static void SlicePawn()
    {
        const string p = A + "Units/Blue Units/Pawn/Pawn_Idle Axe.png"; if (AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().Count() == 8) return;
        var i = (TextureImporter)AssetImporter.GetAtPath(p); i.spriteImportMode = SpriteImportMode.Multiple; i.SaveAndReimport();
        var f = new SpriteDataProviderFactories(); f.Init(); var d = f.GetSpriteEditorDataProviderFromObject(i); d.InitSpriteEditorDataProvider();
        var rects = Enumerable.Range(0, 8).Select(k => new SpriteRect { name = "Pawn_Idle Axe_" + k, rect = new Rect(k * 192, 0, 192, 192), alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0.3125f), spriteID = GUID.Generate() }).ToArray();
        d.SetSpriteRects(rects); var names = d.GetDataProvider<ISpriteNameFileIdDataProvider>(); names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList()); d.Apply(); i.SaveAndReimport();
    }
}
