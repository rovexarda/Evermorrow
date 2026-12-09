using UnityEditor;
using UnityEngine;

public static class Kontrol
{
    // Scene görünümünü tüm haritayı gösterecek şekilde ayarlar
    public static string TumHarita()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return "SceneView yok";
        sv.in2DMode = true;
        sv.Frame(new Bounds(new Vector3(0, 0, 0), new Vector3(42, 30, 1)), true);
        sv.Repaint();
        return "ok";
    }

    // Scene görünümünü bir bölgeye yaklaştırır
    public static string Yakin(float x, float y, float genislik)
    {
        var sv = SceneView.lastActiveSceneView;
        sv.in2DMode = true;
        sv.Frame(new Bounds(new Vector3(x, y, 0), new Vector3(genislik, genislik * 0.56f, 1)), true);
        sv.Repaint();
        return "ok";
    }

    // Belirtilen noktada çarpışma var mı (yükselti ve su sınırı testi)
    public static string Carpisma()
    {
        string Test(float x, float y)
        {
            var c = Physics2D.OverlapPoint(new Vector2(x, y));
            return $"({x},{y}) -> {(c != null ? c.name : "boş")}";
        }
        Physics2D.SyncTransforms();
        string Isin(float x, float y, Vector2 yon)
        {
            var h = Physics2D.Raycast(new Vector2(x, y), yon, 10f);
            return $"ışın ({x},{y}) {yon} -> {(h.collider != null ? h.collider.name + " @ " + h.point : "çarpmadı")}";
        }
        var comp = GameObject.Find("Grid/Elevation").GetComponent<CompositeCollider2D>();
        return $"Elevation composite: yol={comp.pathCount}, sınır={comp.bounds}\n" + string.Join("\n", new[] {
            Isin(0.5f, 1.5f, Vector2.up),     // yükseltinin altından yukarı: uçuruma çarpmalı
            Isin(-3f, 4.5f, Vector2.right),   // batıdan yükseltiye: kenara çarpmalı
            Test(-14.5f, 0.5f),  // batı kıyısına bitişik su (su sınırı)
            Isin(-10f, 0.5f, Vector2.left),   // karadan batıya: su sınırına çarpmalı
            Test(0.5f, 4.5f),    // büyük yükselti üstü (sütun 20, satır 8)
            Test(0.5f, 3.5f),    // uçurum yüzü (satır 10)
            Test(0.5f, 1.5f),    // yükseltinin altındaki düz zemin (boş olmalı)
            Test(-7.5f, -8.5f),  // oyuncu başlangıcı (oyuncu collider'ı)
            Test(-19.5f, 0.5f),  // batı kıyısındaki su (su sınırı)
            Test(-4.5f, -4.5f),  // gölet içi (su sınırı)
        });
    }
}
