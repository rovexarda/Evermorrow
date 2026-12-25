using System.Collections;
using UnityEngine;

// Small visual effects made in code for the perks
public static class Fx
{
    private static Sprite ringSprite;

    // Effects are drawn on the player's sorting layer, a bit above it
    public static void Layer(SpriteRenderer r, int offset)
    {
        var player = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<SpriteRenderer>() : null;
        if (player == null) return;
        r.sortingLayerID = player.sortingLayerID;
        r.sortingOrder = player.sortingOrder + offset;
    }

    // Plays the frames once, then disappears
    public static SpriteRenderer Play(Sprite[] frames, Vector2 position, float fps, float scale, bool flip = false)
    {
        if (frames == null || frames.Length == 0) return null;
        var go = new GameObject("Fx");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;
        var r = go.AddComponent<SpriteRenderer>();
        r.flipX = flip;
        Layer(r, 5);
        go.AddComponent<FrameFx>().Init(frames, fps);
        return r;
    }

    // A circle that grows and fades
    public static void Ring(Vector2 position, Color color, float radius, float seconds)
    {
        if (ringSprite == null) ringSprite = MakeRing();
        var go = new GameObject("Ring");
        go.transform.position = position;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = ringSprite;
        r.color = color;
        Layer(r, 4);
        go.AddComponent<RingFx>().Init(radius, seconds, color);
    }

    static Sprite MakeRing()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size / 2f);
                tex.SetPixel(x, y, d <= 31f && d >= 28f ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size / 2f);   // 2 units wide = radius 1
    }
}

public class FrameFx : MonoBehaviour
{
    private Sprite[] frames;
    private float fps, start;
    private SpriteRenderer r;

    public void Init(Sprite[] newFrames, float newFps)
    {
        frames = newFrames; fps = newFps; start = Time.time;
        r = GetComponent<SpriteRenderer>();
        r.sprite = frames[0];
    }

    void Update()
    {
        int i = (int)((Time.time - start) * fps);
        if (i >= frames.Length) { Destroy(gameObject); return; }
        r.sprite = frames[i];
    }
}

public class RingFx : MonoBehaviour
{
    private float radius, seconds, start;
    private Color color;
    private SpriteRenderer r;

    public void Init(float newRadius, float newSeconds, Color newColor)
    {
        radius = newRadius; seconds = newSeconds; color = newColor; start = Time.time;
        r = GetComponent<SpriteRenderer>();
        Update();
    }

    void Update()
    {
        float t = (Time.time - start) / seconds;
        if (t >= 1f) { Destroy(gameObject); return; }
        transform.localScale = Vector3.one * Mathf.Lerp(0.3f, radius, 1f - (1f - t) * (1f - t));
        r.color = new Color(color.r, color.g, color.b, 1f - t);
    }
}

// Flies forward and cuts every Skull it passes once
public class SwordWave : MonoBehaviour
{
    private Vector2 direction;
    private Sprite[] frames;
    private int damage;
    private float travelled, start;
    private SpriteRenderer r;
    private readonly System.Collections.Generic.HashSet<Skull> hit = new System.Collections.Generic.HashSet<Skull>();
    private const float Speed = 9f, Distance = 4f;

    public void Launch(Vector2 newDirection, Sprite[] newFrames, int newDamage)
    {
        direction = newDirection; frames = newFrames; damage = newDamage; start = Time.time;
        r = GetComponent<SpriteRenderer>();
        Fx.Layer(r, 3);
        r.flipX = direction.x < 0f;
        if (frames == null || frames.Length == 0)
        {
            // no drawing yet: a white crescent made from the ring
            Fx.Ring(transform.position, Color.white, 0.6f, 0.2f);
        }
    }

    void Update()
    {
        if (frames != null && frames.Length > 0) r.sprite = frames[(int)((Time.time - start) * 12f) % frames.Length];
        float step = Speed * Time.deltaTime;
        transform.position += (Vector3)(direction * step);
        travelled += step;

        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 0.6f))
            if (col.TryGetComponent(out Skull skull) && skull.IsAlive && hit.Add(skull))
                skull.TakeHit(damage, (Vector2)transform.position - direction, DamageSource.Ability);

        if (frames == null || frames.Length == 0) Fx.Ring(transform.position, new Color(0.8f, 0.95f, 1f), 0.5f, 0.12f);
        if (travelled >= Distance) Destroy(gameObject);
    }
}

// A burning patch left by Trail of Embers
public class Ember : MonoBehaviour
{
    private Sprite[] frames;
    private float damagePerSecond, life, start, nextTick;
    private SpriteRenderer r;

    public void Burn(Sprite[] newFrames, float newDamagePerSecond, float newLife)
    {
        frames = newFrames; damagePerSecond = newDamagePerSecond; life = newLife; start = Time.time;
        r = GetComponent<SpriteRenderer>();
        Fx.Layer(r, -1);
        transform.localScale = Vector3.one * 0.6f;
        if (frames != null && frames.Length > 0) r.sprite = frames[0];
    }

    void Update()
    {
        float age = Time.time - start;
        if (age >= life) { Destroy(gameObject); return; }
        if (frames != null && frames.Length > 0) r.sprite = frames[(int)(age * 10f) % frames.Length];
        r.color = new Color(1f, 1f, 1f, Mathf.Clamp01((life - age) / 0.5f));

        if (Time.time < nextTick) return;
        nextTick = Time.time + 0.5f;
        int damage = Mathf.Max(1, Mathf.RoundToInt(damagePerSecond * 0.5f));
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 0.5f))
            if (col.TryGetComponent(out Skull skull) && skull.IsAlive) skull.TakeHit(damage, transform.position, DamageSource.Burn);
    }
}
