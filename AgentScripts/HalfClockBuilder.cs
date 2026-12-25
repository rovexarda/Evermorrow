using TMPro; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.UI;

// Puts the half clock in the place of the old day ribbon at the top of the screen. Safe to run again with SampleScene open and saved.
public static class HalfClockBuilder
{
    const float PixelSize = 2f;

    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        AssetDatabase.Refresh();
        var hudScript = Object.FindFirstObjectByType<GameHud>(); var hudRoot = hudScript.transform;
        var clock = (RectTransform)(hudRoot.Find("HalfClock") ?? hudRoot.Find("PhaseRibbon")); clock.name = "HalfClock";
        var old = clock.GetComponent<Image>(); if (old) Object.DestroyImmediate(old);
        var picture = clock.GetComponent<RawImage>(); if (!picture) picture = clock.gameObject.AddComponent<RawImage>(); picture.raycastTarget = false;
        var script = clock.GetComponent<HalfClock>(); if (!script) script = clock.gameObject.AddComponent<HalfClock>();
        var so = new SerializedObject(script); Texture2D day = null;
        foreach (var (field, file) in new[] { ("dayFace", "ClockDay"), ("nightFace", "ClockNight"), ("sun", "ClockSun"), ("moon", "ClockMoon") })
        {
            string path = "Assets/Sprites/UI Elements/Hud/" + file + ".png"; var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default; imp.isReadable = true; imp.mipmapEnabled = false; imp.npotScale = TextureImporterNPOTScale.None; imp.filterMode = FilterMode.Point; imp.alphaIsTransparency = true; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path); so.FindProperty(field).objectReferenceValue = texture; if (!day) day = texture;
        }
        so.ApplyModifiedProperties(); picture.texture = day;
        clock.anchorMin = clock.anchorMax = clock.pivot = new Vector2(0.5f, 1f); clock.anchoredPosition = Vector2.zero; clock.sizeDelta = new Vector2(day.width, day.height) * PixelSize;
        foreach (string name in new[] { "PhaseText", "PhaseTextOutline" }) ((RectTransform)clock.Find(name)).anchoredPosition = new Vector2(0, clock.sizeDelta.y / 2f - 51f * PixelSize + 1f);
        foreach (var t in clock.GetComponentsInChildren<TMP_Text>(true)) { t.text = "Day 1"; t.fontSize = 48; t.enableAutoSizing = false; }
        var hud = new SerializedObject(hudScript); hud.FindProperty("clock").objectReferenceValue = script; hud.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene); return "saved " + EditorSceneManager.SaveScene(scene) + " size " + clock.sizeDelta;
    }
}
