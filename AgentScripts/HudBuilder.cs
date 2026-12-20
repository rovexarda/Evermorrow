using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds Canvas/HUD in SampleScene (layout A, classic corners). Safe to rerun with SampleScene open and saved.
public static class HudBuilder
{
    const string Hud = "Assets/Sprites/UI Elements/Hud/", Icons = "Assets/Sprites/UI Elements/UI Elements/Icons/";
    static readonly Vector2 TopLeft = new Vector2(0, 1), TopRight = new Vector2(1, 1), Top = new Vector2(0.5f, 1), Middle = new Vector2(0.5f, 0.5f);
    static TMP_FontAsset font;

    public static string Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/m5x7 Pixel.asset");
        var canvas = GameObject.Find("Canvas").transform;
        var health = canvas.Find("HealthBar");
        var old = canvas.Find("HUD"); if (old != null) Object.DestroyImmediate(old.gameObject);

        var root = Rect("HUD", canvas, Middle, Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
        root.SetSiblingIndex(health.GetSiblingIndex() + 1);
        var hud = new SerializedObject(root.gameObject.AddComponent<GameHud>());
        void Set(string field, Object value) => hud.FindProperty(field).objectReferenceValue = value;

        Set("cycle", Object.FindFirstObjectByType<DayNightCycle>());
        Set("dayRibbon", Load("HudRibbonDay", 64)); Set("nightRibbon", Load("HudRibbonNight", 64));

        var ribbon = Picture("PhaseRibbon", root, Load("HudRibbonDay", 64), Top, new Vector2(0, -12), new Vector2(340, 64));
        ribbon.type = Image.Type.Sliced; Set("ribbon", ribbon);
        Set("phaseText", Text("PhaseText", ribbon.transform, "Day 1  1:40", Middle, new Vector2(0, 4), new Vector2(260, 48), TextAlignmentOptions.Capline, 2));

        string[] names = { "Wood", "Gold", "Meat" }; string[] fields = { "woodText", "goldText", "meatText" };
        for (int i = 0; i < 3; i++) Set(fields[i], Counter(names[i], root, AssetDatabase.LoadAssetAtPath<Sprite>(Icons + "Icon_0" + (i + 2) + ".png"), new Vector2(-440 + i * 146, -16), new Vector2(64, 64)));

        var skulls = Counter("Skulls", root, Load("HudSkull", 0), new Vector2(-148, -92), new Vector2(82, 68) * 0.75f);
        Set("skullsText", skulls); Set("skulls", skulls.transform.parent.gameObject);

        var bar = Picture("EnergyBar", root, Load("HudBar", 24), TopLeft, new Vector2(24, -80), new Vector2(264, 51)); bar.type = Image.Type.Sliced;
        var fill = Picture("Fill", bar.transform, Load("HudEnergyFill", 0), TopLeft, new Vector2(11, -11), new Vector2(242, 24));
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0;
        Set("energyBar", bar.gameObject); Set("energyFill", fill);
        Set("energyText", Text("EnergyText", bar.transform, "100", TopLeft, new Vector2(280, -1), new Vector2(120, 48), TextAlignmentOptions.CaplineLeft, 3));
        var hidden = hud.FindProperty("hiddenAtDusk"); hidden.arraySize = 2;
        hidden.GetArrayElementAtIndex(0).objectReferenceValue = root.gameObject.AddComponent<CanvasGroup>();
        if (!health.TryGetComponent(out CanvasGroup healthGroup)) healthGroup = health.gameObject.AddComponent<CanvasGroup>();
        hidden.GetArrayElementAtIndex(1).objectReferenceValue = healthGroup;
        hud.ApplyModifiedPropertiesWithoutUndo();

        // the health number gets the same font
        var number = health.Find("HealthText").GetComponent<TMP_Text>();
        var oldOutline = health.Find("HealthTextOutline"); if (oldOutline != null) Object.DestroyImmediate(oldOutline.gameObject);
        Style(number, "100", TextAlignmentOptions.CaplineLeft);
        number.rectTransform.anchoredPosition = new Vector2(360, -10); number.rectTransform.sizeDelta = new Vector2(120, 48);
        Outline(number, 3);

        EditorSceneManager.MarkSceneDirty(scene);
        return "built, saved " + EditorSceneManager.SaveScene(scene);
    }

    static Sprite Load(string name, int border)
    {
        string path = Hud + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) { AssetDatabase.ImportAsset(path); importer = (TextureImporter)AssetImporter.GetAtPath(path); }
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite; settings.spriteMode = 1; settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.filterMode = FilterMode.Point; settings.mipmapEnabled = false; settings.spritePixelsPerUnit = 100; settings.spriteBorder = new Vector4(border, 0, border, 0);
        importer.SetTextureSettings(settings); importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor; rect.pivot = anchor == TopRight ? TopLeft : anchor;
        rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }

    static Image Picture(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var image = Rect(name, parent, anchor, position, size).gameObject.AddComponent<Image>();
        image.sprite = sprite; image.raycastTarget = false;
        return image;
    }

    static TMP_Text Counter(string name, Transform parent, Sprite icon, Vector2 position, Vector2 iconSize)
    {
        var group = Rect(name, parent, TopRight, position, new Vector2(140, 64));
        var image = Picture("Icon", group, icon, TopLeft, new Vector2((64 - iconSize.x) / 2, -(64 - iconSize.y) / 2), iconSize);
        return Text("Count", group, "0", TopLeft, new Vector2(74, -8), new Vector2(90, 48), TextAlignmentOptions.CaplineLeft, 3);
    }

    static TMP_Text Text(string name, Transform parent, string value, Vector2 anchor, Vector2 position, Vector2 size, TextAlignmentOptions alignment, float outline)
    {
        var text = Rect(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        Style(text, value, alignment);
        Outline(text, outline);
        return text;
    }

    static void Style(TMP_Text text, string value, TextAlignmentOptions alignment)
    {
        text.font = font; text.fontSharedMaterial = font.material; text.fontSize = 48; text.text = value; text.alignment = alignment;
        text.color = new Color32(255, 250, 235, 255); text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Overflow;
    }

    static void Outline(TMP_Text source, float distance)
    {
        var rect = source.rectTransform;
        var box = Rect(source.name + "Outline", rect.parent, TopLeft, Vector2.zero, rect.sizeDelta);
        box.anchorMin = rect.anchorMin; box.anchorMax = rect.anchorMax; box.pivot = rect.pivot; box.anchoredPosition = rect.anchoredPosition;
        box.SetSiblingIndex(rect.GetSiblingIndex());
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
        {
            if (x == 0 && y == 0) continue;
            var copy = Object.Instantiate(source, box); copy.name = "Copy"; copy.color = new Color32(22, 28, 46, 255);
            copy.rectTransform.anchorMin = copy.rectTransform.anchorMax = copy.rectTransform.pivot = Middle;
            copy.rectTransform.anchoredPosition = new Vector2(x, y) * distance;
        }
        var outline = new SerializedObject(box.gameObject.AddComponent<TextOutline>());
        outline.FindProperty("source").objectReferenceValue = source; outline.ApplyModifiedPropertiesWithoutUndo();
    }
}
