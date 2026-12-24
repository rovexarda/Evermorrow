using UnityEngine;

// A bone thrown by a Gnoll. Flies straight to where the player stood, so it can be sidestepped;
// a shield blocks it, walls and trees stop it.
[RequireComponent(typeof(SpriteRenderer))]
public class ThrownBone : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;             // spinning
    [SerializeField] private float framesPerSecond = 16f;
    [SerializeField] private float speed = 6.5f;
    [SerializeField] private float maxDistance = 6.5f;
    [SerializeField] private float hitRadius = 0.45f;
    [SerializeField] private float height = 0.45f;        // drawn this far above the ground point it flies over

    private SpriteRenderer spriteRenderer;
    private Vector2 start, ground, direction;
    private int damage;
    private Skull thrower;
    private float age;

    public void Throw(Vector2 from, Vector2 target, int newDamage, Skull newThrower)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        start = ground = from;
        direction = (target - from).normalized;
        damage = newDamage;
        thrower = newThrower;
        spriteRenderer.flipX = direction.x < 0f;
        Show();
    }

    void Update()
    {
        age += Time.deltaTime;
        Vector2 next = ground + direction * speed * Time.deltaTime;

        var player = PlayerController.Instance;
        if (player != null && GameManager.Instance != null && Vector2.Distance(next, player.transform.position) <= hitRadius)
        {
            // a dashing player is not hit: the bone flies on
            var abilities = PlayerAbilities.Instance;
            if (abilities == null || !abilities.IsInvulnerable)
            {
                GameManager.Instance.TakeDamage(damage, start, thrower);
                Destroy(gameObject);
                return;
            }
        }

        if (Vector2.Distance(start, next) >= maxDistance || NavGrid.Instance.WallBetween(ground, next))
        {
            Destroy(gameObject);
            return;
        }
        ground = next;
        Show();
    }

    void Show()
    {
        transform.position = ground + Vector2.up * height;
        if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[(int)(age * framesPerSecond) % frames.Length];
    }
}
