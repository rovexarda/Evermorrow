using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class Inceleme
{
    public static string Katmanlar()
    {
        var sb = new StringBuilder();
        var grid = GameObject.Find("Grid").GetComponent<Grid>();
        sb.AppendLine("Grid cellSize=" + grid.cellSize + " pos=" + grid.transform.position);
        foreach (var tm in grid.GetComponentsInChildren<Tilemap>())
        {
            tm.CompressBounds();
            var r = tm.GetComponent<TilemapRenderer>();
            sb.AppendLine($"[{tm.name}] bounds={tm.cellBounds} order={r.sortingOrder} layer={r.sortingLayerName} mode={r.mode} anchor={tm.tileAnchor} pos={tm.transform.localPosition}");
            var all = new System.Collections.Generic.List<TileBase>();
            foreach (var p in tm.cellBounds.allPositionsWithin) { var t0 = tm.GetTile(p); if (t0 != null) all.Add(t0); }
            var names = all.GroupBy(t => t.name).Select(g => g.Key + "x" + g.Count());
            sb.AppendLine("   tiles: " + string.Join(", ", names));
            var tc = tm.GetComponent<TilemapCollider2D>();
            if (tc != null) sb.AppendLine($"   TilemapCollider2D compositeOp={tc.compositeOperation}");
            var cc = tm.GetComponent<CompositeCollider2D>();
            if (cc != null) sb.AppendLine($"   Composite geometry={cc.geometryType} gen={cc.generationType}");
            var rb = tm.GetComponent<Rigidbody2D>();
            if (rb != null) sb.AppendLine($"   RB type={rb.bodyType}");
        }
        foreach (var i in new[] { 0, 4, 10, 30, 32, 40, 43 })
        {
            var t = AssetDatabase.LoadAssetAtPath<Tile>($"Assets/Sprites/Terrain/Tileset/Tilemap_color1_{i}.asset");
            sb.AppendLine($"Tilemap_color1_{i}: sprite={t.sprite.name} rect={t.sprite.rect} ppu={t.sprite.pixelsPerUnit} pivot={t.sprite.pivot} collider={t.colliderType} shapes={t.sprite.GetPhysicsShapeCount()}");
        }
        var foam = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Sprites/Terrain/Tileset/WaterFoam_Tile.asset");
        sb.AppendLine("WaterFoam_Tile type=" + foam.GetType().Name);
        var w = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Sprites/Terrain/Tileset/Water Background color_0.asset");
        sb.AppendLine("Water bg collider=" + w.colliderType + " sprite=" + w.sprite.rect);
        var pl = GameObject.Find("Player");
        sb.AppendLine("Player pos=" + pl.transform.position);
        var cam = Camera.main;
        sb.AppendLine("Camera ortho=" + cam.orthographicSize + " pos=" + cam.transform.position);
        return sb.ToString();
    }
}
