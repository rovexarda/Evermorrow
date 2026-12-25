using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// "Level 2! Choose a power": three paper cards after the sunrise screen, one per level gained.
// The cards are made in code from the sprites below; hover makes a card glow in its rarity color.
public class LevelUpScreen : MonoBehaviour
{
    public static LevelUpScreen Instance;

    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite paper;
    [SerializeField] private Sprite headerRibbon;
    [SerializeField] private Sprite commonRibbon, rareRibbon, epicRibbon;
    [SerializeField] private Sprite glow;
    [SerializeField] private Sprite badge;
    [SerializeField] private Sprite[] art;                 // one per PerkId, in order

    [SerializeField] private float frameTime = 0.06f;

    public static readonly Color CommonColor = new Color32(150, 150, 150, 255);
    public static readonly Color RareColor = new Color32(70, 140, 220, 255);
    public static readonly Color EpicColor = new Color32(170, 90, 220, 255);

    private static readonly Vector2 CardSize = new Vector2(400, 560);
    private static readonly float[] CardX = { -520f, 0f, 520f };
    private const float CardY = -50f;
    private static readonly float[] PopFrames = { 0.60f, 1.10f, 0.96f, 1.00f };

    private RectTransform root;
    private TMP_Text titleText;
    private readonly List<Card> cards = new List<Card>();
    private int hovered = -1;
    private int chosen = -1;
    private bool accepting;

    class Card
    {
        public PerkId Id;
        public RectTransform Rect, Outer, Inner;
        public Image OuterGlow, InnerGlow;
        public float Lift, Shine;
    }

    void Awake()
    {
        Instance = this;
        root = (RectTransform)transform;
        gameObject.SetActive(false);
    }

    // The run progress in the pause menu uses the same look
    public Sprite Paper => paper;
    public Sprite Badge => badge;
    public Sprite Art(PerkId id) => art != null && (int)id < art.Length ? art[(int)id] : null;

    public static Color RarityColor(Rarity r) => r == Rarity.Common ? CommonColor : r == Rarity.Rare ? RareColor : EpicColor;

    // Shows one choice per level gained; the game stays frozen meanwhile
    public IEnumerator ChooseAll()
    {
        var perks = Perks.Instance;
        if (perks == null) yield break;
        while (perks.PendingPicks > 0)
        {
            List<PerkId> offer = perks.Offer(3);
            if (offer.Count == 0) yield break;   // everything is taken
            yield return Ask(Localization.T("LEVEL {0}!", perks.TotalPicks + 2), Localization.T("Choose a power"), offer, false);
            perks.Take(Answer);
        }
    }

    // The card picked last
    public PerkId Answer { get; private set; }

