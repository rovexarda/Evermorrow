using TMPro; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.UI;

// Adds the Gnoll kill counters next to the Skull ones: in the HUD and on the sunrise screen. Safe to run again with SampleScene open.
public static class GnollCounterBuilder
{
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "SampleScene") return "STOP: open SampleScene, not in play mode";
        const string path = "Assets/Sprites/UI Elements/Hud/HudGnoll.png";
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path); var from = (TextureImporter)AssetImporter.GetAtPath("Assets/Sprites/UI Elements/Hud/HudSkull.png");
        var settings = new TextureImporterSettings(); from.ReadTextureSettings(settings); imp.SetTextureSettings(settings);
        imp.SetPlatformTextureSettings(from.GetDefaultPlatformTextureSettings()); imp.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        var spawner = Object.FindFirstObjectByType<EnemySpawner>();

        var hud = new SerializedObject(Object.FindFirstObjectByType<GameHud>(FindObjectsInactive.Include));
        var hudGnolls = Copy(((GameObject)hud.FindProperty("skulls").objectReferenceValue).transform, sprite, new Vector2(-146, 0));
        Set(hud, "spawner", spawner); Set(hud, "gnolls", hudGnolls.gameObject); Set(hud, "gnollsText", hudGnolls.Find("Count").GetComponent<TMP_Text>());
        hud.ApplyModifiedProperties();

        var sunrise = new SerializedObject(Object.FindFirstObjectByType<SunriseScreen>(FindObjectsInactive.Include));
        var kills = Copy((RectTransform)sunrise.FindProperty("skulls").objectReferenceValue, sprite, new Vector2(195, 0));
        kills.Find("Count").GetComponent<TMP_Text>().text = "4";
        Set(sunrise, "spawner", spawner); Set(sunrise, "gnolls", kills); Set(sunrise, "gnollIcon", kills.Find("Icon")); Set(sunrise, "gnollsText", kills.Find("Count").GetComponent<TMP_Text>());
        sunrise.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        return "saved " + EditorSceneManager.SaveScene(scene) + " groupOnSkulls=" + (hudGnolls.GetComponent<CanvasGroup>() != null) + " parentGroup=" + (hudGnolls.GetComponentInParent<CanvasGroup>(true)?.name ?? "none") + " sprite " + sprite.rect.size;
    }

    static RectTransform Copy(Transform skulls, Sprite sprite, Vector2 offset)
    {
        var old = skulls.parent.Find("Gnolls"); if (old) Object.DestroyImmediate(old.gameObject);
        var copy = (RectTransform)Object.Instantiate(skulls, skulls.parent, false);
        copy.name = "Gnolls"; copy.SetSiblingIndex(skulls.GetSiblingIndex() + 1); copy.anchoredPosition += offset;
        var icon = (RectTransform)copy.Find("Icon"); icon.GetComponent<Image>().sprite = sprite;
        Vector2 size = new Vector2(66, 53), grow = size - icon.sizeDelta;
        icon.anchoredPosition += Vector2.Scale(grow, icon.pivot - Vector2.one * 0.5f); icon.sizeDelta = size;
        return copy;
    }

    static void Set(SerializedObject so, string field, Object value) { if (!value) throw new System.Exception("missing " + field); so.FindProperty(field).objectReferenceValue = value; }
}
