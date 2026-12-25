using System.Collections.Generic;
using UnityEngine;

// Small one-sprite particles (leaves, chips, nuggets, sparks, dust) that move, fade and remove themselves.
// Their sprites come from the particle strips under a Resources folder.
public class SpriteBits : MonoBehaviour
{
    static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();

    Vector2 velocity;
    float gravity, life, age, phase, spin;
    bool flutter;
    SpriteRenderer sr;

    // all frames of a sliced strip, in frame order ("Name_0", "Name_1", ...)
    public static Sprite[] Sheet(string resourcePath)
    {
        if (sheets.TryGetValue(resourcePath, out Sprite[] frames)) return frames;
        frames = Resources.LoadAll<Sprite>(resourcePath);
        System.Array.Sort(frames, (a, b) => FrameIndex(a.name).CompareTo(FrameIndex(b.name)));
        sheets[resourcePath] = frames;
        return frames;
    }

    public static int FrameIndex(string name) => int.Parse(name.Substring(name.LastIndexOf('_') + 1));

    public static void Spawn(SpriteRenderer near, Sprite sprite, Vector2 at, Vector2 velocity, float gravity, float life, bool flutter = false, float size = 1f, float spin = 0f)
    {
        var go = new GameObject("SpriteBit");
        go.transform.position = at;
        go.transform.localScale = Vector3.one * size;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = near.sortingLayerID;
        sr.sortingOrder = near.sortingOrder + 1;
        var bit = go.AddComponent<SpriteBits>();
        bit.sr = sr;
        bit.velocity = velocity;
        bit.gravity = gravity;
        bit.life = life;
        bit.flutter = flutter;
        bit.spin = spin;
        bit.phase = Random.value * 6f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        velocity.y -= gravity * dt;
        velocity *= 1f - 1.5f * dt;
        Vector2 sway = flutter ? new Vector2(Mathf.Sin((age + phase) * 9f) * 0.6f, 0f) : Vector2.zero;
        transform.position += (Vector3)((velocity + sway) * dt);
        if (spin != 0f) transform.Rotate(0f, 0f, spin * dt);
        Color c = sr.color;
        c.a = 1f - Mathf.Clamp01((age - life * 0.5f) / (life * 0.5f));
        sr.color = c;
        if (age >= life) Destroy(gameObject);
    }
}