    // Shows up to three cards and waits for one. owned: cards the player has, shown with the rank they have now
    public IEnumerator Ask(string title, string hint, List<PerkId> offer, bool owned)
    {
        gameObject.SetActive(true);
        Clear();
        BuildScreen(title, hint, offer, owned);
        hovered = -1;
        chosen = -1;

        for (int i = 0; i < cards.Count; i++) StartCoroutine(Pop(cards[i].Rect, i * 0.08f));
        yield return new WaitForSecondsRealtime(0.4f);
        accepting = true;
        while (chosen < 0) yield return null;
        accepting = false;

        Answer = cards[chosen].Id;
        GameAudio.Play(a => a.heal);
        for (int i = 0; i < cards.Count; i++)
            if (i != chosen) cards[i].Rect.gameObject.SetActive(false);
        yield return Pop(cards[chosen].Rect, 0f);
        yield return new WaitForSecondsRealtime(0.35f);
        Clear();
        gameObject.SetActive(false);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            bool on = i == hovered || i == chosen;
            card.Lift = Mathf.MoveTowards(card.Lift, on ? 18f : 0f, 160f * dt);
            card.Shine = Mathf.MoveTowards(card.Shine, on ? 1f : 0f, 5f * dt);
            card.Rect.anchoredPosition = new Vector2(CardX[i], CardY + card.Lift);
            float pulse = 0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * 4f);
            SetAlpha(card.OuterGlow, 0.75f * card.Shine * pulse);
            SetAlpha(card.InnerGlow, card.Shine * pulse);
        }

        if (!accepting) return;
        for (int i = 0; i < cards.Count; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) Pick(i);
    }

    static void SetAlpha(Image image, float a)
    {
        var c = image.color; c.a = a; image.color = c;
    }

    void Pick(int index)
    {
        if (!accepting || index < 0 || index >= cards.Count) return;
        hovered = index;
        chosen = index;
    }

    void Hover(int index)
    {
        if (index != hovered && accepting) GameAudio.Play(a => a.buttonClick);
        hovered = index;
    }

    // ---------- Building ----------

    void Clear()
    {
        foreach (Transform child in root) Destroy(child.gameObject);
        cards.Clear();
    }

    void BuildScreen(string title, string hint, List<PerkId> offer, bool owned)
    {
        var shade = Box("Shade", root, Vector2.zero, Vector2.zero, null, new Color(0f, 0f, 0f, 0.82f));
        shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one;

        var ribbon = Box("Ribbon", root, new Vector2(0, 372), new Vector2(620, 103), headerRibbon, Color.white);
        ribbon.GetComponent<Image>().type = Image.Type.Sliced;
        titleText = Label("Title", ribbon, new Vector2(0, 6), new Vector2(600, 90), title, 72, new Color32(255, 240, 215, 255), true);
        Label("Hint", root, new Vector2(0, 280), new Vector2(900, 60), hint, 40, new Color32(230, 220, 200, 255), false);
        Label("Keys", root, new Vector2(0, -478), new Vector2(900, 60), Localization.T("Press 1 / 2 / 3 or click"), 36, new Color32(200, 190, 170, 255), false);

        for (int i = 0; i < offer.Count; i++) cards.Add(BuildCard(i, offer[i], owned));
    }

    Card BuildCard(int index, PerkId id, bool owned)
    {
        PerkInfo info = PerkCatalog.Get(id);
        Color rarity = RarityColor(info.Rarity);
        int rank = Perks.Rank(id) - (owned ? 1 : 0);   // a new card offers the next rank

        var holder = Box("Card" + (index + 1), root, new Vector2(CardX[index], CardY), CardSize, null, Color.clear);
        var card = new Card { Id = id, Rect = holder };

        card.OuterGlow = Box("GlowOuter", holder, Vector2.zero, CardSize + new Vector2(170, 170), glow, rarity).GetComponent<Image>();
        Color light = Color.Lerp(rarity, Color.white, 0.55f);
        card.InnerGlow = Box("GlowInner", holder, Vector2.zero, CardSize + new Vector2(70, 70), glow, light).GetComponent<Image>();
        SetAlpha(card.OuterGlow, 0f); SetAlpha(card.InnerGlow, 0f);

        var body = Box("Paper", holder, Vector2.zero, CardSize, paper, Color.white);
        var image = body.GetComponent<Image>(); image.type = Image.Type.Sliced;

        Sprite ribbonSprite = info.Rarity == Rarity.Common ? commonRibbon : info.Rarity == Rarity.Rare ? rareRibbon : epicRibbon;
        var ribbon = Box("Ribbon", body, new Vector2(0, 213), new Vector2(440, 90), ribbonSprite, Color.white);
        ribbon.GetComponent<Image>().type = Image.Type.Sliced;
        string name = Localization.T(info.Name);
        float nameSize = name.Length <= 12 ? 50 : name.Length <= 15 ? 42 : 36;
        Label("Name", ribbon, new Vector2(0, 4), new Vector2(330, 70), name, nameSize, new Color32(255, 245, 225, 255), true);

        Sprite picture = Art(id);
        if (picture != null)
        {
            var pic = Box("Art", body, new Vector2(0, 45), new Vector2(300, 200), picture, Color.white);
            pic.GetComponent<Image>().preserveAspect = true;
        }

        string text = Localization.T(info.Text[Mathf.Min(rank, info.Text.Length - 1)]);
        var desc = Label("Text", body, new Vector2(0, -105), new Vector2(340, 110), text, 34, new Color32(70, 50, 40, 255), false);
        desc.textWrappingMode = TextWrappingModes.Normal;
        desc.enableAutoSizing = true; desc.fontSizeMin = 26; desc.fontSizeMax = 34;

        if (!string.IsNullOrEmpty(info.NewKey))
            Label("NewKey", body, new Vector2(0, -172), new Vector2(340, 40), Localization.T("NEW KEY: {0}", info.NewKey), 30, new Color32(170, 60, 40, 255), false);
        if (info.MaxRank > 1)
            Label("Rank", body, new Vector2(-150, -224), new Vector2(80, 40), (rank + 1) + "/" + info.MaxRank, 30, new Color32(120, 95, 70, 255), false);

        var tag = Box("Rarity", body, new Vector2(0, -224), new Vector2(160, 40), badge, rarity);
        tag.GetComponent<Image>().type = Image.Type.Sliced;
        Label("Text", tag, new Vector2(0, 2), new Vector2(160, 40), Localization.T(info.Rarity.ToString().ToUpperInvariant()), 32, Color.white, false);

        Label("Number", holder, new Vector2(0, -320), new Vector2(80, 60), (index + 1).ToString(), 44, new Color32(255, 230, 170, 255), true);

        // mouse: the paper catches the pointer
        var trigger = body.gameObject.AddComponent<EventTrigger>();
        AddEvent(trigger, EventTriggerType.PointerEnter, () => Hover(index));
        AddEvent(trigger, EventTriggerType.PointerExit, () => { if (hovered == index && chosen < 0) hovered = -1; });
        AddEvent(trigger, EventTriggerType.PointerClick, () => Pick(index));
        holder.localScale = Vector3.zero;
        return card;
    }

    public static void AddEvent(EventTrigger trigger, EventTriggerType type, System.Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    public static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        if (sprite != null || color.a > 0f)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = name == "Paper" || name == "Shade";
        }
        return rect;
    }

    public TMP_Text Label(string name, Transform parent, Vector2 position, Vector2 size, string text, float fontSize, Color color, bool outline)
    {
        var rect = Box(name, parent, position, size, null, Color.clear);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        if (outline)
        {
            // the pixel font has no outline material: four dark copies behind it
            foreach (var offset in new[] { new Vector2(-3, 0), new Vector2(3, 0), new Vector2(0, -3), new Vector2(0, 3) })
            {
                var copy = Instantiate(label.gameObject, rect.parent).GetComponent<TMP_Text>();
                copy.name = name + "Outline";
                copy.color = new Color32(40, 25, 25, 255);
                copy.rectTransform.anchoredPosition = position + offset;
                copy.transform.SetSiblingIndex(rect.GetSiblingIndex());
            }
        }
        return label;
    }

    IEnumerator Pop(RectTransform part, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        GameAudio.Play(a => a.buttonClick);
        foreach (float size in PopFrames)
        {
            part.localScale = Vector3.one * size;
            yield return new WaitForSecondsRealtime(frameTime);
        }
    }
}
