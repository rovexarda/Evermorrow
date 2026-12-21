using System.Linq; using UnityEditor; using UnityEngine;
public static class WireSkullHurt {
  static Sprite[] Frames(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => SpriteBits.FrameIndex(s.name)).ToArray();
  public static string Go() {
    const string prefab = "Assets/Prefabs/Skull.prefab";
    var root = PrefabUtility.LoadPrefabContents(prefab);
    var so = new SerializedObject(root.GetComponent<Skull>());
    Set(so.FindProperty("hurtFrames"), Frames("Assets/Sprites/Enemy Pack/Skull/Skull_Hurt.png"));
    Set(so.FindProperty("hitBits"), Frames("Assets/Sprites/Enemy Pack/Skull/Particles_SkullHit.png"));
    so.ApplyModifiedPropertiesWithoutUndo();
    PrefabUtility.SaveAsPrefabAsset(root, prefab); PrefabUtility.UnloadPrefabContents(root);
    var check = AssetDatabase.LoadAssetAtPath<GameObject>(prefab).GetComponent<Skull>();
    var cso = new SerializedObject(check);
    return $"hurt={cso.FindProperty("hurtFrames").arraySize} bits={cso.FindProperty("hitBits").arraySize}"; }
  static void Set(SerializedProperty p, Sprite[] s) { p.arraySize = s.Length; for (int i = 0; i < s.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = s[i]; }
}
