using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// The fox trader's shop: the big fox on the left, three offers on the right and its talk at the bottom.
// The fox sells one thing per visit. The window is made in code from the sprites below, like the level-up cards.
public class FoxShop : MonoBehaviour
{
    public static FoxShop Instance;

    private enum Offer { Potion, CardTrade, MysteryPurse }

    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite paper, buyButton, goldIcon, closeIcon, cardTradeIcon, purseIcon;

    [Header("Prices in gold")]
    [SerializeField] private int potionPrice = 15;
    [SerializeField] private int cardTradePrice = 25;
    [SerializeField] private int pursePrice = 20;

    [Header("In the purse (chances, the rest is empty)")]
    [SerializeField, Range(0f, 1f)] private float meatChance = 0.35f;
    [SerializeField, Range(0f, 1f)] private float potionChance = 0.33f;
    [SerializeField, Range(0f, 1f)] private float goldChance = 0.12f;
    [SerializeField, Range(0f, 1f)] private float cardChance = 0.08f;
    [SerializeField] private int purseMeat = 10;
    [SerializeField] private int purseGold = 40;

    [Header("Timing")]
    [SerializeField] private float lettersPerSecond = 55f;
    [SerializeField] private float goodbyeTime = 1.6f;
    [SerializeField] private float frameTime = 0.05f;

    private static readonly string[] PotionNames = { "Healing Potion", "Rage Potion", "Fear Potion" };
    private static readonly string[] PotionTexts =
    {
        "Press F at night: heals 40 health",
        "Press F at night: 50% more damage for 20 seconds",
        "Press F at night: enemies nearby run away for 6 seconds",
    };

    private static readonly string[] Hello =
    {
        "Oh, you're alive. Good, the dead are bad customers.",
        "Three things today, and you get one. That's the rule, I made it up.",
        "Come closer. Looking is free, touching is not.",
        "I was just leaving. For you I can wait a little.",
    };
    private static readonly string[][] About =
    {
        new[] { "Good choice. I say that to everyone, but this time I mean it.", "I haven't tried it myself. Someone did, and he never complained." },
        new[] { "Give me the card you don't like. Someone always wants it.", "Old card in, new card out. What I do with the old one is my business." },
        new[] { "What's inside? If I tell you, it costs more.", "It might be empty. It might not. That's the fun part, for me." },
    };
    private static readonly string[] Poor =
    {
        "With this money I can only sell you good luck.",
        "My purse is heavy, yours is not. Come back with gold.",
        "I like you, but I like gold more.",
    };
    private static readonly string[] Deal =
    {
        "Deal. No returns, you won't find me anyway.",
        "A pleasure doing business. Mostly mine.",
        "You got a bargain. Don't tell the others.",
    };
    private static readonly string[] Goodbye =
    {
        "Fine. You'll think of me tonight.",
        "Leaving already? That hurts my feelings. Almost.",
        "As you wish. The prices won't get better, though.",
    };
    private const string NoCards = "You have no card to trade. Come back when you're stronger.";
    private const string SoldOut = "That was all for today. Don't get greedy, that's my job.";
    private const string GoodbyeCustomer = "Go on, before it gets dark.";

    private class Row
    {
        public Offer Offer;
        public int Price;
        public RectTransform Rect;
        public CanvasGroup Buy;
        public TMP_Text PriceText;
    }

    private static readonly Color Brown = new Color32(84, 56, 48, 255);
    private static readonly Color Red = new Color32(190, 50, 46, 255);

    // Also true in the frame it closes, so the same Esc does not open the pause menu
    public static bool IsOpen => Instance != null && (Instance.view != null || Instance.closedFrame == Time.frameCount);

    private FoxTrader fox;
    private Potion potion;       // which one this fox has
    private bool sold;           // this fox has sold its one thing
    private RectTransform view;
    private Image portrait;
    private TMP_Text speech, purse;
    private readonly List<Row> rows = new List<Row>();
    private readonly Dictionary<string[], int> lastLine = new Dictionary<string[], int>();
    private bool busy;           // choosing a card or saying goodbye
    private int openedFrame, closedFrame = -1;
    private float letters;

    void Awake() => Instance = this;

    public void Open(FoxTrader trader)
    {
        if (view != null) return;
        if (trader != fox)
        {
            fox = trader;
            sold = false;
            potion = (Potion)Random.Range(0, PotionNames.Length);
        }
        Time.timeScale = 0f;
        openedFrame = Time.frameCount;
        busy = false;
        fox.Talking = true;
        GameAudio.Play(a => a.menuOpen);
        Build();
        Say(sold ? Localization.T(SoldOut) : Pick(Hello));
    }

