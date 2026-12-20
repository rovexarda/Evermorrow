using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Opened with Esc: freezes the game and slides a column of buttons in from the left.
// Esc also closes the window on top (settings, controls, "Leave Run?").
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private SettingsMenu settings;
    [SerializeField] private string menuScene = "MainMenu";

    [Header("UI")]
    [SerializeField] private GameObject panel;               // dark shade and the column
    [SerializeField] private RectTransform column;
    [SerializeField] private GameObject settingsWindow;
    [SerializeField] private GameObject controlsWindow;
    [SerializeField] private GameObject leaveWindow;
    [SerializeField] private CanvasGroup blackCover;

    [Header("Timing")]
    [SerializeField] private float frameTime = 0.06f;
    [SerializeField] private float fadeTime = 0.4f;

    private static readonly float[] OpenFrames = { -460f, -28f, 14f, 0f };   // x of the column
    private static readonly float[] CloseFrames = { -28f, -460f };

    private bool isPaused;
    private bool isLeaving;

    void Start()
    {
        panel.SetActive(false);
        controlsWindow.SetActive(false);
        leaveWindow.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) OnEscape();
    }

    void OnEscape()
    {
        if (isLeaving) return;

        if (settingsWindow.activeSelf) settings.CloseSettings();
        else if (controlsWindow.activeSelf) CloseControls();
        else if (leaveWindow.activeSelf) CancelLeave();
        else if (isPaused) Resume();
        else if (CanPause()) Pause();
    }

    // Not while the dusk menu or the sunrise screen is open, or after the player died
    bool CanPause() => !cycle.WaitingForNight && !cycle.WaitingForDay && GameManager.Instance != null && !GameManager.Instance.IsDead;

    void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;
        GameAudio.Play(a => a.buttonClick);
        panel.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Slide(OpenFrames));
    }

    // Called by the Resume button
    public void Resume()
    {
        if (!isPaused || isLeaving) return;
        isPaused = false;
        GameAudio.Play(a => a.buttonClick);
        StopAllCoroutines();
        StartCoroutine(Close());
    }

    // Called by the Controls button
    public void OpenControls() => Show(controlsWindow, true);

    // Called by the close button of the controls window
    public void CloseControls() => Show(controlsWindow, false);

    // Called by the Main Menu button: leaving loses the run, so ask first
    public void AskLeave() => Show(leaveWindow, true);

    // Called by the Cancel button
    public void CancelLeave() => Show(leaveWindow, false);

    // Called by the Leave button
    public void Leave()
    {
        if (isLeaving) return;
        isLeaving = true;
        GameAudio.Play(a => a.buttonClick);
        GameAudio.StopMusic();
        StopAllCoroutines();
        StartCoroutine(LoadMenu());
    }

    void Show(GameObject window, bool show)
    {
        if (isLeaving) return;
        GameAudio.Play(a => a.buttonClick);
        window.SetActive(show);
    }

    IEnumerator Slide(float[] frames)
    {
        foreach (float x in frames)
        {
            column.anchoredPosition = new Vector2(x, column.anchoredPosition.y);
            yield return new WaitForSecondsRealtime(frameTime);
        }
    }

    IEnumerator Close()
    {
        yield return Slide(CloseFrames);
        panel.SetActive(false);
        Time.timeScale = 1f;
    }

    IEnumerator LoadMenu()
    {
        blackCover.blocksRaycasts = true;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            blackCover.alpha = t / fadeTime;
            yield return null;
        }
        blackCover.alpha = 1f;
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }
}
