using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Editor-side checks for the painted map (run with `unity command script run`).
public static class MapChecks
{
    const string MapFile = "AgentScripts/map-01.txt";

    // Frames the Scene view on the whole map
    public static string FrameMap()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return "No SceneView";
        sv.in2DMode = true;
        sv.Frame(new Bounds(Vector3.zero, new Vector3(42, 30, 1)), true);
        sv.Repaint();
        return "ok";
    }

    // Frames the Scene view on a region
    public static string FrameRegion(float x, float y, float width)
    {
        var sv = SceneView.lastActiveSceneView;
        sv.in2DMode = true;
        sv.Frame(new Bounds(new Vector3(x, y, 0), new Vector3(width, width * 0.56f, 1)), true);
        sv.Repaint();
        return "ok";
    }

    // Lists ground cells the player cannot stand on, grouped by what blocks them
    public static string Walkability(string mapFile = MapFile)
    {
        var map = File.ReadAllLines(mapFile).Where(l => l.Length > 0).ToArray();
        int h = map.Length, w = map.Max(l => l.Length);
        char At(int x, int y) => (x < 0 || y < 0 || x >= w || y >= h || x >= map[y].Length) ? '~' : map[y][x];

        var player = GameObject.Find("Player");
        var playerCol = player.GetComponent<Collider2D>();
        Vector2 probe = new Vector2(0.7f, 0.7f);

        // Player movement clamp from PlayerController (serialized private fields)
        Vector2 clampMin = new Vector2(float.MinValue, float.MinValue), clampMax = new Vector2(float.MaxValue, float.MaxValue);
        var pc = player.GetComponents<MonoBehaviour>().FirstOrDefault(m => m.GetType().Name == "PlayerController");
        if (pc != null)
        {
            var so = new SerializedObject(pc);
            foreach (var n in new[] { "minBounds" }) { var p = so.FindProperty(n); if (p != null) clampMin = p.vector2Value; }
            foreach (var n in new[] { "maxBounds" }) { var p = so.FindProperty(n); if (p != null) clampMax = p.vector2Value; }
        }

        Physics2D.SyncTransforms();
        var blocked = new Dictionary<string, List<string>>();
        int ground = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (At(x, y) != 'G') continue;
                if (At(x, y - 1) == 'E') continue; // cliff face under a plateau: blocked on purpose
                ground++;
                var c = new Vector2(x - w / 2 + 0.5f, h / 2 - 1 - y + 0.5f);
                var reasons = new List<string>();
                foreach (var col in Physics2D.OverlapBoxAll(c, probe, 0f))
                    if (col != playerCol && !col.isTrigger) reasons.Add(col.name);
                if (c.x < clampMin.x || c.x > clampMax.x || c.y < clampMin.y || c.y > clampMax.y) reasons.Add("PlayerController clamp");
                foreach (var r in reasons.Distinct())
                {
                    if (!blocked.ContainsKey(r)) blocked[r] = new List<string>();
                    blocked[r].Add($"({x},{y})");
                }
            }

        var sb = new StringBuilder();
        sb.AppendLine($"Ground cells checked: {ground}. Clamp: {clampMin} .. {clampMax}");
        foreach (var kv in blocked.OrderByDescending(k => k.Value.Count))
            sb.AppendLine($"{kv.Key}: {kv.Value.Count} -> {string.Join(" ", kv.Value.Take(60))}");
        if (blocked.Count == 0) sb.AppendLine("All ground cells are walkable.");
        return sb.ToString();
    }
}
