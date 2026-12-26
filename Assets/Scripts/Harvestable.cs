using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A tree or gold stone the worker can chop or mine by holding Space.
// Used up ones stay in the scene (a stump, or hidden) so that ResourceRegrowth can bring them back.
public class Harvestable : MonoBehaviour
{
    public enum Kind { Tree, Gold }

    [SerializeField] private Kind kind = Kind.Tree;
    [SerializeField] private int durability = 5;          // hits until it is used up
    [SerializeField] private Sprite depletedSprite;       // stump for trees; empty = the object disappears
    [SerializeField] private GameObject breakEffect;      // optional dust cloud when used up

    public static readonly List<Harvestable> UsedUp = new List<Harvestable>();

    private SpriteRenderer look;
    private SpriteFrameAnimator sway;       // swaying tree, glinting gold
    private Collider2D[] colliders;
    private int fullDurability;
    private Sprite fullSprite;
    private bool fullFlip;
    private Vector3 fullScale;

    public Kind Type => kind;
    public bool IsDepleted => durability <= 0;

    void Awake()
    {
        look = GetComponent<SpriteRenderer>();
        sway = GetComponent<SpriteFrameAnimator>();
        colliders = GetComponents<Collider2D>();
        fullDurability = durability;
        fullSprite = look.sprite;
        fullFlip = look.flipX;
        fullScale = transform.localScale;
    }

    void OnDestroy() => UsedUp.Remove(this);

    public void Hit()
    {
        if (IsDepleted) return;

        durability--;
        int amount = 1;
        int yield = Perks.Rank(PerkId.DoubleYield);   // 50%, 75%, 100% chance of one more
        if (yield > 0 && Random.value < 0.25f + 0.25f * yield) amount++;
        if (IsDepleted && kind == Kind.Tree && Perks.Has(PerkId.Lumberjack)) amount += 3;
        if (GameManager.Instance != null)
            GameManager.Instance.CollectResource(kind == Kind.Tree ? "Wood" : "Gold", amount);

        StopAllCoroutines();
        transform.localScale = fullScale;   // it may still have been growing
        if (IsDepleted)
        {
            if (kind == Kind.Tree) GameAudio.Play(a => a.treeFall);
            else GameAudio.Play(a => a.goldBreak);
            Deplete();
        }
        else
        {
            if (kind == Kind.Tree) GameAudio.Play(a => a.chop);
            else GameAudio.Play(a => a.pick);
            StartCoroutine(Shake());
        }
    }

    IEnumerator Shake()
    {
        const float duration = 0.25f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float strength = 1f - t / duration;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 60f) * 5f * strength);
            yield return null;
        }
        transform.localRotation = Quaternion.identity;
    }

    void Deplete()
    {
        UsedUp.Add(this);
        StopAllCoroutines();   // the hit shake
        transform.localRotation = Quaternion.identity;
        if (breakEffect != null)
            Destroy(Instantiate(breakEffect, transform.position, Quaternion.identity), 2f);

        if (kind == Kind.Gold)
        {
            // a gold stone cracks and bursts into nuggets before it disappears
            Sprite[] burst = GoldBreak.FramesFor(look.sprite);
            if (burst != null) { StartCoroutine(GoldBreak.Play(look, burst)); return; }
            GoldBreak.Burst(look);   // small gold pile: just the nuggets and sparkles
        }

        if (depletedSprite == null)
        {
            look.enabled = false;
            foreach (var c in colliders) c.enabled = false;
            return;
        }

        // A tree topples over and becomes a stump: stop the swaying animation first
        if (sway != null) sway.enabled = false;
        Sprite[] fall = kind == Kind.Tree ? TreeFall.FramesFor(look.sprite) : null;
        if (fall != null) StartCoroutine(TreeFall.Play(look, fall, depletedSprite));
        else look.sprite = depletedSprite;
    }

    // ---------- Growing back ----------

    // False when a tower, the player or a sheep stands where this one would come back
    public bool HasRoom()
    {
        if (colliders.Length == 0 || colliders[0].enabled) return true;   // a stump kept its place
        var box = (BoxCollider2D)colliders[0];
        Vector2 center = transform.TransformPoint(box.offset);
        Vector2 size = Vector2.Scale(box.size, transform.lossyScale);
        foreach (var other in Physics2D.OverlapBoxAll(center, new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y)), 0f))
            if (!other.isTrigger && other.GetComponent<Skull>() == null) return false;   // the last enemies are about to vanish
        return true;
    }

    public void GrowBack()
    {
        if (!UsedUp.Remove(this)) return;
        StopAllCoroutines();
        durability = fullDurability;
        look.sprite = fullSprite;
        look.flipX = fullFlip;
        look.enabled = true;
        if (sway != null) sway.enabled = true;
        foreach (var c in colliders) c.enabled = true;
        StartCoroutine(Grow());
    }

    IEnumerator Grow()
    {
        const float duration = 0.6f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float left = 1f - t / duration;
            transform.localScale = fullScale * (1f - left * left * left);
            yield return null;
        }
        transform.localScale = fullScale;
    }
}
