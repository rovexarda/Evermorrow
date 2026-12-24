using System.Collections;
using TMPro;
using UnityEngine;

public class PhaseTitle : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private TMP_Text label;
    [SerializeField] private string nightText = "Night {0}";
    [SerializeField] private string dayText = "Day {0}";
    [SerializeField] private float startScale = 2f;
    [SerializeField] private float appearTime = 0.4f;
    [SerializeField] private float holdTime = 2f;
    [SerializeField] private float fadeTime = 0.8f;

    void Awake() => label.alpha = 0f;

    void OnEnable()
    {
        cycle.NightStarted += ShowNight;
        cycle.DayStarted += ShowDay;
    }

    void OnDisable()
    {
        cycle.NightStarted -= ShowNight;
        cycle.DayStarted -= ShowDay;
    }

    void ShowNight() => Show(Localization.T(nightText, cycle.Day));
    void ShowDay() => Show(Localization.T(dayText, cycle.Day));

    void Show(string message)
    {
        StopAllCoroutines();
        StartCoroutine(Play(message));
    }

    IEnumerator Play(string message)
    {
        label.text = message;

        for (float t = 0f; t < 1f; t += Time.deltaTime / appearTime)
        {
            float eased = 1f - Mathf.Pow(1f - t, 3f);   // fast start, soft landing
            label.alpha = eased;
            label.transform.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, eased);
            yield return null;
        }
        label.alpha = 1f;
        label.transform.localScale = Vector3.one;

        yield return new WaitForSeconds(holdTime);

        for (float t = 0f; t < 1f; t += Time.deltaTime / fadeTime)
        {
            label.alpha = 1f - t;
            yield return null;
        }
        label.alpha = 0f;
    }
}