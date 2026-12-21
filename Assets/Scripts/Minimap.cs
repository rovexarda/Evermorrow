using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Bottom-right map of the island: one texel per ground tile, redrawn a few times a second.
// White = player, red = skulls, green = trees, yellow = gold, pink = sheep, blue = castle and towers.
public class Minimap : MonoBehaviour
{
    const int Scale = 3;             // screen pixels per texel (canvas is 1920x1080)
    const float Margin = 24f;
    const float RedrawTime = 0.1f;

    static readonly Color32 Water = new Color32(66, 140, 160, 255);
    static readonly Color32 Grass = new Color32(96, 150, 80, 255);
    static readonly Color32 High = new Color32(132, 178, 98, 255);
    static readonly Color32 TreeDot = new Color32(30, 84, 44, 255);
    static readonly Color32 GoldDot = new Color32(255, 214, 64, 255);
    static readonly Color32 SheepDot = new Color32(255, 186, 214, 255);
    static readonly Color32 BuildingDot = new Color32(70, 110, 230, 255);
    static readonly Color32 SkullDot = new Color32(235, 40, 40, 255);
    static readonly Color32 PlayerDot = new Color32(255, 255, 255, 255);
    static readonly Color32 Outline = new Color32(20, 20, 28, 255);

    DayNightCycle cycle;
    CanvasGroup group;
    Texture2D texture;
    Color32[] baseMap, pixels;
    int width, height;
    Vector2 origin;               // world position of texel (0,0)
    float nextRedraw;
    Harvestable[] resources;
    Sheep[] sheep;
    Transform castle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => TryCreate();
        TryCreate();
    }

    static void TryCreate()
    {
        if (FindFirstObjectByType<Minimap>() != null) return;
        var hud = FindFirstObjectByType<GameHud>();
        if (hud == null) return;
        var canvas = hud.GetComponentInParent<Canvas>().rootCanvas;

        var go = new GameObject("Minimap", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetSiblingIndex(hud.transform.GetSiblingIndex() + 1);   // menus and screens stay on top
        go.AddComponent<Minimap>();
    }

    void Start()
    {
        cycle = FindFirstObjectByType<DayNightCycle>();
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        BuildBaseMap();
        BuildUi();

        resources = FindObjectsByType<Harvestable>(FindObjectsSortMode.None);
        sheep = FindObjectsByType<Sheep>(FindObjectsSortMode.None);
        var c = GameObject.Find("Castle");
        if (c != null) castle = c.transform;
    }

    void BuildBaseMap()
    {
        Tilemap ground = null, high = null;
        foreach (var map in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            if (map.name == "Ground") ground = map;
            else if (map.name == "Elevation") high = map;
        }

        BoundsInt cells = new BoundsInt(-56, -36, 0, 116, 73, 1);
        if (ground != null) { ground.CompressBounds(); cells = ground.cellBounds; }
        width = cells.size.x;
        height = cells.size.y;
        origin = ground != null ? (Vector2)ground.CellToWorld(cells.min) : new Vector2(cells.xMin, cells.yMin);

        baseMap = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var cell = new Vector3Int(cells.xMin + x, cells.yMin + y, 0);
                Color32 c = Water;
                if (ground != null && ground.HasTile(cell)) c = Grass;
                if (high != null && high.HasTile(cell)) c = High;
                baseMap[y * width + x] = c;
            }

        pixels = new Color32[baseMap.Length];
        texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "MinimapTexture",
        };
    }

    void BuildUi()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        Vector2 mapSize = new Vector2(width * Scale, height * Scale);
        rect.sizeDelta = mapSize + new Vector2(12f, 12f);
        rect.anchoredPosition = new Vector2(-Margin, Margin);

        // dark frame with a light inner line, in the same chunky pixel look as the HUD
        var frame = gameObject.AddComponent<Image>();
        frame.color = Outline;
        frame.raycastTarget = false;

        var inner = new GameObject("Border", typeof(RectTransform), typeof(Image));
        inner.transform.SetParent(transform, false);
        var innerRect = (RectTransform)inner.transform;
        innerRect.anchorMin = innerRect.anchorMax = new Vector2(0.5f, 0.5f);
        innerRect.sizeDelta = mapSize + new Vector2(6f, 6f);
        var innerImage = inner.GetComponent<Image>();
        innerImage.color = new Color32(236, 214, 170, 255);
        innerImage.raycastTarget = false;

        var map = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
        map.transform.SetParent(transform, false);
        var mapRect = (RectTransform)map.transform;
        mapRect.anchorMin = mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        mapRect.sizeDelta = mapSize;
        var raw = map.GetComponent<RawImage>();
        raw.texture = texture;
        raw.raycastTarget = false;
    }

    void Update()
    {
        // hidden behind the dusk menu, the sunrise screen and anything that pauses the game
        bool hide = cycle != null && (cycle.WaitingForNight || cycle.WaitingForDay) || Time.timeScale == 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, hide ? 0f : 1f, Time.unscaledDeltaTime * 6f);

        if (Time.unscaledTime < nextRedraw) return;
        nextRedraw = Time.unscaledTime + RedrawTime;
        Redraw();
    }

    void Redraw()
    {
        System.Array.Copy(baseMap, pixels, baseMap.Length);

        foreach (var r in resources)
        {
            if (r == null || r.IsDepleted) continue;
            Dot(r.transform.position, r.Type == Harvestable.Kind.Tree ? TreeDot : GoldDot, 1);
        }
        foreach (var s in sheep)
            if (s != null && s.isActiveAndEnabled) Dot(s.transform.position, SheepDot, 0);
        if (castle != null) Box(castle.position, BuildingDot, 3, 2);
        foreach (var tower in ArcherTower.All) Dot(tower.transform.position, BuildingDot, 1);
        foreach (var skull in Skull.All) Dot(skull.transform.position, SkullDot, 1);
        if (PlayerController.Instance != null) Box(PlayerController.Instance.transform.position, PlayerDot, 1, 1, true);

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    // radius 0 = one texel, 1 = a 2x2 block
    void Dot(Vector2 world, Color32 color, int radius)
    {
        int x = Mathf.FloorToInt(world.x - origin.x), y = Mathf.FloorToInt(world.y - origin.y);
        for (int dy = 0; dy <= radius; dy++)
            for (int dx = 0; dx <= radius; dx++)
                Set(x + dx, y + dy, color);
    }

    void Box(Vector2 world, Color32 color, int halfW, int halfH, bool outline = false)
    {
        int x = Mathf.FloorToInt(world.x - origin.x), y = Mathf.FloorToInt(world.y - origin.y);
        if (outline)
            for (int dy = -halfH - 1; dy <= halfH + 1; dy++)
                for (int dx = -halfW - 1; dx <= halfW + 1; dx++)
                    Set(x + dx, y + dy, Outline);
        for (int dy = -halfH; dy <= halfH; dy++)
            for (int dx = -halfW; dx <= halfW; dx++)
                Set(x + dx, y + dy, color);
    }

    void Set(int x, int y, Color32 color)
    {
        if (x < 0 || y < 0 || x >= width || y >= height) return;
        pixels[y * width + x] = color;
    }

    void OnDestroy()
    {
        if (texture != null) Destroy(texture);
    }
}
