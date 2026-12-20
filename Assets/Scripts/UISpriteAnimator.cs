using UnityEngine;
using UnityEngine.UI;

// Plays sprite frames on a UI Image.
// Uses real time, so it keeps moving while the game is paused (menus).
[RequireComponent(typeof(Image))]
public class UISpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 10f;

    private Image image;
    private float timer;
    private int index;

    void Awake()
    {
        image = GetComponent<Image>();
    }

    void OnEnable()
    {
        index = 0;
        timer = 0f;
        if (frames.Length > 0) image.sprite = frames[0];
    }

    void Update()
    {
        if (frames.Length == 0) return;

        timer += Time.unscaledDeltaTime;
        float frameTime = 1f / framesPerSecond;
        while (timer >= frameTime)
        {
            timer -= frameTime;
            index = (index + 1) % frames.Length;
            image.sprite = frames[index];
        }
    }
}
