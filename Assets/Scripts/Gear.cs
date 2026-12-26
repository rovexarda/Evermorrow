using UnityEngine;

public enum GearSlot { Sword, Shield, Armor }

// The swords, shields and armor of this run: what they cost, what the player owns and wears, and what the worn ones do.
// Outfit draws them, SmithShop sells them. Prices follow what a day brings, 85-100 pieces of wood and gold together:
// an iron piece takes a bit more than one day, a knight piece two and a half, a guard piece four to five.
public static class Gear
{
    public class Piece
    {
        public string Name, Text;
        public int Wood, Gold;
        public Piece(string name, string text, int wood, int gold) { Name = name; Text = text; Wood = wood; Gold = gold; }
    }

    public const int Kinds = 4;   // the first of every slot is the starting gear; same order as SwordKind, ShieldKind and ArmorKind

    private static readonly Piece[][] pieces =
    {
        new[]
        {
            new Piece("Bronze Sword", "Old and dull: 30% less damage than the other swords", 0, 0),
            new Piece("Iron Sword", "Your hits push enemies much further", 75, 45),
            new Piece("Knight Sword", "The second hit of the combo deals 75% more damage", 150, 95),
            new Piece("Falchion", "35% longer reach and twice the damage", 270, 160),
        },
        new[]
        {
            new Piece("Wooden Shield", "Blocks only 60% of the damage", 0, 0),
            new Piece("Iron Shield", "Blocks 90%. Blocked hits cost half the energy", 75, 40),
            new Piece("Knight Shield", "Blocks 90% for half the energy. Well-timed: +15 energy", 155, 80),
            new Piece("Guard Shield", "Blocks 90%. Blocked hits cost no energy", 280, 145),
        },
        new[]
        {
            new Piece("Leather Armor", "Old and thin: you take 15% more damage", 0, 0),
            new Piece("Iron Armor", "You take 20% less damage", 90, 40),
            new Piece("Knight Armor", "You take 30% less damage and have 25 more health", 170, 80),
            new Piece("Guard Armor", "You take 50% less damage, health +25, speed -8%", 300, 150),
        },
    };

    private static readonly bool[,] owned = new bool[3, Kinds];
    private static readonly int[] worn = new int[3];

    public static Piece Get(GearSlot slot, int kind) => pieces[(int)slot][kind];
    public static bool Owns(GearSlot slot, int kind) => owned[(int)slot, kind];
    public static int Worn(GearSlot slot) => worn[(int)slot];
    public static bool CanPay(Piece piece) =>
        GameManager.Instance != null && GameManager.Instance.woodCount >= piece.Wood && GameManager.Instance.goldCount >= piece.Gold;

    // ---------- What the worn pieces do ----------

    private static bool Has(SwordKind kind) => worn[0] == (int)kind;
    private static bool Has(ShieldKind kind) => worn[1] == (int)kind;
    private static bool Has(ArmorKind kind) => worn[2] == (int)kind;

    public static float Push => Has(SwordKind.Iron) ? 1.8f : 1f;
    public static float SecondHit => Has(SwordKind.Knight) ? 1.75f : 1f;
    public static float SwordBonus => Has(SwordKind.Guard) ? 1f : Has(SwordKind.Bronze) ? -0.3f : 0f;
    public static int Reach => Has(SwordKind.Guard) ? 1 : 0;                    // counts as one rank of the Wide Arc card, 35%

    // The sound of a hit: every sword has its own
    public static GameAudio.Sound HitSound(GameAudio audio) =>
        Has(SwordKind.Iron) ? audio.hitIron : Has(SwordKind.Knight) ? audio.hitKnight : Has(SwordKind.Guard) ? audio.hitGuard : audio.hitBronze;

    public static float BlockedPart => Has(ShieldKind.Wood) ? 0.6f : 0.9f;
    public static float TimedBlockEnergy => Has(ShieldKind.Knight) ? 15f : 0f;
    public static float BlockEnergy => Has(ShieldKind.Wood) ? 10f : Has(ShieldKind.Guard) ? 0f : 5f;

    public static float DamageTaken => Has(ArmorKind.Iron) ? 0.8f : Has(ArmorKind.Knight) ? 0.7f : Has(ArmorKind.Guard) ? 0.5f : 1.15f;
    public static float Speed => Has(ArmorKind.Guard) ? 0.92f : 1f;
    private static int HealthBonus => Has(ArmorKind.Knight) || Has(ArmorKind.Guard) ? 25 : 0;

    // ---------- Changing them ----------

    // Every run starts with the leather set
    public static void StartRun()
    {
        System.Array.Clear(owned, 0, owned.Length);
        for (int slot = 0; slot < 3; slot++) { owned[slot, 0] = true; worn[slot] = 0; }
        ShowWorn();
    }

    // Pays for the piece and puts it on; false when there is not enough
    public static bool Buy(GearSlot slot, int kind)
    {
        Piece piece = Get(slot, kind);
        if (Owns(slot, kind) || !CanPay(piece)) return false;
        GameManager.Instance.woodCount -= piece.Wood;
        GameManager.Instance.goldCount -= piece.Gold;
        owned[(int)slot, kind] = true;
        Wear(slot, kind);
        return true;
    }

    public static void Wear(GearSlot slot, int kind)
    {
        if (!Owns(slot, kind)) return;
        int before = HealthBonus;
        worn[(int)slot] = kind;
        ChangeMaxHealth(HealthBonus - before);
    }

    // Health keeps its share of the bar. Rounded so that changing back and forth never heals.
    private static void ChangeMaxHealth(int change)
    {
        var gm = GameManager.Instance;
        if (gm == null || change == 0) return;
        float share = (float)(gm.maxHealth + change) / gm.maxHealth;
        gm.currentHealth = change > 0 ? Mathf.FloorToInt(gm.currentHealth * share + 0.001f) : Mathf.CeilToInt(gm.currentHealth * share - 0.001f);
        gm.maxHealth += change;
    }

    public static void ShowWorn() => Outfit.Show((ArmorKind)worn[2], (ShieldKind)worn[1], (SwordKind)worn[0]);

    // The worn pieces with one other in its place; only for the shop's preview
    public static void ShowTrying(GearSlot slot, int kind)
    {
        int At(GearSlot s) => s == slot ? kind : worn[(int)s];
        Outfit.Show((ArmorKind)At(GearSlot.Armor), (ShieldKind)At(GearSlot.Shield), (SwordKind)At(GearSlot.Sword), true);
    }
}
