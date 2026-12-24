using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;

// The placement screen, opened by the shop while the game is frozen at dusk: WASD moves the view over the map,
// a see-through tower follows the mouse (green = fits, red = blocked), left click builds it, Esc cancels.
// The minimap grows into a big map with the built towers and their arrow range; clicking it moves the view there.
// Every tower owns a round area and the areas may not overlap, so there is always room to walk between towers.
public class TowerPlacer : MonoBehaviour
{
    [SerializeField] private ArcherTower towerPrefab;
    [SerializeField] private GameObject ghost;             // see-through tower with its area
    [SerializeField] private SpriteRenderer ghostArea;     // also copied to show the areas of the built towers
    [SerializeField] private Tilemap ground;
    [SerializeField] private Vector2 footOffset = new Vector2(0f, 0.9f);   // centre of the tower's foot
    [SerializeField] private Vector2 footSize = new Vector2(1.7f, 1f);
    [SerializeField] private float areaRadius = 1.5f;
    [SerializeField] private float viewSpeed = 14f;
    [SerializeField] private float timeAfterBuilding = 0.7f;   // time to see the new tower
    [SerializeField] private GameObject hint;              // the keys, at the bottom of the screen

    public bool IsPlacing { get; private set; }
    public bool IsOpen => view != null;              // also true while the new tower is shown

    // For the big map
    public bool GhostVisible => ghost.activeSelf;
    public Vector2 GhostPosition => ghost.transform.position;
    public bool GhostFits { get; private set; }
    public float NewTowerRange => towerPrefab.Range;
    public TMP_FontAsset HintFont => hint.GetComponentInChildren<TMP_Text>(true).font;

    private static readonly Color Fits = new Color(0.55f, 1f, 0.55f, 0.7f);
    private static readonly Color Blocked = new Color(1f, 0.35f, 0.35f, 0.7f);
    private static readonly Color TakenArea = new Color(1f, 0.85f, 0.4f, 0.8f);

    private readonly List<GameObject> takenAreas = new List<GameObject>();
    private SpriteRenderer[] ghostParts;
    private Action<bool> whenDone;       // true = a tower was built
    private Camera view;
    private Vector3 viewHome;
    private Minimap map;
    private bool draggingMap;            // the mouse button went down on the map

    void Awake()
    {
        ghostParts = ghost.GetComponentsInChildren<SpriteRenderer>(true);
        ghostArea.transform.localScale = Vector3.one * (areaRadius * 2f / ghostArea.sprite.bounds.size.x);
        ghost.SetActive(false);
        hint.SetActive(false);
    }

    // Called by the shop
    public void Begin(Action<bool> done)
    {
        if (view != null) return;        // already open
        whenDone = done;
        view = Camera.main;
        viewHome = view.transform.position;
        IsPlacing = true;
        draggingMap = false;
        map = FindFirstObjectByType<Minimap>();

        foreach (ArcherTower tower in ArcherTower.All) ShowTakenArea(tower);
        ghost.SetActive(true);
        hint.SetActive(true);
        MoveGhost(WorldPoint(Input.mousePosition));
    }

    void Update()
    {
        if (!IsPlacing) return;

        MoveView(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")));
        if (Input.GetKeyDown(KeyCode.Escape)) Finish(false);
        else HandleMouse(Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButton(0));
    }

    // On the big map the mouse moves the view, everywhere else it places the tower
    void HandleMouse(Vector2 mouse, bool pressed, bool held)
    {
        Vector2 spot = default;
        bool onMap = map != null && map.PointAt(mouse, out spot);
        if (pressed) draggingMap = onMap;
        if (!held) draggingMap = false;

        if (draggingMap) LookAt(spot);
        ghost.SetActive(!onMap && !draggingMap);
        if (!ghost.activeSelf) return;

        bool fits = MoveGhost(WorldPoint(mouse));
        if (fits && pressed) StartCoroutine(Build());
    }

    // The game is frozen, so the camera does not follow the player and can be moved freely
    void MoveView(Vector2 direction)
    {
        LookAt((Vector2)view.transform.position + direction.normalized * viewSpeed * Time.unscaledDeltaTime);
    }

    void LookAt(Vector2 spot)
    {
        Bounds land = ground.localBounds;
        Vector3 position = new Vector3(spot.x, spot.y, view.transform.position.z);
        position.x = Mathf.Clamp(position.x, land.min.x, land.max.x);
        position.y = Mathf.Clamp(position.y, land.min.y, land.max.y);
        view.transform.position = position;
    }

    Vector2 WorldPoint(Vector2 screen)
    {
        // the perspective camera needs the distance to the map
        return view.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -view.transform.position.z));
    }

    // The part of the map that is on the screen
    public Rect ViewArea()
    {
        Vector2 min = WorldPoint(Vector2.zero), max = WorldPoint(new Vector2(view.pixelWidth, view.pixelHeight));
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // Puts the see-through tower under the mouse; returns true if a tower fits there
    bool MoveGhost(Vector2 mouse)
    {
        Vector2 position = mouse - footOffset;
        position = new Vector2(Mathf.Round(position.x * 4f), Mathf.Round(position.y * 4f)) / 4f;
        ghost.transform.position = position;

        bool fits = GhostFits = Fit(position);
        foreach (SpriteRenderer part in ghostParts) part.color = fits ? Fits : Blocked;
        return fits;
    }

    bool Fit(Vector2 position)
    {
        foreach (ArcherTower tower in ArcherTower.All)
            if (Vector2.Distance(tower.transform.position, position) < areaRadius * 2f) return false;

        Vector2 centre = position + footOffset;
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                if (!ground.HasTile(ground.WorldToCell(centre + Vector2.Scale(footSize / 2f, new Vector2(x, y))))) return false;

        foreach (Collider2D other in Physics2D.OverlapBoxAll(centre, footSize, 0f))
            if (!other.isTrigger) return false;
        return true;
    }

    IEnumerator Build()
    {
        IsPlacing = false;               // a second click must not build another one
        Instantiate(towerPrefab, ghost.transform.position, Quaternion.identity);
        GameAudio.Play(a => a.treeFall);
        HideMarks();
        yield return new WaitForSecondsRealtime(timeAfterBuilding);
        Finish(true);
    }

    void Finish(bool built)
    {
        IsPlacing = false;
        HideMarks();
        view.transform.position = viewHome;
        view = null;
        whenDone(built);
    }

    void ShowTakenArea(ArcherTower tower)
    {
        SpriteRenderer area = Instantiate(ghostArea, tower.transform.position + (Vector3)footOffset, Quaternion.identity);
        area.color = TakenArea;
        takenAreas.Add(area.gameObject);
    }

    void HideMarks()
    {
        ghost.SetActive(false);
        hint.SetActive(false);
        foreach (GameObject area in takenAreas) Destroy(area);
        takenAreas.Clear();
    }
}
