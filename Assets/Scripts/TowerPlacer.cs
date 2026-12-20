using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;

// Lets the player put the towers bought in the shop on the map:
// B shows a see-through tower under the mouse (green = fits, red = blocked), left click builds it.
public class TowerPlacer : MonoBehaviour
{
    [SerializeField] private ArcherTower towerPrefab;
    [SerializeField] private GameObject ghost;             // see-through tower
    [SerializeField] private Tilemap ground;
    [SerializeField] private Vector2 footOffset = new Vector2(0f, 0.9f);   // centre of the tower's foot
    [SerializeField] private Vector2 footSize = new Vector2(1.7f, 1f);

    [Header("Hint at the bottom of the screen")]
    [SerializeField] private GameObject hint;
    [SerializeField] private TMP_Text hintText;

    public int TowersToBuild { get; private set; }

    // True while a click belongs to the placement, so the player does not swing
    public static bool UsesMouse => instance != null && (instance.isPlacing || Time.frameCount == instance.builtFrame);

    private static readonly Color Fits = new Color(0.55f, 1f, 0.55f, 0.7f);
    private static readonly Color Blocked = new Color(1f, 0.35f, 0.35f, 0.7f);

    private static TowerPlacer instance;
    private SpriteRenderer[] ghostParts;
    private bool isPlacing;
    private int builtFrame = -1;

    void Awake()
    {
        instance = this;
        ghostParts = ghost.GetComponentsInChildren<SpriteRenderer>(true);
        SetPlacing(false);
        hint.SetActive(false);
    }

    // Called by the shop
    public void AddTower() => TowersToBuild++;

    void Update()
    {
        bool canBuild = TowersToBuild > 0 && Time.timeScale != 0f && !GameManager.Instance.IsDead;
        hint.SetActive(canBuild);
        if (!canBuild)
        {
            if (isPlacing) SetPlacing(false);
            return;
        }

        if (Input.GetKeyDown(KeyCode.B)) SetPlacing(!isPlacing);
        hintText.text = isPlacing ? "Left Click: Build    B: Cancel" : $"Archer Tower x{TowersToBuild}    B: Build";
        if (!isPlacing) return;

        Vector2 mouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        bool fits = MoveGhost(mouse);
        if (fits && Input.GetMouseButtonDown(0)) Build();
    }

    // Puts the see-through tower under the mouse; returns true if a tower fits there
    bool MoveGhost(Vector2 mouse)
    {
        Vector2 position = mouse - footOffset;
        position = new Vector2(Mathf.Round(position.x * 4f), Mathf.Round(position.y * 4f)) / 4f;
        ghost.transform.position = position;

        bool fits = Fit(position);
        foreach (SpriteRenderer part in ghostParts) part.color = fits ? Fits : Blocked;
        return fits;
    }

    void Build()
    {
        Instantiate(towerPrefab, ghost.transform.position, Quaternion.identity);
        GameAudio.Play(a => a.treeFall);
        TowersToBuild--;
        builtFrame = Time.frameCount;
        SetPlacing(false);
    }

    bool Fit(Vector2 position)
    {
        Vector2 centre = position + footOffset;
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                if (!ground.HasTile(ground.WorldToCell(centre + Vector2.Scale(footSize / 2f, new Vector2(x, y))))) return false;

        foreach (Collider2D other in Physics2D.OverlapBoxAll(centre, footSize, 0f))
            if (!other.isTrigger) return false;
        return true;
    }

    void SetPlacing(bool placing)
    {
        isPlacing = placing;
        ghost.SetActive(placing);
    }
}
