using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum Language { English, Turkish, Japanese }

// The language of the on-screen texts. English texts are written in the scenes and scripts; the other languages are
// looked up in Resources/Localization/<Language>.txt. A text without a translation stays English.
// Texts written in a scene are translated when the scene loads; scripts pass theirs through T().
public static class Localization
{
    private const string LanguageKey = "Language";
    private const string Separator = " = ";

    // A text of the open scene, with its English original
    private class SceneLabel
    {
        public TMP_Text Text;
        public string English;
        public RectTransform Icon;   // button icon left of the text, moves aside for longer words
        public float IconX;
        public bool Translated;
    }

    private static readonly Dictionary<string, string> table = new Dictionary<string, string>();
    private static readonly List<SceneLabel> sceneLabels = new List<SceneLabel>();

    public static Language Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        Current = (Language)PlayerPrefs.GetInt(LanguageKey, 0);
        if (!Enum.IsDefined(typeof(Language), Current)) Current = Language.English;
        LoadTable();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // The text in the current language
    public static string T(string english) => table.TryGetValue(english, out string text) ? text : english;

    // The same for a text with numbers: T("Night {0}", 3)
    public static string T(string english, params object[] values) => string.Format(T(english), values);

    // The language after the current one, English again after the last
    public static Language Next => (Language)(((int)Current + 1) % Enum.GetValues(typeof(Language)).Length);

    // Changes the language and the texts of the open scene, and remembers the choice
    public static void SetLanguage(Language language)
    {
        Current = language;
        PlayerPrefs.SetInt(LanguageKey, (int)language);
        PlayerPrefs.Save();
        LoadTable();
        ShowSceneLabels();
    }

    static void LoadTable()
    {
        table.Clear();
        if (Current == Language.English) return;

        var file = Resources.Load<TextAsset>("Localization/" + Current);
        if (file == null)
        {
            Debug.LogError("No translation file for " + Current);
            return;
        }
        foreach (string raw in file.text.Split('\n'))
        {
            string line = raw.Trim();
            int cut = line.IndexOf(Separator, StringComparison.Ordinal);
            if (cut <= 0 || line[0] == '#') continue;
            table[line.Substring(0, cut).Replace("\\n", "\n")] = line.Substring(cut + Separator.Length).Replace("\\n", "\n");
        }
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) sceneLabels.Clear();
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                var icon = text.transform.parent != null ? text.transform.parent.Find("Icon") as RectTransform : null;
                sceneLabels.Add(new SceneLabel { Text = text, English = text.text, Icon = icon, IconX = icon != null ? icon.anchoredPosition.x : 0f });
            }
        if (Current != Language.English) ShowSceneLabels();
    }

    static void ShowSceneLabels()
    {
        foreach (SceneLabel label in sceneLabels)
        {
            if (label.Text == null) continue;
            string shown = T(label.English);
            // numbers and other texts a script writes are not in the table and stay as they are
            if (shown == label.English && !label.Translated) continue;
            label.Text.text = shown;
            label.Translated = true;

            if (label.Icon == null) continue;
            float wider = label.Text.GetPreferredValues(shown).x - label.Text.GetPreferredValues(label.English).x;
            label.Icon.anchoredPosition = new Vector2(label.IconX - wider / 2f, label.Icon.anchoredPosition.y);
        }
    }
}
