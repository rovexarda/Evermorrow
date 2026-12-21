using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sets up the level-up perks in SampleScene: imports the new frames and card sprites,
// adds Perks (GameManager), PlayerAbilities (Player) and Canvas/LevelUpScreen. Safe to rerun with SampleScene open and saved.
public static class PerkBuilder
{
    const string Warrior = "Assets/Sprites/Units/Blue Units/Warrior/";
    const string Fx = "Assets/Sprites/Particle FX/";
    const string PerkFx = "Assets/Sprites/Effects/Perks/";
    const string Menu = "Assets/Sprites/Menu/";

    public static string Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        string log = "";

        // frames
        foreach (var n in new[] { "Whirlwind", "ShieldBash", "WarCry" })
            log += SpriteSheetImport.Import(Warrior + "Warrior_" + n + ".png", Warrior + "Warrior_Attack1.png", 192) + "\n";
        log += SpriteSheetImport.Import(PerkFx + "Effect_SwordWave.png", Fx + "Dust_01.png", 128) + "\n";
        log += SpriteSheetImport.Import(PerkFx + "Effect_FireBurst.png", Fx + "Dust_01.png", 128) + "\n";
        log += SpriteSheetImport.Import(Fx + "Fire_01.png", Fx + "Dust_01.png", 64) + "\n";
        log += SpriteSheetImport.Import(Fx + "Explosion_01.png", Fx + "Dust_01.png", 192) + "\n";

        // card sprites
        foreach (var n in new[] { "Common", "Rare", "Epic" }) UiSprite(Menu + "CardRibbon" + n + ".png", new Vector4(98, 0, 97, 0));
        UiSprite(Menu + "CardGlow.png", Vector4.zero);
        UiSprite(Menu + "CardBadge.png", new Vector4(16, 16, 16, 16));
        var art = new Sprite[System.Enum.GetValues(typeof(PerkId)).Length];
        foreach (PerkId id in System.Enum.GetValues(typeof(PerkId)))
        {
            art[(int)id] = UiSprite(Menu + "CardArt/" + id + ".png", Vector4.zero);
            if (art[(int)id] == null) throw new System.Exception("no picture for " + id);
        }

        // Perks on the GameManager object
        var manager = Object.FindFirstObjectByType<GameManager>().gameObject;
        if (!manager.GetComponent<Perks>()) manager.AddComponent<Perks>();

        // PlayerAbilities on the player
        var player = Object.FindFirstObjectByType<PlayerController>().gameObject;
        var abilities = player.GetComponent<PlayerAbilities>() ?? player.AddComponent<PlayerAbilities>();
        var so = new SerializedObject(abilities);
        SetFrames(so, "heavyAttackFrames", Warrior + "Warrior_HeavyAttack.png");
        SetFrames(so, "whirlwindFrames", Warrior + "Warrior_Whirlwind.png");
        SetFrames(so, "shieldBashFrames", Warrior + "Warrior_ShieldBash.png");
        SetFrames(so, "warCryFrames", Warrior + "Warrior_WarCry.png");
        SetFrames(so, "swordWaveFrames", PerkFx + "Effect_SwordWave.png");
        SetFrames(so, "fireBurstFrames", PerkFx + "Effect_FireBurst.png");
        SetFrames(so, "emberFrames", Fx + "Fire_01.png");
        SetFrames(so, "dustFrames", Fx + "Dust_01.png");
        SetFrames(so, "explosionFrames", Fx + "Explosion_01.png");
        so.ApplyModifiedPropertiesWithoutUndo();

        // the card screen, above every other menu
        var canvas = GameObject.Find("Canvas").transform;
        var old = canvas.Find("LevelUpScreen"); if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("LevelUpScreen", typeof(RectTransform));
        var rect = (RectTransform)go.transform; rect.SetParent(canvas, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        var cover = canvas.Find("BlackCover");   // above the HUD and the sunrise screen, below the fade
        rect.SetSiblingIndex(cover ? cover.GetSiblingIndex() : canvas.childCount - 1);
        var screen = go.AddComponent<LevelUpScreen>();
        var s = new SerializedObject(screen);
        s.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/m5x7 Pixel.asset");
        s.FindProperty("paper").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI Elements/Sliced/RegularPaper_Sliced.png");
        s.FindProperty("headerRibbon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI Elements/Sliced/RedRibbon_Sliced.png");
        s.FindProperty("commonRibbon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Menu + "CardRibbonCommon.png");
        s.FindProperty("rareRibbon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Menu + "CardRibbonRare.png");
        s.FindProperty("epicRibbon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Menu + "CardRibbonEpic.png");
        s.FindProperty("glow").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Menu + "CardGlow.png");
        s.FindProperty("badge").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Menu + "CardBadge.png");
        var list = s.FindProperty("art"); list.arraySize = art.Length;
        for (int i = 0; i < art.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = art[i];
        s.ApplyModifiedPropertiesWithoutUndo();
        foreach (var p in new[] { "font", "paper", "headerRibbon", "commonRibbon", "rareRibbon", "epicRibbon", "glow", "badge" })
            if (s.FindProperty(p).objectReferenceValue == null) throw new System.Exception("missing " + p);

        EditorSceneManager.MarkSceneDirty(scene);
        return log + "built, saved " + EditorSceneManager.SaveScene(scene);
    }

    static void SetFrames(SerializedObject so, string field, string path)
    {
        var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(f => int.Parse(f.name.Substring(f.name.LastIndexOf('_') + 1))).ToArray();
        if (frames.Length == 0) throw new System.Exception("no frames in " + path);
        var p = so.FindProperty(field); p.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }

    static Sprite UiSprite(string path, Vector4 border)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var i = (TextureImporter)AssetImporter.GetAtPath(path);
        if (i == null) return null;
        i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single; i.mipmapEnabled = false;
        i.alphaIsTransparency = true; i.filterMode = FilterMode.Point; i.wrapMode = TextureWrapMode.Clamp;
        i.textureCompression = TextureImporterCompression.Uncompressed; i.spriteBorder = border; i.spritePixelsPerUnit = 64;
        i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
