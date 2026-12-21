using UnityEngine;

public class SheepMovement : MonoBehaviour
{
    [SerializeField] private Sprite[] moveFrames;

    [Header("Wander")]
    [SerializeField] private float walkSpeed = 0.6f;
    [SerializeField] private float wanderRadius = 3f;

    [Header("Flee")]
    [SerializeField] private float fleeSpeed = 3.5f;
    [SerializeField] private float fleeTime = 1.2f;

    private static readonly float[] turnAngles = { 0f, 45f, -45f, 90f, -90f };

    private SpriteRenderer spriteRenderer;
    private SpriteFrameAnimator idleAnimation;
    private Vector2 home;
    private Vector2 direction;
    private float stateEndTime;
    private bool isMoving;
    private bool isFleeing;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        idleAnimation = GetComponent<SpriteFrameAnimator>();
        home = transform.position;
        stateEndTime = Time.time + Random.Range(0f, 5f);   // sheep do not start together
    }

    void Update()
    {
        if (Time.time >= stateEndTime)
        {
            if (isMoving) Rest();
            else Wander();
        }
        if (isMoving) Move();
    }

    // Called when the sheep is hit: run directly away from the attacker
    public void FleeFrom(Vector2 attackerPosition)
    {
        Vector2 away = (Vector2)transform.position - attackerPosition;
        if (away.sqrMagnitude < 0.01f) away = Vector2.right;

        isFleeing = true;
        StartMoving(away.normalized, fleeTime);
    }

    void Wander()
    {
        Vector2 target = home + Random.insideUnitCircle * wanderRadius;
        Vector2 path = target - (Vector2)transform.position;
        StartMoving(path.normalized, path.magnitude / walkSpeed);
    }

    void Rest()
    {
        if (isFleeing) home = transform.position;   // settle down in the new place
        isFleeing = false;
        isMoving = false;
        idleAnimation.enabled = true;
        stateEndTime = Time.time + Random.Range(2f, 6f);
    }

    void StartMoving(Vector2 newDirection, float duration)
    {
        direction = newDirection;
        isMoving = true;
        idleAnimation.enabled = false;
        stateEndTime = Time.time + duration;
    }

    void Move()
    {
        float speed = isFleeing ? fleeSpeed * (1f - 0.2f * Perks.Rank(PerkId.ButchersHaul)) : walkSpeed;
        if (!TryStep(speed * Time.deltaTime))
        {
            Rest();
            return;
        }

        if (Mathf.Abs(direction.x) > 0.1f) spriteRenderer.flipX = direction.x < 0f;

        float framesPerSecond = isFleeing ? 14f : 6f;
        spriteRenderer.sprite = moveFrames[(int)(Time.time * framesPerSecond) % moveFrames.Length];
    }

    // Walks forward, or turns a little when something is in the way
    bool TryStep(float distance)
    {
        foreach (float angle in turnAngles)
        {
            Vector2 turned = Quaternion.Euler(0f, 0f, angle) * direction;
            Vector2 next = (Vector2)transform.position + turned * distance;
            if (IsBlocked(next)) continue;

            transform.position = next;
            return true;
        }
        return false;
    }

    bool IsBlocked(Vector2 position)
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(position + Vector2.up * 0.2f, 0.3f))
        {
            // Triggers are other sheep; the player must not block an escape
            if (!hit.isTrigger && !hit.TryGetComponent(out PlayerController _)) return true;
        }
        return false;
    }
}