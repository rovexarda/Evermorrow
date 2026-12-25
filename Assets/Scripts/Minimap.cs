using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Bottom-right map of the island: one texel per ground tile, redrawn a few times a second.
// On the tower placement screen it grows into a big map: arrow ranges, the visible area, click to look there.
// White = player, red = skulls, green = trees, yellow = gold, pink = sheep, blue = towers, framed orange = fox trader.
public class Minimap : MonoBehaviour
{
    const int Scale = 3;             // screen pixels per texel (canvas is 1920x1080)
    const float Margin = 24f;
    const int BigScale = 6;          // on the tower placement screen
    const float BigBottom = 124f;    // above the key hints
    const float CaptionHeight = 44f;
    const int RangeDetail = 3;       // texels per tile of the range circles
    const float RedrawTime = 0.1f;

    static readonly Color32 Water = new Color32(66, 140, 160, 255);
    static readonly Color32 Grass = new Color32(96, 150, 80, 255);
    static readonly Color32 High = new Color32(132, 178, 98, 255);
    static readonly Color32 TreeDot = new Color32(30, 84, 44, 255);
    static readonly Color32 GoldDot = new Color32(255, 214, 64, 255);
    static readonly Color32 SheepDot = new Color32(255, 186, 214, 255);
    static readonly Color32 BuildingDot = new Color32(70, 110, 230, 255);
    static readonly Color32 SkullDot = new Color32(235, 40, 40, 255);
    static readonly Color32 FoxDot = new Color32(255, 104, 16, 255);   // much redder than the gold
    static readonly Color32 PlayerDot = new Color32(255, 255, 255, 255);
    static readonly Color32 RangeFill = new Color32(120, 200, 255, 70);
    static readonly Color32 RangeEdge = new Color32(215, 240, 255, 230);
    static readonly Color FitsTint = new Color(0.55f, 1f, 0.55f);
    static readonly Color BlockedTint = new Color(1f, 0.4f, 0.4f);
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
    FoxSpawner foxSpawner;

    TowerPlacer placer;
    Canvas canvas;
    RectTransform root, innerRect, mapRect;
    bool big;
    GameObject bigParts;                 // only on the placement screen
    RawImage ranges, ghostRange;
    Texture2D rangeTexture, ghostTexture;
    RectTransform[] viewEdges;           // left, right, bottom, top
    TMP_Text caption;
    int drawnTowers = -1;
    float drawnRange;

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

        placer = FindFirstObjectByType<TowerPlacer>();
        canvas = GetComponentInParent<Canvas>().rootCanvas;

        BuildBaseMap();
        BuildUi();
        if (placer != null) BuildBigParts();
        Resize(false);

