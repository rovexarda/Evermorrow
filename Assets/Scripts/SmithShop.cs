using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The blacksmith of the dusk camp: every sword, shield and armor on one screen. A click on a piece tries it on
// the warrior on the left and shows what it does at the bottom, where it is bought or worn.
// The window is made in code, like the fox's shop.
public class SmithShop : MonoBehaviour
{
    [SerializeField] private DuskMenu duskMenu;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite table, paper, ribbon, redButton, blueButton, woodIcon, goldIcon, closeIcon;
    [SerializeField] private Sprite[] icons;      // 4 swords, 4 shields, 4 armors
    [SerializeField] private Sprite[] idle;       // the warrior's standing frames
    [SerializeField] private float framesPerSecond = 10f;

    private static readonly string[] SlotNames = { "Sword", "Shield", "Armor" };

    private static readonly Color Brown = new Color32(84, 56, 48, 255);
    private static readonly Color Red = new Color32(190, 50, 46, 255);
    private static readonly Color Green = new Color32(62, 120, 70, 255);
    private static readonly Color Cream = new Color32(250, 235, 194, 255);

    private RectTransform view;
    private Image warrior;
    private GearSlot slot;
    private int kind;
    private int openedFrame;

    // Called by the camp's Blacksmith button
    public void Open()
    {
        if (view != null) return;
        GameAudio.Play(a => a.menuOpen);
        openedFrame = Time.frameCount;
        slot = GearSlot.Sword;
        kind = Gear.Worn(slot);
        Outfit.KeepLoaded(true);
        Build();
    }

