using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;

// Harita nesnelerini (ağaç, bina, kaynak, dekor) sahneye yerleştirir.
// 1) unity command script run --file AgentScripts/Nesneler.cs --entry Nesneler.SpritelariHazirla
// 2) unity command script run --file AgentScripts/Nesneler.cs --entry Nesneler.Yerlestir
public static class Nesneler
{
    const string Kok = "Assets/Sprites/";
    const string HaritaDosyasi = "AgentScripts/harita-01.txt";
    const string NesneDosyasi = "AgentScripts/nesneler-01.txt";

    // Bu nesneler şimdilik yerleştirilmez (yapay zekâları yok)
    static bool Atla(string yol) =>
        yol.StartsWith("Units\\") || yol.StartsWith("Enemy Pack\\Skull\\") ||
        yol.StartsWith("Enemy Pack\\Gnome\\") || yol.StartsWith("Enemy Pack\\Minotaur\\");

    // Sprite'ın ayak (taban) noktası: 0 = en alt, 1 = en üst
    static float AyakPivotu(string yol)
    {
        if (yol.Contains("Trees")) return 20f / 256f;
        if (yol.Contains("Bushes")) return 0.22f;
        if (yol.Contains("Sheep")) return 0.28f;
        if (yol.Contains("Rocks in the Water")) return 0.5f;
        if (yol.Contains("Gold Stones")) return 0.12f;
        if (yol.Contains("Wood Resource")) return 0.15f;
        if (yol.Contains("Rocks\\")) return 0.15f;
        if (yol.Contains("Bones")) return 0.25f;
        return 0f; // binalar, mızraklar: taban en altta
    }

    class Kayit { public string yol; public int kare; public int x, y; }

    static List<Kayit> Oku() =>
        File.ReadAllLines(NesneDosyasi).Select(l => l.Trim().TrimStart('﻿'))
            .Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => l.Split('|'))
            .Select(p => new Kayit { yol = p[0], kare = int.Parse(p[1]), x = int.Parse(p[2]), y = int.Parse(p[3]) })
            .Where(k => !Atla(k.yol)).ToList();

    static string AssetYolu(string yol) => Kok + yol.Replace('\\', '/');

    // Sprite sheet'leri karelere böler, tek sprite'ların pivotunu tabana alır; Y'ye göre sıralamayı açar
    public static string SpritelariHazirla()
    {
        var rapor = new List<string>();
        foreach (var grup in Oku().GroupBy(k => k.yol))
        {
            string p = AssetYolu(grup.Key);
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            if (imp == null) { rapor.Add("YOK: " + p); continue; }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            int kare = grup.First().kare;
            var pivot = new Vector2(0.5f, AyakPivotu(grup.Key));
            int adet = tex.width / kare;

            if (adet > 1 && tex.width != tex.height)
            {
                imp.spriteImportMode = SpriteImportMode.Multiple;
                imp.SaveAndReimport();
                var fac = new SpriteDataProviderFactories(); fac.Init();
                var dp = fac.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
                string ad = Path.GetFileNameWithoutExtension(p);
                var rects = Enumerable.Range(0, adet).Select(i => new SpriteRect
                {
                    name = ad + "_" + i, rect = new Rect(i * kare, 0, kare, tex.height),
                    alignment = SpriteAlignment.Custom, pivot = pivot, spriteID = GUID.Generate()
                }).ToArray();
                dp.SetSpriteRects(rects);
                var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
                names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                dp.Apply();
                imp.SaveAndReimport();
                rapor.Add($"{ad}: {adet} kareye bölündü");
            }
            else
            {
                var s = new TextureImporterSettings(); imp.ReadTextureSettings(s);
                s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = pivot;
                imp.SetTextureSettings(s); imp.SaveAndReimport();
                rapor.Add($"{Path.GetFileNameWithoutExtension(p)}: pivot {pivot}");
            }
        }
        // Üstten bakışlı oyunlarda aşağıdaki nesne öne çizilsin (Y eksenine göre sıralama)
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = new Vector3(0, 1, 0);
        AssetDatabase.SaveAssets();
        rapor.Add("Grafik ayarı: Y eksenine göre sıralama açıldı");
        return string.Join("\n", rapor);
    }

    // Çarpışma kutusu: (genişlik, yükseklik, yukarı kayma) birim cinsinden; null = çarpışma yok
    static Vector3? Kutu(string yol)
    {
        if (yol.Contains("Castle")) return new Vector3(4.4f, 2.0f, 1.0f);
        if (yol.Contains("Tower")) return new Vector3(1.5f, 1.2f, 0.6f);
        if (yol.Contains("House")) return new Vector3(1.7f, 1.2f, 0.6f);
        if (yol.Contains("Trees")) return new Vector3(0.5f, 0.35f, 0.25f);
        if (yol.Contains("Gold Stones")) return new Vector3(1.1f, 0.6f, 0.35f);
        if (yol.Contains("Rocks\\")) return new Vector3(0.6f, 0.4f, 0.2f);
        if (yol.Contains("Skull Spike")) return new Vector3(0.4f, 0.3f, 0.15f);
        return null; // çalı, kütük, koyun, kemik, sudaki kayalar: içinden geçilir
    }

    static string Grup(string yol)
    {
        if (yol.StartsWith("Buildings")) return "Binalar";
        if (yol.Contains("Trees")) return "Agaclar";
        if (yol.Contains("Resources")) return "Kaynaklar";
        if (yol.StartsWith("Enemy Pack")) return "Dusman Kampi";
        return "Dekor";
    }

    public static string Yerlestir()
    {
        var harita = File.ReadAllLines(HaritaDosyasi).Where(l => l.Length > 0).ToArray();
        int H = harita.Length, W = harita.Max(l => l.Length);

        var eski = GameObject.Find("Nesneler");
        if (eski != null) Undo.DestroyObjectImmediate(eski);
        var kok = new GameObject("Nesneler");
        Undo.RegisterCreatedObjectUndo(kok, "Nesneler");
        var gruplar = new Dictionary<string, Transform>();

        int adet = 0, carpisan = 0;
        foreach (var k in Oku())
        {
            var p = AssetYolu(k.yol);
            var sprite = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().OrderBy(s => s.name.Length).ThenBy(s => s.name).FirstOrDefault();
            if (sprite == null) continue;
            if (!gruplar.TryGetValue(Grup(k.yol), out var g))
            {
                g = new GameObject(Grup(k.yol)).transform; g.SetParent(kok.transform); gruplar[Grup(k.yol)] = g;
            }
            var go = new GameObject(Path.GetFileNameWithoutExtension(p));
            go.transform.SetParent(g);
            // Hücrenin alt-ortası (sudaki kayalar hücre ortası)
            float tabanY = (H / 2 - 1 - k.y) + (k.yol.Contains("Rocks in the Water") ? 0.5f : 0f);
            go.transform.position = new Vector3(k.x - W / 2 + 0.5f, tabanY, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = 1; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var kutu = Kutu(k.yol);
            if (kutu.HasValue)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(kutu.Value.x, kutu.Value.y);
                bc.offset = new Vector2(0, kutu.Value.z);
                carpisan++;
            }
            adet++;
        }
        EditorSceneManager.MarkSceneDirty(kok.scene);
        EditorSceneManager.SaveScene(kok.scene);
        return $"{adet} nesne yerleştirildi ({carpisan} tanesi çarpışmalı). Gruplar: " +
               string.Join(", ", gruplar.Select(x => x.Key + "=" + x.Value.childCount)) + ". Sahne kaydedildi.";
    }
}
