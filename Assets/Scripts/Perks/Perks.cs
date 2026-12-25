using System;
using System.Collections.Generic;
using UnityEngine;

// The perks taken in this run (one card per level). Lives on the GameManager object,
// so a new run (scene reload) starts with none.
public class Perks : MonoBehaviour
{
    public static Perks Instance;

    [SerializeField] private float commonWeight = 60f;
    [SerializeField] private float rareWeight = 30f;
    [SerializeField] private float epicWeight = 12f;

    private readonly Dictionary<PerkId, int> ranks = new Dictionary<PerkId, int>();

    public int TotalPicks { get; private set; }
    public event Action<PerkId> Taken;

    void Awake() => Instance = this;

    public static int Rank(PerkId id) => Instance != null && Instance.ranks.TryGetValue(id, out int r) ? r : 0;
    public static bool Has(PerkId id) => Rank(id) > 0;

    // Levels gained but not chosen yet
    public int PendingPicks => PlayerLevel.Instance == null ? 0 : Mathf.Max(0, PlayerLevel.Instance.Level - 1 - TotalPicks);

    // extra: from the fox trader, does not use up the card of a level
    public void Take(PerkId id, bool extra = false)
    {
        ranks[id] = Rank(id) + 1;
        if (!extra) TotalPicks++;

        var gm = GameManager.Instance;
        if (gm != null)
        {
            if (id == PerkId.ToughHide) { gm.maxHealth += 25; gm.currentHealth += 25; }
            if (id == PerkId.GlassBlade) { gm.maxHealth = Mathf.Max(10, gm.maxHealth - 30); gm.currentHealth = Mathf.Min(gm.currentHealth, gm.maxHealth); }
        }
        Taken?.Invoke(id);
    }

    // Loses one rank of a card and what it did to the health
    public void GiveAway(PerkId id)
    {
        if (Rank(id) == 0) return;
        ranks[id]--;
        var gm = GameManager.Instance;
        if (gm == null) return;
        if (id == PerkId.ToughHide) gm.maxHealth -= 25;
        if (id == PerkId.GlassBlade) gm.maxHealth += 30;
        gm.currentHealth = Mathf.Min(gm.currentHealth, gm.maxHealth);
    }

    // Cards the player can give away, up to count of them by chance; not one that another card of the player needs
    public List<PerkId> Tradable(int count = int.MaxValue)
    {
        var owned = new List<PerkId>();
        foreach (var perk in PerkCatalog.All)
        {
            if (!Has(perk.Id)) continue;
            bool needed = Rank(perk.Id) == 1 && PerkCatalog.All.Exists(p => p.Requires == perk.Id && Has(p.Id));
            if (!needed) owned.Add(perk.Id);
        }
        while (owned.Count > count) owned.RemoveAt(UnityEngine.Random.Range(0, owned.Count));
        return owned;
    }

    public bool CanOffer(PerkInfo perk)
    {
        if (Rank(perk.Id) >= perk.MaxRank) return false;
        if (perk.Requires.HasValue && !Has(perk.Requires.Value)) return false;
        if (perk.NeedsTower && ArcherTower.All.Count == 0) return false;
        return true;
    }

    // Up to count different perks, rarer ones less often
    public List<PerkId> Offer(int count, PerkId? except = null)
    {
        var pool = new List<PerkInfo>();
        foreach (var perk in PerkCatalog.All) if (perk.Id != except && CanOffer(perk)) pool.Add(perk);

        var picked = new List<PerkId>();
        while (picked.Count < count && pool.Count > 0)
        {
            float total = 0f;
            foreach (var perk in pool) total += Weight(perk.Rarity);
            float roll = UnityEngine.Random.value * total;
            int index = pool.Count - 1;
            for (int i = 0; i < pool.Count; i++)
            {
                roll -= Weight(pool[i].Rarity);
                if (roll <= 0f) { index = i; break; }
            }
            picked.Add(pool[index].Id);
            pool.RemoveAt(index);
        }
        return picked;
    }

    float Weight(Rarity rarity) => rarity == Rarity.Common ? commonWeight : rarity == Rarity.Rare ? rareWeight : epicWeight;
}
