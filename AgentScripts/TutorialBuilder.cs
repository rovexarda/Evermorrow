using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Imports the tutorial sheets and creates Canvas/TutorialScreen. Safe to rerun with SampleScene open and saved.
public static class TutorialBuilder
{
    const string Dir = "Assets/Sprites/Menu/Tutorial/";

    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";

        var day = Import(Dir + "Tutorial_Day.png");
        var night = Import(Dir + "Tutorial_Night.png");

        var canvas = GameObject.Find("Canvas").transform;
        var old = canvas.Find("TutorialScreen"); if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("TutorialScreen", typeof(RectTransform));
        var rect = (RectTransform)go.transform; rect.SetParent(canvas, false);
        Stretch(rect);
        var view = new GameObject("View", typeof(RectTransform)); view.transform.SetParent(rect, false); Stretch((RectTransform)view.transform);
        var cover = canvas.Find("BlackCover");   // above the HUD and menus, below the fade
        rect.SetSiblingIndex(cover ? cover.GetSiblingIndex() : canvas.childCount - 1);

        var screen = go.AddComponent<TutorialScreen>();
        var so = new SerializedObject(screen);
        so.FindProperty("cycle").objectReferenceValue = Object.FindFirstObjectByType<DayNightCycle>();
        so.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/m5x7 Pixel.asset");
        so.FindProperty("daySheet").objectReferenceValue = day;
        so.FindProperty("nightSheet").objectReferenceValue = night;
        so.ApplyModifiedPropertiesWithoutUndo();
        foreach (var p in new[] { "cycle", "font", "daySheet", "nightSheet" })
            if (so.FindProperty(p).objectReferenceValue == null) throw new System.Exception("missing " + p);

        EditorSceneManager.MarkSceneDirty(scene);
        return "built, saved " + EditorSceneManager.SaveScene(scene);
    }

    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    static Sprite Import(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var i = (TextureImporter)AssetImporter.GetAtPath(path);
        i.textureType = TextureImporterType.Sprite;
        i.spriteImportMode = SpriteImportMode.Single;
        i.filterMode = FilterMode.Point;
        i.textureCompression = TextureImporterCompression.Uncompressed;
        i.mipmapEnabled = false;
        i.maxTextureSize = 2048;
        i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
