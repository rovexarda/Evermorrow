using UnityEngine;

// The key above something the player can use. It jumps up from below when shown and drops down again when hidden.
[RequireComponent(typeof(SpriteRenderer))]
public class KeyPrompt : MonoBehaviour
{
    [SerializeField] private float drop = 0.65f;        // how far below its place it starts and ends
    [SerializeField] private float riseTime = 0.34f;
    [SerializeField] private float fallTime = 0.22f;

    public bool Shown { get; private set; }

    private SpriteRenderer look;
    private Vector3 place;
    private float amount;      // 0 = gone, 1 = in its place, a bit more while it jumps
    private float from;
    private float clock = 10f;

    void Awake()
    {
        look = GetComponent<SpriteRenderer>();
        place = transform.localPosition;
        Apply();
    }

    public void Show(bool show)
    {
        if (show == Shown) return;
        Shown = show;
        from = amount;   // turning around halfway starts from where it is
        clock = 0f;
    }

    void Update()
    {
        clock += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(clock / (Shown ? riseTime : fallTime));
        amount = Mathf.LerpUnclamped(from, Shown ? 1f : 0f, Shown ? JumpOut(t) : t * t);
        Apply();
    }

    void Apply()
    {
        look.enabled = amount > 0.01f;
        transform.localPosition = place + Vector3.up * ((amount - 1f) * drop);
        transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, amount);
        look.color = new Color(1f, 1f, 1f, Mathf.Clamp01(amount * 1.6f));
    }

    // Goes past the end and settles back
    static float JumpOut(float t)
    {
        const float over = 2.2f;
        t -= 1f;
        return 1f + t * t * ((over + 1f) * t + over);
    }
}
