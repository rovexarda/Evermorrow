using TMPro;
using UnityEngine;
using UnityEngine.UI;

// In-game display: day and time left, resources; at night also energy and defeated enemies.
// Health has its own script (HealthBar).
public class GameHud : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private CanvasGroup[] hiddenAtDusk;   // would stick out behind the dusk menu

    [Header("Day and Time")]
    [SerializeField] private Image ribbon;
    [SerializeField] private Sprite dayRibbon;
    [SerializeField] private Sprite nightRibbon;
    [SerializeField] private TMP_Text phaseText;       // "Day 1  1:24"

    [Header("Resources")]
    [SerializeField] private TMP_Text woodText;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text meatText;

    [Header("Night Only")]
    [SerializeField] private GameObject energyBar;
    [SerializeField] private Image energyFill;
    [SerializeField] private TMP_Text energyText;
    [SerializeField] private GameObject skulls;
    [SerializeField] private TMP_Text skullsText;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private GameObject gnolls;        // from the first night with Gnolls on
    [SerializeField] private TMP_Text gnollsText;
    [SerializeField] private GameObject minotaurs;
    [SerializeField] private TMP_Text minotaursText;

    private int shownTime = -1;
    private bool shownNight;

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        // gone at once behind the dusk menu, fades for the sunrise screen
        foreach (CanvasGroup part in hiddenAtDusk)
            part.alpha = cycle.WaitingForNight ? 0f : Mathf.MoveTowards(part.alpha, cycle.WaitingForDay ? 0f : 1f, Time.unscaledDeltaTime * 4f);
        ShowPhase();
        ShowNumber(woodText, gm.woodCount);
        ShowNumber(goldText, gm.goldCount);
        ShowNumber(meatText, gm.meatCount);

        if (!cycle.IsNight) return;
        energyFill.fillAmount = gm.currentEnergy / gm.maxEnergy;
        ShowNumber(energyText, Mathf.FloorToInt(gm.currentEnergy));
        ShowNumber(skullsText, gm.skullsDefeated);
        ShowNumber(gnollsText, gm.gnollsDefeated);
        ShowNumber(minotaursText, gm.minotaursDefeated);
    }

    void ShowPhase()
    {
        int seconds = Mathf.Max(0, Mathf.CeilToInt(cycle.TimeLeft));
        if (seconds == shownTime && cycle.IsNight == shownNight) return;
        shownTime = seconds;
        shownNight = cycle.IsNight;

        ribbon.sprite = shownNight ? nightRibbon : dayRibbon;
        energyBar.SetActive(shownNight);
        skulls.SetActive(shownNight);
        gnolls.SetActive(shownNight && spawner.HasGnolls(cycle.Day));
        minotaurs.SetActive(shownNight && spawner.HasMinotaurs(cycle.Day));
        phaseText.text = Localization.T(shownNight ? "Night {0}" : "Day {0}", cycle.Day) + $"  {seconds / 60}:{seconds % 60:00}";
    }

    static void ShowNumber(TMP_Text label, int value)
    {
        string text = value.ToString();
        if (label.text != text) label.text = text;
    }
}
