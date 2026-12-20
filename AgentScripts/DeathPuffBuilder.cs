using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices the dust sheets, builds the DeathPuff prefab and gives it to every Sheep in the scene.
// Run again after ObjectPlacer.Place.
public static class DeathPuffBuilder
{
    const string Dir = "Assets/Sprites/Particle FX/";
    const string PrefabPath = "Assets/Prefabs/DeathPuff.prefab";

    static Sprite[] Frames(string name)
    {
        string path = Dir + name + ".png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp.spriteImportMode != SpriteImportMode.Multiple)
        {
            imp.spriteImportMode = SpriteImportMode.Multiple; imp.SaveAndReimport();
            int count = AssetDatabase.LoadAssetAtPath<Texture2D>(path).width / 64;
            var rects = Enumerable.Range(0, count).Select(i => new SpriteRect { name = name + "_" + i, rect = new Rect(i * 64, 0, 64, 64), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f), spriteID = GUID.Generate() }).ToArray();
            var fac = new SpriteDataProviderFactories(); fac.Init();
            var dp = fac.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
            dp.SetSpriteRects(rects);
            dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            dp.Apply(); imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
    }

    public static string Build()
    {
        if (Application.isPlaying) return "playing";
        var sheep = Object.FindObjectsByType<Sheep>(FindObjectsSortMode.None);
        var look = sheep[0].GetComponent<SpriteRenderer>();
        Sprite[] small = Frames("Dust_01"), big = Frames("Dust_02");

        // sprite set, position above the feet, scale, delay
        var puffs = new (Sprite[] f, Vector2 p, float s, float d)[]
        {
            (big,   new Vector2( 0.00f, 0.40f), 1.2f, 0.00f),
            (small, new Vector2(-0.45f, 0.25f), 1.0f, 0.04f),
            (small, new Vector2( 0.45f, 0.30f), 1.0f, 0.08f),
            (small, new Vector2(-0.25f, 0.75f), 1.0f, 0.12f),
            (small, new Vector2( 0.30f, 0.80f), 1.0f, 0.16f),
        };
        var root = new GameObject("DeathPuff");
        for (int i = 0; i < puffs.Length; i++)
        {
            var go = new GameObject("Puff" + (i + 1)); go.transform.SetParent(root.transform);
            go.transform.localPosition = puffs[i].p; go.transform.localScale = Vector3.one * puffs[i].s;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = puffs[i].f[0]; sr.sharedMaterial = look.sharedMaterial;
            sr.sortingLayerID = look.sortingLayerID; sr.sortingOrder = look.sortingOrder + 1 + i;
            var so = new SerializedObject(go.AddComponent<PuffEffect>());
            var list = so.FindProperty("frames"); list.arraySize = puffs[i].f.Length;
            for (int k = 0; k < puffs[i].f.Length; k++) list.GetArrayElementAtIndex(k).objectReferenceValue = puffs[i].f[k];
            so.FindProperty("delay").floatValue = puffs[i].d; so.ApplyModifiedPropertiesWithoutUndo();
        }
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); Object.DestroyImmediate(root);
        foreach (var s in sheep)
        {
            var so = new SerializedObject(s); so.FindProperty("deathEffect").objectReferenceValue = prefab; so.ApplyModifiedProperties();
        }
        var scene = sheep[0].gameObject.scene; EditorSceneManager.MarkSceneDirty(scene);
        return $"{small.Length}+{big.Length} frames, {sheep.Length} sheep, order {look.sortingOrder}, saved={EditorSceneManager.SaveScene(scene)}";
    }
}
