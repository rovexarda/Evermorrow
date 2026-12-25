using System;
using UnityEngine;
using UnityEngine.Rendering;

public class DayNightCycle : MonoBehaviour
{
    [SerializeField] private Volume nightVolume;
    [SerializeField] private GameObject[] nightOnly;   // e.g. Fireflies
    [SerializeField] private float dayLength = 180f;
    [SerializeField] private float nightLength = 120f;
    [SerializeField] private float transitionTime = 5f;
    [SerializeField] private float sunriseTime = 3.5f;   // the sun rises while the sunrise screen is open

    public bool IsNight { get; private set; }
    public float DayLength => dayLength + 20f * Perks.Rank(PerkId.EarlyBird);
    public int Day { get; private set; } = 1;
    public float TimeLeft { get; private set; }
    public float Passed => 1f - TimeLeft / (IsNight ? nightLength : DayLength);   // of this day or night, 0 to 1

    public event Action NightStarted;
    public event Action DayStarted;
    public event Action DayEnded;          // the dusk menu listens to this
    public bool WaitingForNight { get; private set; }

    public event Action NightEnded;        // the sunrise screen listens to this
    public bool WaitingForDay { get; private set; }

    void Start()
    {
        TimeLeft = DayLength;
        nightVolume.weight = 0f;
        SetNightObjects(false);
    }

    void Update()
    {
        if (WaitingForDay)
        {
            if (Time.timeScale != 0f) return;   // still dark until the sunrise screen opens
            nightVolume.weight = Mathf.MoveTowards(nightVolume.weight, 0f, Time.unscaledDeltaTime / sunriseTime);
            return;
        }

        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            if (IsNight) EndNight();
            else if (!WaitingForNight)
            {
                WaitingForNight = true;          // day is over, wait for the menu
                DayEnded?.Invoke();
            }
        }

        float target = IsNight ? 1f : 0f;
        nightVolume.weight = Mathf.MoveTowards(
            nightVolume.weight, target, Time.deltaTime / transitionTime);
    }

    // Called by the dusk menu's Start Night button
    public void BeginNight()
    {
        if (!WaitingForNight) return;
        WaitingForNight = false;
        SwitchPhase();
    }

    // The night is over: time ran out or every enemy is dead
    public void EndNight()
    {
        if (!enabled || !IsNight || WaitingForDay) return;   // disabled after the player died
        WaitingForDay = true;
        NightEnded?.Invoke();
    }

    // Called by the sunrise screen's Start Day button
    public void BeginDay()
    {
        if (WaitingForDay) SwitchPhase();
    }

    [ContextMenu("Skip Phase")]
    void SwitchPhase()
    {
        WaitingForNight = WaitingForDay = false;
        IsNight = !IsNight;
        TimeLeft = IsNight ? nightLength : DayLength;
        SetNightObjects(IsNight);

        if (IsNight) NightStarted?.Invoke();
        else { Day++; DayStarted?.Invoke(); }
    }

    void SetNightObjects(bool active)
    {
        foreach (var go in nightOnly)
            if (go != null) go.SetActive(active);
    }
}