    void Update()
    {
        if (view == null) return;
        ShowWarrior();
        if (Time.frameCount != openedFrame && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    void ShowWarrior() => warrior.sprite = Outfit.Dress(idle[(int)(Time.unscaledTime * framesPerSecond) % idle.Length]);

    void Close()
    {
        GameAudio.Play(a => a.buttonClick);
        Destroy(view.gameObject);
        view = null;
        Gear.ShowWorn();
        Outfit.KeepLoaded(false);
        duskMenu.ShowCamp(true);   // shows what is left of the wood and gold
    }

    void Select(GearSlot newSlot, int newKind)
    {
        GameAudio.Play(a => a.buttonClick);
        slot = newSlot;
        kind = newKind;
        Build();
    }

    void BuyOrWear()
    {
        if (Gear.Owns(slot, kind)) { GameAudio.Play(a => a.buttonClick); Gear.Wear(slot, kind); }
        else if (Gear.Buy(slot, kind)) GameAudio.Play(a => a.goldBreak);
        else { GameAudio.Play(a => a.buttonClick); return; }
        Build();
    }

    // ---------- Building ----------

    void Build()
    {
        Gear.ShowTrying(slot, kind);
        if (view != null) Destroy(view.gameObject);
        view = LevelUpScreen.Box("View", transform, Vector2.zero, Vector2.zero, null, Color.clear);
        view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
        var shade = LevelUpScreen.Box("Shade", view, Vector2.zero, Vector2.zero, null, new Color(0.06f, 0.08f, 0.13f, 0.6f));
        shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one;

        var window = Frame("Window", view, table, 0, 0, 1880, 1064, 0.5f, Image.Type.Tiled);
        BuildPreview(window);
        BuildRow(window, GearSlot.Sword, 236, 192);
        BuildRow(window, GearSlot.Shield, 38, 192);
        BuildRow(window, GearSlot.Armor, -184, 240);
        BuildDetail(window);

        var title = Frame("Ribbon", window, ribbon, 0, 428, 860, 206, 0.5f, Image.Type.Sliced);
        Text("Title", title, Localization.T("Blacksmith"), 96, Color.white, 0, 22, 640, 120);
        var gm = GameManager.Instance;
        Picture("WoodIcon", window, woodIcon, 460, 400, 80);
        Text("Wood", window, gm.woodCount.ToString(), 80, Cream, 565, 404, 130, 90);
        Picture("GoldIcon", window, goldIcon, 680, 400, 80);
        Text("Gold", window, gm.goldCount.ToString(), 80, Cream, 785, 404, 130, 90);
        AddButton(Picture("Close", window, closeIcon, 880, 470, 96), Close);
    }

    void BuildPreview(Transform window)
    {
        var box = Frame("Preview", window, paper, -620, 18, 440, 628, 0.5f, Image.Type.Sliced);
        Text("Title", box, Localization.T("Preview"), 64, Brown, 0, 262, 380, 70);
        warrior = Picture("Warrior", box, null, 0, 25, 768);
        ShowWarrior();
        for (int i = 0; i < 3; i++)
        {
            var s = (GearSlot)i;
            bool trying = s == slot && kind != Gear.Worn(s);
            Text(SlotNames[i], box, Localization.T(Gear.Get(s, s == slot ? kind : Gear.Worn(s)).Name), 48, trying ? Red : Brown, 0, -180 - i * 48, 400, 50);
        }
    }

    void BuildRow(Transform window, GearSlot row, float y, float height)
    {
        bool tall = row == GearSlot.Armor;
        var box = Frame(row + "Row", window, paper, 225, y, 1190, height, 0.5f, Image.Type.Sliced);
        Text("Name", box, Localization.T(SlotNames[(int)row]), 64, Brown, -460, 0, 230, 80);
        for (int k = 0; k < Gear.Kinds; k++)
        {
            int piece = k;
            bool chosen = row == slot && k == kind;
            var cell = LevelUpScreen.Box("Piece" + k, box, new Vector2(-235 + k * 210, tall ? -22 : 0), new Vector2(208, height - 12), null, Color.clear);
            var area = LevelUpScreen.Box("Area", cell, new Vector2(0, tall ? 16 : -6), new Vector2(208, tall ? 240 : 196), blueButton, Color.white).GetComponent<Image>();
            area.type = Image.Type.Sliced;
            if (!chosen) area.color = Color.clear;
            AddButton(area, () => Select(row, piece));

            Picture("Icon", cell, IconOf(row, k), 0, tall ? 40 : 24, tall ? 160 : 112);
            Color color = chosen ? Color.white : Brown;
            if (k == Gear.Worn(row)) Text("State", cell, Localization.T("Worn"), 48, chosen ? Color.white : Green, 0, -54, 200, 50);
            else if (Gear.Owns(row, k)) Text("State", cell, Localization.T("Yours"), 48, color, 0, -54, 200, 50);
            else Price(cell, Gear.Get(row, k), 0, -54, 32, color, chosen ? new Color32(255, 170, 160, 255) : Red);
        }
    }

    void BuildDetail(Transform window)
    {
        Gear.Piece piece = Gear.Get(slot, kind);
        var box = Frame("Detail", window, paper, 0, -406, 1680, 170, 0.5f, Image.Type.Sliced);
        bool armor = slot == GearSlot.Armor;
        Picture("Icon", box, IconOf(slot, kind), -750, armor ? 4 : 2, armor ? 160 : 112);
        Text("Name", box, Localization.T(piece.Name), 64, Brown, -265, 36, 800, 70, TextAlignmentOptions.Left);
        Text("Text", box, Localization.T(piece.Text), 48, Brown, -195, -32, 940, 60, TextAlignmentOptions.Left);

        if (kind == Gear.Worn(slot)) { Text("State", box, Localization.T("Worn"), 64, Green, 680, 2, 260, 80); return; }
        bool owned = Gear.Owns(slot, kind);
        if (!owned) Price(box, piece, 430, 2, 56, Brown, Red);
        var button = Frame("Button", box, redButton, 685, -2, 250, 120, 1f, Image.Type.Sliced);
        button.gameObject.AddComponent<CanvasGroup>().alpha = owned || Gear.CanPay(piece) ? 1f : 0.45f;
        Text("Label", button, Localization.T(owned ? "Wear" : "Buy"), 64, Color.white, 0, 8, 230, 80);
        AddButton(button.GetComponent<Image>(), BuyOrWear);
    }

    // Wood and gold side by side; what is missing is red
    void Price(Transform parent, Gear.Piece piece, float x, float y, float size, Color color, Color missing)
    {
        var gm = GameManager.Instance;
        Picture("WoodIcon", parent, woodIcon, x - size * 1.95f, y, size * 1.1f);
        Text("Wood", parent, piece.Wood.ToString(), size, gm.woodCount >= piece.Wood ? color : missing, x - size * 0.7f, y + 2, size * 1.3f, size * 1.3f);
        Picture("GoldIcon", parent, goldIcon, x + size * 0.7f, y, size * 1.1f);
        Text("Gold", parent, piece.Gold.ToString(), size, gm.goldCount >= piece.Gold ? color : missing, x + size * 1.75f, y + 2, size * 1.3f, size * 1.3f);
    }

    Sprite IconOf(GearSlot s, int k) => icons[(int)s * Gear.Kinds + k];

    static RectTransform Frame(string name, Transform parent, Sprite sprite, float x, float y, float width, float height, float scale, Image.Type type)
    {
        var image = LevelUpScreen.Box(name, parent, new Vector2(x, y), new Vector2(width, height), sprite, Color.white).GetComponent<Image>();
        image.type = type;
        image.pixelsPerUnitMultiplier = scale;
        return image.rectTransform;
    }

    static Image Picture(string name, Transform parent, Sprite sprite, float x, float y, float size) =>
        LevelUpScreen.Box(name, parent, new Vector2(x, y), Vector2.one * size, sprite, Color.white).GetComponent<Image>();

    static void AddButton(Image image, UnityEngine.Events.UnityAction action)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
    }

    void Text(string name, Transform parent, string text, float size, Color color, float x, float y, float width, float height, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var label = LevelUpScreen.Box(name, parent, new Vector2(x, y), new Vector2(width, height), null, Color.clear).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.lineSpacing = -20f;
        label.raycastTarget = false;
    }
}
