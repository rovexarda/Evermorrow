using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Imports the pictures of the fox's shop and puts the key prompt into the fox prefab, the shop and the potion slot into SampleScene.
// Run ArtSource/NPC/shop_icons.py and key_caps.py first. Safe to rerun with SampleScene open and saved.
public static class FoxShopBuilder
{
    const string Shop = "Assets/Sprites/UI Elements/Shop/", UI = "Assets/Sprites/UI Elements/", Prefab = "Assets/Prefabs/FoxTrader.prefab";
    static readonly string[] Names = { "Potion_Heal", "Potion_Rage", "Potion_Fear", "Mystery_Bag", "Card_Swap", "Key_E", "Key_F" };

    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty || Application.isPlaying) return "open SampleScene, saved, not playing";

        System.IO.Directory.CreateDirectory(Shop);
        foreach (string name in Names) System.IO.File.Copy("ArtSource/NPC/Shop/" + name + ".png", Shop + name + ".png", true);
        AssetDatabase.Refresh();
        foreach (string name in Names)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Shop + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // ---------- the key above the fox ----------
        var fox = PrefabUtility.LoadPrefabContents(Prefab);
        var old = fox.transform.Find("KeyPrompt");
        if (old) Object.DestroyImmediate(old.gameObject);
        var body = fox.GetComponent<SpriteRenderer>();
        var key = new GameObject("KeyPrompt").AddComponent<SpriteRenderer>();
        key.transform.SetParent(fox.transform, false);
        key.transform.localPosition = new Vector3(0.05f, 1.5f, 0f);
        key.sprite = Load(Shop + "Key_E.png");
        key.sharedMaterial = body.sharedMaterial;
        key.sortingLayerID = body.sortingLayerID;
        key.sortingOrder = 30;   // in front of trees and buildings
        var data = new SerializedObject(fox.GetComponent<FoxTrader>());
        data.FindProperty("prompt").objectReferenceValue = key.gameObject.AddComponent<KeyPrompt>();
        data.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(fox, Prefab);
        PrefabUtility.UnloadPrefabContents(fox);

        // ---------- the shop ----------
        var canvas = GameObject.Find("Canvas").transform;
        var font = canvas.Find("DuskMenu/DuskPanel/Window/Content/Subtitle").GetComponent<TMP_Text>().font;
        foreach (var t in new[] { canvas.Find("FoxShop"), canvas.Find("HUD/PotionBelt") }) if (t) Object.DestroyImmediate(t.gameObject);
        var shop = Rect("FoxShop", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        shop.SetSiblingIndex(canvas.Find("LevelUpScreen").GetSiblingIndex());   // the cards open on top of it
        data = new SerializedObject(shop.gameObject.AddComponent<FoxShop>());
        Set(data, "font", font);
        Set(data, "paper", Load(UI + "Sliced/RegularPaper_Sliced.png"));
        Set(data, "buyButton", Load(UI + "Sliced/BigRedButton_Regular_Sliced.png"));
        Set(data, "goldIcon", Load(UI + "UI Elements/Icons/Icon_03.png"));
        Set(data, "closeIcon", Load(UI + "UI Elements/Icons/Icon_09.png"));
        Set(data, "cardTradeIcon", Load(Shop + "Card_Swap.png"));
        Set(data, "purseIcon", Load(Shop + "Mystery_Bag.png"));
        data.ApplyModifiedPropertiesWithoutUndo();

        // ---------- the potion slot, bottom left ----------
        var belt = Rect("PotionBelt", canvas.Find("HUD"), Vector2.zero, Vector2.zero, new Vector2(84, 84), new Vector2(120, 120));
        var slot = Rect("Slot", belt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var icon = Picture("Icon", slot, null, new Vector2(0, 0), new Vector2(96, 96));
        var cap = Picture("Key", slot, Load(Shop + "Key_F.png"), new Vector2(78, -22), new Vector2(56, 60));
        // the number with its outline, copied from the gold on the top right
        var number = Rect("Number", slot, Vector2.one / 2, Vector2.one / 2, new Vector2(160, -20), new Vector2(110, 48));
        var gold = canvas.Find("HUD/Gold");
        var outline = Object.Instantiate(gold.Find("CountOutline").gameObject, number).GetComponent<TextOutline>();
        var text = Object.Instantiate(gold.Find("Count").gameObject, number).GetComponent<TMP_Text>();
        outline.name = "CountOutline"; text.name = "Count"; text.text = "";
        foreach (var part in new[] { (RectTransform)outline.transform, text.rectTransform }) part.anchoredPosition = Vector2.zero;
        var link = new SerializedObject(outline); Set(link, "source", text); link.ApplyModifiedPropertiesWithoutUndo();
        data = new SerializedObject(belt.gameObject.AddComponent<PotionBelt>());
        Set(data, "slot", slot.gameObject); Set(data, "icon", icon); Set(data, "keyCap", cap.gameObject); Set(data, "text", text); Set(data, "number", number);
        var icons = data.FindProperty("icons"); icons.arraySize = 3;
        for (int i = 0; i < 3; i++) icons.GetArrayElementAtIndex(i).objectReferenceValue = Load(Shop + Names[i] + ".png");
        data.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "done";
    }

    static Sprite Load(string path)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite s) return s;
        throw new System.Exception("no sprite " + path);
    }

    static void Set(SerializedObject data, string field, Object value) => data.FindProperty(field).objectReferenceValue = value;

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min; rect.anchorMax = max; rect.sizeDelta = size; rect.anchoredPosition = position;
        return rect;
    }

    static Image Picture(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size)
    {
        var image = Rect(name, parent, Vector2.one / 2, Vector2.one / 2, position, size).gameObject.AddComponent<Image>();
        image.sprite = sprite; image.raycastTarget = false;
        return image;
    }
}