    void Update()
    {
        if (view == null) return;
        if (fox != null) portrait.sprite = fox.Look;
        letters += lettersPerSecond * Time.unscaledDeltaTime;
        speech.maxVisibleCharacters = (int)letters;
        if (!busy && Time.frameCount != openedFrame && Input.GetKeyDown(KeyCode.Escape)) Leave();
    }

    // ---------- Talking ----------

    void Say(string line)
    {
        speech.text = line;
        speech.maxVisibleCharacters = 0;
        letters = 0f;
    }

    // A random line, not the same one twice in a row
    string Pick(string[] lines)
    {
        int index = Random.Range(0, lines.Length);
        if (lastLine.TryGetValue(lines, out int last) && index == last) index = (index + 1) % lines.Length;
        lastLine[lines] = index;
        return Localization.T(lines[index]);
    }

    // ---------- Buying ----------

    void Buy(Row row)
    {
        if (busy || sold) return;
        var gm = GameManager.Instance;
        if (gm.goldCount < row.Price) { GameAudio.Play(a => a.buttonClick); Say(Pick(Poor)); return; }
        if (row.Offer == Offer.CardTrade && Perks.Instance.Tradable().Count == 0) { GameAudio.Play(a => a.buttonClick); Say(Localization.T(NoCards)); return; }

        gm.goldCount -= row.Price;
        sold = true;
        GameAudio.Play(a => a.goldBreak);
        Refresh();
        if (row.Offer == Offer.Potion) { PotionBelt.Instance.Add(potion); Say(Pick(Deal)); }
        else if (row.Offer == Offer.CardTrade) StartCoroutine(TradeCard());
        else OpenPurse(Random.value);
    }

    IEnumerator TradeCard()
    {
        busy = true;
        view.gameObject.SetActive(false);   // only the cards on the screen
        var cards = LevelUpScreen.Instance;
        yield return cards.Ask(Localization.T("CARD TRADE"), Localization.T("Which one do you give away?"), Perks.Instance.Tradable(3), true);
        PerkId given = cards.Answer;
        Perks.Instance.GiveAway(given);
        yield return cards.Ask(Localization.T("CARD TRADE"), Localization.T("Choose a power"), Perks.Instance.Offer(3, given), false);
        Perks.Instance.Take(cards.Answer, true);
        view.gameObject.SetActive(true);
        Say(Pick(Deal));
        busy = false;
    }

    void OpenPurse(float roll)
    {
        var gm = GameManager.Instance;
        if ((roll -= meatChance) < 0f)
        {
            gm.meatCount += purseMeat;
            Say(Localization.T("Meat! Fresh enough. You get {0}.", purseMeat));
        }
        else if ((roll -= potionChance) < 0f)
        {
            var found = (Potion)Random.Range(0, PotionNames.Length);
            PotionBelt.Instance.Add(found);
            Say(Localization.T("{0}! I forgot I had that one.", Localization.T(PotionNames[(int)found])));
        }
        else if ((roll -= goldChance) < 0f)
        {
            gm.goldCount += purseGold;
            Say(Localization.T("{0} gold! Wait, that was my own purse!", purseGold));
        }
        else if ((roll -= cardChance) < 0f && Perks.Instance.Offer(3).Count > 0) StartCoroutine(FreeCard());
        else Say(Localization.T("Empty. But look at it, it's a nice purse."));
        Refresh();
    }

    IEnumerator FreeCard()
    {
        busy = true;
        view.gameObject.SetActive(false);   // only the cards on the screen
        var cards = LevelUpScreen.Instance;
        yield return cards.Ask(Localization.T("FREE CARD"), Localization.T("Choose a power"), Perks.Instance.Offer(3), false);
        Perks.Instance.Take(cards.Answer, true);
        view.gameObject.SetActive(true);
        Say(Localization.T("A card! I should look into my purses before I sell them."));
        busy = false;
    }

    // ---------- Closing ----------

    void Leave()
    {
        if (busy) return;
        busy = true;
        GameAudio.Play(a => a.buttonClick);
        StartCoroutine(SayGoodbye());
    }

    // The offers go away, the fox says one more thing; a key or a click skips it
    IEnumerator SayGoodbye()
    {
        foreach (Row row in rows) row.Rect.gameObject.SetActive(false);
        Say(sold ? Localization.T(GoodbyeCustomer) : Pick(Goodbye));
        yield return null;
        for (float t = 0f; t < goodbyeTime && !Input.anyKeyDown; t += Time.unscaledDeltaTime) yield return null;

        if (fox != null) fox.Talking = false;
        Destroy(view.gameObject);
        view = null;
        rows.Clear();
        closedFrame = Time.frameCount;
        Time.timeScale = 1f;
    }

    // ---------- Building ----------

