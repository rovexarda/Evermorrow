using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A tower the player builds: the archer on top shoots the closest Skull in range
public class ArcherTower : MonoBehaviour
{
    [SerializeField] private SpriteRenderer archer;
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] shootFrames;
    [SerializeField] private float framesPerSecond = 10f;

    [Header("Shooting")]
    [SerializeField] private Arrow arrowPrefab;
    [SerializeField] private float range = 6f;             // measured from the foot of the tower
    [SerializeField] private float timeBetweenShots = 1.2f;
    [SerializeField] private int arrowDamage = 12;
    [SerializeField] private int releaseFrame = 5;         // the frame where the arrow leaves the bow
    [SerializeField] private float bowHeight = 0.35f;

    [Header("Building")]
    [SerializeField] private GameObject buildEffect;       // dust cloud

    public static readonly List<ArcherTower> All = new List<ArcherTower>();   // no two towers too close together

    private int shots;   // every 5th arrow is a fire arrow (Fire Arrows perk)

    public float Range => range + Perks.Rank(PerkId.WarDrum);

    float Cooldown()
    {
        float time = timeBetweenShots * Mathf.Pow(0.82f, Perks.Rank(PerkId.WarDrum));
        var player = PlayerController.Instance;
        if (Perks.Has(PerkId.Captain) && player != null && Vector2.Distance(player.transform.position, transform.position) <= 3f) time *= 0.5f;
        return time;
    }

    private static readonly float[] BuildFrames = { 0.45f, 1.12f, 0.95f, 1f };   // height

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        if (buildEffect != null)
            Destroy(Instantiate(buildEffect, transform.position + Vector3.up * 0.6f, Quaternion.identity), 2f);
        StartCoroutine(Work());
    }

    IEnumerator Work()
    {
        foreach (float height in BuildFrames)
        {
            transform.localScale = new Vector3(2f - height, height, 1f);
            yield return new WaitForSecondsRealtime(0.06f);   // the game is frozen while it is built
        }
        transform.localScale = Vector3.one;

        while (true)
        {
            Skull target = FindClosestSkull();
            if (target != null) yield return Shoot(target);

            // breathe until the next shot
            float end = Time.time + Cooldown();
            do
            {
                archer.sprite = idleFrames[(int)(Time.time * framesPerSecond) % idleFrames.Length];
                yield return null;
            }
            while (Time.time < end);
        }
    }

    IEnumerator Shoot(Skull target)
    {
        for (int i = 0; i < shootFrames.Length; i++)
        {
            if (target != null) archer.flipX = target.transform.position.x < transform.position.x;
            archer.sprite = shootFrames[i];
            if (i == releaseFrame && target != null)
            {
                Vector3 bow = archer.transform.position + Vector3.up * bowHeight;
                shots++;
                bool fire = Perks.Has(PerkId.FireArrows) && shots % 5 == 0;
                Instantiate(arrowPrefab, bow, Quaternion.identity).Fly(target, arrowDamage, fire);

                // Split Shot: more arrows at the Skulls closest to the target
                int extra = Perks.Rank(PerkId.SplitShot);
                if (extra > 0)
                {
                    var others = Skull.All.FindAll(o => o != target && Vector2.Distance(o.transform.position, transform.position) <= Range);
                    Vector3 at = target.transform.position;
                    others.Sort((x, y) => (x.transform.position - at).sqrMagnitude.CompareTo((y.transform.position - at).sqrMagnitude));
                    for (int k = 0; k < extra && k < others.Count; k++)
                        Instantiate(arrowPrefab, bow, Quaternion.identity).Fly(others[k], Mathf.RoundToInt(arrowDamage * 0.75f), false);
                }
                GameAudio.Play(a => a.bowShot);
            }
            yield return new WaitForSeconds(1f / framesPerSecond);
        }
    }

    Skull FindClosestSkull()
    {
        Skull closest = null;
        float best = Range;
        foreach (Skull skull in Skull.All)
        {
            float distance = Vector2.Distance(skull.transform.position, transform.position);
            if (distance > best) continue;
            best = distance;
            closest = skull;
        }
        return closest;
    }
}
