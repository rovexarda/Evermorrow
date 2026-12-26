using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum DamageSource { Sword, Arrow, Ability, Burn }

public enum HitMaterial { Bone, Fur, Dust }   // how the pieces of an enemy fly

// A night enemy: walks to the player, swings its sword when close, dies after enough sword hits.
// Other enemies (Gnoll, Minotaur) derive from it, so towers, perks and the minimap treat them all the same.
[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public class Skull : MonoBehaviour
{
    [Header("Frames")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] protected Sprite[] runFrames;
    [SerializeField] protected Sprite[] attackFrames;
    [SerializeField] private Sprite[] hurtFrames;          // short recoil when hit
    [SerializeField] private Sprite[] stunFrames;          // optional, loops while stunned
    [SerializeField] private Sprite[] hitBits;             // bone chips and sparks that fly off
    [SerializeField] private Sprite[] hitPieces;           // bones, tufts of fur or dust
    [SerializeField] private HitMaterial hitMaterial;
    [SerializeField] private float numberHeight = 1.2f;    // where the damage numbers start, above the feet
    [SerializeField] protected float framesPerSecond = 10f;

    [Header("Combat")]
    [SerializeField] protected int health = 60;
    [SerializeField] private float moveSpeed = 1.8f;
    [SerializeField] protected float attackRange = 0.9f;
    [SerializeField] protected int attackDamage = 11;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private int attackImpactFrame = 2;   // the frame where the sword lands
    [SerializeField] private GameObject deathEffect;

    [Header("XP for defeating it")]
    [SerializeField] private int minXp = 5;
    [SerializeField] private int maxXp = 10;

    public static readonly List<Skull> All = new List<Skull>();   // targets for the archer towers
    public static event System.Action<Skull, DamageSource> Killed;   // perks listen to this
    public static Transform Decoy;                                   // while set, Skulls chase it instead of the player

    public bool IsAlive => health > 0;
    protected bool IsStunned => Time.time < stunnedUntil;
    protected bool IsStaggered => Time.time < staggeredUntil;
    protected float SpeedFactor => Time.time < slowUntil ? slowFactor : 1f;
    private bool HasStunFrames => stunFrames != null && stunFrames.Length > 0;

    private float slowUntil, slowFactor = 1f;
    private float stunnedUntil;
    private float fleeUntil;
    private Vector2 fleeFrom;
    private float markedUntil;
    private float flashEnd;

    protected Rigidbody2D body;
    protected SpriteRenderer spriteRenderer;
    private Transform player;

    private bool isAttacking;
    protected float nextAttackTime;
    private float animationTime;
    private Sprite[] currentFrames;

    private const float HurtLength = 0.3f;
    private float hurtStart = -10f;
    private const float RecoverTime = 0.2f;      // after a stagger, before it can attack again
    private const float SquashTime = 0.2f;
    private float staggeredUntil;
    private float squash, squashStart = -10f;
    protected Vector2 feetOffset;
    private Vector2 pushLeft;              // knockback still to come
    private bool lineClear = true;
    private float nextLineCheck;

    // Runs when the component is added in the Editor: sets up the body and collider like the player's
    void Reset()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var shape = GetComponent<CapsuleCollider2D>();
        shape.offset = new Vector2(0f, 0.27f);
        shape.size = new Vector2(0.6f, 0.6f);
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        currentFrames = idleFrames;
        feetOffset = GetComponent<CapsuleCollider2D>().offset;
    }

    // Later nights bring stronger enemies; called by the spawner
    public void Strengthen(float healthFactor, float damageFactor)
    {
        health = Mathf.RoundToInt(health * healthFactor);
        attackDamage = Mathf.RoundToInt(attackDamage * damageFactor);
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        if (PlayerController.Instance != null) player = PlayerController.Instance.transform;
    }

    protected virtual void FixedUpdate()
    {
        if (SlideBack()) return;
        if (player == null || isAttacking || health <= 0) return;
        if (GameManager.Instance != null && GameManager.Instance.IsDead) return;   // nothing left to attack
        if (IsStunned || IsStaggered) return;

        float speed = moveSpeed * SpeedFactor;
        if (Time.time < fleeUntil)
        {
            Vector2 away = (body.position - fleeFrom).normalized;
            body.MovePosition(body.position + away * speed * 1.4f * Time.fixedDeltaTime);
            return;
        }

        if (InReach(Target().position))
        {
            if (Time.time >= nextAttackTime) StartCoroutine(Attack());
            return;
        }
        // Walk around rocks, houses and towers instead of pushing into them
        Vector2 feet = body.position + feetOffset;
        if (Time.time >= nextLineCheck)
        {
            lineClear = NavGrid.Instance.ClearPath(feet, Target().position);
            nextLineCheck = Time.time + Random.Range(0.15f, 0.25f);
        }
        Vector2 way = NavGrid.Instance.Direction(feet, Target().position, lineClear);
        body.MovePosition(body.position + way * speed * Time.fixedDeltaTime);
    }

    void Update()
    {
        if (health <= 0) return;
        ShowSquash();
        if (isAttacking && !IsStaggered) return;

        if (IsStunned && HasStunFrames) { Play(stunFrames); return; }
        bool playerDead = GameManager.Instance != null && GameManager.Instance.IsDead;
        float hurtTime = Time.time - hurtStart;
        float hurtLength = Mathf.Max(HurtLength, staggeredUntil - hurtStart);   // a stagger holds the recoil longer
        if (hurtTime < hurtLength)
        {
            spriteRenderer.color = Color.white;
            spriteRenderer.sprite = hurtFrames[HurtFrame(hurtTime, hurtLength)];
            currentFrames = null;   // the walk or idle starts again from its first frame
            return;
        }
        if (Time.time < stunnedUntil) { Play(idleFrames); return; }
        bool fleeing = Time.time < fleeUntil;
        Transform target = player != null ? Target() : null;
        bool chasing = fleeing || (target != null && !playerDead && !InReach(target.position));
        Play(chasing ? runFrames : idleFrames);
        if (fleeing) spriteRenderer.flipX = fleeFrom.x > transform.position.x;
        else if (target != null) spriteRenderer.flipX = target.position.x < transform.position.x;
        if (Time.time >= flashEnd) spriteRenderer.color = Time.time < slowUntil ? new Color(0.65f, 0.85f, 1f) : (Time.time < markedUntil ? new Color(1f, 0.85f, 0.6f) : Color.white);
    }

    // The white flash stays short, the other frames share the rest of the time
    int HurtFrame(float time, float length)
    {
        const float flash = 0.07f;
        if (time < flash) return 0;
        return Mathf.Min(1 + (int)((time - flash) / (length - flash) * (hurtFrames.Length - 1)), hurtFrames.Length - 1);
    }

    // A hit presses it flat, then it springs back
    void ShowSquash()
    {
        if (squash == 0f) return;
        float t = (Time.time - squashStart) / SquashTime;
        float amount = t < 1f ? squash * (1f - t) * Mathf.Cos(t * Mathf.PI * 1.5f) : 0f;
        if (t >= 1f) squash = 0f;
        transform.localScale = new Vector3(1f + amount, 1f - amount, 1f);
    }

    // Loops a set of frames
    protected void Play(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0) return;
        if (frames != currentFrames) { currentFrames = frames; animationTime = 0f; }
        animationTime += Time.deltaTime;
        spriteRenderer.sprite = frames[(int)(animationTime * framesPerSecond) % frames.Length];
    }

    IEnumerator Attack()
    {
        isAttacking = true;
        yield return AttackMoves();
        nextAttackTime = IsStaggered ? staggeredUntil + RecoverTime : Time.time + attackCooldown;
        isAttacking = false;
    }

    protected virtual IEnumerator AttackMoves()
    {
        AttackStarted();
        float frameTime = 1f / framesPerSecond;

        for (int i = 0; i < attackFrames.Length; i++)
        {
            spriteRenderer.sprite = attackFrames[i];
            // the player's sword is faster: no strike while it comes down on this enemy
            if (i == attackImpactFrame && player != null && !IsStunned && !PlayerController.Instance.IsStriking(this)) Strike();
            yield return new WaitForSeconds(frameTime);
            if (IsStaggered) yield break;
        }
    }

    // Close enough to attack from here
    protected virtual bool InReach(Vector2 target) => Vector2.Distance(target, body.position) <= attackRange;

    protected virtual void AttackStarted() => GameAudio.Play(a => a.skullSwing);

    // The impact frame of the attack
    protected virtual void Strike()
    {
        if (Decoy != null || GameManager.Instance == null) return;
        if (Vector2.Distance(player.position, transform.position) <= attackRange + 0.3f)
            GameManager.Instance.TakeDamage(attackDamage, transform.position, this);
    }

    // A hit of the player: the attack it had started breaks off and it cannot act for a moment
    public virtual void Stagger(float seconds)
    {
        if (health <= 0) return;
        Squash(0.22f);
        staggeredUntil = Mathf.Max(staggeredUntil, Time.time + seconds);
        nextAttackTime = Mathf.Max(nextAttackTime, staggeredUntil + RecoverTime);
    }

    protected void Squash(float amount)
    {
        squash = amount;
        squashStart = Time.time;
    }

    // Called by the player's sword and the arrows of the towers
    public void TakeHit(int damage, Vector2 attackerPosition, DamageSource source = DamageSource.Sword)
    {
        if (health <= 0) return;
        damage = Soften(damage);

        if (source == DamageSource.Arrow && Time.time < markedUntil) damage = Mathf.RoundToInt(damage * 1.5f);
        if (source == DamageSource.Sword && Perks.Has(PerkId.MarkedPrey)) markedUntil = Time.time + 3f;

        health -= damage;
        DamageNumber.Spawn(damage, (Vector2)transform.position + Vector2.up * numberHeight, source);
        if (health <= 0)
        {
            // counted here, not in Die(): skulls that crumble at dawn are not kills
            if (GameManager.Instance != null) CountKill(GameManager.Instance);
            if (PlayerLevel.Instance != null) PlayerLevel.Instance.CollectXp(Random.Range(minXp, maxXp + 1));
            if (source == DamageSource.Sword || source == DamageSource.Ability) { HitBits(attackerPosition); HitBits(attackerPosition); }
            Killed?.Invoke(this, source);
            Die();
            return;
        }

        Hurt(damage);
        if (source == DamageSource.Burn) return;   // embers: no sound, no push
        GameAudio.Play(a => a.skullHit);
        if (hurtFrames != null && hurtFrames.Length > 0 && (!isAttacking || IsStaggered) && !(IsStunned && HasStunFrames))
        {
            hurtStart = Time.time;   // the first hurt frame is the white flash
            HitBits(attackerPosition);
        }
        else
        {
            if (HasStunFrames) HitBits(attackerPosition);
            StartCoroutine(Flash());
        }
        if (source != DamageSource.Arrow) Push(attackerPosition, 0.3f);   // the towers do not hold enemies back
    }

    // The damage that really gets through
    protected virtual int Soften(int damage) => damage;

    // Survived a hit
    protected virtual void Hurt(int damage) { }

    protected virtual void CountKill(GameManager gm) => gm.skullsDefeated++;

    public virtual void Push(Vector2 from, float distance)
    {
        if (health <= 0) return;
        Vector2 away = ((Vector2)transform.position - from).normalized;
        if (distance > pushLeft.magnitude) pushLeft = away * distance;
    }

    // Slides away from a hit: fast at first, then slower. True while it still moves.
    bool SlideBack()
    {
        if (pushLeft == Vector2.zero) return false;
        Vector2 step = pushLeft * (1f - Mathf.Exp(-16f * Time.fixedDeltaTime));
        pushLeft -= step;
        if (pushLeft.magnitude < 0.04f) pushLeft = Vector2.zero;
        body.MovePosition(body.position + step);
        return true;
    }

    public void Slow(float amount, float seconds) { slowFactor = 1f - amount; slowUntil = Time.time + seconds; }
    public void Stun(float seconds) => stunnedUntil = Time.time + seconds;
    public void Flee(Vector2 from, float seconds) { fleeFrom = from; fleeUntil = Time.time + seconds; }

    protected Transform Target() => Decoy != null ? Decoy : player;

    // a few bone chips and a spark burst away from whoever struck
    void HitBits(Vector2 attackerPosition)
    {
        if (hitBits == null || hitBits.Length < 5) return;
        Vector2 chest = (Vector2)transform.position + Vector2.up * 0.45f;
        float away = chest.x >= attackerPosition.x ? 1f : -1f;
        for (int i = 0; i < 4; i++)
            SpriteBits.Spawn(spriteRenderer, hitBits[Random.Range(0, 3)], chest, new Vector2(away * Random.Range(0.8f, 2f), Random.Range(1.2f, 2.6f)), 7f, Random.Range(0.4f, 0.6f));
        SpriteBits.Spawn(spriteRenderer, hitBits[3 + Random.Range(0, 2)], chest + new Vector2(-away * 0.15f, 0f), Vector2.zero, 0f, 0.2f, false, 1.4f);
        HitPieces(chest, away);
    }

    // What this enemy is made of: bones tumble, fur floats down, dust hangs over the ground
    void HitPieces(Vector2 chest, float away)
    {
        if (hitPieces == null || hitPieces.Length == 0) return;
        for (int i = 0; i < 4; i++)
        {
            Sprite piece = hitPieces[Random.Range(0, hitPieces.Length)];
            if (hitMaterial == HitMaterial.Bone)
                SpriteBits.Spawn(spriteRenderer, piece, chest, new Vector2(away * Random.Range(2f, 6.5f), Random.Range(2.5f, 5f)), 11f, Random.Range(0.6f, 0.85f), false, Random.Range(0.8f, 1f), -away * Random.Range(300f, 700f));
            else if (hitMaterial == HitMaterial.Fur)
                SpriteBits.Spawn(spriteRenderer, piece, chest, new Vector2(away * Random.Range(-1f, 5f), Random.Range(2.2f, 4f)), 5f, Random.Range(0.8f, 1.1f), true, Random.Range(0.8f, 1f), Random.Range(-120f, 120f));
            else
                SpriteBits.Spawn(spriteRenderer, piece, (Vector2)transform.position + new Vector2(Random.Range(-0.5f, 0.5f), 0.15f), new Vector2(away * Random.Range(-1.5f, 3f), Random.Range(0.3f, 1f)), -0.4f, Random.Range(0.6f, 0.9f), false, Random.Range(1.1f, 1.7f));
        }
    }

    IEnumerator Flash()
    {
        flashEnd = Time.time + 0.12f;
        spriteRenderer.color = new Color(1f, 0.4f, 0.4f);
        yield return new WaitForSeconds(0.12f);
        spriteRenderer.color = Color.white;
    }

    public void Die()
    {
        health = 0;
        GameAudio.Play(a => a.skullDie);
        if (deathEffect != null)
            Destroy(Instantiate(deathEffect, transform.position, Quaternion.identity), 2f);
        Destroy(gameObject);
    }
}