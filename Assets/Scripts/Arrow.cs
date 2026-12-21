using UnityEngine;

// Flies to its target and hits it. Disappears if the target is already gone.
public class Arrow : MonoBehaviour
{
    [SerializeField] private float speed = 11f;

    private Skull target;
    private int damage;
    private Vector3 start;
    private bool fire;

    public void Fly(Skull newTarget, int newDamage, bool fireArrow = false)
    {
        target = newTarget;
        damage = newDamage;
        fire = fireArrow;
        if (fire) GetComponentInChildren<SpriteRenderer>().color = new Color(1f, 0.55f, 0.25f);
        else if (Perks.Has(PerkId.FrostArrows)) GetComponentInChildren<SpriteRenderer>().color = new Color(0.6f, 0.85f, 1f);
        start = transform.position;
        Aim();
    }

    void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        Aim();
        Vector3 goal = Goal();
        transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
        if (transform.position != goal) return;

        Vector2 at = target.transform.position;
        int frost = Perks.Rank(PerkId.FrostArrows);
        if (frost > 0 && target.IsAlive) target.Slow(frost >= 2 ? 0.55f : 0.4f, 2f);
        target.TakeHit(damage, start, DamageSource.Arrow);
        if (fire)
        {
            if (PlayerAbilities.Instance != null) PlayerAbilities.Instance.FireBurst(at);
            foreach (var col in Physics2D.OverlapCircleAll(at, 1.5f))
                if (col.TryGetComponent(out Skull skull) && skull.IsAlive) skull.TakeHit(20, at, DamageSource.Ability);
        }
        Destroy(gameObject);
    }

    Vector3 Goal() => target.transform.position + Vector3.up * 0.4f;   // the chest, not the feet

    void Aim()
    {
        Vector3 direction = Goal() - transform.position;
        if (direction.sqrMagnitude > 0.001f)
            transform.right = new Vector3(direction.x, direction.y, 0f);
    }
}
