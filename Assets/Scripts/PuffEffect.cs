using UnityEngine;

// Plays its frames once after a short delay, then hides.
// Several puffs under one parent make a cloud. Also plays while the game is frozen (a tower built at dusk).
[RequireComponent(typeof(SpriteRenderer))]
public class PuffEffect : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 12f;
    [SerializeField] private float delay = 0f;

    private SpriteRenderer spriteRenderer;
    private float startTime;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.enabled = false;
        startTime = Time.unscaledTime + delay;

        float duration = delay + frames.Length / framesPerSecond;
        Destroy(gameObject, duration + 0.1f);
    }

    void Update()
    {
        if (Time.unscaledTime < startTime) return;

        int index = (int)((Time.unscaledTime - startTime) * framesPerSecond);
        spriteRenderer.enabled = index < frames.Length;
        if (index < frames.Length) spriteRenderer.sprite = frames[index];
    }
}
