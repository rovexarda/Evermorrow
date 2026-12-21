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
    [SerializeField] private float hitStopDuration = 0.08f;

    [Header("Taking Damage")]
    [SerializeField] private float hurtHitStopDuration = 0.1f;
    [SerializeField] private float blockHitStopDuration = 0.05f;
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
    private bool hurtAfterSwing;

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

        if (CanFight && Input.GetMouseButtonDown(0))
        {
            Attack();
        }
    }

    public float MoveSpeed => (moveSpeed + 0.7f * Perks.Rank(PerkId.FleetFoot))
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
        float gap = minTimeBetweenHits * (Berserk ? 0.75f : 1f);
        if (Time.time - lastAttackTime < gap) return;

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
        yield return new WaitForSeconds(hitDelay * (Berserk ? 0.8f : 1f));
        isSwinging = false;
        if (!CanFight) yield break;   // day came while swinging

        int total = PlayerAbilities.Instance != null ? PlayerAbilities.Instance.SwordDamage(damage) : damage;
        float push = hit == 3 ? 1.0f : 0f;
        if (hit == 2 && Perks.Has(PerkId.Whirlwind))
            HitArea(transform.position + Vector3.up * 0.3f, 1.7f, total, push);
        else
        {
            float reach = 1f + 0.35f * Perks.Rank(PerkId.WideArc);
            float directionSign = spriteRenderer.flipX ? -1f : 1f;
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(directionSign * (attackDistance + 0.35f * Perks.Rank(PerkId.WideArc)), 0f);
            HitArea(hitCenter, attackRadius * reach, total, push);
        }
        if (hit == 2 && Perks.Has(PerkId.SwordWave) && PlayerAbilities.Instance != null) PlayerAbilities.Instance.LaunchSwordWave();
        if (hurtAfterSwing) PlayHurt();
    }

    // Damages every Skull in the circle; returns how many were hit
    public int HitArea(Vector2 center, float radius, int damage, float push = 0f, DamageSource source = DamageSource.Sword)
    {
        int count = 0;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, radius))
        {
            if (!hit.TryGetComponent(out Skull skull) || !skull.IsAlive) continue;
            skull.TakeHit(damage, transform.position, source);
            if (push > 0f) skull.Push(transform.position, push);
            count++;
        }

        if (count > 0 && HitStop.Instance != null)
            HitStop.Instance.Play(hitStopDuration);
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
