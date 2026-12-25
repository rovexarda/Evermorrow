using System;
using UnityEngine;
using Random = UnityEngine.Random;

// The fox trader standing around: breathes, blinks, twitches an ear and now and then plays with the coin or the purse.
// Every clip starts and ends in the same pose, so a new one may begin whenever the last one is over.
// A key appears above it when the player is near; pressing it opens the shop.
[RequireComponent(typeof(SpriteRenderer))]
public class FoxTrader : MonoBehaviour
{
    [Serializable]
    public class Clip
    {
        public Sprite[] frames;
        public float[] seconds;   // how long each frame stays
    }

    [SerializeField] private Clip idle, blink, ear, coin, purse;
    [SerializeField] private Vector2 blinkPause = new Vector2(3f, 5f);
    [SerializeField] private Vector2 earPause = new Vector2(8f, 15f);
    [SerializeField] private Vector2 actionPause = new Vector2(5f, 9f);   // plus the rest of the breath: 5 to 10 seconds

    [Header("Talking")]
    [SerializeField] private KeyPrompt prompt;
    [SerializeField] private KeyCode talkKey = KeyCode.E;
    [SerializeField] private float talkRange = 1.8f;

    public bool Talking { get; set; }                  // the shop is open: keeps moving while the game is frozen
    public Sprite Look => spriteRenderer.sprite;

    private SpriteRenderer spriteRenderer;
    private float now;
    private Clip current;
    private int frame;
    private float clock;
    private float nextBlink, nextEar, nextAction;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        nextBlink = After(blinkPause);
        nextEar = After(earPause);
        nextAction = After(actionPause);
        Play(idle);
    }

    void Update()
    {
        UpdatePrompt();
        float passed = Talking ? Time.unscaledDeltaTime : Time.deltaTime;
        now += passed;
        clock += passed;
        while (clock >= current.seconds[frame])
        {
            clock -= current.seconds[frame];
            if (++frame == current.frames.Length) Play(Choose());
            else spriteRenderer.sprite = current.frames[frame];
        }
    }

    void UpdatePrompt()
    {
        var player = PlayerController.Instance;
        if (player == null) return;
        // a little farther to leave than to arrive, so the key does not flicker at the border
        float range = prompt.Shown ? talkRange + 0.3f : talkRange;
        prompt.Show(!Talking && Vector2.Distance(player.transform.position, transform.position) <= range);

        bool free = Time.timeScale != 0f && player.CanMove && !player.CanFight;   // not while chopping, only the worker
        if (prompt.Shown && free && Input.GetKeyDown(talkKey)) FoxShop.Instance.Open(this);
    }

    Clip Choose()
    {
        if (current == coin || current == purse) nextAction = After(actionPause);
        if (now >= nextAction) return Random.value < 0.5f ? coin : purse;
        if (now >= nextBlink) { nextBlink = After(blinkPause); return blink; }
        if (now >= nextEar) { nextEar = After(earPause); return ear; }
        return idle;
    }

    void Play(Clip clip)
    {
        current = clip;
        frame = 0;
        spriteRenderer.sprite = clip.frames[0];
    }

    float After(Vector2 range) => now + Random.Range(range.x, range.y);
}
