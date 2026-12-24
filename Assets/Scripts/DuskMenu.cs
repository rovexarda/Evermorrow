using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Opens when the day ends, freezes the game, and starts the night on button press
public class DuskMenu : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text subtitle;                            // "End of Day 1"
    [SerializeField] private Vector2 screenMargin = new Vector2(16f, 16f); // gap between table and screen edge

    [Header("Resources")]
    [SerializeField] private TMP_Text woodText;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text meatText;

    [Header("Heal")]
    [SerializeField] private int healMeatCost = 5;     // meat spent per heal
    [SerializeField] private int healAmount = 10;      // health gained per heal
    [SerializeField] private Button healButton;
    [SerializeField] private TMP_Text healCostText;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthText;

    [Header("Animation")]
    [SerializeField] private RectTransform window;
    [SerializeField] private RectTransform ribbon;
    [SerializeField] private GameObject content;
    [SerializeField] private RectTransform startButton;
    [SerializeField] private float frameTime = 0.1f;   // 10 frames per second, like the asset pack

    // Each entry is one animation frame, as a fraction of the full size
    private static readonly Vector2[] OpenFrames =
    {
        new Vector2(0.50f, 0.60f),   // small
        new Vector2(0.48f, 0.58f),   // tiny squash before the jump
        new Vector2(0.87f, 0.88f),   // big jump
        new Vector2(1.04f, 1.05f),   // a bit too big
        new Vector2(1.00f, 1.00f),   // settle
    };
    private static readonly float[] RibbonFrames = { 0.75f, 1.08f, 1.00f };   // width only
    private static readonly float[] ButtonFrames = { 0.60f, 1.12f, 1.00f };   // scale
    private static readonly Vector2[] CloseFrames =
    {
        new Vector2(1.03f, 1.03f),   // puff up
        new Vector2(0.93f, 0.90f),
        new Vector2(0.48f, 0.58f),   // shrink away
    };

    private Vector2 fullSize;
    private Vector2 ribbonSize;

    void Awake()
    {
        ribbonSize = ribbon.sizeDelta;   // remember the size set in the editor
    }

    void Start()
    {
        Time.timeScale = 1f;     // safety: time scale survives scene reloads
        panel.SetActive(false);
    }

    void OnEnable() => cycle.DayEnded += Open;
    void OnDisable() => cycle.DayEnded -= Open;

    void Open()
    {
        panel.SetActive(true);
        Time.timeScale = 0f;     // freeze everything except the UI

        // the table fills the whole screen, whatever the resolution
        fullSize = ((RectTransform)window.parent).rect.size - screenMargin * 2f;
        subtitle.text = Localization.T("End of Day {0}", cycle.Day);

        RefreshCamp();

        StopAllCoroutines();
        StartCoroutine(PlayOpen());
    }

    // Called by the shop: the camp is hidden while a tower is placed on the map
    public void ShowCamp(bool show)
    {
        panel.SetActive(show);
        if (show) RefreshCamp();
    }

    // Called by the Heal button: spend meat, get health back
    public void Heal()
    {
        var gm = GameManager.Instance;
        if (gm == null || !CanHeal(gm)) return;

        GameAudio.Play(a => a.heal);
        gm.meatCount -= healMeatCost;
        gm.currentHealth = Mathf.Min(gm.currentHealth + HealAmount, gm.maxHealth);
        RefreshCamp();
    }

    int HealAmount => Perks.Has(PerkId.HeartyMeal) ? healAmount * 2 : healAmount;   // Hearty Meal perk

    bool CanHeal(GameManager gm) => gm.meatCount >= healMeatCost && gm.currentHealth < gm.maxHealth;

    // Writes the current numbers into the camp screen
    void RefreshCamp()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        woodText.text = gm.woodCount.ToString();
        goldText.text = gm.goldCount.ToString();
        meatText.text = gm.meatCount.ToString();

        healthFill.fillAmount = (float)gm.currentHealth / gm.maxHealth;
        healthText.text = $"{gm.currentHealth}/{gm.maxHealth}";

        healCostText.text = Localization.T("{0}  >  +{1} HP", healMeatCost, HealAmount);   // e.g. "5  >  +10 HP"
        healButton.interactable = CanHeal(gm);                        // grey when no meat or full health
    }

    public void StartNight()
    {
        GameAudio.Play(a => a.buttonClick);
        StopAllCoroutines();
        StartCoroutine(PlayClose());
    }

    IEnumerator PlayOpen()
    {
        ShowParts(false);

        // 1. the wooden table pops open
        foreach (Vector2 f in OpenFrames)
        {
            window.sizeDelta = Snap(Vector2.Scale(fullSize, f));
            yield return new WaitForSecondsRealtime(frameTime);
        }

        // 2. paper and ribbon appear, the ribbon stretches out
        content.SetActive(true);
        ribbon.gameObject.SetActive(true);
        foreach (float f in RibbonFrames)
        {
            ribbon.sizeDelta = Snap(new Vector2(ribbonSize.x * f, ribbonSize.y));
            yield return new WaitForSecondsRealtime(frameTime);
        }

        // 3. the button pops in
        startButton.gameObject.SetActive(true);
        foreach (float f in ButtonFrames)
        {
            startButton.localScale = Vector3.one * f;
            yield return new WaitForSecondsRealtime(frameTime);
        }
    }

    IEnumerator PlayClose()
    {
        ShowParts(false);
        foreach (Vector2 f in CloseFrames)
        {
            window.sizeDelta = Snap(Vector2.Scale(fullSize, f));
            yield return new WaitForSecondsRealtime(frameTime);
        }

        // put everything back for the next evening
        window.sizeDelta = fullSize;
        ribbon.sizeDelta = ribbonSize;
        startButton.localScale = Vector3.one;
        ShowParts(true);

        panel.SetActive(false);
        Time.timeScale = 1f;
        cycle.BeginNight();
    }

    void ShowParts(bool show)
    {
        content.SetActive(show);
        ribbon.gameObject.SetActive(show);
        startButton.gameObject.SetActive(show);
    }

    // Round to whole 4-pixel steps so the pixel art stays crisp
    static Vector2 Snap(Vector2 v) =>
        new Vector2(Mathf.Round(v.x / 4f) * 4f, Mathf.Round(v.y / 4f) * 4f);
}
