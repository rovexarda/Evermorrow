using System.Linq; using TMPro; using UnityEditor; using UnityEditor.Events; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.UI;

// Adds the Language row to the settings window of MainMenu.unity and the Turkish letters to both font assets. Safe to run again.
public static class LanguageBuilder
{
    public static string Go()
    {
        if (EditorApplication.isPlaying) return "STOP: in play mode";
        AssetDatabase.Refresh(); string log = "";
        foreach (var path in new[] { "Assets/Fonts/m5x7 Pixel.asset", "Assets/Fonts/Righteous SDF.asset" })
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); font.TryAddCharacters("çÇğĞıİöÖşŞüÜâ", out string missing); EditorUtility.SetDirty(font); log += font.name + " missing '" + missing + "' ";
            AssetDatabase.SaveAssetIfDirty(font);
        }
        var active = EditorSceneManager.GetActiveScene(); bool open = active.name == "MainMenu";
        var scene = open ? active : EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive);
        var canvas = scene.GetRootGameObjects().First(g => g.name == "Canvas").transform; var paper = canvas.Find("SettingsWindow/Paper");
        foreach (var n in new[] { "LanguageLabel", "LanguageButton" }) { var old = paper.Find(n); if (old) Object.DestroyImmediate(old.gameObject); }
        var volume = (RectTransform)paper.Find("VolumeLabel"); int at = volume.GetSiblingIndex();
        void Y(string n, float y) { var r = (RectTransform)paper.Find(n); r.anchoredPosition = new Vector2(r.anchoredPosition.x, y); }
        Y("VolumeLabel", 50); Y("VolumeText", 50); Y("VolumeSlider", 50);
        var label = (RectTransform)Object.Instantiate(volume, paper); label.name = "LanguageLabel"; label.anchoredPosition = new Vector2(volume.anchoredPosition.x, -60); label.GetComponent<TMP_Text>().text = "Language";
        var button = (RectTransform)Object.Instantiate(canvas.Find("QuitButton"), paper); button.name = "LanguageButton"; button.anchoredPosition = new Vector2(30, -60); button.sizeDelta = new Vector2(340, 128);
        Object.DestroyImmediate(button.Find("Icon").gameObject);
        var text = (RectTransform)button.Find("Label"); text.anchorMin = text.anchorMax = new Vector2(0.5f, 0.5f); text.anchoredPosition = new Vector2(0, 8); text.sizeDelta = new Vector2(260, 90); text.GetComponent<TMP_Text>().text = "English";
        var b = button.GetComponent<Button>(); for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(b.onClick, i);
        UnityEventTools.AddPersistentListener(b.onClick, canvas.GetComponent<SettingsMenu>().SwitchLanguage);
        label.SetSiblingIndex(at + 1); button.SetSiblingIndex(at + 2);
        EditorSceneManager.MarkSceneDirty(scene); log += "saved " + EditorSceneManager.SaveScene(scene); if (!open) EditorSceneManager.CloseScene(scene, true);
        return log;
    }
}
