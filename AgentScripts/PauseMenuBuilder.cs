using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the Esc menu (design C, left drawer) in SampleScene from the buttons and windows of the MainMenu scene.
// Safe to rerun with SampleScene open and saved.
public static class PauseMenuBuilder
{
    const string UI = "Assets/Sprites/UI Elements/";
    static readonly Vector2 Middle = Vector2.one * 0.5f;

    public static string Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        var canvas = GameObject.Find("Canvas").transform;
        foreach (var name in new[] { "PauseMenu", "ControlsWindow", "LeaveWindow", "BlackCover" }) { var old = canvas.Find(name); if (old) Object.DestroyImmediate(old.gameObject); }

        var menuScene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive);
        var source = menuScene.GetRootGameObjects().First(g => g.name == "Canvas").transform;
        AddEscRow(source.Find("ControlsWindow/Paper"));
        EditorSceneManager.MarkSceneDirty(menuScene); EditorSceneManager.SaveScene(menuScene);

        // below the health bar and the HUD, so they stay readable
        var root = Stretch(Rect("PauseMenu", canvas, Vector2.zero, Vector2.zero)); root.SetSiblingIndex(canvas.Find("HealthBar").GetSiblingIndex());
        var pause = root.gameObject.AddComponent<PauseMenu>();
        var panel = Stretch(Rect("Panel", root, Vector2.zero, Vector2.zero));
        var shade = panel.gameObject.AddComponent<Image>(); shade.sprite = Shade();
        var column = Rect("Column", panel, Vector2.zero, new Vector2(500, 1080)); column.anchorMin = column.anchorMax = column.pivot = new Vector2(0, 1);

        var ribbon = Clone(source.Find("TitleRibbon"), column, "Ribbon", 250, 236, 440, 103);
        ribbon.GetComponent<Image>().pixelsPerUnitMultiplier *= 2;
        Object.DestroyImmediate(ribbon.Find("TitleOutline").gameObject);
        var title = ribbon.Find("Title").GetComponent<TMP_Text>(); title.text = "Paused"; title.fontSize = 64; title.rectTransform.sizeDelta = new Vector2(300, 64); title.rectTransform.anchoredPosition = new Vector2(0, 8);
        Outline(title, 4);

        var settings = canvas.Find("DuskMenu").GetComponent<SettingsMenu>();
        Button(source, column, "ResumeButton", "Resume", "Red", 7, 250, 370, 400, 64, pause.Resume);
        Button(source, column, "SettingsButton", "Settings", "Blue", 10, 250, 478, 400, 64, settings.OpenSettings);
        Button(source, column, "ControlsButton", "Controls", "Blue", 11, 250, 586, 400, 64, pause.OpenControls);
        Button(source, column, "MainMenuButton", "Main Menu", "Blue", 8, 250, 726, 400, 64, pause.AskLeave);
        var hint = Label(column, title, "Hint", "Esc to Resume", 32, new Color32(216, 212, 194, 255), 250, 812, 400, 40); Outline(hint, 2);

        // the settings window is shared by the dusk menu and the pause menu
        var settingsWindow = (RectTransform)(canvas.Find("SettingsWindow") ?? canvas.Find("DuskMenu/DuskPanel/SettingsWindow"));
        settingsWindow.SetParent(canvas, false); Stretch(settingsWindow); settingsWindow.SetAsLastSibling();

        var controls = Window(source.Find("ControlsWindow"), canvas, "ControlsWindow"); Click(controls.Find("Paper/CloseButton"), pause.CloseControls);

        var leave = Window(source.Find("ControlsWindow"), canvas, "LeaveWindow"); var paper = (RectTransform)leave.Find("Paper"); paper.sizeDelta = new Vector2(760, 380);
        var header = paper.Find("Header").GetComponent<TMP_Text>(); header.text = "Leave Run?"; header.rectTransform.anchoredPosition = new Vector2(0, 90);
        foreach (Transform t in paper.Cast<Transform>().Where(t => t.name != "Header").ToArray()) Object.DestroyImmediate(t.gameObject);
        var line = Object.Instantiate(header, paper); line.name = "Text"; line.text = "Your progress will be lost."; line.fontSize = 48; line.rectTransform.sizeDelta = new Vector2(700, 60); line.rectTransform.anchoredPosition = new Vector2(0, 8);
        Button(source, paper, "CancelButton", "Cancel", "Blue", 7, 205, 285, 320, 48, pause.CancelLeave, false);
        Button(source, paper, "LeaveButton", "Leave", "Red", 9, 555, 285, 320, 48, pause.Leave, false);

        var cover = Stretch(Rect("BlackCover", canvas, Vector2.zero, Vector2.zero)); cover.gameObject.AddComponent<Image>().color = Color.black;
        var group = cover.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0; group.blocksRaycasts = false;

        var so = new SerializedObject(pause);
        void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
        Set("cycle", Object.FindFirstObjectByType<DayNightCycle>()); Set("settings", settings); Set("panel", panel.gameObject); Set("column", column);
        Set("settingsWindow", settingsWindow.gameObject); Set("controlsWindow", controls.gameObject); Set("leaveWindow", leave.gameObject); Set("blackCover", group);
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false); controls.gameObject.SetActive(false); leave.gameObject.SetActive(false); settingsWindow.gameObject.SetActive(false);

        EditorSceneManager.CloseScene(menuScene, true);
        EditorSceneManager.MarkSceneDirty(scene);
        return "built, saved " + EditorSceneManager.SaveScene(scene);
    }

    // "Esc  Pause" as the fifth line of the controls list
    static void AddEscRow(Transform paper)
    {
        if (paper.Find("Key5")) return;
        foreach (var (name, text) in new[] { ("Key", "Esc"), ("Action", "Pause") })
        {
            for (int i = 1; i <= 4; i++) { var r = (RectTransform)paper.Find(name + i); r.anchoredPosition = new Vector2(r.anchoredPosition.x, 125 - (i - 1) * 82); }
            var row = Object.Instantiate(paper.Find(name + "4").GetComponent<TMP_Text>(), paper); row.name = name + "5"; row.text = text;
            row.rectTransform.anchoredPosition = new Vector2(row.rectTransform.anchoredPosition.x, 125 - 4 * 82);
        }
    }

    static Sprite Shade()
    {
        const string path = "Assets/Sprites/Menu/PauseShade.png"; AssetDatabase.ImportAsset(path);
        var i = (TextureImporter)AssetImporter.GetAtPath(path); i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single; i.mipmapEnabled = false;
        i.wrapMode = TextureWrapMode.Clamp; i.npotScale = TextureImporterNPOTScale.None; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // x, y = center, measured from the top left corner of the parent
    static RectTransform Place(RectTransform r, float x, float y, float w, float h)
    { r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = Middle; r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); r.localScale = Vector3.one; return r; }

    static RectTransform Clone(Transform source, Transform parent, string name, float x, float y, float w, float h)
    { var r = (RectTransform)Object.Instantiate(source, parent, false); r.name = name; r.gameObject.SetActive(true); return Place(r, x, y, w, h); }

    static RectTransform Window(Transform source, Transform canvas, string name)
    { var r = (RectTransform)Object.Instantiate(source, canvas, false); r.name = name; r.SetAsLastSibling(); return Stretch(r); }

    static void Button(Transform source, Transform parent, string name, string label, string color, int icon, float x, float y, float width, float size, UnityAction click, bool outline = true)
    {
        var r = Clone(source.Find("PlayButton"), parent, name, x, y, width, 128);
        r.GetComponent<Image>().sprite = Load($"Sliced/Big{color}Button_Regular_Sliced.png");
        var button = r.GetComponent<Button>(); var state = button.spriteState; state.pressedSprite = Load($"Sliced/Big{color}Button_Pressed_Sliced.png"); button.spriteState = state; Click(r, click);
        var text = r.Find("Label").GetComponent<TMP_Text>(); text.text = label; text.fontSize = size;
        var image = (RectTransform)r.Find("Icon"); image.GetComponent<Image>().sprite = Load($"UI Elements/Icons/Icon_{icon:00}.png");
        float w = text.GetPreferredValues(label).x, left = (width - 64 - 18 - w) / 2;      // icon and label are centered together
        image.anchoredPosition = new Vector2(left + 32, 8);
        text.rectTransform.sizeDelta = new Vector2(w + 8, 90); text.rectTransform.anchoredPosition = new Vector2(left + 82 + w / 2, 8);
    }

    static TMP_Text Label(Transform parent, TMP_Text source, string name, string value, float size, Color color, float x, float y, float w, float h)
    { var t = Object.Instantiate(source, parent); t.name = name; t.text = value; t.fontSize = size; t.color = color; t.raycastTarget = false; Place(t.rectTransform, x, y, w, h); return t; }

    static void Outline(TMP_Text source, float distance)
    {
        var s = source.rectTransform; var box = Rect(source.name + "Outline", s.parent, Vector2.zero, s.sizeDelta);
        box.anchorMin = s.anchorMin; box.anchorMax = s.anchorMax; box.pivot = s.pivot; box.anchoredPosition = s.anchoredPosition; box.SetSiblingIndex(s.GetSiblingIndex());
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
        {
            if (x == 0 && y == 0) continue;
            var c = Object.Instantiate(source, box); c.name = "Copy"; c.color = new Color32(0x2B, 0x10, 0x18, 255); c.raycastTarget = false;
            c.rectTransform.anchorMin = c.rectTransform.anchorMax = c.rectTransform.pivot = Middle; c.rectTransform.anchoredPosition = new Vector2(x, y) * distance;
        }
        var so = new SerializedObject(box.gameObject.AddComponent<TextOutline>()); so.FindProperty("source").objectReferenceValue = source; so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Click(Transform t, UnityAction action)
    { var b = t.GetComponent<Button>(); while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0); UnityEventTools.AddPersistentListener(b.onClick, action); }

    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    { var r = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchoredPosition = position; r.sizeDelta = size; return r; }
    static RectTransform Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; r.localScale = Vector3.one; return r; }
    static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(UI + path) ?? throw new System.Exception("missing " + path);
}
