using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shown when the night is survived: the sun rises over the battlefield, a ribbon unfolds,
// the results count up and a button starts the next day.
public class SunriseScreen : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private CanvasGroup shade;          // dark top and bottom
    [SerializeField] private CanvasGroup sunlight;       // warm light from the top right
    [SerializeField] private RectTransform rays;
    [SerializeField] private RectTransform ribbon;
    [SerializeField] private TMP_Text title;             // "Night 1 Survived"
    [SerializeField] private RectTransform skulls;
    [SerializeField] private RectTransform skullIcon;
    [SerializeField] private TMP_Text skullsText;        // "12 defeated"
    [SerializeField] private RectTransform health;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthText;        // "62 health"
    [SerializeField] private RectTransform startButton;

    [Header("Timing")]
    [SerializeField] private float pauseBeforeScreen = 0.9f;   // time to see the last enemy fall
    [SerializeField] private float frameTime = 0.06f;
    [SerializeField] private float letterDelay = 0.035f;
    [SerializeField] private float countTime = 0.6f;

    private static readonly float[] RibbonWidths = { 0.42f, 0.42f, 0.75f, 1.08f, 0.97f, 1.00f };
    private static readonly float[] RibbonHeights = { 420f, -24f, 0f, 0f, 0f, 0f };   // above its place
    private static readonly float[] PopFrames = { 0.60f, 1.14f, 0.96f, 1.00f };
    private const float LetterTime = 0.28f;
    private const float LetterDrop = 90f;

    private Vector2 ribbonSize;
    private Vector2 ribbonPlace;
    private TMP_Text[] titleTexts;      // the title and the copies of its outline
    private int skullsBefore;           // kills before this night
    private bool isReady;

    void Awake()
    {
        ribbonSize = ribbon.sizeDelta;
        ribbonPlace = ribbon.anchoredPosition;
        titleTexts = ribbon.GetComponentsInChildren<TMP_Text>(true);
    }

    void Start() => panel.SetActive(false);

    void OnEnable()
    {
        cycle.NightStarted += OnNightStarted;
        cycle.NightEnded += OnNightEnded;
    }

    void OnDisable()
    {
        cycle.NightStarted -= OnNightStarted;
        cycle.NightEnded -= OnNightEnded;
    }

    void OnNightStarted() => skullsBefore = GameManager.Instance.skullsDefeated;
    void OnNightEnded() => StartCoroutine(Show());

    // Called by the Start Day button
    public void StartDay()
    {
        if (!isReady) return;
        isReady = false;
        GameAudio.Play(a => a.buttonClick);
        StopAllCoroutines();
        StartCoroutine(Hide());
    }

    IEnumerator Show()
    {
        yield return new WaitForSecondsRealtime(pauseBeforeScreen);
        Time.timeScale = 0f;

        GameManager gm = GameManager.Instance;
        int defeated = gm.skullsDefeated - skullsBefore;
        string message = $"Night {cycle.Day} Survived";
        foreach (TMP_Text text in titleTexts) { text.text = message; text.enabled = false; }

        skulls.gameObject.SetActive(false);
        health.gameObject.SetActive(false);
        startButton.gameObject.SetActive(false);
        MoveRibbon(0);
        shade.alpha = sunlight.alpha = 0f;
        panel.SetActive(true);
        GameAudio.Play(a => a.dayStart);
        StartCoroutine(ShineSunlight());

        // 1. the ribbon falls in rolled up and unfolds
        yield return Tween(0.35f, t => shade.alpha = t);
        for (int i = 0; i < RibbonWidths.Length; i++)
        {
            MoveRibbon(i);
            yield return new WaitForSecondsRealtime(frameTime);
        }

        // 2. the letters drop onto it one by one
        foreach (TMP_Text text in titleTexts) text.enabled = true;
        float titleTime = message.Length * letterDelay + LetterTime;
        yield return Tween(titleTime, t => DropLetters(t * titleTime));

        // 3. the results count up
        ShowSkulls(0);
        yield return Pop(skulls);
        int shown = 0;
        yield return Tween(defeated > 0 ? countTime : 0f, t =>
        {
            int now = Mathf.RoundToInt(defeated * t);
            if (now != shown) GameAudio.Play(a => a.pick);
            shown = now;
            ShowSkulls(now);
            skullIcon.localScale = Vector3.one * (1f + 0.14f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4f)));
        });

        ShowHealth(0f);
        yield return Pop(health);
        yield return Tween(countTime, t => ShowHealth(gm.currentHealth * EaseOut(t)));

        // 4. the button pops in and keeps breathing
        isReady = true;
        yield return Pop(startButton);
        for (float time = 0f; ; time += Time.unscaledDeltaTime)
        {
            startButton.localScale = Vector3.one * (1f + 0.02f * (1f - Mathf.Cos(time * 3.5f)));
            ribbon.anchoredPosition = ribbonPlace + Vector2.up * Mathf.Round(Mathf.Sin(time * 2f)) * 4f;
            yield return null;
        }
    }

    IEnumerator Hide()
    {
        startButton.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(frameTime);
        skulls.gameObject.SetActive(false);
        health.gameObject.SetActive(false);

        float light = sunlight.alpha;
        yield return Tween(0.3f, t =>
        {
            ribbon.anchoredPosition = ribbonPlace + Vector2.up * (t * t * 420f);
            shade.alpha = 1f - t;
            sunlight.alpha = light * (1f - t);
        });

        panel.SetActive(false);
        Time.timeScale = 1f;
        cycle.BeginDay();
    }

    // The light grows slowly, then the rays keep swaying
    IEnumerator ShineSunlight()
    {
        for (float time = 0f; ; time += Time.unscaledDeltaTime)
        {
            float grown = EaseOut(Mathf.Clamp01(time / 2.2f));
            sunlight.alpha = grown * (0.92f + 0.08f * Mathf.Sin(time * 1.6f));
            rays.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-16f, 0f, grown) + 2f * Mathf.Sin(time * 0.7f));
            yield return null;
        }
    }

    void MoveRibbon(int frame)
    {
        ribbon.sizeDelta = new Vector2(Mathf.Round(ribbonSize.x * RibbonWidths[frame] / 4f) * 4f, ribbonSize.y);
        ribbon.anchoredPosition = ribbonPlace + Vector2.up * RibbonHeights[frame];
    }

    // Moves the corners of every letter: hidden before its turn, then it falls and bounces into place
    void DropLetters(float time)
    {
        foreach (TMP_Text text in titleTexts)
        {
            text.ForceMeshUpdate();
            TMP_TextInfo info = text.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                if (!letter.isVisible) continue;

                float t = Mathf.Clamp01((time - i * letterDelay) / LetterTime);
                Vector3[] corners = info.meshInfo[letter.materialReferenceIndex].vertices;
                for (int k = 0; k < 4; k++)
                {
                    int corner = letter.vertexIndex + k;
                    corners[corner] = t <= 0f ? Vector3.zero : corners[corner] + Vector3.up * (LetterDrop * (1f - EaseOutBack(t)));
                }
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }
    }

    void ShowSkulls(int count) => skullsText.text = count + " defeated";

    void ShowHealth(float value)
    {
        healthFill.fillAmount = value / GameManager.Instance.maxHealth;
        healthText.text = Mathf.RoundToInt(value) + " health";
    }

    IEnumerator Pop(RectTransform part)
    {
        part.gameObject.SetActive(true);
        foreach (float size in PopFrames)
        {
            part.localScale = Vector3.one * size;
            yield return new WaitForSecondsRealtime(frameTime);
        }
    }

    // Runs step with 0..1 over the given time, also while the game is frozen
    static IEnumerator Tween(float time, Action<float> step)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            step(t / time);
            yield return null;
        }
        step(1f);
    }

    static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

    static float EaseOutBack(float t)      // goes a little too far, then comes back
    {
        t -= 1f;
        return 1f + 2.7f * t * t * t + 1.7f * t * t;
    }
}
