using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sound on/off button and the small settings window with the volume and the damage numbers. The main menu's window also has the language button. Choices are remembered between sessions.
public class SettingsMenu : MonoBehaviour
{
    private const string VolumeKey = "MasterVolume";
    private const string MutedKey = "Muted";

    [SerializeField] private GameObject settingsWindow;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeText;     // "80%"
    [SerializeField] private TMP_Text damageNumbersText;   // "On" or "Off"
    [SerializeField] private GameObject mutedMark;    // red cross on the sound button

    private float volume;
    private bool muted;

    void Awake()
    {
        volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;

        settingsWindow.SetActive(false);
        volumeSlider.SetValueWithoutNotify(volume);
        volumeSlider.onValueChanged.AddListener(SetVolume);
        Apply();
    }

    // Called by the Sound button
    public void ToggleSound()
    {
        muted = !muted;
        if (!muted && volume <= 0f) volume = 1f;   // turning sound on must be audible
        Apply();
        GameAudio.Play(a => a.buttonClick);
    }

    // Called by the Settings button
    public void OpenSettings()
    {
        GameAudio.Play(a => a.buttonClick);
        settingsWindow.SetActive(true);
        Apply();
    }

    // Called by the close button of the settings window
    public void CloseSettings()
    {
        GameAudio.Play(a => a.buttonClick);
        settingsWindow.SetActive(false);
        PlayerPrefs.Save();
    }

    // Called by the Language button of the main menu
    public void SwitchLanguage()
    {
        GameAudio.Play(a => a.buttonClick);
        Localization.SetLanguage(Localization.Next);
        Apply();   // the percent sign changes sides
    }

    // Called by the Damage Numbers button
    public void ToggleDamageNumbers()
    {
        GameAudio.Play(a => a.buttonClick);
        DamageNumber.Enabled = !DamageNumber.Enabled;
        Apply();
    }

    void SetVolume(float value)
    {
        volume = Mathf.Round(value * 100f) / 100f; // whole percents, so "0%" is really silent
        muted = volume <= 0f;                      // moving the slider also unmutes
        Apply();
    }

    // Sends the current choices to the game, the UI and the saved settings
    void Apply()
    {
        AudioListener.volume = muted ? 0f : volume;

        volumeSlider.SetValueWithoutNotify(volume);
        volumeText.text = Localization.T("{0}%", Mathf.RoundToInt(volume * 100f));
        mutedMark.SetActive(muted);
        if (damageNumbersText != null) damageNumbersText.text = Localization.T(DamageNumber.Enabled ? "On" : "Off");

        PlayerPrefs.SetFloat(VolumeKey, volume);
        PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
    }
}
