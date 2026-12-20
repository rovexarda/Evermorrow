using TMPro; using UnityEditor; using UnityEditor.Events; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Events; using UnityEngine.UI;

// Builds the death screen from the dusk menu's art. Safe to run again.
public static class DeathScreenBuilder
{
    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "in play mode";
        var canvas = GameObject.Find("Canvas").transform; var menu = canvas.Find("DuskMenu/DuskPanel/Window");
        var old = canvas.Find("DeathScreen"); if (old) Object.DestroyImmediate(old.gameObject);
        var root = Stretch(canvas, "DeathScreen"); var screen = root.gameObject.AddComponent<DeathScreen>();
        var panel = Stretch(root, "Panel");
        var cover = Stretch(panel, "Cover"); cover.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.06f, 0.88f);
        var group = cover.gameObject.AddComponent<CanvasGroup>();

        var ribbon = Copy(menu.Find("TitleRibbon"), panel, "Ribbon", new Vector2(0, 270)); ribbon.Find("Title").GetComponent<TMP_Text>().text = "You Died";
        var summary = Copy(menu.Find("Content/ResourcePanel"), panel, "Summary", new Vector2(0, -20)); summary.sizeDelta = new Vector2(760, 300);
        foreach (var n in new[] { "WoodRow", "GoldRow", "MeatRow" }) Object.DestroyImmediate(summary.Find(n).gameObject);
        var phase = summary.Find("Header").GetComponent<TMP_Text>(); phase.name = "PhaseText"; phase.text = "Night 1"; phase.fontSize = 96; phase.alignment = TextAlignmentOptions.Center;
        Place(phase.rectTransform, new Vector2(0, 50), new Vector2(680, 110));
        var skulls = Object.Instantiate(phase, summary); skulls.name = "SkullsText"; skulls.text = "Skulls defeated: 0"; skulls.fontSize = 64;
        Place(skulls.rectTransform, new Vector2(0, -50), new Vector2(680, 80));

        var button = Copy(menu.Find("StartNightButton"), panel, "TryAgainButton", new Vector2(0, -310)); Object.DestroyImmediate(button.Find("Arrow").gameObject);
        var label = button.GetComponentInChildren<TMP_Text>(); label.text = "Try Again"; label.alignment = TextAlignmentOptions.Center; label.rectTransform.anchoredPosition = new Vector2(0, label.rectTransform.anchoredPosition.y);
        var b = button.GetComponent<Button>(); while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0);
        UnityEventTools.AddPersistentListener(b.onClick, (UnityAction)screen.TryAgain);

        var skull = new SerializedObject(new SerializedObject(Object.FindFirstObjectByType<EnemySpawner>()).FindProperty("skullPrefab").objectReferenceValue);
        var so = new SerializedObject(screen);
        void Set(string n, Object o) { if (!o) throw new System.Exception("missing " + n); so.FindProperty(n).objectReferenceValue = o; }
        Set("gameManager", Object.FindFirstObjectByType<GameManager>()); Set("cycle", Object.FindFirstObjectByType<DayNightCycle>()); Set("deathEffect", skull.FindProperty("deathEffect").objectReferenceValue);
        Set("panel", panel.gameObject); Set("cover", group); Set("ribbon", ribbon); Set("summary", summary); Set("retryButton", button); Set("phaseText", phase); Set("skullsText", skulls);
        so.ApplyModifiedPropertiesWithoutUndo(); panel.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        return "built, saved=" + EditorSceneManager.SaveScene(root.gameObject.scene);
    }
    static RectTransform Stretch(Transform p, string n) { var g = new GameObject(n, typeof(RectTransform)); g.layer = p.gameObject.layer; var r = (RectTransform)g.transform; r.SetParent(p, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
    static RectTransform Copy(Transform src, Transform p, string n, Vector2 pos) { var r = (RectTransform)Object.Instantiate(src.gameObject, p).transform; r.name = n; r.gameObject.SetActive(true); Place(r, pos, r.sizeDelta); return r; }
    static void Place(RectTransform r, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = Vector2.one * 0.5f; r.anchoredPosition = pos; r.sizeDelta = size; }
}
