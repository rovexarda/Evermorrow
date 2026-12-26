using System.Globalization; using System.IO; using System.Text; using UnityEditor; using UnityEngine;
// Writes every resource on the map (kind, hits, place) to Library/resources.csv, for balancing prices
public static class CountResources {
  public static string Go() {
    var s = new StringBuilder(); var c = CultureInfo.InvariantCulture;
    foreach (var h in Object.FindObjectsByType<Harvestable>(FindObjectsSortMode.None)) { var col = h.GetComponent<Collider2D>(); Vector2 p = col != null ? (Vector2)col.bounds.center : h.transform.position; s.AppendLine(h.Type + "," + new SerializedObject(h).FindProperty("durability").intValue + "," + p.x.ToString(c) + "," + p.y.ToString(c)); }
    File.WriteAllText("Library/resources.csv", s.ToString()); var w = new SerializedObject(Object.FindFirstObjectByType<WorkerActions>(FindObjectsInactive.Include)); var pl = PlayerController.FindFirstObjectByType<PlayerController>().transform.position;
    return "axe " + w.FindProperty("axeFrames").arraySize + " pickaxe " + w.FindProperty("pickaxeFrames").arraySize + " start " + pl;
  }
}
