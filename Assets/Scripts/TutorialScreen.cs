using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows the hand-drawn day sheet when the first day starts and the night sheet when the first night starts.
// Each sheet is shown once per game session, so a retry after death does not show it again.
// This object stays active; the sheet is built under its "View" child while it is open.
public class TutorialScreen : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite daySheet;
    [SerializeField] private Sprite nightSheet;
    [SerializeField] private float delayAtStart = 0.6f;    // let the scene show first
    [SerializeField] private float minimumShowTime = 0.6f; // so a held key does not skip it at once

    private static bool daySeen, nightSeen;
    private RectTransform view;

    // Text next to the numbered circles, in the sheet's own pixels (1920x1080, top-left origin)
    struct Note
    {
        public float X, Y, Width; public string Text;
        public Note(float x, float y, float width, string text) { X = x; Y = y; Width = width; Text = text; }
    }

    static readonly Note[] DayNotes =
    {
        new Note(165, 157, 760, "Move the worker with WASD"),
        new Note(1085, 157, 760, "Stand next to a tree or a gold rock and hold SPACE to chop wood and mine gold"),
        new Note(165, 645, 760, "Left click a sheep to hit it. It drops meat"),
        new Note(1085, 645, 760, "When the sun sets, the camp opens: meat heals you, gold buys archer towers"),
    };

    static readonly Note[] NightNotes =
    {
        new Note(162, 150, 460, "Move the warrior with WASD"),
        new Note(780, 150, 470, "Left click to swing your sword. Keep clicking for a combo"),
        new Note(1404, 150, 450, "Hold right click to raise your shield and block"),
        new Note(162, 630, 770, "Enemies come out of the dark. Your archer towers shoot them"),
        new Note(1088, 630, 770, "Survive until sunrise. Enemies give XP, and every level up lets you pick a power card"),
    };

    static readonly Color Ink = new Color32(78, 46, 24, 255);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { daySeen = nightSeen = false; IsOpen = false; }

    void Awake()
    {
        view = (RectTransform)transform.Find("View");
        view.gameObject.SetActive(false);
    }

    void OnEnable() => cycle.NightStarted += OnNightStarted;
    void OnDisable() => cycle.NightStarted -= OnNightStarted;

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(delayAtStart);
        if (daySeen || IsOpen || Time.timeScale == 0f) yield break;
        daySeen = true;
        yield return Show(daySheet, DayNotes, "Day: gather");
    }

    void OnNightStarted()
    {
        if (nightSeen || IsOpen) return;
        nightSeen = true;
        StartCoroutine(Show(nightSheet, NightNotes, "Night: fight"));
    }

    IEnumerator Show(Sprite sheet, Note[] notes, string title)
    {
        IsOpen = true;
        Time.timeScale = 0f;
        foreach (Transform child in view) Destroy(child.gameObject);
        RectTransform paper = Build(sheet, notes, title, out TMP_Text hint);
        view.gameObject.SetActive(true);
        GameAudio.Play(a => a.pick);

        // the sheet pops in, then waits for any key or click
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            paper.localScale = Vector3.one * Mathf.Lerp(0.78f, 0.88f, t / 0.25f);
            yield return null;
        }
        paper.localScale = Vector3.one * 0.88f;

        for (float shown = 0.25f; shown < minimumShowTime || !Input.anyKeyDown; shown += Time.unscaledDeltaTime)
        {
            hint.alpha = shown < minimumShowTime ? 0f : 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(shown * 3f));
            yield return null;
        }

        GameAudio.Play(a => a.buttonClick);
        view.gameObject.SetActive(false);
        yield return null;          // one frame later, so the closing key does not also attack or pause
        Time.timeScale = 1f;
        IsOpen = false;
    }

    RectTransform Build(Sprite sheet, Note[] notes, string title, out TMP_Text hint)
    {
        var shade = Box("Shade", view, Vector2.zero, Vector2.zero, null, new Color(0f, 0f, 0f, 0.75f));
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.GetComponent<Image>().raycastTarget = true;   // clicks do not reach the game or other menus

        var paper = Box("Sheet", view, new Vector2(0, 25), new Vector2(1920, 1080), sheet, Color.white);
        Label("Title", paper, new Vector2(0, 540 - 62), new Vector2(480, 70), Localization.T(title), 60, Ink, TextAlignmentOptions.Center);
        for (int i = 0; i < notes.Length; i++)
        {
            Note n = notes[i];
            var label = Label("Note" + (i + 1), paper, new Vector2(n.X - 960 + n.Width / 2f, 540 - n.Y), new Vector2(n.Width, 110),
                              Localization.T(n.Text), 46, Ink, TextAlignmentOptions.Left);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = true;
            label.fontSizeMin = 30;
            label.fontSizeMax = 46;
        }

        hint = Label("Hint", view, new Vector2(0, -505), new Vector2(1200, 60), Localization.T("Press any key or click to continue"), 44, Color.white, TextAlignmentOptions.Center);
        hint.alpha = 0f;
        return paper;
    }

    RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        if (sprite != null || color.a > 0f)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
        }
        return rect;
    }

    TMP_Text Label(string name, Transform parent, Vector2 position, Vector2 size, string text, float fontSize, Color color, TextAlignmentOptions alignment)
    {
        var rect = Box(name, parent, position, size, null, Color.clear);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }
}
