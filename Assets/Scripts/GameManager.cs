using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Health and Energy")]
    public int maxHealth = 100;
    public int currentHealth = 100;
    public float maxEnergy = 100f;
    public float currentEnergy = 100f;

    [Header("Collected Resources")]
    public int woodCount = 0;
    public int goldCount = 0;
    public int meatCount = 0;

    [Header("This Run")]
    public int skullsDefeated = 0;
    public int gnollsDefeated = 0;
    public int minotaursDefeated = 0;
    public int EnemiesDefeated => skullsDefeated + gnollsDefeated + minotaursDefeated;

    public bool IsDead { get; private set; }
    public event Action PlayerDied;        // the death screen listens to this

    [Header("Three-Step Quest Chain")]
    public int activeQuestStep = 1;
    public int requiredWood = 3;
    public int requiredGold = 2;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        LogQuestStatus();
    }

    void Update()
    {
        if (currentEnergy < maxEnergy)
        {
            currentEnergy += (10f + 2f * Perks.Rank(PerkId.BattleAdrenaline)) * Time.deltaTime;
            currentEnergy = Mathf.Clamp(currentEnergy, 0f, maxEnergy);
        }
    }

    // type: "Wood", "Gold" or "Meat"
    public void CollectResource(string type, int amount)
    {
        if (type == "Wood") woodCount += amount;
        else if (type == "Gold") goldCount += amount;
        else if (type == "Meat")
        {
            meatCount += amount;   // stored, spent later (e.g. healing at the dusk camp)
            Debug.Log("Collected meat: " + meatCount);
            return;
        }

        Debug.Log($"Collected -> Wood: {woodCount}/{requiredWood}, Gold: {goldCount}/{requiredGold}");

        if (activeQuestStep == 1 && woodCount >= requiredWood && goldCount >= requiredGold)
        {
            activeQuestStep = 2;
            LogQuestStatus();
        }
    }

    // Directional damage (enemy attacks, arrows): the shield can block it
    public void TakeDamage(int damage, Vector2 attackerPosition) => TakeDamage(damage, attackerPosition, null);

    public void TakeDamage(int damage, Vector2 attackerPosition, Skull attacker)
    {
        if (IsDead) return;
        var abilities = PlayerAbilities.Instance;
        if (abilities != null && abilities.IsInvulnerable) return;   // dashing

        bool blocked = PlayerController.Instance != null && PlayerController.Instance.IsBlockedByShield(attackerPosition);
        if (blocked)
        {
            if (abilities != null && abilities.TryParry(attacker))
            {
                GameAudio.Play(a => a.shield);
                PlayerController.Instance.OnDamaged(true);
                return;
            }
            int full = damage;
            damage = Mathf.RoundToInt(damage * (1f - Gear.BlockedPart));   // the shield stops most of a frontal hit
            currentEnergy = Mathf.Max(0f, currentEnergy - Gear.BlockEnergy);
            if (Time.time - PlayerController.Instance.GuardStartTime <= 0.25f) currentEnergy = Mathf.Min(maxEnergy, currentEnergy + Gear.TimedBlockEnergy);
            if (abilities != null) abilities.OnBlocked(full - damage, attacker);
        }
        else if (PlayerController.IsGuarding && Perks.Has(PerkId.FullGuard))
        {
            damage = Mathf.RoundToInt(damage * 0.4f);   // the shield also covers the back
            blocked = true;
        }

        if (abilities != null) damage = abilities.AbsorbWithArmor(damage);
        ReduceHealth(damage, blocked);
    }

    // Non-directional environmental damage (e.g. fire on the ground)
    public void TakeDamage(int damage)
    {
        ReduceHealth(damage, false);
    }

    private void ReduceHealth(int damage, bool blocked)
    {
        if (IsDead) return;
        damage = Mathf.RoundToInt(damage * Gear.DamageTaken);

        if (blocked) GameAudio.Play(a => a.shield);
        else GameAudio.Play(a => a.playerHurt);

        currentHealth = Mathf.Max(0, currentHealth - damage);
        Debug.Log("Health left: " + currentHealth);
        if (PlayerController.Instance != null) PlayerController.Instance.OnDamaged(blocked);

        if (PlayerAbilities.Instance != null) PlayerAbilities.Instance.OnHealthLost(damage, blocked);

        if (currentHealth <= 0 && PlayerAbilities.Instance != null && PlayerAbilities.Instance.TryRevive()) return;
        if (currentHealth <= 0)
        {
            IsDead = true;
            Debug.Log("Health reached zero!");
            PlayerDied?.Invoke();
        }
    }

    public bool ActivateTower()
    {
        if (activeQuestStep < 2)
        {
            Debug.Log("Locked! Finish quest 1 first (3 Wood, 2 Gold).");
            return false;
        }

        if (activeQuestStep == 2)
        {
            activeQuestStep = 3;
            LogQuestStatus();
            return true;
        }
        return false;
    }

    public void ReachCastle()
    {
        if (activeQuestStep < 3)
        {
            Debug.Log("The castle gate is locked! Activate the watchtower first.");
            return;
        }

        Debug.Log("CONGRATULATIONS! All quests complete, you reached the castle!");
    }

    private void LogQuestStatus()
    {
        string[] questTexts = {
            "QUEST 1: Collect 3 Wood and 2 Gold.",
            "QUEST 2: Go to the Watchtower and activate it.",
            "QUEST 3: Reach the opened Castle gate!"
        };

        for (int i = 0; i < questTexts.Length; i++)
        {
            if (i + 1 == activeQuestStep)
                Debug.Log(">> ACTIVE " + questTexts[i]);
        }
    }
}
