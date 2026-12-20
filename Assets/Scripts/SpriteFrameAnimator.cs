using UnityEngine;

// Lightweight looping sprite animation for decor (trees, bushes, sheep, rocks in water).
// Each object starts on a random frame so neighbours do not move in sync.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 8f;
    [SerializeField] private bool randomStart = true;
    [SerializeField] private float pauseBetweenLoops = 0f; // seconds on the original sprite (gold glint)

    private SpriteRenderer spriteRenderer;
    private float timeOffset;
    private Sprite restSprite;
    private float pause;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        restSprite = spriteRenderer.sprite;
        pause = pauseBetweenLoops * Random.Range(0.7f, 1.3f);
        if (randomStart && frames != null && frames.Length > 0)
            timeOffset = Random.Range(0f, frames.Length / framesPerSecond + pause);
    }

    void Update()
    {
        if (frames == null || frames.Length < 2 || framesPerSecond <= 0f) return;
        float loopLength = frames.Length / framesPerSecond;
        float t = (Time.time + timeOffset) % (loopLength + pause);
        spriteRenderer.sprite = t < loopLength
            ? frames[Mathf.Min((int)(t * framesPerSecond), frames.Length - 1)]
            : restSprite;
    }
}
