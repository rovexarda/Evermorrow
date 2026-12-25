using System.Linq; using TMPro; using UnityEditor; using UnityEditor.Events; using UnityEditor.SceneManagement; using UnityEditor.U2D.Sprites; using UnityEngine; using UnityEngine.UI;

// Wires the sword arc, the pieces of each enemy and the Damage Numbers row in the settings of both scenes.
// Safe to run again with SampleScene open and saved.
public static class HitDetailsBuilder
{
    static readonly Vector2 Middle = Vector2.one * 0.5f;

    static Sprite[] Slice(string path, int width, int height, int count)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path); string name = System.IO.Path.GetFileNameWithoutExtension(path);
        if (imp.spriteImportMode != SpriteImportMode.Multiple || AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() != count)
        {
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Multiple; imp.spritePixelsPerUnit = 64; imp.filterMode = FilterMode.Point; imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
            var factory = new SpriteDataProviderFactories(); factory.Init(); var data = factory.GetSpriteEditorDataProviderFromObject(imp); data.InitSpriteEditorDataProvider();
            var rects = Enumerable.Range(0, count).Select(i => new SpriteRect { name = name + "_" + i, rect = new Rect(i * width, 0, width, height), alignment = SpriteAlignment.Center, pivot = Middle, spriteID = GUID.Generate() }).ToArray();
            data.SetSpriteRects(rects); data.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID))); data.Apply(); imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
    }

    static void Fill(SerializedProperty list, Sprite[] sprites) { list.arraySize = sprites.Length; for (int i = 0; i < sprites.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i]; }

    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        AssetDatabase.Refresh();
        Slice("Assets/Resources/Fx/DamageDigits.png", 14, 18, 10);

        var player = new SerializedObject(Object.FindFirstObjectByType<PlayerController>());
        const string arc = "Assets/Sprites/Units/Blue Units/Warrior/Slash_Arc_";
        Fill(player.FindProperty("slashArc"), Slice(arc + "1.png", 192, 192, 5)); Fill(player.FindProperty("slashArcUp"), Slice(arc + "2.png", 192, 192, 5)); player.ApplyModifiedProperties();

        foreach (var (name, material, height) in new[] { ("Skull", HitMaterial.Bone, 1.2f), ("Gnoll", HitMaterial.Fur, 1.3f), ("Minotaur", HitMaterial.Dust, 2f) })
        {
            var enemy = new SerializedObject(AssetDatabase.LoadAssetAtPath<Skull>($"Assets/Prefabs/{name}.prefab"));
            Fill(enemy.FindProperty("hitPieces"), Slice($"Assets/Sprites/Enemy Pack/{name}/Pieces_{name}.png", 24, 24, 3));
            enemy.FindProperty("hitMaterial").enumValueIndex = (int)material; enemy.FindProperty("numberHeight").floatValue = height; enemy.ApplyModifiedProperties(); AssetDatabase.SaveAssetIfDirty(enemy.targetObject);
        }

        var menuScene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive);
        var menu = menuScene.GetRootGameObjects().First(g => g.name == "Canvas").transform;
        var button = (RectTransform)menu.Find("SettingsWindow/Paper/LanguageButton");
        string log = Row(menu, button, 690, 225, 105, -5, -115, -245);
        log += Row(GameObject.Find("Canvas").scene == scene ? scene.GetRootGameObjects().First(g => g.name == "Canvas").transform : null, button, 640, 200, 50, 0, -60, -215);
        EditorSceneManager.MarkSceneDirty(menuScene); EditorSceneManager.MarkSceneDirty(scene);
        log += " saved " + EditorSceneManager.SaveScene(menuScene) + " " + EditorSceneManager.SaveScene(scene); EditorSceneManager.CloseScene(menuScene, true);
        return log;
    }

    // A taller paper with the row "Damage Numbers  [On]" under the others
    static string Row(Transform canvas, RectTransform like, float height, float header, float volume, float language, float numbers, float credits)
    {
        var paper = (RectTransform)canvas.Find("SettingsWindow/Paper"); paper.sizeDelta = new Vector2(900, height);
        foreach (var n in new[] { "DamageNumbersLabel", "DamageNumbersButton" }) { var old = paper.Find(n); if (old) Object.DestroyImmediate(old.gameObject); }
        void Y(string n, float y) { var r = (RectTransform)paper.Find(n); if (r) r.anchoredPosition = new Vector2(r.anchoredPosition.x, y); }
        Y("Header", header); Y("CloseButton", header + 42); Y("VolumeLabel", volume); Y("VolumeText", volume); Y("VolumeSlider", volume); Y("LanguageLabel", language); Y("LanguageButton", language); Y("CreditsText", credits);
        var first = (RectTransform)paper.Find("VolumeLabel"); var label = (RectTransform)Object.Instantiate(first, paper); label.name = "DamageNumbersLabel"; label.sizeDelta = new Vector2(440, 80); label.anchoredPosition = new Vector2(-150, numbers);
        var text = label.GetComponent<TMP_Text>(); text.text = "Damage Numbers"; text.textWrappingMode = TextWrappingModes.NoWrap;
        var button = (RectTransform)Object.Instantiate(like, paper); button.name = "DamageNumbersButton"; button.anchoredPosition = new Vector2(245, numbers); button.sizeDelta = new Vector2(260, 128);
        var state = button.Find("Label").GetComponent<TMP_Text>(); state.text = "On"; state.rectTransform.sizeDelta = new Vector2(200, 90);
        var settings = canvas.GetComponentInChildren<SettingsMenu>(true); var b = button.GetComponent<Button>();
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(b.onClick, i);
        UnityEventTools.AddPersistentListener(b.onClick, settings.ToggleDamageNumbers);
        int at = paper.Find("CreditsText").GetSiblingIndex(); label.SetSiblingIndex(at); button.SetSiblingIndex(at + 1);
        var so = new SerializedObject(settings); so.FindProperty("damageNumbersText").objectReferenceValue = state; so.ApplyModifiedProperties();
        return canvas.gameObject.scene.name + " label width " + text.GetPreferredValues("Damage Numbers").x + "; ";
    }
}