        resources = FindObjectsByType<Harvestable>(FindObjectsSortMode.None);
        sheep = FindObjectsByType<Sheep>(FindObjectsSortMode.None);
        foxSpawner = FindFirstObjectByType<FoxSpawner>();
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
        root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 0f);

        // dark frame with a light inner line, in the same chunky pixel look as the HUD
        var frame = gameObject.AddComponent<Image>();
        frame.color = Outline;
        frame.raycastTarget = false;

        var inner = new GameObject("Border", typeof(RectTransform), typeof(Image));
        inner.transform.SetParent(transform, false);
        innerRect = (RectTransform)inner.transform;
        innerRect.anchorMin = innerRect.anchorMax = innerRect.pivot = new Vector2(0.5f, 0f);
        innerRect.anchoredPosition = new Vector2(0f, 3f);
        var innerImage = inner.GetComponent<Image>();
        innerImage.color = new Color32(236, 214, 170, 255);
        innerImage.raycastTarget = false;

        var map = new GameObject("Map", typeof(RectTransform), typeof(RawImage), typeof(RectMask2D));
        map.transform.SetParent(transform, false);
        mapRect = (RectTransform)map.transform;
        mapRect.anchorMin = mapRect.anchorMax = mapRect.pivot = new Vector2(0.5f, 0f);
        mapRect.anchoredPosition = new Vector2(0f, 6f);
        var raw = map.GetComponent<RawImage>();
        raw.texture = texture;
        raw.raycastTarget = false;
    }

    void Resize(bool toBig)
    {
        big = toBig;
        Vector2 mapSize = new Vector2(width, height) * (big ? BigScale : Scale);
        mapRect.sizeDelta = mapSize;
        innerRect.sizeDelta = mapSize + new Vector2(6f, 6f);
        root.sizeDelta = mapSize + new Vector2(12f, big ? 12f + CaptionHeight : 12f);
        root.anchoredPosition = new Vector2(-Margin, big ? BigBottom : Margin);
        if (bigParts != null) bigParts.SetActive(big);
        if (caption != null) caption.gameObject.SetActive(big);
        nextRedraw = 0f;
    }

    // ---------- tower placement screen ----------

    void BuildBigParts()
    {
        bigParts = new GameObject("PlacementMarks", typeof(RectTransform));
        bigParts.transform.SetParent(mapRect, false);
        Stretch((RectTransform)bigParts.transform);

        rangeTexture = NewTexture(width * RangeDetail, height * RangeDetail);
        ranges = NewMark<RawImage>("TowerRanges");
        ranges.texture = rangeTexture;
        Stretch(ranges.rectTransform);

        ghostRange = NewMark<RawImage>("NewTowerRange");

        viewEdges = new RectTransform[4];
        for (int i = 0; i < viewEdges.Length; i++) viewEdges[i] = NewMark<Image>("ViewEdge").rectTransform;

        var label = new GameObject("Caption", typeof(RectTransform));
        label.transform.SetParent(transform, false);
        caption = label.AddComponent<TextMeshProUGUI>();
        caption.font = placer.HintFont;
        caption.fontSize = 40f;
        caption.color = new Color32(255, 250, 235, 255);
        caption.alignment = TextAlignmentOptions.Center;
        caption.raycastTarget = false;
        caption.text = Localization.T("Click: Look there      Circle: Arrow range");
        var rect = caption.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(0f, CaptionHeight);
        rect.anchoredPosition = Vector2.zero;
    }

    T NewMark<T>(string markName) where T : Graphic
    {
        var go = new GameObject(markName, typeof(RectTransform));
        go.transform.SetParent(bigParts.transform, false);
        var mark = go.AddComponent<T>();
        mark.raycastTarget = false;
        mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = Vector2.zero;
        return mark;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static Texture2D NewTexture(int w, int h) =>
        new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

    // Only when a tower was built or a card changed the range
    void DrawRanges()
    {
        float newRange = placer.NewTowerRange;
        if (drawnTowers == ArcherTower.All.Count && drawnRange == newRange) return;
        drawnTowers = ArcherTower.All.Count;

        var centres = new List<Vector2>();
        var radii = new List<float>();
        foreach (var tower in ArcherTower.All)
        {
            centres.Add(((Vector2)tower.transform.position - origin) * RangeDetail);
            radii.Add(tower.Range * RangeDetail);
        }
        DrawCircles(rangeTexture, centres, radii, RangeFill, RangeEdge);
        foreach (var centre in centres)
        {
            FillSquare(rangeTexture, centre, 5, Outline);
            FillSquare(rangeTexture, centre, 3, BuildingDot);
        }
        rangeTexture.Apply(false);

        if (drawnRange != newRange)
        {
            drawnRange = newRange;
            int size = Mathf.CeilToInt(newRange * RangeDetail) * 2 + 2;
            if (ghostTexture != null) Destroy(ghostTexture);
            ghostTexture = NewTexture(size, size);
            DrawCircles(ghostTexture, new List<Vector2> { Vector2.one * (size / 2f) }, new List<float> { newRange * RangeDetail },
                new Color32(255, 255, 255, 70), new Color32(255, 255, 255, 255));
            ghostRange.texture = ghostTexture;
            ghostRange.rectTransform.sizeDelta = Vector2.one * ((float)size / RangeDetail * BigScale);
        }
    }

    // Circles that touch melt together, so the outline shows the whole covered area
    static void DrawCircles(Texture2D target, List<Vector2> centres, List<float> radii, Color32 fill, Color32 edge)
    {
        int w = target.width, h = target.height;
        var colors = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float depth = -1f;       // how far inside the covered area
                for (int i = 0; i < centres.Count; i++)
                    depth = Mathf.Max(depth, radii[i] - Vector2.Distance(centres[i], new Vector2(x + 0.5f, y + 0.5f)));
                if (depth >= 0f) colors[y * w + x] = depth < 1f ? edge : fill;
            }
        target.SetPixels32(colors);
        target.Apply(false);
    }

    static void FillSquare(Texture2D target, Vector2 centre, int half, Color32 color)
    {
        int cx = Mathf.RoundToInt(centre.x), cy = Mathf.RoundToInt(centre.y);
        for (int y = cy - half; y < cy + half; y++)
            for (int x = cx - half; x < cx + half; x++)
                if (x >= 0 && y >= 0 && x < target.width && y < target.height) target.SetPixel(x, y, color);
    }

    void UpdateMarks()
    {
        DrawRanges();

        ghostRange.enabled = placer.GhostVisible;
        ghostRange.rectTransform.anchoredPosition = (placer.GhostPosition - origin) * BigScale;
        ghostRange.color = placer.GhostFits ? FitsTint : BlockedTint;

        const float Line = 3f;
        Rect area = placer.ViewArea();
        Vector2 min = (area.min - origin) * BigScale, max = (area.max - origin) * BigScale;
        Vector2 middle = (min + max) / 2f, size = max - min;
        Place(viewEdges[0], new Vector2(min.x, middle.y), new Vector2(Line, size.y + Line));
        Place(viewEdges[1], new Vector2(max.x, middle.y), new Vector2(Line, size.y + Line));
        Place(viewEdges[2], new Vector2(middle.x, min.y), new Vector2(size.x + Line, Line));
        Place(viewEdges[3], new Vector2(middle.x, max.y), new Vector2(size.x + Line, Line));
    }

    static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    // True when the screen point is on the big map; 'world' is the place it shows
    public bool PointAt(Vector2 screen, out Vector2 world)
    {
        world = default;
        if (!big) return false;
        Camera eye = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mapRect, screen, eye, out Vector2 local);
        world = origin + (local - mapRect.rect.min) / BigScale;
        return RectTransformUtility.RectangleContainsScreenPoint(root, screen, eye);
    }

    void LateUpdate()
    {
        if (big && placer.IsOpen) UpdateMarks();   // after the view and the new tower have moved
    }

    void Update()
    {
        bool placing = placer != null && placer.IsOpen;
        if (placing != big)
        {
            Resize(placing);
            group.alpha = placing ? 1f : 0f;
        }
        // hidden behind the dusk menu, the sunrise screen and anything that pauses the game
        bool hide = cycle != null && (cycle.WaitingForNight || cycle.WaitingForDay) || Time.timeScale == 0f;
        if (placing) hide = false;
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
            if (!big && s != null && s.isActiveAndEnabled) Dot(s.transform.position, SheepDot, 0);
        foreach (var tower in ArcherTower.All) Dot(tower.transform.position, BuildingDot, 1);
        foreach (var skull in Skull.All) Dot(skull.transform.position, SkullDot, 1);
        if (foxSpawner != null && foxSpawner.Fox != null) Box(foxSpawner.Fox.transform.position, FoxDot, 1, 1, true);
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
        if (rangeTexture != null) Destroy(rangeTexture);
        if (ghostTexture != null) Destroy(ghostTexture);
    }
}
