using UnityEngine;
using UnityEngine.Tilemaps;

// A single firefly: drifts randomly over ground tiles, breathes (glow pulses),
// and every so often fades out and reappears somewhere else on the map.
public class Firefly : MonoBehaviour
{
    public Tilemap ground;
    public SpriteRenderer core;
    public SpriteRenderer halo;

    [Header("Movement")]
    public float speed = 0.6f;
    public float wanderStrength = 2.2f;   // how fast the heading drifts
    public float bobAmount = 0.08f;

    [Header("Glow")]
    public float breathPeriod = 2.6f;
    [Range(0f, 1f)] public float minGlow = 0.2f;
    public float coreScale = 3f;
    public float haloScale = 2.6f;

    [Header("Relocation")]
    public float stayMin = 18f;
    public float stayMax = 35f;
    public float fadeTime = 1.5f;

    float heading, seed, phase, stayTimer, fade, baseY;
    bool leaving;

    void Start()
    {
        seed = Random.value * 100f;
        phase = Random.value * Mathf.PI * 2f;
        breathPeriod *= Random.Range(0.85f, 1.15f);
        Relocate();
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // Wander: heading follows smooth noise, turn back at the edge of the ground
        heading += (Mathf.PerlinNoise(Time.time * 0.4f, seed) - 0.5f) * 2f * wanderStrength * dt;
        Vector2 dir = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
        Vector2 pos = new Vector2(transform.position.x, baseY);
        Vector2 next = pos + dir * speed * dt;
        if (OnGround(next)) pos = next;
        else heading += Mathf.PI + Random.Range(-1f, 1f);
        baseY = pos.y;
        float bob = Mathf.Sin(Time.time * 1.7f + phase) * bobAmount;
        transform.position = new Vector3(pos.x, baseY + bob, 0f);

        // Relocation: stay a while, fade out, jump to a new spot, fade in
        stayTimer -= dt;
        if (!leaving && stayTimer <= 0f) leaving = true;
        fade = Mathf.MoveTowards(fade, leaving ? 0f : 1f, dt / fadeTime);
        if (leaving && fade <= 0f) Relocate();

        // Breathing glow
        float b = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f / breathPeriod + phase);
        float glow = Mathf.Lerp(minGlow, 1f, b * b) * fade;
        SetAlpha(core, glow);
        SetAlpha(halo, glow * 0.85f);
        core.transform.localScale = Vector3.one * coreScale * (0.85f + 0.15f * b);
        halo.transform.localScale = Vector3.one * haloScale * (0.75f + 0.25f * b);
    }

    void Relocate()
    {
        Vector2 p = RandomGroundPoint();
        baseY = p.y;
        transform.position = new Vector3(p.x, p.y, 0f);
        heading = Random.value * Mathf.PI * 2f;
        stayTimer = Random.Range(stayMin, stayMax);
        leaving = false;
        fade = 0f;
    }

    bool OnGround(Vector2 p) => ground == null || ground.HasTile(ground.WorldToCell(p));

    Vector2 RandomGroundPoint()
    {
        if (ground == null) return transform.position;
        var b = ground.cellBounds;
        for (int i = 0; i < 100; i++)
        {
            var cell = new Vector3Int(Random.Range(b.xMin, b.xMax), Random.Range(b.yMin, b.yMax), 0);
            if (ground.HasTile(cell))
                return (Vector2)ground.GetCellCenterWorld(cell) + Random.insideUnitCircle * 0.4f;
        }
        return transform.position;
    }

    static void SetAlpha(SpriteRenderer r, float a)
    {
        var c = r.color; c.a = a; r.color = c;
    }
}
