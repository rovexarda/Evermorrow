using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Imports the gear pictures and puts the blacksmith's shop and its button in the dusk camp into SampleScene.
// Run ArtSource/Gear/icons.py first. Safe to rerun with SampleScene open and saved.
public static class SmithShopBuilder
{
    const string UI = "Assets/Sprites/UI Elements/", Icons = UI + "Shop/Gear/", Warrior = "Assets/Sprites/Units/Blue Units/Warrior/Warrior_Idle.png";
    static readonly string[] Names = { "Sword_Bronze", "Sword_Iron", "Sword_Knight", "Sword_Guard", "Shield_Wood", "Shield_Iron", "Shield_Knight", "Shield_Guard", "Armor_Leather", "Armor_Iron", "Armor_Knight", "Armor_Guard" };

    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty || Application.isPlaying) return "open SampleScene, saved, not playing";
        System.IO.Directory.CreateDirectory(Icons);
        foreach (string name in Names) System.IO.File.Copy("ArtSource/Gear/Icons/" + name + ".png", Icons + name + ".png", true);
        AssetDatabase.Refresh();
        foreach (string name in Names)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Icons + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        var canvas = GameObject.Find("Canvas").transform;
        var old = canvas.Find("SmithShop");
        if (old) Object.DestroyImmediate(old.gameObject);
        var rect = new GameObject("SmithShop", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(canvas, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero;
        rect.SetSiblingIndex(canvas.Find("DuskMenu").GetSiblingIndex() + 1);   // on top of the camp
        var shop = rect.gameObject.AddComponent<SmithShop>();
        var data = new SerializedObject(shop);
        void Set(string field, Object value) => data.FindProperty(field).objectReferenceValue = value;
        void SetAll(string field, Sprite[] all) { var p = data.FindProperty(field); p.arraySize = all.Length; for (int i = 0; i < all.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = all[i]; }
        Set("duskMenu", canvas.GetComponentInChildren<DuskMenu>(true));
        Set("font", canvas.Find("DuskMenu/DuskPanel/Window/Content/Subtitle").GetComponent<TMP_Text>().font);
        Set("table", Load(UI + "Sliced/WoodTable_Sliced.png"));
        Set("paper", Load(UI + "Sliced/RegularPaper_Sliced.png"));
        Set("ribbon", Load(UI + "Sliced/RedRibbon_Sliced.png"));
        Set("redButton", Load(UI + "Sliced/BigRedButton_Regular_Sliced.png"));
        Set("blueButton", Load(UI + "Sliced/BigBlueButton_Regular_Sliced.png"));
        Set("woodIcon", Load(UI + "UI Elements/Icons/Icon_02.png"));
        Set("goldIcon", Load(UI + "UI Elements/Icons/Icon_03.png"));
        Set("closeIcon", Load(UI + "UI Elements/Icons/Icon_09.png"));
        SetAll("icons", System.Array.ConvertAll(Names, n => Load(Icons + n + ".png")));
        var idle = new Sprite[8];
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Warrior)) if (o is Sprite s) idle[(int)(s.rect.x / 192)] = s;
        SetAll("idle", idle);
        data.ApplyModifiedPropertiesWithoutUndo();

        // ---------- the camp's old Shop button ----------
        var button = (RectTransform)canvas.Find("DuskMenu/DuskPanel/Window/Content/ShopButton");
        button.gameObject.SetActive(true);
        button.sizeDelta = new Vector2(440, 144);
        button.Find("Label").GetComponent<TMP_Text>().text = "Blacksmith";
        var label = button.Find("Label").GetComponent<RectTransform>();
        label.anchorMin = label.anchorMax = label.pivot = Vector2.one / 2;
        label.sizeDelta = new Vector2(280, 90);
        label.anchoredPosition = new Vector2(46, 8);
        label.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
        var icon = (RectTransform)button.Find("Icon");
        icon.GetComponent<Image>().sprite = Load(Icons + "Sword_Iron.png");
        icon.anchorMin = icon.anchorMax = icon.pivot = Vector2.one / 2;
        icon.sizeDelta = new Vector2(112, 112);
        icon.anchoredPosition = new Vector2(-150, 6);
        var click = button.GetComponent<Button>().onClick;
        for (int i = click.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(click, i);
        UnityEventTools.AddPersistentListener(click, shop.Open);
        EditorUtility.SetDirty(button.GetComponent<Button>());

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "done";
    }

    static Sprite Load(string path)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite s) return s;
        throw new System.Exception("no sprite " + path);
    }
}
