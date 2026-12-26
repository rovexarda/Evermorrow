using System.Collections;
using UnityEngine;

// Everything the level-up perks add to the player: new keys (dash, slam, war cry),
// shield tricks, buffs from kills and the once-a-night or once-a-run rescues.
public class PlayerAbilities : MonoBehaviour
{
    public static PlayerAbilities Instance;

    [Header("Frames (horizontal sheets, 192 px)")]
    [SerializeField] private Sprite[] heavyAttackFrames;
    [SerializeField] private int heavyImpactFrame = 4;
    [SerializeField] private Sprite[] whirlwindFrames;
    [SerializeField] private Sprite[] shieldBashFrames;
    [SerializeField] private Sprite[] warCryFrames;
    [SerializeField] private float framesPerSecond = 14f;

    [Header("Effects")]
    [SerializeField] private Sprite[] swordWaveFrames;
    [SerializeField] private Sprite[] fireBurstFrames;
    [SerializeField] private Sprite[] emberFrames;
    [SerializeField] private Sprite[] dustFrames;
    [SerializeField] private Sprite[] explosionFrames;

    [Header("Keys")]
    [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;
    [SerializeField] private KeyCode slamKey = KeyCode.E;
    [SerializeField] private KeyCode warCryKey = KeyCode.Q;

    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public float SpeedMultiplier => Time.time < hitAndRunUntil ? 1.3f : 1f;
    public float Armor { get; private set; }

    private PlayerController controller;
    private PlayerRole role;
    private Rigidbody2D body;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private DayNightCycle cycle;

    private float invulnerableUntil, hitAndRunUntil;
    private float nextDash, nextSlam, nextWarCry, nextBash;
    private int momentumStacks, killsForVampire, storedAnger;
    private bool secondWindUsed, phoenixUsed, wasGuarding, playingFrames;
    private float nextEmber, nextBulldoze, beaconHealth;

    void Awake()
    {
        Instance = this;
        controller = GetComponent<PlayerController>();
        role = GetComponent<PlayerRole>();
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        Skull.Killed += OnSkullKilled;
        cycle = FindFirstObjectByType<DayNightCycle>();
        if (cycle != null) cycle.NightStarted += OnNightStarted;
    }

    void OnDisable()
    {
        Skull.Killed -= OnSkullKilled;
        if (cycle != null) cycle.NightStarted -= OnNightStarted;
        Skull.Decoy = null;
    }

    void OnNightStarted()
    {
        secondWindUsed = false;
        int armor = Perks.Rank(PerkId.MorningArmor);
        Armor = armor == 0 ? 0 : armor == 1 ? 25 : 40;
        momentumStacks = 0;
    }

    bool Fighting => controller.CanFight && (GameManager.Instance == null || !GameManager.Instance.IsDead);

    void Update()
    {
        if (Time.timeScale == 0f || !Fighting) { wasGuarding = false; return; }
        var gm = GameManager.Instance;

        if (!controller.Locked)
        {
            if (Perks.Has(PerkId.ShadowDash) && Input.GetKeyDown(dashKey) && Time.time >= nextDash && Spend(20f)) StartCoroutine(Dash());
            else if (Perks.Has(PerkId.LeapSlam) && Input.GetKeyDown(slamKey) && Time.time >= nextSlam && Spend(25f)) StartCoroutine(LeapSlam());
            else if (Perks.Has(PerkId.WarCry) && Input.GetKeyDown(warCryKey) && Time.time >= nextWarCry) StartCoroutine(WarCry());
        }

        // Shield Bash: lowering the shield after holding it a moment
        bool guarding = PlayerController.IsGuarding;
        if (wasGuarding && !guarding && !controller.Locked && Perks.Has(PerkId.ShieldBash)
            && Time.time - controller.GuardStartTime > 0.15f && Time.time >= nextBash && !Input.GetMouseButton(0))
            StartCoroutine(ShieldBash());
        wasGuarding = guarding;

        if (guarding && Perks.Has(PerkId.Bulldozer) && controller.MoveInput.sqrMagnitude > 0.01f && Time.time >= nextBulldoze)
        {
            nextBulldoze = Time.time + 0.1f;
            Vector2 front = (Vector2)transform.position + Facing * 0.7f;
            foreach (var hit in Physics2D.OverlapCircleAll(front, 0.8f))
                if (hit.TryGetComponent(out Skull skull)) skull.Push(transform.position, 0.25f);
        }

        if (Perks.Has(PerkId.TrailOfEmbers) && cycle != null && cycle.IsNight && Time.time >= nextEmber
            && controller.MoveInput.sqrMagnitude > 0.01f)
        {
            nextEmber = Time.time + 0.3f;
            SpawnEmber(transform.position);
        }

        if (Perks.Has(PerkId.BeaconRepair) && gm != null && NearTower(3.5f))
        {
            gm.currentEnergy = Mathf.Min(gm.maxEnergy, gm.currentEnergy + 5f * Time.deltaTime);
            beaconHealth += 2f * Time.deltaTime;
            if (beaconHealth >= 1f && gm.currentHealth < gm.maxHealth)
            {
                int whole = (int)beaconHealth;
                gm.currentHealth = Mathf.Min(gm.maxHealth, gm.currentHealth + whole);
                beaconHealth -= whole;
            }
        }
    }

    Vector2 Facing => controller.FacingLeft ? Vector2.left : Vector2.right;

    bool Spend(float energy)
    {
        var gm = GameManager.Instance;
        if (gm == null) return true;
        if (gm.currentEnergy < energy) return false;
        gm.currentEnergy -= energy;
        return true;
    }

    public bool NearTower(float distance)
    {
        foreach (var tower in ArcherTower.All)
            if (Vector2.Distance(tower.transform.position, transform.position) <= distance) return true;
        return false;
    }

    // ---------- Sword ----------

    public int SwordDamage(int damage)
    {
        float multiplier = 1f + 0.1f * momentumStacks + PotionBelt.DamageBonus + Gear.SwordBonus;
        if (Perks.Has(PerkId.GlassBlade)) multiplier += 0.6f;
        var gm = GameManager.Instance;
        if (Perks.Has(PerkId.BerserkBlood) && gm != null && gm.currentHealth < gm.maxHealth * 0.5f) multiplier += 0.5f;
        int total = Mathf.RoundToInt(damage * multiplier) + storedAnger;
        storedAnger = 0;
        return total;
    }

    // Returns false when the frames are missing; the normal second hit plays then
    public bool PlayWhirlwind()
    {
        if (whirlwindFrames == null || whirlwindFrames.Length == 0 || playingFrames) return false;
        StartCoroutine(PlayFrames(whirlwindFrames, framesPerSecond * 1.4f, false));
        return true;
    }

    public void LaunchSwordWave()
    {
        var wave = new GameObject("SwordWave");
        wave.transform.position = transform.position + Vector3.up * 0.4f + (Vector3)(Facing * 0.6f);
        wave.AddComponent<SpriteRenderer>();
        wave.AddComponent<SwordWave>().Launch(Facing, swordWaveFrames, 20);
    }

    IEnumerator LeapSlam()
    {
        nextSlam = Time.time + 4f;
        controller.Locked = true;
        yield return PlayFrames(heavyAttackFrames, framesPerSecond, true, heavyImpactFrame, () =>
        {
            controller.HitArea(transform.position + Vector3.up * 0.2f, 2.5f, SwordDamage(55), 1.2f, 0.3f, DamageSource.Ability);
            Fx.Play(dustFrames, transform.position, 12f, 2.2f);
            GameAudio.Play(a => a.treeFall);
        });
        controller.Locked = false;
    }

    IEnumerator WarCry()
    {
        nextWarCry = Time.time + 15f;
        controller.Locked = true;
        GameAudio.Play(a => a.shield);
        Fx.Ring(transform.position + Vector3.up * 0.4f, new Color(1f, 0.9f, 0.5f), 4f, 0.4f);
        foreach (var skull in Skull.All)
            if (Vector2.Distance(skull.transform.position, transform.position) <= 4f) skull.Flee(transform.position, 2f);
        if (warCryFrames != null && warCryFrames.Length > 0) yield return PlayFrames(warCryFrames, framesPerSecond, true);
        else yield return new WaitForSeconds(0.25f);
        controller.Locked = false;
    }

    IEnumerator ShieldBash()
    {
        nextBash = Time.time + 3f;
        controller.Locked = true;
        int damage = Perks.Rank(PerkId.ShieldBash) >= 2 ? 25 : 15;
        void Bash()
        {
            Vector2 center = (Vector2)transform.position + Facing * 0.9f + Vector2.up * 0.2f;
            controller.HitArea(center, 1.1f, damage, 2.5f, 0.2f, DamageSource.Ability);
            GameAudio.Play(a => a.shield);
        }
        if (shieldBashFrames != null && shieldBashFrames.Length > 0)
            yield return PlayFrames(shieldBashFrames, framesPerSecond, true, shieldBashFrames.Length / 2, Bash);
        else { Bash(); yield return new WaitForSeconds(0.15f); }
        controller.Locked = false;
    }

    // ---------- Dash ----------

    IEnumerator Dash()
    {
        nextDash = Time.time + 1.4f;
        controller.Locked = true;
        Vector2 direction = controller.MoveInput.sqrMagnitude > 0.01f ? controller.MoveInput.normalized : Facing;
        if (direction.x != 0f) spriteRenderer.flipX = direction.x < 0f;
        animator.SetTrigger("Dash");
        GameAudio.Play(a => a.sword);
        invulnerableUntil = Time.time + 0.25f;

        if (Perks.Has(PerkId.Decoy)) StartCoroutine(Decoy(transform.position));

        const float distance = 3.5f, duration = 0.2f;
        var cut = new System.Collections.Generic.HashSet<Skull>();
        for (float t = 0f; t < duration; t += Time.fixedDeltaTime)
        {
            Vector2 next = controller.ClampToBounds(body.position + direction * (distance / duration) * Time.fixedDeltaTime);
            body.MovePosition(next);
            if (Perks.Has(PerkId.GhostBlade))
                foreach (var hit in Physics2D.OverlapCircleAll(next + Vector2.up * 0.3f, 0.7f))
                    if (hit.TryGetComponent(out Skull skull) && cut.Add(skull)) skull.TakeHit(30, body.position, DamageSource.Ability);
            if (Perks.Has(PerkId.TrailOfEmbers)) SpawnEmber(next);
            yield return new WaitForFixedUpdate();
        }
        controller.Locked = false;
    }

    IEnumerator Decoy(Vector3 position)
    {
        var shadow = new GameObject("Decoy");
        shadow.transform.position = position;
        var r = shadow.AddComponent<SpriteRenderer>();
        r.sprite = spriteRenderer.sprite;
        r.flipX = spriteRenderer.flipX;
        r.color = new Color(0.3f, 0.3f, 0.6f, 0.7f);
        r.sortingLayerID = spriteRenderer.sortingLayerID;
        r.sortingOrder = spriteRenderer.sortingOrder;
        Skull.Decoy = shadow.transform;
        for (float t = 0f; t < 2f; t += Time.deltaTime)
        {
            r.color = new Color(0.3f, 0.3f, 0.6f, 0.7f * (1f - t / 2f * 0.6f));
            yield return null;
        }
        if (Skull.Decoy == shadow.transform) Skull.Decoy = null;
        Destroy(shadow);
    }

    void SpawnEmber(Vector2 position)
    {
        var ember = new GameObject("Ember");
        ember.transform.position = position;
        ember.AddComponent<SpriteRenderer>();
        ember.AddComponent<Ember>().Burn(emberFrames, Perks.Rank(PerkId.TrailOfEmbers) >= 2 ? 14f : 8f, 2.5f);
    }

    public void FireBurst(Vector2 at)
    {
        if (fireBurstFrames != null && fireBurstFrames.Length > 0) Fx.Play(fireBurstFrames, at + Vector2.up * 0.3f, 14f, 1.2f);
        else Fx.Play(explosionFrames, at + Vector2.up * 0.3f, 16f, 0.9f);
        GameAudio.Play(a => a.skullDie);
    }

    // ---------- Shield ----------

    public bool TryParry(Skull attacker)
    {
        if (!Perks.Has(PerkId.PerfectParry) || Time.time - controller.GuardStartTime > 0.25f) return false;
        if (attacker != null) attacker.Stun(1.5f);
        var gm = GameManager.Instance;
        if (gm != null) gm.currentEnergy = Mathf.Min(gm.maxEnergy, gm.currentEnergy + 15f);
        StartCoroutine(Tint(Color.white * 2f, 0.12f));
        Fx.Ring(transform.position + Vector3.up * 0.4f, Color.white, 1.4f, 0.2f);
        return true;
    }

    public void OnBlocked(int prevented, Skull attacker)
    {
        if (Perks.Has(PerkId.StoredAnger)) storedAnger += prevented * 2;
        int spikes = Perks.Rank(PerkId.SpikedRim);
        if (spikes > 0 && attacker != null && attacker.IsAlive)
        {
            attacker.TakeHit(6 + 12 * spikes, transform.position, DamageSource.Ability);
            attacker.Push(transform.position, 0.8f);
        }
    }

    // ---------- Health ----------

    public int AbsorbWithArmor(int damage)
    {
        if (Armor <= 0f || damage <= 0) return damage;
        float taken = Mathf.Min(Armor, damage);
        Armor -= taken;
        StartCoroutine(Tint(new Color(0.6f, 0.8f, 1f), 0.1f));
        return damage - Mathf.RoundToInt(taken);
    }

    public void OnHealthLost(int damage, bool blocked)
    {
        if (!blocked && damage > 0) momentumStacks = 0;
        var gm = GameManager.Instance;
        if (gm == null || secondWindUsed || !Perks.Has(PerkId.SecondWind)) return;
        if (gm.currentHealth > 0 && gm.currentHealth < gm.maxHealth * 0.25f)
        {
            secondWindUsed = true;
            gm.currentHealth = Mathf.Min(gm.maxHealth, gm.currentHealth + 30);
            gm.currentEnergy = Mathf.Min(gm.maxEnergy, gm.currentEnergy + 25f);
            PushAll(2.5f);
            GameAudio.Play(a => a.heal);
            Fx.Ring(transform.position + Vector3.up * 0.4f, new Color(0.5f, 1f, 0.6f), 2.5f, 0.35f);
        }
    }

    public bool TryRevive()
    {
        if (phoenixUsed || !Perks.Has(PerkId.PhoenixFeather)) return false;
        phoenixUsed = true;
        GameManager.Instance.currentHealth = 50;
        PushAll(3f);
        invulnerableUntil = Time.time + 1.5f;
        GameAudio.Play(a => a.heal);
        Fx.Play(fireBurstFrames, transform.position + Vector3.up * 0.4f, 12f, 2f);
        Fx.Ring(transform.position + Vector3.up * 0.4f, new Color(1f, 0.6f, 0.2f), 3f, 0.4f);
        return true;
    }

    void PushAll(float radius)
    {
        foreach (var skull in Skull.All.ToArray())
            if (Vector2.Distance(skull.transform.position, transform.position) <= radius) skull.Push(transform.position, 1.5f);
    }

    // ---------- Kills ----------

    void OnSkullKilled(Skull skull, DamageSource source)
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (Perks.Has(PerkId.BoneBurst))
        {
            Vector2 at = skull.transform.position;
            StartCoroutine(BoneBurst(at));
        }
        if (Perks.Has(PerkId.SpoilsOfWar) && Random.value < (Perks.Rank(PerkId.SpoilsOfWar) >= 2 ? 0.5f : 0.35f)) gm.goldCount += 3;
        if (Perks.Has(PerkId.Momentum)) momentumStacks = Mathf.Min(5, momentumStacks + 1);
        if (Perks.Has(PerkId.HitAndRun)) hitAndRunUntil = Time.time + 2f;
        int adrenaline = Perks.Rank(PerkId.BattleAdrenaline);
        if (adrenaline > 0) gm.currentEnergy = Mathf.Min(gm.maxEnergy, gm.currentEnergy + 8f * adrenaline);
        if (Perks.Has(PerkId.VampiricEdge) && ++killsForVampire >= 3)
        {
            killsForVampire = 0;
            gm.currentHealth = Mathf.Min(gm.maxHealth, gm.currentHealth + 5);
            StartCoroutine(Tint(new Color(1f, 0.6f, 0.6f), 0.15f));
        }
    }

