using System.Collections;
using UnityEngine;

// A tree or gold stone the worker can chop or mine by holding Space
public class Harvestable : MonoBehaviour
{
    public enum Kind { Tree, Gold }

    [SerializeField] private Kind kind = Kind.Tree;
    [SerializeField] private int durability = 5;          // hits until it is used up
    [SerializeField] private Sprite depletedSprite;       // stump for trees; empty = the object disappears
    [SerializeField] private GameObject breakEffect;      // optional dust cloud when used up

    public Kind Type => kind;
    public bool IsDepleted => durability <= 0;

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
        StopAllCoroutines();   // the hit shake
        transform.localRotation = Quaternion.identity;
        if (breakEffect != null)
            Destroy(Instantiate(breakEffect, transform.position, Quaternion.identity), 2f);

        if (kind == Kind.Gold)
        {
            // a gold stone cracks and bursts into nuggets before it disappears
            var stone = GetComponent<SpriteRenderer>();
            Sprite[] burst = GoldBreak.FramesFor(stone.sprite);
            if (burst != null) { StartCoroutine(GoldBreak.Play(stone, burst)); return; }
            GoldBreak.Burst(stone);   // small gold pile: just the nuggets and sparkles
        }

        if (depletedSprite == null)
        {
            Destroy(gameObject);
            return;
        }

        // A tree topples over and becomes a stump: stop the swaying animation first
        var sway = GetComponent<SpriteFrameAnimator>();
        if (sway != null) sway.enabled = false;
        var look = GetComponent<SpriteRenderer>();
        Sprite[] fall = kind == Kind.Tree ? TreeFall.FramesFor(look.sprite) : null;
        if (fall != null) StartCoroutine(TreeFall.Play(look, fall, depletedSprite));
        else look.sprite = depletedSprite;
    }
}