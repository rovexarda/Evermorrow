using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds Canvas/SunriseScreen in SampleScene (design B). Uses the ribbon and health bar of the dusk menu and
// the Resume button of the pause menu. Safe to rerun with SampleScene open and saved.
public static class SunriseScreenBuilder
{
    static readonly Vector2 Middle = Vector2.one * 0.5f;
    static readonly Color32 Dark = new Color32(0x2B, 0x10, 0x18, 255);

    public static string Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        var canvas = GameObject.Find("Canvas").transform; var window = canvas.Find("DuskMenu/DuskPanel/Window");
        var old = canvas.Find("SunriseScreen"); if (old) Object.DestroyImmediate(old.gameObject);

        var root = Stretch(Rect("SunriseScreen", canvas)); root.SetSiblingIndex(canvas.Find("DuskMenu").GetSiblingIndex());
        var screen = root.gameObject.AddComponent<SunriseScreen>();
        var panel = Stretch(Rect("Panel", root));

        var sunlight = Stretch(Rect("Sunlight", panel)); Picture(sunlight, Load("SunriseGlow"));
        var rays = Rect("Rays", sunlight); rays.anchorMin = rays.anchorMax = rays.pivot = Vector2.one; rays.anchoredPosition = new Vector2(60, 60); rays.sizeDelta = Vector2.one * 1900; Picture(rays, Load("SunriseRays"));
        var shade = Stretch(Rect("Shade", panel)); Picture(shade, Load("SunriseShade"));

        var ribbon = Clone(window.Find("TitleRibbon"), panel, "Ribbon", 960, 180, 1040, 206);
        var title = ribbon.Find("Title").GetComponent<TMP_Text>(); title.text = "Night 1 Survived"; title.fontSize = 112; title.textWrappingMode = TextWrappingModes.NoWrap; title.overflowMode = TextOverflowModes.Overflow;
        var tr = title.rectTransform; tr.anchorMin = tr.anchorMax = tr.pivot = Middle; tr.sizeDelta = new Vector2(760, 130); tr.anchoredPosition = new Vector2(0, 12); Outline(title, 5);

        var skulls = Place(Rect("Skulls", panel), 510, 842, 330, 64);
        var icon = Place(Rect("Icon", skulls), 31, 32, 62, 51); Picture(icon, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI Elements/Hud/HudSkull.png"));
        var skullsText = Label(skulls, title, "Count", "12 defeated", 76, 260);

        var health = Place(Rect("Health", panel), 1250, 842, 520, 64);
        var bar = Clone(window.Find("Content/CharacterPanel/CampHealthBar"), health, "Bar", 150, 32, 0, 0); bar.sizeDelta = ((RectTransform)window.Find("Content/CharacterPanel/CampHealthBar")).sizeDelta;
        foreach (var t in bar.GetComponentsInChildren<TMP_Text>(true)) Object.DestroyImmediate(t.gameObject);
        var healthText = Label(health, title, "Value", "100 health", 322, 260);

        var gain = Place(Rect("XpGain", panel), 850, 842, 230, 64); var gainText = Label(gain, title, "Value", "+94 XP", 0, 230);

        // "Level 1 [======    ] 94/100": the health bar, twice as long and blue
        var level = Place(Rect("Level", panel), 960, 742, 1180, 64);
        var levelName = Place(Rect("Name", level), 110, 32, 220, 64); var levelText = Label(levelName, title, "Text", "Level 1", 0, 220);
        var xpBar = Clone(bar, level, "Bar", 584, 32, 704, 64); const float Longer = 320;
        var middle = (RectTransform)xpBar.Find("Middle"); middle.sizeDelta += new Vector2(Longer, 0); ((RectTransform)xpBar.Find("Right")).anchoredPosition += new Vector2(Longer, 0);
        var xpFill = xpBar.Find("Fill").GetComponent<Image>(); xpFill.rectTransform.sizeDelta += new Vector2(Longer, 0); xpFill.sprite = Load("XpFill");
        var xpText = Label(level, title, "Value", "94/100", 960, 220);

        var levelUp = Place(Rect("LevelUp", panel), 960, 590, 900, 170); var upText = Label(levelUp, title, "Text", "Level Up!", 0, 900, 144, 170);
        upText.color = new Color32(255, 214, 90, 255);

        var button = Clone(canvas.Find("PauseMenu/Panel/Column/ResumeButton"), panel, "StartDayButton", 960, 965, 440, 128);
        var b = button.GetComponent<Button>(); while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0); UnityEventTools.AddPersistentListener(b.onClick, screen.StartDay);
        var text = button.Find("Label").GetComponent<TMP_Text>(); text.text = "Start Day"; float w = text.GetPreferredValues("Start Day").x, left = (440 - 82 - w) / 2;
        ((RectTransform)button.Find("Icon")).anchoredPosition = new Vector2(left + 32, 8); text.rectTransform.sizeDelta = new Vector2(w + 8, 90); text.rectTransform.anchoredPosition = new Vector2(left + 82 + w / 2, 8);

