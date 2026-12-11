using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builds the "ForegroundFoliage" object from the darkened foreground sheets.
// Layout mirrors ArtSource/foreground_mockup2.png (round bushes, high at the sides, low in the middle) (1280x720, 720 px = 20 units on screen).
public static class ForegroundBuilder
{
    const string Folder = "Assets/Sprites/Foreground/";
    const float PxPerUnit = 36f;   // screen pixels per world unit at 720p (perspective camera, 20 units tall)
    const float ScreenW = 1280f, ScreenH = 720f;

    // sheet, mockup x, mockup y, mockup scale, flip, anchor (-1 left, 0 centre, 1 right)
    static readonly (string sheet, float x, float y, float s, bool flip, int anchor)[] Layout =
    {
        ("Tree2_70", -167, 390, 2, false, -1),
        ("Tree2_70", 1063, 390, 2, true, 1),
        ("Bushe1_70", -180, 397, 4, false, -1),
        ("Bushe1_70", 948, 397, 4, true, 1),
        ("Bushe1_70", 38, 484, 3, false, -1),
        ("Bushe1_70", 858, 484, 3, true, 1),
        ("Bushe2_78", -238, 432, 4, false, -1),
        ("Bushe2_78", 1006, 432, 4, true, 1),
        ("Bushe1_70", 158, 529, 3, false, -1),
        ("Bushe1_70", 738, 529, 3, true, 1),
        ("Bushe2_78", -36, 514, 3, false, -1),
        ("Bushe2_78", 932, 514, 3, true, 1),
        ("Bushe2_70", 331, 576, 2, false, -1),
        ("Bushe2_70", 693, 576, 2, true, 1),
        ("Bushe1_78", -128, 564, 3, false, -1),
        ("Bushe1_78", 1024, 564, 3, true, 1),
        ("Bushe1_78", 155, 608, 2, false, -1),
        ("Bushe1_78", 869, 608, 2, true, 1),
    };

    public static string Build()
    {
        // keep the tuning done in the Inspector (size, parallax...)
        var keep = new System.Collections.Generic.Dictionary<string, float>();
        string[] tuned = { "sizeScale", "planeZ", "parallax", "maxParallax", "parallaxSmoothing", "referenceHalfHeight" };
        var old = GameObject.Find("ForegroundFoliage");
        if (old != null)
        {
            var oldSo = new SerializedObject(old.GetComponent<ForegroundFoliage>());
            foreach (var n in tuned) { var pr = oldSo.FindProperty(n); if (pr != null) keep[n] = pr.floatValue; }
            Undo.DestroyObjectImmediate(old);
        }
        var root = new GameObject("ForegroundFoliage");
        Undo.RegisterCreatedObjectUndo(root, "Foreground");
        var comp = root.AddComponent<ForegroundFoliage>();

        var so = new SerializedObject(comp);
        var arr = so.FindProperty("pieces");
        arr.arraySize = Layout.Length;
        var rng = new System.Random(7);

        for (int i = 0; i < Layout.Length; i++)
        {
            var L = Layout[i];
            string path = Folder + "Foreground_" + L.sheet + ".png";
            var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
            if (frames.Length == 0) return "MISSING " + path;
            var f0 = frames[0];
            float fw = f0.rect.width, fh = f0.rect.height;
            Vector2 pv = f0.pivot; // pixels from bottom-left

            var go = new GameObject(L.sheet.Split('_')[0] + "_" + i);
            go.transform.SetParent(root.transform);
            float k = L.s * f0.pixelsPerUnit / PxPerUnit;   // world scale giving L.s screen px per sprite px
            go.transform.localScale = new Vector3(k, k, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = f0; sr.flipX = L.flip; sr.sortingOrder = 200 + i;

            var anim = go.AddComponent<SpriteFrameAnimator>();
            var aso = new SerializedObject(anim);
            var fp = aso.FindProperty("frames");
            fp.arraySize = frames.Length;
            for (int j = 0; j < frames.Length; j++) fp.GetArrayElementAtIndex(j).objectReferenceValue = frames[j];
            aso.FindProperty("framesPerSecond").floatValue = 6f + (float)rng.NextDouble() * 2f;
            aso.ApplyModifiedPropertiesWithoutUndo();

            // pivot position on the 1280x720 mockup
            float px = L.x + pv.x * L.s;
            float py = L.y + (fh - pv.y) * L.s;
            float edgeX = L.anchor < 0 ? 0f : (L.anchor > 0 ? ScreenW : ScreenW / 2f);
            var offset = new Vector2((px - edgeX) / PxPerUnit, (ScreenH - py) / PxPerUnit);

            var e = arr.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("target").objectReferenceValue = go.transform;
            e.FindPropertyRelative("anchor").enumValueIndex = L.anchor + 1;
            e.FindPropertyRelative("offset").vector2Value = offset;
            e.FindPropertyRelative("swayAmount").floatValue = L.s >= 4 ? 0.04f : 0.06f;
            e.FindPropertyRelative("swaySpeed").floatValue = 0.6f + (float)rng.NextDouble() * 0.5f;
        }
        foreach (var kv in keep) so.FindProperty(kv.Key).floatValue = kv.Value;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        return $"ForegroundFoliage: {Layout.Length} pieces. Scene saved.";
    }
}