    IEnumerator BoneBurst(Vector2 at)
    {
        yield return null;   // after the dead Skull is gone
        Fx.Play(explosionFrames, at + Vector2.up * 0.3f, 16f, 0.9f);
        foreach (var hit in Physics2D.OverlapCircleAll(at, 1.5f))
            if (hit.TryGetComponent(out Skull other) && other.IsAlive) other.TakeHit(15, at, DamageSource.Ability);
    }

    // ---------- Helpers ----------

    // Shows the frames instead of the Animator; calls onImpact at the impact frame
    IEnumerator PlayFrames(Sprite[] frames, float fps, bool keepStill, int impactFrame = -1, System.Action onImpact = null)
    {
        if (frames == null || frames.Length == 0)
        {
            onImpact?.Invoke();
            yield break;
        }
        playingFrames = true;
        animator.enabled = false;
        for (int i = 0; i < frames.Length; i++)
        {
            spriteRenderer.sprite = frames[i];
            if (i == impactFrame) onImpact?.Invoke();
            yield return new WaitForSeconds(1f / fps);
        }
        animator.enabled = true;
        playingFrames = false;
    }

    IEnumerator Tint(Color color, float seconds)
    {
        spriteRenderer.color = color;
        yield return new WaitForSeconds(seconds);
        spriteRenderer.color = Color.white;
    }
}
