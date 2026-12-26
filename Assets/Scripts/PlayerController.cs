using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;
    public static bool IsGuarding = false;
    public bool CanFight { get; set; } = true;
    public bool CanMove { get; set; } = true;
    public bool Locked { get; set; }          // an ability animation is playing (dash, slam...)
    public float GuardStartTime { get; private set; }
    public bool FacingLeft => spriteRenderer != null && spriteRenderer.flipX;
    public Vector2 MoveInput => moveDirection;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float stepInterval = 0.27f;      // time between footstep sounds

    [Header("Play Area Bounds")]
    [SerializeField] private Vector2 minBounds = new Vector2(-20f, -14f);
    [SerializeField] private Vector2 maxBounds = new Vector2(20f, 14f);

    [Header("Sword Attack and Combo")]
    [SerializeField] private int firstHitDamage = 20;
    [SerializeField] private int secondHitDamage = 35;
    [SerializeField] private float attackEnergyCost = 10f;
    [SerializeField] private float comboWindow = 0.85f;
    [SerializeField] private float minTimeBetweenHits = 0.25f;
    [SerializeField] private float attackRadius = 1.1f;
    [SerializeField] private float attackDistance = 0.8f;
    [SerializeField] private float hitDelay = 0.18f;          // when the sword lands
    [SerializeField] private float[] hitStops = { 0.06f, 0.1f, 0.13f };    // how long the 1st, 2nd and 3rd hit stop the game
    [SerializeField] private float killHitStopBonus = 0.05f;   // a deadly hit stops the game a bit longer
    [SerializeField] private float[] hitPush = { 0.45f, 0.8f, 1.4f };     // knockback of the 1st, 2nd and 3rd hit
    [SerializeField] private float[] hitShake = { 0.09f, 0.15f, 0.22f };  // camera shake, in world units
    [SerializeField] private float[] hitStagger = { 0.3f, 0.4f, 0.6f };  // how long the enemy cannot act
    [SerializeField] private Sprite[] hitFlash;                 // drawn where the sword lands
    [SerializeField] private Sprite[] slashArc;                 // bright arc behind the falling blade
    [SerializeField] private Sprite[] slashArcUp;               // behind the rising blade of the 2nd hit
    [SerializeField] private float[] slashSize = { 1f, 1.2f, 1.35f };     // of the 1st, 2nd and 3rd hit
    [SerializeField] private float lungeDistance = 0.22f;      // a small step into every swing
    [SerializeField] private float lungeTime = 0.12f;
    [SerializeField] private float clickMemory = 0.2f;         // a click just before the next swing is possible still counts

    [Header("Taking Damage")]
    [SerializeField] private float hurtHitStopDuration = 0.1f;
    [SerializeField] private float blockHitStopDuration = 0.05f;
    [SerializeField] private float hurtShake = 0.25f;
    [SerializeField] private float hurtDuration = 0.33f;      // length of the hurt animation

    [Header("Slowdown While Attacking")]
    [Range(0f, 1f)]
    [SerializeField] private float attackSpeedMultiplier = 0.35f;
    [SerializeField] private float attackSlowdownDuration = 0.35f;

    [Header("Shield (Guard)")]
    [Range(0f, 1f)]
    [SerializeField] private float guardSpeedMultiplier = 0.4f;
    [SerializeField] private float guardEnergyPerSecond = 15f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Vector2 moveDirection;

    private int comboStep = 0;
    private float lastAttackTime = -10f;
    private float nextStepTime;
    private float hurtEndTime;
    private bool isSwinging;          // the sword has not landed yet
    private int swingHit;             // the 1st, 2nd or 3rd hit of the combo
    private bool hurtAfterSwing;
    private float clickTime = -10f;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        IsGuarding = false;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;   // game is paused (menu open)
        if (Locked) { moveDirection = Vector2.zero; IsGuarding = false; return; }
        moveDirection.x = Input.GetAxisRaw("Horizontal");
        moveDirection.y = Input.GetAxisRaw("Vertical");
        moveDirection = moveDirection.normalized;
        if (!CanMove) moveDirection = Vector2.zero;

        bool isAttacking = (Time.time - lastAttackTime) < attackSlowdownDuration;

        // Keep the shield up while the right mouse button is held
        bool wasGuarding = IsGuarding;
        if (CanFight && Input.GetMouseButton(1) && !isAttacking)
        {
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.currentEnergy > 1f)
                {
                    IsGuarding = true;
                    GameManager.Instance.currentEnergy -= Mathf.Max(3f, guardEnergyPerSecond - 4f * Perks.Rank(PerkId.IronWall)) * Time.deltaTime;
                }
                else
                {
                    IsGuarding = false;
                }
            }
            else
            {
                IsGuarding = true;
            }
        }
        else
        {
            IsGuarding = false;
        }
        if (IsGuarding && !wasGuarding) GuardStartTime = Time.time;

        // Lock the facing direction while attacking or guarding
        if (!isAttacking && !IsGuarding)
        {
            if (moveDirection.x > 0)
                spriteRenderer.flipX = false;
            else if (moveDirection.x < 0)
                spriteRenderer.flipX = true;
        }

        bool isRunning = moveDirection.sqrMagnitude > 0.01f;
        animator.SetBool("isGuarding", IsGuarding && Time.time >= hurtEndTime);   // a hit from behind shows first
        animator.SetBool("isRunning", isRunning && !IsGuarding);

        if (isRunning && Time.time >= nextStepTime)
        {
            nextStepTime = Time.time + (IsGuarding ? stepInterval * 2f : stepInterval);
            GameAudio.Play(a => a.step);
        }

        if (IsGuarding)
        {
            comboStep = 0;
            return;
        }

        if (comboStep > 0 && (Time.time - lastAttackTime) > comboWindow)
        {
            comboStep = 0;
        }

        if (Input.GetMouseButtonDown(0)) clickTime = Time.time;
        if (CanFight && Time.time - clickTime <= clickMemory && CanSwing)
        {
            clickTime = -10f;
            Attack();
        }
    }

    public float MoveSpeed => (moveSpeed + 0.7f * Perks.Rank(PerkId.FleetFoot)) * (CanFight ? Gear.Speed : 1f)   // the worker wears no armor
                              * (PlayerAbilities.Instance != null ? PlayerAbilities.Instance.SpeedMultiplier : 1f);

    public Vector2 ClampToBounds(Vector2 position) =>
        new Vector2(Mathf.Clamp(position.x, minBounds.x, maxBounds.x), Mathf.Clamp(position.y, minBounds.y, maxBounds.y));

    void FixedUpdate()
    {
        if (Locked) return;   // the ability moves the player itself
        bool isAttacking = (Time.time - lastAttackTime) < attackSlowdownDuration;

        float speed = MoveSpeed;
        float currentSpeed = speed;
        if (IsGuarding)
            currentSpeed = speed * (guardSpeedMultiplier + 0.1f * Perks.Rank(PerkId.IronWall));
        else if (isAttacking)
            currentSpeed = speed * attackSpeedMultiplier;

        Vector2 newPosition = rb.position + moveDirection * currentSpeed * Time.fixedDeltaTime;
        if (Time.time - lastAttackTime < lungeTime) newPosition += (FacingLeft ? Vector2.left : Vector2.right) * (lungeDistance / lungeTime * Time.fixedDeltaTime);
        newPosition.x = Mathf.Clamp(newPosition.x, minBounds.x, maxBounds.x);
        newPosition.y = Mathf.Clamp(newPosition.y, minBounds.y, maxBounds.y);
        rb.MovePosition(newPosition);
    }

    // Returns true if the shield blocks a hit coming from the attacker's position (front side only)
    public bool IsBlockedByShield(Vector2 attackerPosition)
    {
        if (!IsGuarding) return false;

        Vector2 offset = attackerPosition - (Vector2)transform.position;
        if (offset.sqrMagnitude < 0.001f) return true;

        // Facing direction (flipX false = right, true = left)
        Vector2 facing = spriteRenderer.flipX ? Vector2.left : Vector2.right;

        // Positive dot product means the attacker is in front of the player
        return Vector2.Dot(facing, offset.normalized) > 0f;
    }

    // Called by the GameManager when the player loses health
    public void OnDamaged(bool blocked)
    {
        if (HitStop.Instance != null)
            HitStop.Instance.Play(blocked ? blockHitStopDuration : hurtHitStopDuration);
        CameraFollow.Shake(blocked ? hurtShake * 0.4f : hurtShake);

        if (blocked || !CanFight) return;   // the shield stays up; the worker has no hurt animation
        if (isSwinging) hurtAfterSwing = true;
        else PlayHurt();
    }

    private void PlayHurt()
    {
        hurtAfterSwing = false;
        hurtEndTime = Time.time + hurtDuration;
        animator.SetTrigger("Hurt");
    }

    private void Attack()
    {
        if (!CanSwing) return;

        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.currentEnergy < attackEnergyCost)
            {
                Debug.Log("Not enough energy! You need to rest.");
                return;
            }
            GameManager.Instance.currentEnergy -= attackEnergyCost;
        }

        lastAttackTime = Time.time;
        GameAudio.Play(a => a.sword);
        animator.speed = Berserk ? 1.3f : 1f;

        if (comboStep == 0)
        {
            comboStep = 1;
            animator.ResetTrigger("Attack2");
            animator.SetTrigger("Attack1");
            StartCoroutine(HitAfterDelay(firstHitDamage, 1));
        }
        else if (comboStep == 1)
        {
            comboStep = Perks.Has(PerkId.ThirdEdge) ? 2 : 0;
            animator.ResetTrigger("Attack1");
            if (Perks.Has(PerkId.Whirlwind) && PlayerAbilities.Instance != null && PlayerAbilities.Instance.PlayWhirlwind())
                StartCoroutine(HitAfterDelay(secondHitDamage, 2));
            else
            {
                animator.SetTrigger("Attack2");
                StartCoroutine(HitAfterDelay(secondHitDamage, 2));
            }
        }
        else
        {
            comboStep = 0;   // Third Edge: a heavy finisher
            animator.ResetTrigger("Attack2");
            animator.SetTrigger("Attack1");
            StartCoroutine(FinisherGlow());
            StartCoroutine(HitAfterDelay(Perks.Rank(PerkId.ThirdEdge) >= 2 ? 60 : 45, 3));
        }
    }

    bool CanSwing => Time.time - lastAttackTime >= minTimeBetweenHits * (Berserk ? 0.75f : 1f);

    bool Berserk => Perks.Has(PerkId.BerserkBlood) && GameManager.Instance != null
                    && GameManager.Instance.currentHealth < GameManager.Instance.maxHealth * 0.5f;

    IEnumerator FinisherGlow()
    {
        spriteRenderer.color = new Color(1f, 1f, 0.7f);
        yield return new WaitForSeconds(0.25f);
        spriteRenderer.color = Color.white;
    }

    private IEnumerator HitAfterDelay(int damage, int hit)
    {
        isSwinging = true;
        swingHit = hit;
        yield return new WaitForSeconds(hitDelay * (Berserk ? 0.8f : 1f));
        isSwinging = false;
        if (!CanFight) yield break;   // day came while swinging

        if (hit == 2) damage = Mathf.RoundToInt(damage * Gear.SecondHit);
        int total = PlayerAbilities.Instance != null ? PlayerAbilities.Instance.SwordDamage(damage) : damage;
        SwordArea(hit, out Vector2 center, out float radius);
        ShowSlash(hit);
        HitArea(center, radius, total, hitPush[hit - 1] * Gear.Push, hitShake[hit - 1], DamageSource.Sword, hitStagger[hit - 1], hitStops[hit - 1]);
        if (hit == 2 && Perks.Has(PerkId.SwordWave) && PlayerAbilities.Instance != null) PlayerAbilities.Instance.LaunchSwordWave();
        if (hurtAfterSwing) PlayHurt();
    }

    // The arc follows the player; the second swing goes upwards, and Wide Arc makes it as large as the reach
    private void ShowSlash(int hit)
    {
        if (hit == 2 && Perks.Has(PerkId.Whirlwind)) return;   // has its own drawing
        float wide = 0.35f * (Perks.Rank(PerkId.WideArc) + Gear.Reach);
        var offset = new Vector2((FacingLeft ? -1f : 1f) * (0.14f + 0.5f * wide), 0.47f);
        SpriteRenderer arc = Fx.Play(hit == 2 ? slashArcUp : slashArc, (Vector2)transform.position + offset, 22f, slashSize[hit - 1] * (1f + wide), FacingLeft);
        if (arc == null) return;
        if (hit == 3) arc.color = new Color(1f, 0.85f, 0.45f);
        arc.transform.SetParent(transform, true);
    }

    // The circle that a hit of the combo reaches
    private void SwordArea(int hit, out Vector2 center, out float radius)
    {
        if (hit == 2 && Perks.Has(PerkId.Whirlwind))
        {
            center = transform.position + Vector3.up * 0.3f;
            radius = 1.7f;
            return;
        }
        int wide = Perks.Rank(PerkId.WideArc) + Gear.Reach;
        center = (Vector2)transform.position + (FacingLeft ? Vector2.left : Vector2.right) * (attackDistance + 0.35f * wide);
        radius = attackRadius * (1f + 0.35f * wide);
    }

    // The sword is on its way and will hit this enemy
    public bool IsStriking(Skull enemy)
    {
        if (!isSwinging) return false;
        SwordArea(swingHit, out Vector2 center, out float radius);
        return Vector2.Distance(enemy.GetComponent<Collider2D>().ClosestPoint(center), center) <= radius;
    }

    // Damages every Skull in the circle and staggers it; returns how many were hit
    public int HitArea(Vector2 center, float radius, int damage, float push = 0f, float shake = 0.15f,
                       DamageSource source = DamageSource.Sword, float stagger = 0.5f, float stop = 0.1f)
    {
        int count = 0;
        bool killed = false;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, radius))
        {
            if (!hit.TryGetComponent(out Skull skull) || !skull.IsAlive) continue;
            Vector2 chest = (Vector2)skull.transform.position + Vector2.up * 0.4f;
            Vector2 toPlayer = (Vector2)transform.position + Vector2.up * 0.4f - chest;
            Fx.Play(hitFlash, chest + Vector2.ClampMagnitude(toPlayer, 0.25f), 20f, stop >= 0.1f ? 1.4f : 1f, FacingLeft);
            skull.Stagger(stagger);
            skull.TakeHit(damage, transform.position, source);
            if (push > 0f) skull.Push(transform.position, push);
            killed |= !skull.IsAlive;
            count++;
        }

        if (count == 0) return 0;
        if (source == DamageSource.Sword) GameAudio.Play(Gear.HitSound);
        else GameAudio.Play(a => a.hitThud);
        CameraFollow.Kick((FacingLeft ? Vector2.left : Vector2.right) * (killed ? shake * 1.5f : shake));
        if (HitStop.Instance != null) HitStop.Instance.Play(stop + (killed ? killHitStopBonus : 0f));
        CameraFollow.Shake(killed ? shake * 1.5f : shake);
        return count;
    }

    void OnDrawGizmosSelected()
    {
        float directionSign = (spriteRenderer != null && spriteRenderer.flipX) ? -1f : 1f;
        Vector2 hitCenter = (Vector2)transform.position + new Vector2(directionSign * attackDistance, 0f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(hitCenter, attackRadius);
    }
}
