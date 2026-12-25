using UnityEngine;
using UnityEngine.UI;

// The screen edges turn red little by little as the player loses health, and clear again when it comes back.
// When the health is low at night, a heartbeat is heard too.
public class LowHealthWarning : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private Image edges;
    [SerializeField, Range(0f, 1f)] private float lowHealth = 0.35f;    // the heartbeat starts here, part of the full health
    [SerializeField, Range(0f, 1f)] private float strongest = 0.5f;    // how red the edges are with no health left
    [SerializeField] private float curve = 2.6f;                        // higher: the first lost health shows less
    [SerializeField] private float fadeSpeed = 0.25f;                   // per second, so a hit never makes the edges jump

    private float shown;
    private float beatTime = 10f;     // since the last heartbeat

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        float health = Mathf.Clamp01((float)gm.currentHealth / gm.maxHealth);
        float target = gm.IsDead ? 0f : strongest * Mathf.Pow(1f - health, curve);
        shown = Mathf.MoveTowards(shown, target, fadeSpeed * Time.deltaTime);
        // menus stay clean
        SetAlpha(Time.timeScale == 0f ? 0f : shown);

        beatTime += Time.deltaTime;
        // nothing can hurt the player by day: no heartbeat then
        if (gm.IsDead || health > lowHealth || !cycle.IsNight || Time.timeScale == 0f) return;
        if (beatTime < Mathf.Lerp(1.15f, 0.7f, Mathf.InverseLerp(lowHealth, 0.1f, health))) return;
        beatTime = 0f;
        GameAudio.Play(a => a.heartbeat);
    }

    void SetAlpha(float alpha)
    {
        Color color = edges.color;
        color.a = alpha;
        edges.color = color;
        edges.enabled = alpha > 0.005f;
    }
}
