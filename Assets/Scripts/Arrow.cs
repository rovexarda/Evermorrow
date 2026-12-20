using UnityEngine;

// Flies to its target and hits it. Disappears if the target is already gone.
public class Arrow : MonoBehaviour
{
    [SerializeField] private float speed = 11f;

    private Skull target;
    private int damage;
    private Vector3 start;

    public void Fly(Skull newTarget, int newDamage)
    {
        target = newTarget;
        damage = newDamage;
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

        target.TakeHit(damage, start);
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
