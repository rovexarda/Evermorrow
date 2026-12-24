using UnityEngine;

// A night enemy that stops at a distance and throws bones; worth more XP than a Skull
public class Gnoll : Skull
{
    [Header("Bone")]
    [SerializeField] private ThrownBone bonePrefab;

    private bool seesTarget;
    private float nextLook;

    // In range and nothing solid in the way of the bone
    protected override bool InReach(Vector2 target)
    {
        if (!base.InReach(target)) return false;
        if (Time.time >= nextLook)
        {
            seesTarget = !NavGrid.Instance.WallBetween(body.position + feetOffset, target);
            nextLook = Time.time + 0.15f;
        }
        return seesTarget;
    }

    protected override void CountKill(GameManager gm) => gm.gnollsDefeated++;

    protected override void AttackStarted() { }   // silent wind-up: the sound comes with the bone

    protected override void Strike()
    {
        GameAudio.Play(a => a.boneThrow);
        Vector2 target = Target().position;
        spriteRenderer.flipX = target.x < body.position.x;   // the player may have moved past it
        ThrownBone bone = Instantiate(bonePrefab);
        bone.Throw(body.position + feetOffset, target, attackDamage, this);
    }
}
