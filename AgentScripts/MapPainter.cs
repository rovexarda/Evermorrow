using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Paints a map layout file (~ water, G ground, E elevation) onto the Grid tilemaps in the scene.
// Run: unity command script run --file AgentScripts/MapPainter.cs --entry MapPainter.Paint
public static class MapPainter
{
    const string TileFolder = "Assets/Sprites/Terrain/Tileset/";
    const string TilePrefix = "Tilemap_color4_"; // green tileset used in the scene
    const int OceanMargin = 10;                   // extra ocean around the map so the camera never sees the void
    const string DefaultMap = "AgentScripts/map-01.txt";

    static string[] map;
    static int W, H;

    // Tilemap_colorN.png is a 9x6 grid; slice indices run row by row, skipping empty cells.
    static readonly int[][] ColumnsPerRow =
    {
        new[] {0,1,2,3,5,6,7,8}, new[] {0,1,2,3,5,6,7,8}, new[] {0,1,2,3,5,6,7,8},
        new[] {0,1,2,3,5,6,7,8}, new[] {0,3,5,6,7,8},     new[] {0,3,5,6,7,8},
    };

    static Tile Slice(int col, int row)
    {
        int idx = 0;
        for (int r = 0; r < row; r++) idx += ColumnsPerRow[r].Length;
        idx += System.Array.IndexOf(ColumnsPerRow[row], col);
        var t = AssetDatabase.LoadAssetAtPath<Tile>(TileFolder + TilePrefix + idx + ".asset");
        if (t == null) throw new System.Exception("Tile not found: " + TilePrefix + idx);
        return t;
    }

    static void Load(string file)
    {
        map = File.ReadAllLines(file).Where(l => l.Length > 0).ToArray();
        H = map.Length; W = map.Max(l => l.Length);
        for (int i = 0; i < H; i++) map[i] = map[i].PadRight(W, '~');
    }

    static char Cell(int x, int y) => (x < 0 || y < 0 || x >= W || y >= H) ? '~' : map[y][x];
    static bool IsLand(int x, int y) { var c = Cell(x, y); return c == 'G' || c == 'E'; }
    static bool IsHigh(int x, int y) => Cell(x, y) == 'E';

    // 4-neighbour auto-tiling: edges, centre, strips and single pieces
    static Tile Pick(System.Func<int, int, bool> f, int x, int y, int baseCol)
    {
        bool n = f(x, y - 1), s = f(x, y + 1), w = f(x - 1, y), e = f(x + 1, y);
        int col = (!w && !e) ? 3 : (!w ? 0 : (!e ? 2 : 1));
        int row = (!n && !s) ? 3 : (!n ? 0 : (!s ? 2 : 1));
        return Slice(baseCol + col, row);
    }

    // Layout row (0 = top) -> Unity cell; map centred around (0,0)
    static Vector3Int ToCell(int x, int y) => new Vector3Int(x - W / 2, H / 2 - 1 - y, 0);

    public static string Paint(string file = DefaultMap)
    {
        Load(file);

        var grid = GameObject.Find("Grid").transform;
        Tilemap Layer(string name) => grid.Find(name).GetComponent<Tilemap>();
        var ocean = Layer("Water_Ocean");
        var border = Layer("Water_Border");
        var foam = Layer("Water_Foam");
        var ground = Layer("Ground");
        var elevation = Layer("Elevation");
        var all = new[] { ocean, border, foam, ground, elevation };

        foreach (var tm in all) Undo.RegisterCompleteObjectUndo(tm, "Paint map");
        foreach (var tm in all) tm.ClearAllTiles();

        var water = AssetDatabase.LoadAssetAtPath<Tile>(TileFolder + "Water Background color_0.asset");
        var foamTile = AssetDatabase.LoadAssetAtPath<TileBase>(TileFolder + "WaterFoam_Tile.asset");

        int nOcean = 0, nBorder = 0, nFoam = 0, nGround = 0, nHigh = 0, nCliff = 0;

        // 1) Ocean: the map plus a margin
        for (int y = -OceanMargin; y < H + OceanMargin; y++)
            for (int x = -OceanMargin; x < W + OceanMargin; x++) { ocean.SetTile(ToCell(x, y), water); nOcean++; }

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var p = ToCell(x, y);
                if (!IsLand(x, y))
                {
                    // 2) Water border (collider): water cells touching land in any of 8 directions
                    bool touchesLand = false;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (IsLand(x + dx, y + dy)) touchesLand = true;
                    if (touchesLand) { border.SetTile(p, water); nBorder++; }
                    continue;
                }
                // 3) Foam: land cells touching water
                if (!IsLand(x - 1, y) || !IsLand(x + 1, y) || !IsLand(x, y - 1) || !IsLand(x, y + 1)) { foam.SetTile(p, foamTile); nFoam++; }
                // 4) Ground
                ground.SetTile(p, Pick(IsLand, x, y, 0)); nGround++;
            }

        // 5) Plateau tops and the cliff face below them (both on Elevation => collider)
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (!IsHigh(x, y)) continue;
                elevation.SetTile(ToCell(x, y), Pick(IsHigh, x, y, 5)); nHigh++;
                if (!IsHigh(x, y + 1))
                {
                    bool w = IsHigh(x - 1, y) && !IsHigh(x - 1, y + 1);
                    bool e = IsHigh(x + 1, y) && !IsHigh(x + 1, y + 1);
                    int col = (!w && !e) ? 8 : (!w ? 5 : (!e ? 7 : 6));
                    int row = IsLand(x, y + 1) ? 4 : 5;
                    elevation.SetTile(ToCell(x, y + 1), Slice(col, row)); nCliff++;
                }
            }

        // Rebuild colliders
        foreach (var tc in new[] { border, elevation }.Select(t => t.GetComponent<TilemapCollider2D>()).Where(c => c != null))
            tc.ProcessTilemapChanges();
        var comp = elevation.GetComponent<CompositeCollider2D>();
        if (comp != null) comp.GenerateGeometry();

        EditorSceneManager.MarkSceneDirty(elevation.gameObject.scene);
        EditorSceneManager.SaveScene(elevation.gameObject.scene);

        return $"Painted {W}x{H} map. Ocean {nOcean}, water border {nBorder}, foam {nFoam}, ground {nGround}, elevation {nHigh} + cliff {nCliff}. " +
               $"Elevation collider: {(comp != null ? comp.pathCount + " paths" : "none")}. Scene saved.";
    }

    // Moves the player to a layout cell (default: village, column 12, row 22)
    public static string MovePlayer(int x = 12, int y = 22, string file = DefaultMap)
    {
        Load(file);
        var player = GameObject.Find("Player").transform;
        Undo.RecordObject(player, "Move player");
        var c = ToCell(x, y);
        player.position = new Vector3(c.x + 0.5f, c.y + 0.5f, player.position.z);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        EditorSceneManager.SaveScene(player.gameObject.scene);
        return "Player -> " + player.position;
    }

    // Sets PlayerController's movement bounds to the map size
    public static string FitPlayerBounds(string file = DefaultMap)
    {
        Load(file);
        var player = GameObject.Find("Player");
        var pc = player.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "PlayerController");
        var so = new SerializedObject(pc);
        so.FindProperty("minBounds").vector2Value = new Vector2(-W / 2f, -H / 2f);
        so.FindProperty("maxBounds").vector2Value = new Vector2(W / 2f, H / 2f);
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorSceneManager.SaveScene(player.scene);
        return $"Player bounds -> ({-W / 2f}, {-H / 2f}) .. ({W / 2f}, {H / 2f})";
    }
}