    void Build()
    {
        view = LevelUpScreen.Box("View", transform, Vector2.zero, Vector2.zero, null, Color.clear);
        view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
        var shade = LevelUpScreen.Box("Shade", view, Vector2.zero, Vector2.zero, null, new Color(0.06f, 0.08f, 0.13f, 0.6f));
        shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one;

        portrait = Picture("Fox", view, fox.Look, -640, 60, 1536);

        var box = Paper("Speech", view, 0, -385, 1800, 250);
        Text("Name", box, Localization.T("Fox"), 64, Red, -600, 62, 500, 70);
        speech = Text("Line", box, "", 56, Brown, -10, -32, 1680, 130);
        Picture("GoldIcon", box, goldIcon, 690, 62, 80);
        purse = Text("Gold", box, "", 80, Brown, 800, 66, 130, 80);

        AddRow(0, Offer.Potion, PotionBelt.Instance.Icon(potion), PotionNames[(int)potion], PotionTexts[(int)potion], potionPrice);
        AddRow(1, Offer.CardTrade, cardTradeIcon, "Card Trade", "Give one of your cards, pick one of three new ones", cardTradePrice);
        AddRow(2, Offer.MysteryPurse, purseIcon, "Mystery Purse", "What's inside? You find out after you pay", pursePrice);

        var close = Picture("Close", view, closeIcon, 880, 370, 96);
        AddButton(close, Leave);
        Refresh();
    }

    void AddRow(int index, Offer offer, Sprite icon, string title, string text, int price)
    {
        var rect = Paper("Offer" + (index + 1), view, 280, 318 - index * 212, 1060, 206);
        Picture("Icon", rect, icon, -430, 2, 144);
        Text("Name", rect, Localization.T(title), 64, Brown, -90, 46, 500, 70);
        Text("Text", rect, Localization.T(text), 48, Brown, -75, -30, 530, 92);
        Picture("GoldIcon", rect, goldIcon, 234, 0, 64);
        var row = new Row { Offer = offer, Price = price, Rect = rect, PriceText = Text("Price", rect, price.ToString(), 64, Brown, 318, 2, 90, 70) };

        var buy = LevelUpScreen.Box("Buy", rect, new Vector2(412, -4), new Vector2(190, 120), buyButton, Color.white).GetComponent<Image>();
        buy.type = Image.Type.Sliced;
        row.Buy = buy.gameObject.AddComponent<CanvasGroup>();
        Text("Label", buy.transform, Localization.T("Buy"), 64, Color.white, 0, 8, 180, 80).alignment = TextAlignmentOptions.Center;
        AddButton(buy, () => Buy(row));

        var trigger = rect.gameObject.AddComponent<EventTrigger>();
        LevelUpScreen.AddEvent(trigger, EventTriggerType.PointerEnter, () => { if (!busy && !sold) Say(Pick(About[(int)offer])); });
        rows.Add(row);
        StartCoroutine(Pop(rect, index * 0.07f));
    }

    void Refresh()
    {
        int gold = GameManager.Instance.goldCount;
        purse.text = gold.ToString();
        foreach (Row row in rows)
        {
            bool can = !sold && gold >= row.Price;
            row.Buy.alpha = can ? 1f : 0.45f;
            row.PriceText.color = sold || can ? Brown : Red;
        }
    }

    IEnumerator Pop(RectTransform part, float delay)
    {
        part.localScale = Vector3.zero;
        yield return new WaitForSecondsRealtime(delay);
        foreach (float size in new[] { 0.6f, 1.08f, 0.97f, 1f })
        {
            if (part == null) yield break;
            part.localScale = Vector3.one * size;
            yield return new WaitForSecondsRealtime(frameTime);
        }
    }

    RectTransform Paper(string name, Transform parent, float x, float y, float width, float height)
    {
        var image = LevelUpScreen.Box(name, parent, new Vector2(x, y), new Vector2(width, height), paper, Color.white).GetComponent<Image>();
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 0.5f;
        image.raycastTarget = true;
        return image.rectTransform;
    }

    static Image Picture(string name, Transform parent, Sprite sprite, float x, float y, float size) =>
        LevelUpScreen.Box(name, parent, new Vector2(x, y), Vector2.one * size, sprite, Color.white).GetComponent<Image>();

    static void AddButton(Image image, UnityEngine.Events.UnityAction action)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
    }

    TMP_Text Text(string name, Transform parent, string text, float size, Color color, float x, float y, float width, float height)
    {
        var label = LevelUpScreen.Box(name, parent, new Vector2(x, y), new Vector2(width, height), null, Color.clear).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Left;
        label.lineSpacing = -20f;
        label.raycastTarget = false;
        return label;
    }
}
