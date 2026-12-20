using UnityEngine;

// Briefly slows the whole game down when a hit lands
public class HitStop : MonoBehaviour
{
    public static HitStop Instance;

    private const float SlowScale = 0.05f;   // not 0: that means "menu open"
    private float endTime;
    private bool isStopping;

    void Awake()
    {
        Instance = this;
    }

    public void Play(float duration)
    {
        if (Time.timeScale == 0f) return;    // a menu is open

        endTime = Mathf.Max(endTime, Time.unscaledTime + duration);
        Time.timeScale = SlowScale;
        isStopping = true;
    }

    void Update()
    {
        if (!isStopping || Time.unscaledTime < endTime) return;

        isStopping = false;
        if (Time.timeScale != 0f) Time.timeScale = 1f;   // keep the menu pause
    }
}