using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Moves the Warrior sprites' pivot to the feet so the player is Y-sorted by its feet like the map objects.
// The Player transform and collider are shifted so nothing moves on screen.
public static class PlayerSortFix
{
    // Lowest opaque pixel row (from the bottom) of a sprite rect
    static int FeetRow(Texture2D tex, Rect r)
    {
        for (int y = (int)r.y; y < (int)(r.y + r.height); y++)
            for (int x = (int)r.x; x < (int)(r.x + r.width); x++)
                if (tex.GetPixel(x, y).a > 0.5f) return y - (int)r.y;
        return 0;
    }

    public static string Apply()
    {
        var player = GameObject.Find("Player");
        var sr = player.GetComponent<SpriteRenderer>();
        string idlePath = AssetDatabase.GetAssetPath(sr.sprite);
        string folder = Path.GetDirectoryName(idlePath).Replace('\\', '/');

        // Measure the feet on the idle frame
        var raw = new Texture2D(2, 2);
        raw.LoadImage(File.ReadAllBytes(idlePath));
        Rect frame = sr.sprite.rect;
        int feet = FeetRow(raw, frame);
        float pivotY = feet / frame.height;
        float oldPivotY = sr.sprite.pivot.y / frame.height;
        float shift = (oldPivotY - pivotY) * frame.height / sr.sprite.pixelsPerUnit; // units the pivot moves down

        var report = $"Feet row {feet}px of {frame.height} -> pivot y {pivotY:F3} (was {oldPivotY:F3}), shift {shift:F3} units\n";

        // Apply to every sprite sheet in the Warrior folder
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            if (imp.spriteImportMode != SpriteImportMode.Multiple) continue;
            var fac = new SpriteDataProviderFactories(); fac.Init();
            var dp = fac.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            foreach (var r in rects) { r.alignment = SpriteAlignment.Custom; r.pivot = new Vector2(0.5f, pivotY); }
            dp.SetSpriteRects(rects);
            dp.Apply();
            imp.SaveAndReimport();
            report += $"{Path.GetFileName(p)}: {rects.Length} frames\n";
        }

        // Keep the player where it was on screen: move it down by the shift, raise the collider by the same amount.
        // z = 0 so the player sits on the same plane as the map (it was behind it).
        Undo.RecordObject(player.transform, "Player sort fix");
        var pos = player.transform.position;
        player.transform.position = new Vector3(pos.x, pos.y - shift, 0f);
        foreach (var col in player.GetComponents<Collider2D>())
        {
            Undo.RecordObject(col, "Player sort fix");
            col.offset += new Vector2(0, shift);
        }
        Undo.RecordObject(sr, "Player sort fix");
        sr.spriteSortPoint = SpriteSortPoint.Pivot;

        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorSceneManager.SaveScene(player.scene);
        report += $"Player -> {player.transform.position}, collider offset {player.GetComponent<Collider2D>().offset}, sort point Pivot";
        return report;
    }

    // Puts the player at a world position (for screenshots)
    public static string MoveTo(float x, float y)
    {
        var t = GameObject.Find("Player").transform;
        t.position = new Vector3(x, y, 0);
        var cam = Camera.main.transform;
        cam.position = new Vector3(x, y, cam.position.z);
        return "ok";
    }
}
