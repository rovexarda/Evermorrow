using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the archer tower prefabs, the tower placement and the shop of the dusk camp in SampleScene.
// Safe to rerun with SampleScene open and saved. Run it after PauseMenuBuilder.
public static class ShopBuilder
{
    const string Archer = "Assets/Sprites/Units/Blue Units/Archer/", UI = "Assets/Sprites/UI Elements/";
    static readonly Vector2 Middle = Vector2.one * 0.5f;
    static readonly Color32 Brown = new Color32(84, 56, 48, 255);

    public static string Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        var idle = Slice("Archer_Idle", 6); var shoot = Slice("Archer_Shoot", 8);
        var towerArt = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).First(r => r.name == "Tower");
        var spawner = new SerializedObject(Object.FindFirstObjectByType<EnemySpawner>());
        var skull = new SerializedObject(spawner.FindProperty("skullPrefab").objectReferenceValue);

        // ---------- prefabs ----------
        var arrowGo = new GameObject("Arrow"); Art(arrowGo, AssetDatabase.LoadAssetAtPath<Sprite>(Archer + "Arrow.png"), towerArt, 5); arrowGo.AddComponent<Arrow>();
        var arrow = PrefabUtility.SaveAsPrefabAsset(arrowGo, "Assets/Prefabs/Arrow.prefab"); Object.DestroyImmediate(arrowGo);

        var towerGo = Tower("ArcherTower", towerArt, idle[0], out var archer);
        var box = towerGo.AddComponent<BoxCollider2D>(); box.offset = new Vector2(0, 0.9f); box.size = new Vector2(1.5f, 0.76f);
        var so = new SerializedObject(towerGo.AddComponent<ArcherTower>());
        Set(so, "archer", archer); Frames(so, "idleFrames", idle); Frames(so, "shootFrames", shoot); Set(so, "arrowPrefab", arrow.GetComponent<Arrow>()); Set(so, "buildEffect", skull.FindProperty("deathEffect").objectReferenceValue); so.ApplyModifiedPropertiesWithoutUndo();
        var tower = PrefabUtility.SaveAsPrefabAsset(towerGo, "Assets/Prefabs/ArcherTower.prefab"); Object.DestroyImmediate(towerGo);

        // ---------- placement ----------
        var canvas = GameObject.Find("Canvas").transform; var dusk = canvas.Find("DuskMenu"); var content = dusk.Find("DuskPanel/Window/Content");
        var oldPlacer = Object.FindFirstObjectByType<TowerPlacer>(FindObjectsInactive.Include); if (oldPlacer) Object.DestroyImmediate(oldPlacer.gameObject);
        foreach (var t in new[] { canvas.Find("BuildHint"), canvas.Find("ShopWindow"), content.Find("ShopButton") }) if (t) Object.DestroyImmediate(t.gameObject);
        var oldShop = dusk.GetComponent<ShopMenu>(); if (oldShop) Object.DestroyImmediate(oldShop);

        var placer = new GameObject("TowerPlacer").AddComponent<TowerPlacer>();
        var ghost = Tower("Ghost", towerArt, idle[0], out _); ghost.transform.SetParent(placer.transform, false); ghost.GetComponent<SortingGroup>().sortingOrder = 20;
        var area = new GameObject("Area"); area.transform.SetParent(ghost.transform, false); area.transform.localPosition = new Vector3(0, 0.9f, 0); var areaArt = Art(area, AreaSprite(), towerArt, -1);

        var font = content.Find("Subtitle").GetComponent<TMP_Text>();
        var hint = Rect("BuildHint", canvas, 0, 0, 1180, 80); hint.anchorMin = hint.anchorMax = hint.pivot = new Vector2(0.5f, 0); hint.anchoredPosition = new Vector2(0, 28); hint.SetSiblingIndex(canvas.Find("HUD").GetSiblingIndex() + 1);
        var back = hint.gameObject.AddComponent<Image>(); back.color = new Color32(22, 28, 46, 190); back.raycastTarget = false;
        Label(hint, font, "Text", "WASD: Move the map      Left Click: Build      Esc: Cancel", 48, new Color32(255, 250, 235, 255), 590, 38, 1180, 60, TextAlignmentOptions.Center);

        so = new SerializedObject(placer); Set(so, "towerPrefab", tower.GetComponent<ArcherTower>()); Set(so, "ghost", ghost); Set(so, "ghostArea", areaArt);
        Set(so, "ground", spawner.FindProperty("ground").objectReferenceValue); Set(so, "hint", hint.gameObject); so.ApplyModifiedPropertiesWithoutUndo();

        // ---------- shop ----------
        var shop = dusk.gameObject.AddComponent<ShopMenu>();
        var source = canvas.Find("PauseMenu/Panel/Column/SettingsButton");
        var open = Button(source, content, "ShopButton", "Shop", 3, 360, 64, shop.OpenShop); open.anchorMin = open.anchorMax = new Vector2(1, 0.5f); open.anchoredPosition = new Vector2(-300, -40);

        var window = (RectTransform)Object.Instantiate(canvas.Find("ControlsWindow"), canvas, false); window.name = "ShopWindow"; window.SetSiblingIndex(canvas.Find("SettingsWindow").GetSiblingIndex());
        var paper = window.Find("Paper"); ((RectTransform)paper).sizeDelta = new Vector2(1100, 640);
        foreach (Transform t in paper.Cast<Transform>().Where(t => t.name != "Header" && t.name != "CloseButton").ToArray()) Object.DestroyImmediate(t.gameObject);
        var header = paper.Find("Header").GetComponent<TMP_Text>(); header.text = "Shop"; header.rectTransform.anchoredPosition = new Vector2(0, 215);
        var close = (RectTransform)paper.Find("CloseButton"); close.anchoredPosition = new Vector2(470, 240); Click(close, shop.CloseShop);

        Picture(paper, "TowerPicture", towerArt.sprite, 250, 350, 192, 384); Picture(paper, "ArcherPicture", idle[0], 250, 270, 288, 288);
        Label(paper, font, "ItemName", "Archer Tower", 64, Brown, 680, 215, 560, 70, TextAlignmentOptions.Left);
        Label(paper, font, "ItemText", "Shoots enemies that come near", 48, Brown, 680, 275, 560, 60, TextAlignmentOptions.Left);
        Picture(paper, "WoodIcon", Icon(2), 440, 355, 64, 64); var wood = Label(paper, font, "WoodPrice", "0/25", 64, Brown, 580, 353, 180, 70, TextAlignmentOptions.Left);
        Picture(paper, "GoldIcon", Icon(3), 700, 355, 64, 64); var gold = Label(paper, font, "GoldPrice", "0/30", 64, Brown, 840, 353, 180, 70, TextAlignmentOptions.Left);
        var buy = Button(source, paper, "BuyButton", "Buy", 7, 300, 64, shop.BuyTower); buy.GetComponent<Image>().sprite = Load("Sliced/BigRedButton_Regular_Sliced.png");
        var b = buy.GetComponent<Button>(); var st = b.spriteState; st.pressedSprite = Load("Sliced/BigRedButton_Pressed_Sliced.png"); b.spriteState = st;
        buy.anchoredPosition = new Vector2(550, -460);
        Label(paper, font, "InfoText", "You choose where to build it", 48, Brown, 680, 550, 560, 60, TextAlignmentOptions.Left);

        so = new SerializedObject(shop); Set(so, "duskMenu", dusk.GetComponent<DuskMenu>()); Set(so, "towerPlacer", placer); Set(so, "shopWindow", window.gameObject); Set(so, "buyButton", b); Set(so, "buyLook", buy.gameObject.AddComponent<CanvasGroup>());
        Set(so, "woodPriceText", wood); Set(so, "goldPriceText", gold); so.ApplyModifiedPropertiesWithoutUndo();
        window.gameObject.SetActive(false); hint.gameObject.SetActive(false); ghost.SetActive(false);

        // ---------- both controls lists: the B key is gone ----------
        RemoveBuildKey(canvas.Find("ControlsWindow/Paper"));
        var menu = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive);
        RemoveBuildKey(menu.GetRootGameObjects().First(g => g.name == "Canvas").transform.Find("ControlsWindow/Paper"));
        EditorSceneManager.MarkSceneDirty(menu); EditorSceneManager.SaveScene(menu); EditorSceneManager.CloseScene(menu, true);

        EditorSceneManager.MarkSceneDirty(scene);
        return "built, saved " + EditorSceneManager.SaveScene(scene);
    }

    // the tower picture with the archer on top; sorted as one object by its foot
    static GameObject Tower(string name, SpriteRenderer look, Sprite archerSprite, out SpriteRenderer archer)
    {
        var root = new GameObject(name); root.AddComponent<SortingGroup>().sortingOrder = 1;
        var body = new GameObject("Tower"); body.transform.SetParent(root.transform, false); Art(body, look.sprite, look, 0);
        var top = new GameObject("Archer"); top.transform.SetParent(root.transform, false); top.transform.localPosition = new Vector3(0, 2.28f, 0); archer = Art(top, archerSprite, look, 1);
        return root;
    }
    static SpriteRenderer Art(GameObject g, Sprite s, SpriteRenderer look, int order) { var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sharedMaterial = look.sharedMaterial; r.sortingOrder = order; return r; }

    static Sprite[] Slice(string name, int count)
    {
        string path = Archer + name + ".png"; var i = (TextureImporter)AssetImporter.GetAtPath(path);
        if (AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() != count)
        {
            i.spriteImportMode = SpriteImportMode.Multiple; i.SaveAndReimport();
            var f = new SpriteDataProviderFactories(); f.Init(); var d = f.GetSpriteEditorDataProviderFromObject(i); d.InitSpriteEditorDataProvider();
            var rects = Enumerable.Range(0, count).Select(k => new SpriteRect { name = name + "_" + k, rect = new Rect(k * 192, 0, 192, 192), alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0.3125f), spriteID = GUID.Generate() }).ToArray();
            d.SetSpriteRects(rects); d.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList()); d.Apply(); i.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
    }

    // older scenes have "B  Build a tower from the shop" as the fifth line
    static void RemoveBuildKey(Transform paper)
    {
        if (!paper.Find("Key6")) return;
        foreach (var name in new[] { "Key", "Action" })
        {
            Object.DestroyImmediate(paper.Find(name + "5").gameObject); paper.Find(name + "6").name = name + "5";
            for (int i = 1; i <= 5; i++) { var r = (RectTransform)paper.Find(name + i); r.anchoredPosition = new Vector2(r.anchoredPosition.x, 125 - (i - 1) * 82); }
        }
    }

    static Sprite AreaSprite()
    {
        const string path = "Assets/Sprites/Menu/TowerArea.png"; AssetDatabase.ImportAsset(path);
        var i = (TextureImporter)AssetImporter.GetAtPath(path); i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single; i.spritePixelsPerUnit = 64; i.filterMode = FilterMode.Point; i.mipmapEnabled = false;
        i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void Set(SerializedObject so, string field, Object value) { if (!value) throw new System.Exception("missing " + field); so.FindProperty(field).objectReferenceValue = value; }
    static void Frames(SerializedObject so, string field, Sprite[] f) { var p = so.FindProperty(field); p.arraySize = f.Length; for (int i = 0; i < f.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = f[i]; }
    static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(UI + path) ?? throw new System.Exception("missing " + path);
    static Sprite Icon(int i) => Load($"UI Elements/Icons/Icon_{i:00}.png");
    static void Click(Transform t, UnityAction a) { var b = t.GetComponent<Button>(); while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0); UnityEventTools.AddPersistentListener(b.onClick, a); }

    // x, y = center, measured from the top left corner of the parent
    static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    { var r = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r; }
    static void Picture(Transform p, string n, Sprite s, float x, float y, float w, float h) { var i = Rect(n, p, x, y, w, h).gameObject.AddComponent<Image>(); i.sprite = s; i.raycastTarget = false; }
    static TMP_Text Label(Transform p, TMP_Text look, string n, string value, float size, Color c, float x, float y, float w, float h, TextAlignmentOptions al)
    { var t = Rect(n, p, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>(); t.font = look.font; t.fontSharedMaterial = look.fontSharedMaterial; t.text = value; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; return t; }

    static RectTransform Button(Transform source, Transform parent, string name, string label, int icon, float width, float size, UnityAction click)
    {
        var r = (RectTransform)Object.Instantiate(source, parent, false); r.name = name; r.sizeDelta = new Vector2(width, 128); Click(r, click);
        var text = r.Find("Label").GetComponent<TMP_Text>(); text.text = label; text.fontSize = size; r.Find("Icon").GetComponent<Image>().sprite = Icon(icon);
        float w = text.GetPreferredValues(label).x, left = (width - 82 - w) / 2;
        ((RectTransform)r.Find("Icon")).anchoredPosition = new Vector2(left + 32, 8); text.rectTransform.sizeDelta = new Vector2(w + 8, 90); text.rectTransform.anchoredPosition = new Vector2(left + 82 + w / 2, 8);
        return r;
    }
}