        var so = new SerializedObject(screen); void Set(string field, Object value) { if (!value) throw new System.Exception("missing " + field); so.FindProperty(field).objectReferenceValue = value; }
        Set("cycle", Object.FindFirstObjectByType<DayNightCycle>()); Set("panel", panel.gameObject); Set("shade", shade.gameObject.AddComponent<CanvasGroup>()); Set("sunlight", sunlight.gameObject.AddComponent<CanvasGroup>());
        Set("rays", rays); Set("ribbon", ribbon); Set("title", title); Set("skulls", skulls); Set("skullIcon", icon); Set("skullsText", skullsText);
        Set("health", health); Set("healthFill", bar.Find("Fill").GetComponent<Image>()); Set("healthText", healthText); Set("startButton", button);
        Set("xpGain", gain); Set("xpGainText", gainText); Set("level", level); Set("levelName", levelName); Set("levelText", levelText); Set("xpFill", xpFill); Set("xpText", xpText); Set("levelUp", levelUp);
        so.ApplyModifiedPropertiesWithoutUndo();
        var manager = Object.FindFirstObjectByType<GameManager>().gameObject; if (!manager.GetComponent<PlayerLevel>()) manager.AddComponent<PlayerLevel>();
        panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        return "built, bar " + bar.sizeDelta + ", saved " + EditorSceneManager.SaveScene(scene);
    }

    static Sprite Load(string name)
    {
        string path = "Assets/Sprites/Menu/" + name + ".png"; AssetDatabase.ImportAsset(path);
        var i = (TextureImporter)AssetImporter.GetAtPath(path); i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single; i.mipmapEnabled = false; i.alphaIsTransparency = true;
        i.wrapMode = TextureWrapMode.Clamp; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static void Picture(RectTransform r, Sprite s) { if (!s) throw new System.Exception("missing sprite " + r.name); var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.raycastTarget = false; }

    static TMP_Text Label(Transform parent, TMP_Text source, string name, string value, float x, float w, float size = 64, float h = 64)
    {
        var t = Object.Instantiate(source, parent); t.name = name; t.text = value; t.fontSize = size; t.alignment = size > 64 ? TextAlignmentOptions.Center : TextAlignmentOptions.CaplineLeft; t.raycastTarget = false;
        Place(t.rectTransform, x + w / 2, h / 2 - 2, w, h); Outline(t, size > 64 ? 6 : 3); return t;
    }

    static void Outline(TMP_Text source, float distance)
    {
        var s = source.rectTransform; var box = Rect(source.name + "Outline", s.parent);
        box.anchorMin = s.anchorMin; box.anchorMax = s.anchorMax; box.pivot = s.pivot; box.sizeDelta = s.sizeDelta; box.anchoredPosition = s.anchoredPosition; box.SetSiblingIndex(s.GetSiblingIndex());
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
        {
            if (x == 0 && y == 0) continue;
            var c = Object.Instantiate(source, box); c.name = "Copy"; c.color = Dark; c.raycastTarget = false;
            c.rectTransform.anchorMin = c.rectTransform.anchorMax = c.rectTransform.pivot = Middle; c.rectTransform.anchoredPosition = new Vector2(x, y) * distance;
        }
        var so = new SerializedObject(box.gameObject.AddComponent<TextOutline>()); so.FindProperty("source").objectReferenceValue = source; so.ApplyModifiedPropertiesWithoutUndo();
    }

    // x, y = center, measured from the top left corner of the parent
    static RectTransform Place(RectTransform r, float x, float y, float w, float h)
    { r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = Middle; r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); r.localScale = Vector3.one; return r; }
    static RectTransform Clone(Transform source, Transform parent, string name, float x, float y, float w, float h)
    { var r = (RectTransform)Object.Instantiate(source, parent, false); r.name = name; r.gameObject.SetActive(true); return Place(r, x, y, w, h); }
    static RectTransform Rect(string name, Transform parent) { var r = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>(); r.SetParent(parent, false); return r; }
    static RectTransform Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
}
