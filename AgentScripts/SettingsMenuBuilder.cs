using TMPro; using UnityEditor; using UnityEditor.Events; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Events; using UnityEngine.UI;

// Builds the settings/sound buttons and the shared settings window (Canvas/SettingsWindow). Safe to run again;
// run PauseMenuBuilder afterwards, it uses the same window.
public static class SettingsMenuBuilder
{
    const string UI = "Assets/Sprites/UI Elements/UI Elements/";
    static Sprite S(string p) => AssetDatabase.LoadAssetAtPath<Sprite>(UI + p + ".png") ?? throw new System.Exception("missing " + p);

    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "in play mode";
        var root = GameObject.Find("Canvas").transform.Find("DuskMenu");
        var panel = root.Find("DuskPanel"); var content = panel.Find("Window/Content");
        foreach (var old in new[] { content.Find("SettingsButton"), content.Find("SoundButton"), panel.Find("SettingsWindow"), root.parent.Find("SettingsWindow") })
            if (old) Object.DestroyImmediate(old.gameObject);
        var menu = root.GetComponent<SettingsMenu>(); if (!menu) menu = root.gameObject.AddComponent<SettingsMenu>();
        var font = content.Find("Subtitle").GetComponent<TMP_Text>();
        var character = content.Find("CharacterPanel");
        var brown = character.Find("NameText").GetComponent<TMP_Text>().color;

        // round buttons under the resource panel
        RoundButton(content, "SettingsButton", new Vector2(226, 134), "Icons/Icon_10", menu.OpenSettings);
        var sound = RoundButton(content, "SoundButton", new Vector2(414, 134), "Icons/Icon_12", menu.ToggleSound);
        var mark = Img(sound, "MutedMark", S("Icons/Icon_09"), new Vector2(38, -26), Vector2.one * 64); mark.raycastTarget = false;

        // dark cover that also blocks clicks on the camp behind it
        var win = Rect(root.parent, "SettingsWindow"); win.anchorMin = Vector2.zero; win.anchorMax = Vector2.one; win.offsetMin = win.offsetMax = Vector2.zero;
        win.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);

        var src = character.GetComponent<Image>();
        var paper = Img(win, "Paper", src.sprite, new Vector2(0, -40), new Vector2(900, 580));
        paper.type = src.type; paper.pixelsPerUnitMultiplier = src.pixelsPerUnitMultiplier;
        Text(paper.transform, "Header", "Settings", font, 96, brown, new Vector2(0, 170), new Vector2(600, 110), TextAlignmentOptions.Center);
        Text(paper.transform, "VolumeLabel", "Volume", font, 64, brown, new Vector2(-270, -50), new Vector2(200, 80), TextAlignmentOptions.Left);
        var percent = Text(paper.transform, "VolumeText", "100%", font, 64, brown, new Vector2(300, -50), new Vector2(150, 80), TextAlignmentOptions.Right);

        // slider made from the health bar art
        var bar = (RectTransform)Object.Instantiate(character.Find("CampHealthBar").gameObject, paper.transform).transform;
        bar.name = "VolumeSlider"; Object.DestroyImmediate(bar.Find("HealthText").gameObject);
        bar.anchorMin = bar.anchorMax = bar.pivot = Vector2.one * 0.5f; bar.anchoredPosition = new Vector2(30, -50);
        var area = Rect(bar, "HandleArea"); area.anchorMin = area.anchorMax = area.pivot = new Vector2(0, 1); area.anchoredPosition = new Vector2(51, 0); area.sizeDelta = new Vector2(282, 64);
        // the slider stretches its fill to the parent, so the fill needs its own area
        var fillArea = Rect(bar, "FillArea"); fillArea.anchorMin = fillArea.anchorMax = fillArea.pivot = new Vector2(0, 1); fillArea.anchoredPosition = area.anchoredPosition; fillArea.sizeDelta = area.sizeDelta;
        var fill = (RectTransform)bar.Find("Fill"); fill.SetParent(fillArea, false); fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
        area.SetAsLastSibling();
        var handle = Img(area, "Handle", S("Buttons/TinyRoundBlueButton"), Vector2.zero, new Vector2(64, 0));
        var slider = bar.gameObject.AddComponent<Slider>();
        slider.fillRect = fill; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle; slider.value = 1;

        var close = Img(paper.transform, "CloseButton", S("Icons/Icon_09"), new Vector2(372, 212), Vector2.one * 96);
        var cb = close.gameObject.AddComponent<Button>(); UnityEventTools.AddPersistentListener(cb.onClick, (UnityAction)menu.CloseSettings);

        var so = new SerializedObject(menu);
        so.FindProperty("settingsWindow").objectReferenceValue = win.gameObject;
        so.FindProperty("volumeSlider").objectReferenceValue = slider;
        so.FindProperty("volumeText").objectReferenceValue = percent;
        so.FindProperty("mutedMark").objectReferenceValue = mark.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        mark.gameObject.SetActive(false); win.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        return "built, saved=" + EditorSceneManager.SaveScene(root.gameObject.scene);
    }

    static Transform RoundButton(Transform parent, string name, Vector2 pos, string icon, UnityAction click)
    {
        var img = Img(parent, name, S("Buttons/SmallBlueRoundButton_Regular"), pos, Vector2.one * 192);
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero; img.rectTransform.anchoredPosition = pos;
        var b = img.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.SpriteSwap;
        var st = b.spriteState; st.pressedSprite = S("Buttons/SmallBlueRoundButton_Pressed"); b.spriteState = st;
        UnityEventTools.AddPersistentListener(b.onClick, click);
        Img(img.transform, "Icon", S(icon), new Vector2(0, 6), Vector2.one * 80).raycastTarget = false;
        return img.transform;
    }
    static RectTransform Rect(Transform p, string n) { var g = new GameObject(n, typeof(RectTransform)); g.layer = p.gameObject.layer; g.transform.SetParent(p, false); return (RectTransform)g.transform; }
    static Image Img(Transform p, string n, Sprite s, Vector2 pos, Vector2 size) { var r = Rect(p, n); r.anchoredPosition = pos; r.sizeDelta = size; var i = r.gameObject.AddComponent<Image>(); i.sprite = s; return i; }
    static TMP_Text Text(Transform p, string n, string t, TMP_Text src, float size, Color c, Vector2 pos, Vector2 box, TextAlignmentOptions al)
    { var r = Rect(p, n); r.anchoredPosition = pos; r.sizeDelta = box; var x = r.gameObject.AddComponent<TextMeshProUGUI>(); x.font = src.font; x.text = t; x.fontSize = size; x.color = c; x.alignment = al; x.raycastTarget = false; return x; }
}
