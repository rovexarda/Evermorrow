using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
// The small "Gold_Resource" piles become one-hit gold: a Harvestable plus a trigger the worker can find
// (a trigger, so the piles never block walking).
public static class SmallGold {
  public static string Go() {
    GameObject effectSource = null; int done = 0;
    foreach (var h in Object.FindObjectsByType<Harvestable>(FindObjectsSortMode.None)) if (h.Type == Harvestable.Kind.Gold) { effectSource = h.gameObject; break; }
    var effect = new SerializedObject(effectSource.GetComponent<Harvestable>()).FindProperty("breakEffect").objectReferenceValue;
    foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) {
      if (sr.sprite == null || !sr.sprite.name.StartsWith("Gold_Resource") || sr.GetComponent<Harvestable>() != null) continue;
      var box = Undo.AddComponent<BoxCollider2D>(sr.gameObject);
      box.isTrigger = true;
      box.offset = new Vector2(-0.016f, 0.63f);   // the pile's body, measured from the sprite
      box.size = new Vector2(0.38f, 0.4f);
      var h = Undo.AddComponent<Harvestable>(sr.gameObject);
      var so = new SerializedObject(h);
      so.FindProperty("kind").enumValueIndex = (int)Harvestable.Kind.Gold;
      so.FindProperty("durability").intValue = 1;
      so.FindProperty("breakEffect").objectReferenceValue = effect;
      so.ApplyModifiedProperties(); done++; }
    var scene = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    return $"small gold piles made harvestable: {done}, breakEffect={(effect ? effect.name : "none")}"; } }
