using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class WorkerActions : MonoBehaviour
{
    [Header("Knife (left click)")]
    [SerializeField] private float swingCooldown = 0.45f;
    [SerializeField] private float hitDelay = 0.15f;   // the knife lands a bit after the click
    [SerializeField] private float reach = 0.6f;
    [SerializeField] private float hitRadius = 0.7f;

    [Header("Gathering (hold Space)")]
    [SerializeField] private Sprite[] axeFrames;
    [FormerlySerializedAs("hammerFrames")]
    [SerializeField] private Sprite[] pickaxeFrames;
    [SerializeField] private int axeImpactFrame = 3;     // the frame where the axe hits the tree
    [FormerlySerializedAs("hammerImpactFrame")]
    [SerializeField] private int pickaxeImpactFrame = 3;
    [SerializeField] private float toolFramesPerSecond = 10f;
    [SerializeField] private float gatherRange = 1f;

    private PlayerRole role;
    private PlayerController controller;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private float nextSwingTime;

    private bool isGathering;
    private Harvestable gatherTarget;
    private float gatherStartTime;
    private int lastStep;

    void Awake()
    {
        role = GetComponent<PlayerRole>();
        controller = GetComponent<PlayerController>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;   // game is paused (menu open)
        if (isGathering)
        {
            UpdateGathering();
            return;
        }
        if (!role.IsWorker) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            Harvestable target = FindClosestHarvestable();
            if (target != null) StartGathering(target);
        }
        else if (Input.GetMouseButtonDown(0) && Time.time >= nextSwingTime)
        {
            StartCoroutine(Swing());
        }
    }

    // ---------- Gathering ----------

    void StartGathering(Harvestable target)
    {
        isGathering = true;
        gatherTarget = target;
        gatherStartTime = Time.time;
        lastStep = -1;

        controller.CanMove = false;
        animator.enabled = false;   // we show the tool frames ourselves
        spriteRenderer.flipX = target.transform.position.x < transform.position.x;
    }

    void UpdateGathering()
    {
        bool keepGoing = Input.GetKey(KeyCode.Space) && role.IsWorker
                         && gatherTarget != null && !gatherTarget.IsDepleted;
        if (!keepGoing)
        {
            StopGathering();
            return;
        }

        bool isTree = gatherTarget.Type == Harvestable.Kind.Tree;
        Sprite[] frames = isTree ? axeFrames : pickaxeFrames;
        int impactFrame = isTree ? axeImpactFrame : pickaxeImpactFrame;

        float fps = toolFramesPerSecond * (1f + 0.3f * Perks.Rank(PerkId.SharpTools));
        int step = (int)((Time.time - gatherStartTime) * fps);
        int frame = step % frames.Length;
        spriteRenderer.sprite = frames[frame];

        if (step != lastStep && frame == impactFrame) gatherTarget.Hit();
        lastStep = step;
    }

    void StopGathering()
    {
        isGathering = false;
        gatherTarget = null;
        animator.enabled = true;
        controller.CanMove = true;
    }

    Harvestable FindClosestHarvestable()
    {
        Vector2 center = (Vector2)transform.position + Vector2.up * 0.3f;
        Harvestable closest = null;
        float closestDistance = float.MaxValue;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, gatherRange))
        {
            if (!hit.TryGetComponent(out Harvestable target) || target.IsDepleted) continue;

            float distance = Vector2.Distance(center, hit.ClosestPoint(center));
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = target;
            }
        }
        return closest;
    }

    // ---------- Knife ----------

    IEnumerator Swing()
    {
        nextSwingTime = Time.time + swingCooldown;
        animator.SetTrigger("Attack1");
        GameAudio.Play(a => a.knife);
        yield return new WaitForSeconds(hitDelay);

        Sheep target = FindClosestSheep();
        if (target != null) target.TakeHit(transform.position);
    }

    Sheep FindClosestSheep()
    {
        Vector2 center = HitCenter();
        Sheep closest = null;
        float closestDistance = float.MaxValue;

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, hitRadius))
        {
            if (!hit.TryGetComponent(out Sheep sheep)) continue;

            float distance = Vector2.Distance(center, sheep.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = sheep;
            }
        }
        return closest;
    }

    Vector2 HitCenter()
    {
        float side = spriteRenderer.flipX ? -1f : 1f;
        return (Vector2)transform.position + new Vector2(side * reach, 0.3f);
    }
}