using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Start menu: Play, Controls and Quit. The Settings and sound buttons use SettingsMenu.
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameScene = "SampleScene";
    [SerializeField] private GameObject controlsWindow;
    [SerializeField] private CanvasGroup blackCover;      // fades in and out, also blocks clicks
    [SerializeField] private float fadeTime = 0.6f;

    private bool loading;

    void Start()
    {
        Time.timeScale = 1f;
        controlsWindow.SetActive(false);
#if UNITY_WEBGL && !UNITY_EDITOR
        // A browser game cannot close itself, so the Quit button is hidden there
        var quit = GameObject.Find("QuitButton");
        if (quit != null) quit.SetActive(false);
#endif
        StartCoroutine(Fade(1f, 0f));
    }

    // Called by the Play button
    public void Play()
    {
        if (loading) return;
        loading = true;
        GameAudio.Play(a => a.buttonClick);
        GameAudio.StopMusic();
        StopAllCoroutines();
        StartCoroutine(LoadGame());
    }

    // Called by the Controls button
    public void OpenControls()
    {
        GameAudio.Play(a => a.buttonClick);
        controlsWindow.SetActive(true);
    }

    // Called by the close button of the controls window
    public void CloseControls()
    {
        GameAudio.Play(a => a.buttonClick);
        controlsWindow.SetActive(false);
    }

    // Called by the Quit button
    public void Quit()
    {
        GameAudio.Play(a => a.buttonClick);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator LoadGame()
    {
        yield return Fade(blackCover.alpha, 1f);
        SceneManager.LoadScene(gameScene);
    }

    IEnumerator Fade(float from, float to)
    {
        blackCover.blocksRaycasts = true;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            blackCover.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        blackCover.alpha = to;
        blackCover.blocksRaycasts = to > 0f;
    }
}
