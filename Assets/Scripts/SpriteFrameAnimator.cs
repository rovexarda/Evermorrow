using UnityEngine;

// Lightweight looping sprite animation for decor (trees, bushes, sheep, rocks in water).
// Each object starts on a random frame so neighbours do not move in sync.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 8f;
    [SerializeField] private bool randomStart = true;

    private SpriteRenderer spriteRenderer;
    private float timeOffset;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (randomStart && frames != null && frames.Length > 0)
            timeOffset = Random.Range(0f, frames.Length / framesPerSecond);
    }

    void Update()
    {
        if (frames == null || frames.Length < 2 || framesPerSecond <= 0f) return;
        int index = (int)((Time.time + timeOffset) * framesPerSecond) % frames.Length;
        spriteRenderer.sprite = frames[index];
    }
}
