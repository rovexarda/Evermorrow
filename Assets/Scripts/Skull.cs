using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A night enemy: walks to the player, swings its sword when close, dies after enough sword hits
[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public class Skull : MonoBehaviour
{
    [Header("Frames")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private float framesPerSecond = 10f;

    [Header("Combat")]
    [SerializeField] private int health = 50;
    [SerializeField] private float moveSpeed = 1.8f;
    [SerializeField] private float attackRange = 0.9f;
    [SerializeField] private int attackDamage = 8;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private int attackImpactFrame = 2;   // the frame where the sword lands
    [SerializeField] private GameObject deathEffect;

    public static readonly List<Skull> All = new List<Skull>();   // targets for the archer towers

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Transform player;

    private bool isAttacking;
    private float nextAttackTime;
    private float animationTime;
    private Sprite[] currentFrames;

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
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        if (PlayerController.Instance != null) player = PlayerController.Instance.transform;
    }

    void FixedUpdate()
    {
        if (player == null || isAttacking || health <= 0) return;
        if (GameManager.Instance != null && GameManager.Instance.IsDead) return;   // nothing left to attack

        Vector2 toPlayer = (Vector2)player.position - body.position;
        if (toPlayer.magnitude <= attackRange)
        {
            if (Time.time >= nextAttackTime) StartCoroutine(Attack());
            return;
        }
        body.MovePosition(body.position + toPlayer.normalized * moveSpeed * Time.fixedDeltaTime);
    }

    void Update()
    {
        if (isAttacking || health <= 0) return;

        bool playerDead = GameManager.Instance != null && GameManager.Instance.IsDead;
        bool chasing = player != null && !playerDead && Vector2.Distance(player.position, transform.position) > attackRange;
        Play(chasing ? runFrames : idleFrames);
        if (player != null) spriteRenderer.flipX = player.position.x < transform.position.x;
    }

    // Loops a set of frames
    void Play(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0) return;
        if (frames != currentFrames) { currentFrames = frames; animationTime = 0f; }
        animationTime += Time.deltaTime;
        spriteRenderer.sprite = frames[(int)(animationTime * framesPerSecond) % frames.Length];
    }

    IEnumerator Attack()
    {
        isAttacking = true;
        GameAudio.Play(a => a.skullSwing);
        float frameTime = 1f / framesPerSecond;

        for (int i = 0; i < attackFrames.Length; i++)
        {
            spriteRenderer.sprite = attackFrames[i];
            if (i == attackImpactFrame && player != null &&
                Vector2.Distance(player.position, transform.position) <= attackRange + 0.3f &&
                GameManager.Instance != null)
            {
                GameManager.Instance.TakeDamage(attackDamage, transform.position);
            }
            yield return new WaitForSeconds(frameTime);
        }

        nextAttackTime = Time.time + attackCooldown;
        isAttacking = false;
    }

    // Called by the player's sword
    public void TakeHit(int damage, Vector2 attackerPosition)
    {
        if (health <= 0) return;

        health -= damage;
        if (health <= 0)
        {
            // counted here, not in Die(): skulls that crumble at dawn are not kills
            if (GameManager.Instance != null) GameManager.Instance.skullsDefeated++;
            Die();
            return;
        }

        GameAudio.Play(a => a.skullHit);
        StartCoroutine(Flash());
        Vector2 away = ((Vector2)transform.position - attackerPosition).normalized;
        body.MovePosition(body.position + away * 0.3f);   // small knockback
    }

    IEnumerator Flash()
    {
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