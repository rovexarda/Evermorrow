using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Spawns Skulls around the player when night starts; more each night. Later nights mix in Gnolls and Minotaurs.
// The night ends early when all of them are dead; if time runs out first, the rest crumble.
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private Skull skullPrefab;
    [SerializeField] private Tilemap ground;              // skulls only appear on land
    [SerializeField] private int firstNightMin = 14;      // the first night spawns a random number in this range
    [SerializeField] private int firstNightMax = 18;
    [SerializeField] private int extraPerNightMin = 8;    // every night adds a random number in this range
    [SerializeField] private int extraPerNightMax = 12;
    [SerializeField] private int slowGrowthNight = 6;     // from this night on fewer Skulls are added: the Minotaurs make up for it
    [SerializeField] private int slowGrowthMin = 4;
    [SerializeField] private int slowGrowthMax = 7;
    [Header("Gnolls come in addition to the Skulls")]
    [SerializeField] private Gnoll gnollPrefab;
    [SerializeField] private int firstGnollNight = 3;
    [SerializeField] private int firstGnollCount = 5;
    [SerializeField] private int extraGnollsPerNight = 3;
    [Header("Minotaurs: few but dangerous")]
    [SerializeField] private Minotaur minotaurPrefab;
    [SerializeField] private int firstMinotaurNight = 6;
    [SerializeField] private int nightsPerExtraMinotaur = 2;   // 1 on night 6, 2 on night 8, 3 on night 10
    [Header("Every night after the first makes all enemies stronger by this part")]
    [SerializeField] private float healthPerNight = 0.05f;
    [SerializeField] private float damagePerNight = 0.05f;
    [Header("Spawning")]
    [SerializeField] private float spawnInterval = 1.5f;
    [SerializeField, Range(0.1f, 1f)] private float spawnPart = 0.6f;   // big waves come faster: all are out in this part of the night
    [SerializeField] private float minDistance = 7f;      // just outside the screen
    [SerializeField] private float maxDistance = 11f;

    private readonly List<Skull> alive = new List<Skull>();
    private int enemyCount;      // Skulls of the current night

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
        if (enemyCount == 0) enemyCount = Random.Range(firstNightMin, firstNightMax + 1);
        else if (cycle.Day >= slowGrowthNight) enemyCount += Random.Range(slowGrowthMin, slowGrowthMax + 1);
        else enemyCount += Random.Range(extraPerNightMin, extraPerNightMax + 1);

        List<Skull> wave = BuildWave(enemyCount, GnollCount(cycle.Day), MinotaurCount(cycle.Day));
        float interval = Mathf.Min(spawnInterval, cycle.TimeLeft * spawnPart / wave.Count);
        StartCoroutine(SpawnWave(wave, interval));
    }

    public bool HasGnolls(int night) => GnollCount(night) > 0;

    int GnollCount(int night) =>
        gnollPrefab == null || night < firstGnollNight ? 0 : firstGnollCount + extraGnollsPerNight * (night - firstGnollNight);

    public bool HasMinotaurs(int night) => MinotaurCount(night) > 0;

    int MinotaurCount(int night) =>
        minotaurPrefab == null || night < firstMinotaurNight ? 0 : 1 + (night - firstMinotaurNight) / nightsPerExtraMinotaur;

    // The prefabs of the night in the order they appear: Gnolls at random places between the Skulls, Minotaurs not among the first
    List<Skull> BuildWave(int skulls, int gnolls, int minotaurs)
    {
        var wave = new List<Skull>();
        for (int i = 0; i < skulls; i++) wave.Add(skullPrefab);
        for (int i = 0; i < gnolls; i++) wave.Insert(Random.Range(0, wave.Count + 1), gnollPrefab);
        for (int i = 0; i < minotaurs; i++) wave.Insert(Random.Range(wave.Count / 4, wave.Count + 1), minotaurPrefab);
        return wave;
    }

    void RemoveSkulls()
    {
        StopAllCoroutines();
        foreach (Skull skull in alive)
            if (skull != null) skull.Die();
        alive.Clear();
    }

    IEnumerator SpawnWave(List<Skull> wave, float interval)
    {
        yield return null;   // let the player move to the start and the NavGrid rebuild first

        foreach (Skull prefab in wave)
        {
            if (TryFindSpawnPoint(out Vector2 point))
            {
                Skull enemy = Instantiate(prefab, point, Quaternion.identity);
                enemy.Strengthen(1f + healthPerNight * (cycle.Day - 1), 1f + damagePerNight * (cycle.Day - 1));
                alive.Add(enemy);
            }
            yield return new WaitForSeconds(interval);
        }

        // destroyed skulls compare equal to null; not while the pause menu is open
        yield return new WaitUntil(() => Time.timeScale != 0f && alive.TrueForAll(skull => skull == null));
        cycle.EndNight();
    }

    bool TryFindSpawnPoint(out Vector2 point)
    {
        Vector2 center = PlayerController.Instance.transform.position;
        for (int attempt = 0; attempt < 60; attempt++)
        {
            point = center + Random.insideUnitCircle.normalized * Random.Range(minDistance, maxDistance);
            bool onLand = ground == null || ground.HasTile(ground.WorldToCell(point));
            bool free = Physics2D.OverlapCircle(point + Vector2.up * 0.27f, 0.4f) == null;
            // high ground is grass too, but its cliffs close it off: only use points a Skull can walk out of
            if (onLand && free && NavGrid.Instance.CanReach(point, center)) return true;
        }
        point = Vector2.zero;
        return false;
    }
}