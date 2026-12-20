using System.Collections;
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

    private static readonly float[] BuildFrames = { 0.45f, 1.12f, 0.95f, 1f };   // height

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
            yield return new WaitForSeconds(0.06f);
        }
        transform.localScale = Vector3.one;

        while (true)
        {
            Skull target = FindClosestSkull();
            if (target != null) yield return Shoot(target);

            // breathe until the next shot
            float end = Time.time + timeBetweenShots;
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
                Arrow arrow = Instantiate(arrowPrefab, archer.transform.position + Vector3.up * bowHeight, Quaternion.identity);
                arrow.Fly(target, arrowDamage);
                GameAudio.Play(a => a.bowShot);
            }
            yield return new WaitForSeconds(1f / framesPerSecond);
        }
    }

    Skull FindClosestSkull()
    {
        Skull closest = null;
        float best = range;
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
