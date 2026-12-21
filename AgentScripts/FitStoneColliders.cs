using System.Collections.Generic; using System.Text.RegularExpressions; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
// Fits every gold stone and rock collider the way Emir Bey set GoldStone3 / GoldStone4 by hand:
// as wide as the stone's solid body, starting right at the body's bottom edge, about 45% of its height.
public static class FitStoneColliders {
  // solid body of each sprite in units relative to the pivot: left, right, bottom, top (measured from the PNGs)
  static readonly Dictionary<string, Vector4> Body = new Dictionary<string, Vector4> {
    {"Gold Stone 1", new Vector4(-0.203f, 0.219f, 0.588f, 0.979f)}, {"Gold Stone 2", new Vector4(-0.219f, 0.219f, 0.588f, 1.026f)},
    {"Gold Stone 3", new Vector4(-0.375f, 0.359f, 0.448f, 1.198f)}, {"Gold Stone 4", new Vector4(-0.375f, 0.438f, 0.463f, 1.276f)},
    {"Gold Stone 5", new Vector4(-0.516f, 0.562f, 0.338f, 1.448f)}, {"Gold Stone 6", new Vector4(-0.578f, 0.547f, 0.354f, 1.494f)},
    {"Rock1", new Vector4(-0.25f, 0.203f, 0.084f, 0.459f)}, {"Rock2", new Vector4(-0.359f, 0.359f, 0.069f, 0.584f)},
    {"Rock3", new Vector4(-0.25f, 0.297f, 0.116f, 0.491f)}, {"Rock4", new Vector4(-0.422f, 0.422f, 0.022f, 0.631f)} };
  public static string Go() {
    var counts = new Dictionary<string, int>(); string log = "";
    foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) {
      if (sr.sprite == null) continue;
      string key = Regex.Replace(sr.sprite.name, "_.*$", "");
      if (!Body.TryGetValue(key, out Vector4 b)) continue;
      var box = sr.GetComponent<BoxCollider2D>(); if (box == null) continue;
      if (sr.name == "GoldStone3" && Mathf.Abs(box.size.x - 0.67f) < 0.02f) { log += "kept hand-made GoldStone3\n"; continue; }
      if (sr.name == "GoldStone4" && Mathf.Abs(box.size.x - 0.81f) < 0.02f) { log += "kept hand-made GoldStone4\n"; continue; }
      float left = b.x + 0.03f, right = b.y - 0.03f, bottom = b.z - 0.02f, height = (b.w - b.z) * 0.45f;
      Undo.RecordObject(box, "Fit stone colliders");
      box.offset = new Vector2((left + right) / 2f, bottom + height / 2f);
      box.size = new Vector2(right - left, height);
      counts[key] = counts.TryGetValue(key, out int c) ? c + 1 : 1; }
    foreach (var k in counts) log += $"{k.Key}: {k.Value}\n";
    // empty decoration towers outside the castle
    foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
      if (sr != null && sr.name == "Tower" && sr.transform.parent != null && sr.transform.parent.name == "Buildings") { log += $"removed Tower at {sr.transform.position}\n"; Undo.DestroyObjectImmediate(sr.gameObject); }
    var scene = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    return log + "saved " + scene.path; } }
