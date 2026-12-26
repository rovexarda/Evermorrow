using System.Collections;
using UnityEngine;

// A slow, tough night enemy. It winds up, charges in a straight line and swings its hammer at the end.
// If the swing misses, or the charge ends at a wall, it stands stunned for a moment: the time to strike back.
public class Minotaur : Skull
{
    [Header("Charge")]
    [SerializeField] private float windupTime = 0.9f;
    [SerializeField] private float chargeSpeed = 7f;
    [SerializeField] private float chargeDistance = 6.5f;
    [SerializeField] private float swingDistance = 1.2f;     // swings when the target is this close
    [SerializeField] private float swingReach = 1.6f;        // hits the player within this distance
    [SerializeField] private float stunTime = 1.8f;
    [SerializeField, Range(0.1f, 1f)] private float stunDamageLimit = 0.5f;   // after losing this part of its full health it shakes off the stun
    [SerializeField] private float hitDelay = 0.12f;         // a hit during the wind-up sets it back by this time
    [SerializeField] private float knockback = 0.25f;        // part of the usual push it takes
    [SerializeField] private int swingFrame = 5;             // attack frames before this one are the wind-up

    private const float FuriousWindup = 0.6f, FuriousDamage = 0.4f;   // seconds, part of the damage it takes
    private bool IsFurious => Time.time < furiousUntil;

    private static readonly Color WindupTint = new Color(1f, 0.62f, 0.55f);

    private bool seesTarget;
    private float nextLook;
    private bool isCharging;
    private bool isStanding;   // winding up or swinging
    private bool isWindingUp;
    private float windup;      // seconds of the wind-up that are done
    private int fullHealth;
    private int stunDamage;    // taken in the current stun
    private float furiousUntil;   // just shook off a stun: until its next attack is over, hits hardly hurt it and do not hold it back

    // Only starts a charge along a free way
    protected override bool InReach(Vector2 target)
    {
        if (!base.InReach(target)) return false;
        if (Time.time >= nextLook)
        {
            seesTarget = Vector2.Distance(target, body.position) <= swingDistance || NavGrid.Instance.ClearPath(Feet, target);
            nextLook = Time.time + 0.15f;
        }
        return seesTarget;
    }

    private Vector2 Feet => body.position + feetOffset;

    private static bool PlayerDead => GameManager.Instance != null && GameManager.Instance.IsDead;

    // Stunned, winding up or swinging it stands like a rock: neither hits nor other enemies move it
    private bool IsPlanted => IsStunned || isStanding;

    protected override void FixedUpdate()
    {
        if (fullHealth == 0) fullHealth = health;
        if (!IsStunned) stunDamage = 0;
        var wanted = IsPlanted ? RigidbodyConstraints2D.FreezeAll : RigidbodyConstraints2D.FreezeRotation;
        if (body.constraints != wanted)
        {
            body.linearVelocity = Vector2.zero;
            body.constraints = wanted;
        }
        base.FixedUpdate();
    }

    protected override IEnumerator AttackMoves()
    {
        isStanding = true;
        yield return ChargeAndSwing();
        isStanding = isCharging = isWindingUp = false;
        furiousUntil = 0f;
    }

    private IEnumerator ChargeAndSwing()
    {
        // 1. the wind-up: hammer raised, eyes on the target
        GameAudio.Play(a => a.minotaurGrowl);
        isWindingUp = true;
        float length = IsFurious ? FuriousWindup : windupTime;
        for (windup = 0f; windup < length; windup += Time.deltaTime)
        {
            float t = windup;
            if (IsStunned) { spriteRenderer.color = Color.white; yield break; }
            spriteRenderer.sprite = attackFrames[Mathf.Min((int)(t / length * swingFrame), swingFrame - 1)];
            spriteRenderer.color = Color.Lerp(Color.white, WindupTint, t / length);
            FaceTo(Target().position.x - body.position.x);
            yield return null;
        }
        spriteRenderer.color = Color.white;
        isWindingUp = false;

        // 2. the charge: the direction does not change any more
        Vector2 direction = ((Vector2)Target().position - body.position).normalized;
        bool hitWall = false;
        isCharging = true;
        isStanding = false;
        yield return new WaitForFixedUpdate();   // the body is free to move again
        for (float gone = 0f; gone < chargeDistance && !IsStunned && !PlayerDead;)
        {
            if (Vector2.Distance(Target().position, body.position) <= swingDistance) break;
            if (!NavGrid.Instance.ClearPath(Feet, Feet + direction * 0.4f)) { hitWall = true; break; }

            float step = chargeSpeed * SpeedFactor * Time.fixedDeltaTime;
            body.MovePosition(body.position + direction * step);
            gone += step;
            spriteRenderer.sprite = runFrames[(int)(gone * 4f) % runFrames.Length];
            yield return new WaitForFixedUpdate();
        }
        isCharging = false;
        isStanding = true;
        if (IsStunned || PlayerDead) yield break;

        // 3. the hammer
        float frameTime = 1f / framesPerSecond;
        spriteRenderer.sprite = attackFrames[swingFrame];
        yield return new WaitForSeconds(frameTime * 0.7f);
        GameAudio.Play(a => a.hammerSlam);
        spriteRenderer.sprite = attackFrames[swingFrame + 1];
        bool hit = !hitWall && HitPlayer();
        yield return new WaitForSeconds(frameTime);

        if (hit || IsStunned)   // stunned already: a perfect parry
        {
            for (int i = swingFrame + 2; i < attackFrames.Length && !IsStunned; i++)
            {
                spriteRenderer.sprite = attackFrames[i];
                yield return new WaitForSeconds(frameTime);
            }
            yield break;
        }
        spriteRenderer.sprite = attackFrames[swingFrame + 2];
        yield return new WaitForSeconds(frameTime);
        Stun(stunTime);
    }

    bool HitPlayer()
    {
        var player = PlayerController.Instance;
        if (Decoy != null || player == null || GameManager.Instance == null) return false;
        if (Vector2.Distance(player.transform.position, body.position) > swingReach) return false;
        if (PlayerAbilities.Instance != null && PlayerAbilities.Instance.IsInvulnerable) return false;   // dashed away
        GameManager.Instance.TakeDamage(attackDamage, body.position, this);
        return true;
    }

    void FaceTo(float x) => spriteRenderer.flipX = x < 0f;

    protected override void CountKill(GameManager gm) => gm.minotaursDefeated++;

    // It never dies in a single stun: at the limit it wakes up and goes over to the attack
    protected override void Hurt(int damage)
    {
        if (!IsStunned) return;
        stunDamage += damage;
        if (stunDamage < fullHealth * stunDamageLimit) return;
        stunDamage = 0;
        Stun(0f);
        furiousUntil = Time.time + 4f;
        nextAttackTime = Time.time + 0.1f;
    }

    protected override int Soften(int damage) => IsFurious ? Mathf.CeilToInt(damage * FuriousDamage) : damage;

    // Hits hold it back while it walks or winds up, but nothing breaks off the charge and the hammer
    public override void Stagger(float seconds)
    {
        if (IsFurious) Squash(0.1f);
        else if (isWindingUp)
        {
            windup = Mathf.Max(0f, windup - hitDelay);
            Squash(0.1f);
        }
        else if (!isCharging && !IsPlanted) base.Stagger(seconds * 0.7f);
        else Squash(0.1f);
    }

    // Too heavy to be pushed far, and not at all while it charges or stands planted
    public override void Push(Vector2 from, float distance)
    {
        if (!isCharging && !IsPlanted) base.Push(from, distance * knockback);
    }
}
