using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Harita düzen dosyasını (~ su, G zemin, E yükselti) sahnedeki Grid katmanlarına boyar.
// Çalıştırma: unity command script run --file AgentScripts/HaritaBoya.cs --entry HaritaBoya.Boya
public static class HaritaBoya
{
    const string TileKlasoru = "Assets/Sprites/Terrain/Tileset/";
    const string Renk = "Tilemap_color4_"; // sahnede kullanılan yeşil tileset
    const int SuKenarPayi = 10;             // haritanın dışına taşan okyanus (kamera boşluk görmesin)

    static string[] harita;
    static int W, H;

    // Tilemap_colorN.png 9x6 hücre; dilim numaraları satır satır, boş hücreler atlanarak sıralı.
    static readonly int[][] SatirSutunlari =
    {
        new[] {0,1,2,3,5,6,7,8}, new[] {0,1,2,3,5,6,7,8}, new[] {0,1,2,3,5,6,7,8},
        new[] {0,1,2,3,5,6,7,8}, new[] {0,3,5,6,7,8},     new[] {0,3,5,6,7,8},
    };

    static Tile Dilim(int col, int row)
    {
        int idx = 0;
        for (int r = 0; r < row; r++) idx += SatirSutunlari[r].Length;
        idx += System.Array.IndexOf(SatirSutunlari[row], col);
        var t = AssetDatabase.LoadAssetAtPath<Tile>(TileKlasoru + Renk + idx + ".asset");
        if (t == null) throw new System.Exception("Tile bulunamadı: " + Renk + idx);
        return t;
    }

    static char Hucre(int x, int y) => (x < 0 || y < 0 || x >= W || y >= H) ? '~' : harita[y][x];
    static bool Kara(int x, int y) { var c = Hucre(x, y); return c == 'G' || c == 'E'; }
    static bool Yuksek(int x, int y) => Hucre(x, y) == 'E';

    // 4 komşulu otomatik seçim: kenar, orta, şerit ve tek parça
    static Tile Sec(System.Func<int, int, bool> f, int x, int y, int bazSutun)
    {
        bool n = f(x, y - 1), s = f(x, y + 1), w = f(x - 1, y), e = f(x + 1, y);
        int col = (!w && !e) ? 3 : (!w ? 0 : (!e ? 2 : 1));
        int row = (!n && !s) ? 3 : (!n ? 0 : (!s ? 2 : 1));
        return Dilim(bazSutun + col, row);
    }

    // Düzen satırı (0 = en üst) -> Unity hücresi; harita merkezi (0,0) civarında
    static Vector3Int Pos(int x, int y) => new Vector3Int(x - W / 2, H / 2 - 1 - y, 0);

    public static string Boya(string dosya = "AgentScripts/harita-01.txt")
    {
        harita = File.ReadAllLines(dosya).Where(l => l.Length > 0).ToArray();
        H = harita.Length; W = harita.Max(l => l.Length);
        for (int i = 0; i < H; i++) harita[i] = harita[i].PadRight(W, '~');

        var grid = GameObject.Find("Grid").transform;
        Tilemap Katman(string ad) => grid.Find(ad).GetComponent<Tilemap>();
        var ocean = Katman("Water_Ocean");
        var border = Katman("Water_Border");
        var foam = Katman("Water_Foam");
        var ground = Katman("Ground");
        var elev = Katman("Elevation");
        var hepsi = new[] { ocean, border, foam, ground, elev };

        foreach (var tm in hepsi) Undo.RegisterCompleteObjectUndo(tm, "Harita boya");
        foreach (var tm in hepsi) tm.ClearAllTiles();

        var su = AssetDatabase.LoadAssetAtPath<Tile>(TileKlasoru + "Water Background color_0.asset");
        var kopuk = AssetDatabase.LoadAssetAtPath<TileBase>(TileKlasoru + "WaterFoam_Tile.asset");

        int nOcean = 0, nBorder = 0, nFoam = 0, nGround = 0, nElev = 0, nCliff = 0;

        // 1) Okyanus: harita + kenar payı
        for (int y = -SuKenarPayi; y < H + SuKenarPayi; y++)
            for (int x = -SuKenarPayi; x < W + SuKenarPayi; x++) { ocean.SetTile(Pos(x, y), su); nOcean++; }

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var p = Pos(x, y);
                if (!Kara(x, y))
                {
                    // 2) Su sınırı (collider): karaya 8 yönden komşu su hücreleri
                    bool karayaKomsu = false;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (Kara(x + dx, y + dy)) karayaKomsu = true;
                    if (karayaKomsu) { border.SetTile(p, su); nBorder++; }
                    continue;
                }
                // 3) Köpük: suya değen kara hücreleri
                if (!Kara(x - 1, y) || !Kara(x + 1, y) || !Kara(x, y - 1) || !Kara(x, y + 1)) { foam.SetTile(p, kopuk); nFoam++; }
                // 4) Zemin
                ground.SetTile(p, Sec(Kara, x, y, 0)); nGround++;
            }

        // 5) Yükselti üstü ve altındaki uçurum yüzü (ikisi de Elevation katmanında => collider)
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (!Yuksek(x, y)) continue;
                elev.SetTile(Pos(x, y), Sec(Yuksek, x, y, 5)); nElev++;
                if (!Yuksek(x, y + 1))
                {
                    bool w = Yuksek(x - 1, y) && !Yuksek(x - 1, y + 1);
                    bool e = Yuksek(x + 1, y) && !Yuksek(x + 1, y + 1);
                    int col = (!w && !e) ? 8 : (!w ? 5 : (!e ? 7 : 6));
                    int row = Kara(x, y + 1) ? 4 : 5;
                    elev.SetTile(Pos(x, y + 1), Dilim(col, row)); nCliff++;
                }
            }

        // Collider'ları yeniden üret
        foreach (var tc in new[] { border, elev }.Select(t => t.GetComponent<TilemapCollider2D>()).Where(c => c != null))
            tc.ProcessTilemapChanges();
        var comp = elev.GetComponent<CompositeCollider2D>();
        if (comp != null) comp.GenerateGeometry();

        EditorSceneManager.MarkSceneDirty(elev.gameObject.scene);
        EditorSceneManager.SaveScene(elev.gameObject.scene);

        return $"Harita {W}x{H} boyandı. Okyanus {nOcean}, su sınırı {nBorder}, köpük {nFoam}, zemin {nGround}, yükselti {nElev} + uçurum {nCliff}. " +
               $"Elevation collider: {(comp != null ? comp.pathCount + " yol" : "yok")}. Sahne kaydedildi.";
    }

    // Oyuncuyu düzendeki bir hücreye taşır (varsayılan: köy, sütun 12, satır 22)
    public static string OyuncuyuTasi(int x = 12, int y = 22, string dosya = "AgentScripts/harita-01.txt")
    {
        harita = File.ReadAllLines(dosya).Where(l => l.Length > 0).ToArray();
        H = harita.Length; W = harita.Max(l => l.Length);
        var pl = GameObject.Find("Player").transform;
        Undo.RecordObject(pl, "Oyuncuyu taşı");
        var c = Pos(x, y);
        pl.position = new Vector3(c.x + 0.5f, c.y + 0.5f, pl.position.z);
        EditorSceneManager.MarkSceneDirty(pl.gameObject.scene);
        EditorSceneManager.SaveScene(pl.gameObject.scene);
        return "Player -> " + pl.position;
    }
}
