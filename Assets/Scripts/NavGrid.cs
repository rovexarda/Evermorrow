using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// A walkability grid over the map plus a flow field toward the Skulls' target.
// Skulls ask Direction() each physics step: straight at the target when nothing is in the way,
// otherwise toward the neighbouring cell that is closest (by walking distance) to the target.
public class NavGrid : MonoBehaviour
{
    const float CellSize = 0.5f;
    const float AgentRadius = 0.32f;          // a Skull's body is about 0.6 wide
    const float RefreshTime = 0.25f;          // how often the flow field follows the target
    const int Unreached = int.MaxValue;

    static NavGrid instance;

    Vector2 origin;
    int width, height;
    bool[] blocked;
    int[] distance;
    Vector2Int fieldTarget = new Vector2Int(-1, -1);
    float nextRefresh;
    bool built;

    readonly Collider2D[] overlapBuffer = new Collider2D[16];
    readonly RaycastHit2D[] castBuffer = new RaycastHit2D[16];
    ContactFilter2D solidFilter;

    static readonly Vector2Int[] Steps =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
    };

    public static NavGrid Instance
    {
        get
        {
            if (instance == null) instance = new GameObject("NavGrid").AddComponent<NavGrid>();
            return instance;
        }
    }

    void Awake()
    {
        instance = this;
        solidFilter = new ContactFilter2D { useTriggers = false };
        solidFilter.NoFilter();
        solidFilter.useTriggers = false;
    }

    void Start()
    {
        var cycle = FindFirstObjectByType<DayNightCycle>();
        if (cycle != null) cycle.NightStarted += Build;   // towers and stumps may have changed during the day
    }

    void OnDestroy()
    {
        var cycle = FindFirstObjectByType<DayNightCycle>();
        if (cycle != null) cycle.NightStarted -= Build;
        if (instance == this) instance = null;
    }

    // Static things block the way; moving bodies (player, Skulls), sheep and triggers do not
    bool IsSolid(Collider2D c)
    {
        if (c.isTrigger) return false;
        if (c.GetComponent<Sheep>() != null) return false;   // sheep wander around, they are not walls
        var rb = c.attachedRigidbody;
        return rb == null || rb.bodyType != RigidbodyType2D.Dynamic;
    }

    public void Build()
    {
        Bounds area = MapBounds();
        origin = area.min;
        width = Mathf.CeilToInt(area.size.x / CellSize);
        height = Mathf.CeilToInt(area.size.y / CellSize);
        blocked = new bool[width * height];
        distance = new int[width * height];

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int count = Physics2D.OverlapCircle(CellCenter(x, y), AgentRadius, solidFilter, overlapBuffer);
                bool solid = false;
                for (int i = 0; i < count && !solid; i++) solid = IsSolid(overlapBuffer[i]);
                blocked[y * width + x] = solid;
            }

        built = true;
        fieldTarget = new Vector2Int(-1, -1);
    }

    Bounds MapBounds()
    {
        foreach (var map in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            if (map.name == "Ground")
            {
                map.CompressBounds();
                Bounds b = map.localBounds;
                b.center = map.transform.TransformPoint(b.center);
                return b;
            }
        return new Bounds(Vector3.zero, new Vector3(120f, 80f, 0f));
    }

    Vector2 CellCenter(int x, int y) => origin + new Vector2((x + 0.5f) * CellSize, (y + 0.5f) * CellSize);

    Vector2Int CellOf(Vector2 p) => new Vector2Int(Mathf.FloorToInt((p.x - origin.x) / CellSize), Mathf.FloorToInt((p.y - origin.y) / CellSize));

    bool Inside(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;

    bool Open(Vector2Int c) => Inside(c) && !blocked[c.y * width + c.x];

    // Dijkstra from the target cell over the whole grid (8 directions, no cutting corners)
    void RefreshField(Vector2 target)
    {
        Vector2Int start = CellOf(target);
        if (!Inside(start)) return;
        if (!Open(start)) start = NearestOpen(start, target);
        if (start == fieldTarget && Time.time < nextRefresh) return;
        fieldTarget = start;
        nextRefresh = Time.time + RefreshTime;

        for (int i = 0; i < distance.Length; i++) distance[i] = Unreached;
        var queue = new SortedSet<(int cost, int index)>();
        int s = start.y * width + start.x;
        distance[s] = 0;
        queue.Add((0, s));

        while (queue.Count > 0)
        {
            var (cost, index) = queue.Min;
            queue.Remove(queue.Min);
            if (cost > distance[index]) continue;
            var cell = new Vector2Int(index % width, index / width);
            for (int k = 0; k < Steps.Length; k++)
            {
                Vector2Int next = cell + Steps[k];
                if (!Open(next)) continue;
                bool diagonal = k >= 4;
                if (diagonal && (!Open(new Vector2Int(next.x, cell.y)) || !Open(new Vector2Int(cell.x, next.y)))) continue;
                int n = next.y * width + next.x;
                int nextCost = cost + (diagonal ? 14 : 10);
                if (nextCost >= distance[n]) continue;
                if (distance[n] != Unreached) queue.Remove((distance[n], n));
                distance[n] = nextCost;
                queue.Add((nextCost, n));
            }
        }
    }

    // The closest open cell on the same side of the walls as 'target' (not across a cliff edge)
    Vector2Int NearestOpen(Vector2Int c, Vector2 target)
    {
        Vector2Int best = c;
        float bestDistance = float.MaxValue;
        for (int dy = -5; dy <= 5; dy++)
            for (int dx = -5; dx <= 5; dx++)
            {
                var n = new Vector2Int(c.x + dx, c.y + dy);
                if (!Open(n)) continue;
                float d = (CellCenter(n.x, n.y) - target).sqrMagnitude;
                if (d >= bestDistance || WallBetween(target, CellCenter(n.x, n.y))) continue;
                bestDistance = d;
                best = n;
            }
        return best;
    }

    // True when something solid stands on the line from 'a' to 'b'
    public bool WallBetween(Vector2 a, Vector2 b)
    {
        int count = Physics2D.Linecast(a, b, solidFilter, castBuffer);
        for (int i = 0; i < count; i++)
            if (IsSolid(castBuffer[i].collider)) return true;
        return false;
    }

    // True when a Skull standing at 'from' can walk to 'target' (false inside closed-off high ground)
    public bool CanReach(Vector2 from, Vector2 target)
    {
        if (!built) Build();
        RefreshField(target);
        Vector2Int cell = CellOf(from);
        return Open(cell) && distance[cell.y * width + cell.x] != Unreached;
    }

    // True when a body of the Skull's size can walk straight from 'from' to 'to'
    public bool ClearPath(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        float length = delta.magnitude;
        if (length < 0.01f) return true;
        int count = Physics2D.CircleCast(from, AgentRadius * 0.9f, delta / length, solidFilter, castBuffer, length);
        for (int i = 0; i < count; i++)
            if (IsSolid(castBuffer[i].collider)) return false;
        return true;
    }

    // The way a Skull standing at 'from' should walk to reach 'target'
    public Vector2 Direction(Vector2 from, Vector2 target, bool clearLine)
    {
        Vector2 straight = (target - from).normalized;
        if (clearLine) return straight;
        if (!built) Build();
        RefreshField(target);

        Vector2Int here = CellOf(from);
        if (!Inside(here)) return straight;
        int best = Open(here) ? distance[here.y * width + here.x] : Unreached;
        Vector2Int bestCell = here;
        for (int k = 0; k < Steps.Length; k++)
        {
            Vector2Int next = here + Steps[k];
            if (!Open(next)) continue;
            if (k >= 4 && (!Open(new Vector2Int(next.x, here.y)) || !Open(new Vector2Int(here.x, next.y)))) continue;
            int d = distance[next.y * width + next.x];
            if (d < best) { best = d; bestCell = next; }
        }
        if (best == Unreached || bestCell == here) return straight;
        return (CellCenter(bestCell.x, bestCell.y) - from).normalized;
    }
}
