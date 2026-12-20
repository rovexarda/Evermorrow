using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Spawns Skulls around the player when night starts; more each night.
// The night ends early when all of them are dead; if time runs out first, the rest crumble.
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private Skull skullPrefab;
    [SerializeField] private Tilemap ground;              // skulls only appear on land
    [SerializeField] private int firstNightMin = 10;      // the first night spawns a random number in this range
    [SerializeField] private int firstNightMax = 15;
    [SerializeField] private int extraPerNight = 2;
    [SerializeField] private float spawnInterval = 1.5f;
    [SerializeField] private float minDistance = 7f;      // just outside the screen
    [SerializeField] private float maxDistance = 11f;

    private readonly List<Skull> alive = new List<Skull>();

    void OnEnable()
    {
        cycle.NightStarted += OnNightStarted;
        cycle.NightEnded += RemoveSkulls;
        cycle.DayStarted += RemoveSkulls;
    }

    void OnDisable()
    {
        cycle.NightStarted -= OnNightStarted;
        cycle.NightEnded -= RemoveSkulls;
        cycle.DayStarted -= RemoveSkulls;
    }

    void OnNightStarted()
    {
        int count = Random.Range(firstNightMin, firstNightMax + 1) + (cycle.Day - 1) * extraPerNight;
        StartCoroutine(SpawnWave(count));
    }

    void RemoveSkulls()
    {
        StopAllCoroutines();
        foreach (Skull skull in alive)
            if (skull != null) skull.Die();
        alive.Clear();
    }

    IEnumerator SpawnWave(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (TryFindSpawnPoint(out Vector2 point))
                alive.Add(Instantiate(skullPrefab, point, Quaternion.identity));
            yield return new WaitForSeconds(spawnInterval);
        }

        // destroyed skulls compare equal to null; not while the pause menu is open
        yield return new WaitUntil(() => Time.timeScale != 0f && alive.TrueForAll(skull => skull == null));
        cycle.EndNight();
    }

    bool TryFindSpawnPoint(out Vector2 point)
    {
        Vector2 center = PlayerController.Instance.transform.position;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            point = center + Random.insideUnitCircle.normalized * Random.Range(minDistance, maxDistance);
            bool onLand = ground == null || ground.HasTile(ground.WorldToCell(point));
            bool free = Physics2D.OverlapCircle(point + Vector2.up * 0.27f, 0.4f) == null;
            if (onLand && free) return true;
        }
        point = Vector2.zero;
        return false;
    }
}