using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum Potion { Heal, Rage, Fear }

// The potions the player carries. F drinks the oldest one at night; the slot is at the bottom left of the screen.
public class PotionBelt : MonoBehaviour
{
    public static PotionBelt Instance;

    [SerializeField] private GameObject slot;
    [SerializeField] private Image icon;
    [SerializeField] private GameObject keyCap;
    [SerializeField] private TMP_Text text;            // how many are left, or the seconds of the rage
    [SerializeField] private RectTransform number;     // the text with its outline
    [SerializeField] private Sprite[] icons;           // one per Potion, in order
    [SerializeField] private KeyCode drinkKey = KeyCode.F;

    [Header("Effects")]
    [SerializeField] private int healAmount = 40;
    [SerializeField] private float rageBonus = 0.5f;
    [SerializeField] private float rageSeconds = 20f;
    [SerializeField] private float fearRange = 6f;
    [SerializeField] private float fearSeconds = 6f;

    private readonly List<Potion> potions = new List<Potion>();
    private float rageUntil;

    // Added to the sword's damage multiplier
    public static float DamageBonus => Instance != null && Time.time < Instance.rageUntil ? Instance.rageBonus : 0f;

    public int Count => potions.Count;
    public Sprite Icon(Potion potion) => icons[(int)potion];

    void Awake()
    {
        Instance = this;
        Refresh();
    }

    public void Add(Potion potion)
    {
        potions.Add(potion);
        Refresh();
    }

    void Update()
    {
        if (Time.timeScale != 0f && potions.Count > 0 && Input.GetKeyDown(drinkKey)) Drink();
        Refresh();
    }

    // Only at night, and never wasted: no healing at full health, no second rage during the first
    public bool Drink()
    {
        var gm = GameManager.Instance;
        var player = PlayerController.Instance;
        if (potions.Count == 0 || gm == null || gm.IsDead || player == null || !player.CanFight) return false;

        Vector3 middle = player.transform.position + Vector3.up * 0.4f;
        switch (potions[0])
        {
            case Potion.Heal:
                if (gm.currentHealth >= gm.maxHealth) return false;
                gm.currentHealth = Mathf.Min(gm.maxHealth, gm.currentHealth + healAmount);
                Fx.Ring(middle, new Color(1f, 0.45f, 0.4f), 1.5f, 0.4f);
                break;
            case Potion.Rage:
                if (DamageBonus > 0f) return false;
                rageUntil = Time.time + rageSeconds;
                Fx.Ring(middle, new Color(1f, 0.6f, 0.2f), 1.5f, 0.4f);
                break;
            case Potion.Fear:
                foreach (var enemy in Skull.All)
                    if (Vector2.Distance(enemy.transform.position, player.transform.position) <= fearRange)
                        enemy.Flee(player.transform.position, fearSeconds);
                Fx.Ring(middle, new Color(0.7f, 0.5f, 0.9f), fearRange, 0.5f);
                break;
        }
        potions.RemoveAt(0);
        GameAudio.Play(a => a.heal);
        Refresh();
        return true;
    }

    void Refresh()
    {
        bool raging = DamageBonus > 0f;
        slot.SetActive(raging || potions.Count > 0);
        if (!slot.activeSelf) return;
        icon.sprite = Icon(raging ? Potion.Rage : potions[0]);
        keyCap.SetActive(!raging);
        number.anchoredPosition = new Vector2(raging ? 104f : 160f, number.anchoredPosition.y);   // the rage has no key beside it
        text.text = raging ? Mathf.CeilToInt(rageUntil - Time.time).ToString() : potions.Count > 1 ? "x" + potions.Count : "";
    }
}
