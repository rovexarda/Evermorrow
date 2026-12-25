using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The paper beside the pause menu: the level, the XP bar and the cards taken in this run.
// Pointing at a card shows what it does. The cards are made in code with the sprites of the level-up screen.
public class RunProgress : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private TMP_Text levelText;       // "Level 3"
    [SerializeField] private Image xpFill;
    [SerializeField] private TMP_Text xpText;          // "30/150"
    [SerializeField] private TMP_Text nightXpText;     // "+45 XP this night", added at sunrise
    [SerializeField] private RectTransform cardArea;
    [SerializeField] private TMP_Text cardText;        // what the card under the mouse does

    private static readonly Vector2 CardSize = new Vector2(190, 224);
    private static readonly Color32 Ink = new Color32(70, 50, 40, 255);
    private static readonly int[] ColumnChoices = { 6, 8, 11 };
    private const float Gap = 14f;

    private Language shownLanguage;
    private Vector2 textPlace;

    void Awake() => textPlace = cardText.rectTransform.anchoredPosition;

    void OnEnable() => Show();

    void Update()
    {
        if (shownLanguage != Localization.Current) Show();   // changed in the settings
    }

    void Show()
    {
        shownLanguage = Localization.Current;
        PlayerLevel level = PlayerLevel.Instance;
        if (level == null || LevelUpScreen.Instance == null) return;

        int needed = level.XpNeeded(level.Level);
        levelText.text = Localization.T("Level {0}", level.Level);
        xpFill.fillAmount = (float)level.Xp / needed;
        xpText.text = $"{level.Xp}/{needed}";
        nightXpText.text = cycle.IsNight ? Localization.T("+{0} XP this night", level.NightXp) : "";
        ShowCards();
    }

    void ShowCards()
    {
        foreach (Transform child in cardArea) Destroy(child.gameObject);

        var taken = new List<PerkInfo>();
        foreach (PerkInfo perk in PerkCatalog.All) if (Perks.Has(perk.Id)) taken.Add(perk);
        taken.Sort((a, b) => b.Rarity.CompareTo(a.Rarity));    // the rarest first
        ShowHint(taken.Count);
        if (taken.Count == 0) return;

        // the largest cards that still fit
        Vector2 area = cardArea.rect.size;
        int columns = 0;
        float scale = 1f;
        foreach (int choice in ColumnChoices)
        {
            columns = choice;
            scale = Mathf.Min(1f, area.x / (choice * (CardSize.x + Gap)));
            int rows = Mathf.CeilToInt((float)taken.Count / choice);
            if (rows * (CardSize.y + Gap) * scale <= area.y) break;
        }

        Vector2 step = (CardSize + Vector2.one * Gap) * scale;
        for (int i = 0; i < taken.Count; i++)
        {
            int inRow = Mathf.Min(columns, taken.Count);
            var place = new Vector2((i % columns - (inRow - 1) / 2f) * step.x, area.y / 2f - step.y * (i / columns + 0.5f));
            BuildCard(taken[i], place, scale, taken.Count);
        }
    }

    void ShowHint(int count)
    {
        // without cards the note takes their place
        cardText.rectTransform.anchoredPosition = count == 0 ? cardArea.anchoredPosition : textPlace;
        cardText.text = Localization.T(count == 0 ? "No cards yet. Every level up gives you one." : "Point at a card to see its power");
    }

    void BuildCard(PerkInfo perk, Vector2 place, float scale, int count)
    {
        LevelUpScreen look = LevelUpScreen.Instance;
        int rank = Perks.Rank(perk.Id);
        Color rarity = LevelUpScreen.RarityColor(perk.Rarity);

        var card = LevelUpScreen.Box("Card", cardArea, place, CardSize, look.Paper, Color.white);
        card.localScale = Vector3.one * scale;
        var paper = card.GetComponent<Image>();
        paper.type = Image.Type.Sliced;
        paper.pixelsPerUnitMultiplier = 2f;
        paper.raycastTarget = true;

        Sprite picture = look.Art(perk.Id);
        if (picture != null)
            LevelUpScreen.Box("Art", card, new Vector2(0, 38), new Vector2(150, 100), picture, Color.white).GetComponent<Image>().preserveAspect = true;

        TMP_Text name = look.Label("Name", card, new Vector2(0, -42), new Vector2(166, 56), Localization.T(perk.Name), 32, Ink, false);
        name.textWrappingMode = TextWrappingModes.Normal;
        name.lineSpacing = -30f;
        name.enableAutoSizing = true;
        name.fontSizeMin = 22;
        name.fontSizeMax = 32;

        var tag = LevelUpScreen.Box("Rarity", card, new Vector2(0, -86), new Vector2(130, 30), look.Badge, rarity);
        tag.GetComponent<Image>().type = Image.Type.Sliced;
        look.Label("Text", tag, new Vector2(0, 2), new Vector2(130, 30), Localization.T(perk.Rarity.ToString().ToUpperInvariant()), 26, Color.white, false);
        if (perk.MaxRank > 1)
            look.Label("Rank", card, new Vector2(66, 88), new Vector2(60, 34), rank + "/" + perk.MaxRank, 32, Ink, false);

        var trigger = card.gameObject.AddComponent<EventTrigger>();
        string power = Localization.T(perk.Text[Mathf.Min(rank, perk.Text.Length) - 1]).Replace("\n", " ");
        LevelUpScreen.AddEvent(trigger, EventTriggerType.PointerEnter, () =>
        {
            GameAudio.Play(a => a.buttonClick);
            card.localScale = Vector3.one * (scale * 1.08f);
            cardText.text = power;
        });
        LevelUpScreen.AddEvent(trigger, EventTriggerType.PointerExit, () =>
        {
            card.localScale = Vector3.one * scale;
            ShowHint(count);
        });
    }
}
