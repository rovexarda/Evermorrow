using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The fall of a chopped tree: frame animation from Resources/Wood/Trees/Fall, then leaves,
// wood chips and dust burst out where the trunk hits the ground.
public static class TreeFall
{
    // seconds per frame: leans, speeds up, hits the ground, then breaks apart
    static readonly float[] FrameTimes = { 0.10f, 0.09f, 0.07f, 0.05f, 0.05f, 0.14f, 0.16f, 0.2f };
    const int ImpactFrame = 5;

    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    // "Tree1".."Tree4" from the name of the current sway frame, null when there is no fall animation for it
    public static Sprite[] FramesFor(Sprite current)
    {
        if (current == null) return null;
        int cut = current.name.LastIndexOf('_');                  // sway frames are named "Tree1_0".."Tree1_7"
        string tree = cut > 0 ? current.name.Substring(0, cut) : current.name;
        if (cache.TryGetValue(tree, out Sprite[] frames)) return frames;

        frames = Resources.LoadAll<Sprite>("Wood/Trees/Fall/" + tree + "_Fall");
        System.Array.Sort(frames, (a, b) => SpriteBits.FrameIndex(a.name).CompareTo(SpriteBits.FrameIndex(b.name)));
        if (frames.Length == 0) frames = null;
        cache[tree] = frames;
        return frames;
    }

    public static IEnumerator Play(SpriteRenderer tree, Sprite[] frames, Sprite stump)
    {
        bool left = Random.value < 0.5f;      // mirrored around the trunk, so it can fall either way
        tree.flipX = left;
        float side = left ? -1f : 1f;
        float scale = Mathf.Abs(tree.transform.lossyScale.x);

        for (int i = 0; i < frames.Length; i++)
        {
            tree.sprite = frames[i];
            if (i == ImpactFrame) Burst(tree, side, scale);
            yield return new WaitForSeconds(FrameTimes[Mathf.Min(i, FrameTimes.Length - 1)]);
        }

        tree.flipX = false;
        if (stump != null) tree.sprite = stump;
        else Object.Destroy(tree.gameObject);
    }

    static void Burst(SpriteRenderer tree, float side, float scale)
    {
        Sprite[] particles = SpriteBits.Sheet("Wood/Trees/Fall/Particles_TreeFall");
        if (particles.Length < 9) return;

        Vector2 trunk = tree.transform.position;   // the sprite pivot sits at the trunk base
        float length = 2.2f * scale;   // how far the crown lands from the trunk

        // leaves (frames 0-3) shower over the whole fallen crown
        for (int i = 0; i < 14; i++)
        {
            Vector2 at = trunk + new Vector2(side * Random.Range(0.4f, length), Random.Range(-0.15f, 0.5f));
            SpriteBits.Spawn(tree, particles[Random.Range(0, 4)], at, new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(0.8f, 2.2f)), 0.7f, Random.Range(0.9f, 1.4f), true);
        }
        // wood chips (frames 4-6) fly from the cut
        for (int i = 0; i < 7; i++)
            SpriteBits.Spawn(tree, particles[Random.Range(4, 7)], trunk + Vector2.up * 0.15f, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(1.5f, 3f)), 5f, Random.Range(0.5f, 0.8f), false);
        // dust (frames 7-8) where the trunk lands
        for (int i = 0; i < 6; i++)
        {
            Vector2 at = trunk + new Vector2(side * Random.Range(0.6f, length), Random.Range(-0.25f, 0.05f));
            SpriteBits.Spawn(tree, particles[7 + (i % 2)], at, new Vector2(side * Random.Range(0.1f, 0.6f), Random.Range(0.05f, 0.3f)), 0f, Random.Range(0.5f, 0.8f), false, 1.6f);
        }
    }
}
