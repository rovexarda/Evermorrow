using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Adds SpriteFrameAnimator to every object under "Objects" whose sprite sheet has more than one frame.
// Run after ObjectPlacer.Place (placing again removes the components).
public static class DecorAnimator
{
    static float Fps(string path)
    {
        if (path.Contains("Sheep")) return 6f;
        if (path.Contains("Rocks in the Water")) return 6f;
        if (path.Contains("_Highlight")) return 10f; // gold glint
        return 8f; // trees, bushes
    }

    // Gold has a separate "_Highlight" sheet next to the still sprite
    static string FramesPath(string path)
    {
        string highlight = path.Replace(".png", "_Highlight.png");
        return path.Contains("/Gold/") && System.IO.File.Exists(highlight) ? highlight : path;
    }

    static int FrameIndex(Sprite s)
    {
        int i = s.name.LastIndexOf('_');
        return i >= 0 && int.TryParse(s.name.Substring(i + 1), out int n) ? n : 0;
    }

    public static string Apply()
    {
        var root = GameObject.Find("Objects");
        if (root == null) return "No Objects root";
        var type = System.AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("SpriteFrameAnimator")).First(t => t != null);

        int count = 0;
        var summary = new System.Collections.Generic.Dictionary<string, int>();
        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>())
        {
            string path = FramesPath(AssetDatabase.GetAssetPath(sr.sprite));
            var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(FrameIndex).ToArray();
            if (frames.Length < 2) continue;

            var anim = sr.GetComponent(type) ?? Undo.AddComponent(sr.gameObject, type);
            var so = new SerializedObject(anim);
            var list = so.FindProperty("frames");
            list.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            so.FindProperty("framesPerSecond").floatValue = Fps(path);
            so.FindProperty("pauseBetweenLoops").floatValue = path.Contains("_Highlight") ? 4f : 0f;
            so.ApplyModifiedProperties();

            string key = System.IO.Path.GetFileNameWithoutExtension(path) + " (" + frames.Length + " frames)";
            summary[key] = summary.TryGetValue(key, out int c) ? c + 1 : 1;
            count++;
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        return $"Animated {count} objects: " + string.Join(", ", summary.Select(kv => kv.Value + "x " + kv.Key));
    }
}
