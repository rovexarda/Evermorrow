using UnityEngine;

public class PlayerRole : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private RuntimeAnimatorController workerAnimator;
    [SerializeField] private RuntimeAnimatorController soldierAnimator;

    public bool IsWorker { get; private set; }

    private Animator animator;
    private PlayerController controller;
    private Rigidbody2D body;
    private Vector3 nightStartPosition;   // where the game starts

    void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
        nightStartPosition = transform.position;
    }

    void OnEnable()
    {
        cycle.DayStarted += BecomeWorker;
        cycle.NightStarted += BecomeSoldier;
    }

    void OnDisable()
    {
        cycle.DayStarted -= BecomeWorker;
        cycle.NightStarted -= BecomeSoldier;
    }

    void Start() => BecomeWorker();   // the game starts in the morning

    void BecomeWorker() => SetRole(true);
    void BecomeSoldier()
    {
        SetRole(false);
        MoveToStart();
    }

    // Every night starts where the game began, not where the day ended
    void MoveToStart()
    {
        transform.position = nightStartPosition;
        if (body != null)
        {
            body.position = nightStartPosition;
            body.linearVelocity = Vector2.zero;
        }
        var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.SnapToTarget();
    }

    void SetRole(bool worker)
    {
        IsWorker = worker;
        controller.CanFight = !worker;
        animator.runtimeAnimatorController = worker ? workerAnimator : soldierAnimator;
    }
}
