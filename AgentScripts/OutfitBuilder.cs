using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;
// Puts WarriorOutfit on the player, the camp preview and the main menu's warrior
public static class OutfitBuilder {
  public static string Go() {
    var game = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
    Put(Find(game, "Player"), true); Put(Find(game, "Canvas/DuskMenu/DuskPanel/Window/Content/CharacterPanel/WarriorPreview"), false);
    EditorSceneManager.MarkSceneDirty(game); EditorSceneManager.SaveScene(game);
    var menu = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity"); Put(Find(menu, "World/Warrior"), true);
    EditorSceneManager.MarkSceneDirty(menu); EditorSceneManager.SaveScene(menu);
    EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity"); return "done";
  }
  static GameObject Find(Scene s, string path) {
    int cut = path.IndexOf('/'); string root = cut < 0 ? path : path.Substring(0, cut);
    foreach (var g in s.GetRootGameObjects()) if (g.name == root) return cut < 0 ? g : g.transform.Find(path.Substring(cut + 1)).gameObject;
    throw new System.Exception("missing " + path);
  }
  static void Put(GameObject g, bool startsRun) {
    var o = g.GetComponent<WarriorOutfit>(); if (o == null) o = g.AddComponent<WarriorOutfit>();
    var s = new SerializedObject(o); s.FindProperty("startsRun").boolValue = startsRun; s.ApplyModifiedPropertiesWithoutUndo();
  }
}
