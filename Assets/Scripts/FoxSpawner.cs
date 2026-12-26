using System.Collections.Generic;
using UnityEngine;

// Every morning there is a small chance that the fox trader visits the island for the day.
// It stands on one of the child transforms ("Spot_1" ...) and is gone when the evening comes.
public class FoxSpawner : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private FoxTrader foxPrefab;
    [SerializeField, Range(0f, 1f)] private float chancePerDay = 0.15f;
    [SerializeField] private float freeRadius = 0.5f;   // a spot with a tower, a sheep or the player on it is skipped

    public FoxTrader Fox { get; private set; }

    void OnEnable()
    {
        cycle.DayStarted += Roll;
        cycle.DayEnded += Leave;
        cycle.NightStarted += Leave;
    }

    void OnDisable()
    {
        cycle.DayStarted -= Roll;
        cycle.DayEnded -= Leave;
        cycle.NightStarted -= Leave;
    }

    void Start() => Roll();   // the first day has no DayStarted event

    void Roll()
    {
        Leave();
        if (Random.value < chancePerDay) Visit();
    }

    [ContextMenu("Visit Now")]
    void Visit()
    {
        Leave();
        var free = new List<Transform>();
        foreach (Transform spot in transform)
            if (IsFree(spot.position)) free.Add(spot);
        if (free.Count == 0) return;
        Fox = Instantiate(foxPrefab, free[Random.Range(0, free.Count)].position, Quaternion.identity);
    }

    bool IsFree(Vector2 point)
    {
        foreach (var hit in Physics2D.OverlapCircleAll(point + Vector2.up * 0.25f, freeRadius))
            if (!hit.isTrigger) return false;
        return true;
    }

    void Leave()
    {
        if (Fox == null) return;
        Fox.gameObject.SetActive(false);   // its collider must be gone before the enemies' grid is rebuilt
        Destroy(Fox.gameObject);
        Fox = null;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.55f, 0.15f);
        foreach (Transform spot in transform) Gizmos.DrawWireSphere(spot.position, 0.6f);
    }
}
