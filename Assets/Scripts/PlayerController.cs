using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;
    public static bool IsGuarding = false;
    public bool CanFight { get; set; } = true;
    public bool CanMove { get; set; } = true;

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
        moveDirection.x = Input.GetAxisRaw("Horizontal");
        moveDirection.y = Input.GetAxisRaw("Vertical");
        moveDirection = moveDirection.normalized;
        if (!CanMove) moveDirection = Vector2.zero;

        bool isAttacking = (Time.time - lastAttackTime) < attackSlowdownDuration;

        // Keep the shield up while the right mouse button is held
        if (CanFight && Input.GetMouseButton(1) && !isAttacking)
        {
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.currentEnergy > 1f)
                {
                    IsGuarding = true;
                    GameManager.Instance.currentEnergy -= guardEnergyPerSecond * Time.deltaTime;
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

        if (CanFight && Input.GetMouseButtonDown(0) && !TowerPlacer.UsesMouse)
        {
            Attack();
        }
    }

    void FixedUpdate()
    {
        bool isAttacking = (Time.time - lastAttackTime) < attackSlowdownDuration;

        float currentSpeed = moveSpeed;
        if (IsGuarding)
            currentSpeed = moveSpeed * guardSpeedMultiplier;
        else if (isAttacking)
            currentSpeed = moveSpeed * attackSpeedMultiplier;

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
        if (Time.time - lastAttackTime < minTimeBetweenHits) return;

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

        if (comboStep == 0)
        {
            comboStep = 1;
            animator.ResetTrigger("Attack2");
            animator.SetTrigger("Attack1");
            StartCoroutine(HitAfterDelay(firstHitDamage));
        }
        else if (comboStep == 1)
        {
            comboStep = 0;
            animator.ResetTrigger("Attack1");
            animator.SetTrigger("Attack2");
            StartCoroutine(HitAfterDelay(secondHitDamage));
        }
    }

    private IEnumerator HitAfterDelay(int damage)
    {
        isSwinging = true;
        yield return new WaitForSeconds(hitDelay);
        isSwinging = false;
        CheckHitArea(damage);
        if (hurtAfterSwing) PlayHurt();
    }

    private void CheckHitArea(int damage)
    {
        float directionSign = spriteRenderer.flipX ? -1f : 1f;
        Vector2 hitCenter = (Vector2)transform.position + new Vector2(directionSign * attackDistance, 0f);

        Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackRadius);
        bool hitSomething = false;

        foreach (Collider2D hit in hits)
        {
            if (hit.TryGetComponent(out Skull skull))
            {
                skull.TakeHit(damage, transform.position);
                hitSomething = true;
            }
        }

        if (hitSomething && HitStop.Instance != null)
            HitStop.Instance.Play(hitStopDuration);
    }

    void OnDrawGizmosSelected()
    {
        float directionSign = (spriteRenderer != null && spriteRenderer.flipX) ? -1f : 1f;
        Vector2 hitCenter = (Vector2)transform.position + new Vector2(directionSign * attackDistance, 0f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(hitCenter, attackRadius);
    }
}
