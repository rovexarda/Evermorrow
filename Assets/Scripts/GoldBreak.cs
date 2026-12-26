using System.Collections;
using UnityEngine;

// A mined-out gold stone cracks and bursts into nuggets and rock chips, then is hidden until it grows back.
// Frames come from Resources/Gold/Break ("Gold Stone 3" -> "GoldStone3_Break").
public static class GoldBreak
{
    // seconds per frame: crack, glint, squash, burst, land, bounce, pebbles
    static readonly float[] FrameTimes = { 0.08f, 0.08f, 0.07f, 0.09f, 0.1f, 0.12f, 0.2f };
    const int BurstFrame = 3;

    public static Sprite[] FramesFor(Sprite current)
    {
        if (current == null) return null;
        // "Gold Stone 3" or a shimmer frame "Gold Stone 3_Highlight_4" -> "GoldStone3"
        string stone = current.name;
        int cut = stone.IndexOf("_Highlight");
        if (cut >= 0) stone = stone.Substring(0, cut);
        stone = stone.Replace(" ", "");
        Sprite[] frames = SpriteBits.Sheet("Gold/Break/" + stone + "_Break");
        return frames.Length > 0 ? frames : null;
    }

    public static IEnumerator Play(SpriteRenderer stone, Sprite[] frames)
    {
        foreach (var c in stone.GetComponents<Collider2D>()) c.enabled = false;   // nothing left to bump into
        var shimmer = stone.GetComponent<SpriteFrameAnimator>();
        if (shimmer != null) shimmer.enabled = false;   // would paint its own frames over the break

        for (int i = 0; i < frames.Length; i++)
        {
            stone.sprite = frames[i];
            if (i == BurstFrame) Burst(stone);
            yield return new WaitForSeconds(FrameTimes[Mathf.Min(i, FrameTimes.Length - 1)]);
        }
        stone.enabled = false;
    }

    // also used alone for the small gold piles, which have no break frames
    public static void Burst(SpriteRenderer stone)
    {
        Sprite[] bits = SpriteBits.Sheet("Gold/Break/Particles_GoldBreak");
        if (bits.Length < 10) return;
        Vector2 centre = (Vector2)stone.transform.position + Vector2.up * 0.35f;

        // nuggets (0-2) and rock chips (3-5) fly out and fall back
        for (int i = 0; i < 12; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Sprite s = bits[i < 6 ? Random.Range(0, 3) : Random.Range(3, 6)];
            SpriteBits.Spawn(stone, s, centre, new Vector2(dir.x * Random.Range(1.2f, 2.6f), Random.Range(1.8f, 3.4f)), 7f, Random.Range(0.55f, 0.85f));
        }
        // sparkles (6-7) hang in the air
        for (int i = 0; i < 5; i++)
            SpriteBits.Spawn(stone, bits[6 + (i % 2)], centre + Random.insideUnitCircle * 0.5f, Random.insideUnitCircle * 0.4f, 0f, Random.Range(0.4f, 0.7f));
        // dust (8-9) rolls out along the ground
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            SpriteBits.Spawn(stone, bits[8 + (i / 2)], (Vector2)stone.transform.position + new Vector2(side * 0.2f, 0.05f), new Vector2(side * Random.Range(0.4f, 0.9f), Random.Range(0f, 0.2f)), 0f, Random.Range(0.5f, 0.7f), false, 1.5f);
        }
    }
}
