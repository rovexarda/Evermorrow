using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Shown when the player dies: a short summary, a button that starts the game over and one back to the main menu
public class DeathScreen : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private GameObject deathEffect;          // dust cloud where the player falls

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private CanvasGroup cover;               // dark background
    [SerializeField] private RectTransform ribbon;
    [SerializeField] private RectTransform summary;
    [SerializeField] private RectTransform retryButton;
    [SerializeField] private RectTransform menuButton;
    [SerializeField] private string menuScene = "MainMenu";
    [SerializeField] private TMP_Text phaseText;              // "Night 2"
    [SerializeField] private TMP_Text skullsText;             // "Skulls defeated: 7"

    [Header("Timing")]
    [SerializeField] private float pauseBeforeScreen = 1.2f;  // time to see the player fall
    [SerializeField] private float frameTime = 0.1f;

    private static readonly float[] PopFrames = { 0.60f, 1.12f, 1.00f };
    private const int FadeSteps = 6;

    private bool isRestarting;

    void Start() => panel.SetActive(false);

    void OnEnable() => gameManager.PlayerDied += OnPlayerDied;
    void OnDisable() => gameManager.PlayerDied -= OnPlayerDied;

    void OnPlayerDied() => StartCoroutine(ShowScreen());

    IEnumerator ShowScreen()
    {
        cycle.enabled = false;      // the phase must not change any more
        HidePlayer();
        GameAudio.StopMusic();
        GameAudio.Play(a => a.gameOver);

        yield return new WaitForSecondsRealtime(pauseBeforeScreen);
        Time.timeScale = 0f;

        phaseText.text = Localization.T(cycle.IsNight ? "Night {0}" : "Day {0}", cycle.Day);
        skullsText.text = Localization.T("Enemies defeated: {0}", gameManager.EnemiesDefeated);

        ribbon.gameObject.SetActive(false);
        summary.gameObject.SetActive(false);
        retryButton.gameObject.SetActive(false);
        if (menuButton != null) menuButton.gameObject.SetActive(false);
        cover.alpha = 0f;
        panel.SetActive(true);

        for (int i = 1; i <= FadeSteps; i++)
        {
            cover.alpha = (float)i / FadeSteps;
            yield return new WaitForSecondsRealtime(frameTime);
        }
        yield return Pop(ribbon);
        yield return Pop(summary);
        yield return Pop(retryButton);
        if (menuButton != null) yield return Pop(menuButton);
    }

    void HidePlayer()
    {
        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        player.enabled = false;
        if (player.TryGetComponent(out WorkerActions actions)) actions.enabled = false;
        foreach (Renderer r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;

        if (deathEffect != null)
            Destroy(Instantiate(deathEffect, player.transform.position, Quaternion.identity), 2f);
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

    // Called by the Try Again button
    public void TryAgain()
    {
        if (isRestarting) return;
        isRestarting = true;
        StartCoroutine(Load(SceneManager.GetActiveScene().name));
    }

    // Called by the Main Menu button
    public void GoToMenu()
    {
        if (isRestarting) return;
        isRestarting = true;
        StartCoroutine(Load(menuScene));
    }

    IEnumerator Load(string scene)
    {
        GameAudio.Play(a => a.buttonClick);
        yield return new WaitForSecondsRealtime(0.15f);   // let the click be heard
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
