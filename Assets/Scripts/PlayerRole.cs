using UnityEngine;

public class PlayerRole : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private RuntimeAnimatorController workerAnimator;
    [SerializeField] private RuntimeAnimatorController soldierAnimator;

    public bool IsWorker { get; private set; }

    private Animator animator;
    private PlayerController controller;

    void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponent<PlayerController>();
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
    void BecomeSoldier() => SetRole(false);

    void SetRole(bool worker)
    {
        IsWorker = worker;
        controller.CanFight = !worker;
        animator.runtimeAnimatorController = worker ? workerAnimator : soldierAnimator;
    }
}
