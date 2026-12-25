using System.Collections.Generic;

public enum PerkId
{
    // Sword
    WideArc, ThirdEdge, VampiricEdge, LeapSlam, Whirlwind, SwordWave, Momentum, BoneBurst, GlassBlade, BerserkBlood,
    // Shield
    PerfectParry, SpikedRim, IronWall, ShieldBash, StoredAnger, FullGuard, Bulldozer,
    // Movement
    ShadowDash, GhostBlade, Decoy, FleetFoot, TrailOfEmbers, HitAndRun, WarCry,
    // Health and energy
    SecondWind, BattleAdrenaline, ToughHide, PhoenixFeather, HeartyMeal, MorningArmor,
    // Towers
    Captain, MarkedPrey, FireArrows, MasterBuilder, SplitShot, FrostArrows, WarDrum, BeaconRepair,
    // Day work
    EarlyBird, Lumberjack, DoubleYield, SharpTools, ButchersHaul, SpoilsOfWar,
}

public enum Rarity { Common, Rare, Epic }

public enum PerkGroup { Sword, Shield, Movement, Health, Tower, Day }

// What a level-up card offers. The text for each rank is what the card shows when that rank is the next one.
public class PerkInfo
{
    public PerkId Id;
    public string Name;
    public Rarity Rarity;
    public PerkGroup Group;
    public int MaxRank;
    public string[] Text;          // one line per rank
    public string NewKey;          // shown on the card when the perk adds a key
    public PerkId? Requires;       // another perk that must be taken first
    public bool NeedsTower;        // only offered once a tower is built
}

public static class PerkCatalog
{
    public static readonly List<PerkInfo> All = new List<PerkInfo>();
    private static readonly Dictionary<PerkId, PerkInfo> byId = new Dictionary<PerkId, PerkInfo>();

    public static PerkInfo Get(PerkId id) => byId[id];

    static void Add(PerkId id, string name, Rarity rarity, PerkGroup group, params string[] text) =>
        Add(id, name, rarity, group, null, null, false, text);

    static void Add(PerkId id, string name, Rarity rarity, PerkGroup group, string newKey, PerkId? requires, bool needsTower, params string[] text)
    {
        var info = new PerkInfo { Id = id, Name = name, Rarity = rarity, Group = group, MaxRank = text.Length, Text = text,
                                  NewKey = newKey, Requires = requires, NeedsTower = needsTower };
        All.Add(info);
        byId[id] = info;
    }

    static PerkCatalog()
    {
        const Rarity C = Rarity.Common, R = Rarity.Rare, E = Rarity.Epic;
        const PerkGroup Sw = PerkGroup.Sword, Sh = PerkGroup.Shield, Mv = PerkGroup.Movement, Hp = PerkGroup.Health, Tw = PerkGroup.Tower, Dy = PerkGroup.Day;

        // Sword
        Add(PerkId.WideArc, "Wide Arc", C, Sw, "Sword reach +35%. Hit more enemies per swing.", "Sword reach +70% in total.", "Sword reach +105% in total.");
        Add(PerkId.ThirdEdge, "Third Edge", R, Sw, "Your combo gets a third hit: 45 damage and a big push.", "The third hit deals 60 damage.");
        Add(PerkId.VampiricEdge, "Vampiric Edge", E, Sw, "Every 3rd kill heals you 5 health.");
        Add(PerkId.LeapSlam, "Leap Slam", E, Sw, "E", null, false, "Press E to leap and slam. 55 damage around you.");
        Add(PerkId.Whirlwind, "Whirlwind", R, Sw, "The second hit of your combo spins and hits all around you.");
        Add(PerkId.SwordWave, "Sword Wave", E, Sw, "The second hit of your combo sends a wave forward: 20 damage.");
        Add(PerkId.Momentum, "Momentum", R, Sw, "Each kill gives +10% damage, up to +50%. Lost when you get hit.");
        Add(PerkId.BoneBurst, "Bone Burst", R, Sw, "Defeated enemies burst and deal 15 damage around them.");
        Add(PerkId.GlassBlade, "Glass Blade", E, Sw, "+60% sword damage, but -30 max health.");
        Add(PerkId.BerserkBlood, "Berserk Blood", E, Sw, "Below half health: +50% damage and faster swings.");

        // Shield
        Add(PerkId.PerfectParry, "Perfect Parry", E, Sh, "Raise the shield just before a hit: no damage, the enemy is stunned.");
        Add(PerkId.SpikedRim, "Spiked Rim", C, Sh, "Blocked hits deal 18 damage back and push the enemy away.", "Blocked hits deal 30 damage back.", "Blocked hits deal 42 damage back.");
        Add(PerkId.IronWall, "Iron Wall", C, Sh, "The shield costs 4 less energy per second. Walk faster with it.", "The shield costs 8 less energy. Walk even faster.", "The shield costs 12 less energy. Walk even faster.");
        Add(PerkId.ShieldBash, "Shield Bash", R, Sh, "Lower the shield to bash: 15 damage and a big push in front.", "Shield Bash deals 25 damage.");
        Add(PerkId.StoredAnger, "Stored Anger", R, Sh, "Damage you block is added twice to your next sword hit.");
        Add(PerkId.FullGuard, "Full Guard", E, Sh, "The shield also blocks 60% of hits from behind.");
        Add(PerkId.Bulldozer, "Bulldozer", R, Sh, "Walk with the shield up to push enemies out of your way.");

        // Movement
        Add(PerkId.ShadowDash, "Shadow Dash", R, Mv, "Shift", null, false, "Press Shift to dash. No damage while dashing.");
        Add(PerkId.GhostBlade, "Ghost Blade", E, Mv, null, PerkId.ShadowDash, false, "Your dash cuts every enemy you pass through: 30 damage.");
        Add(PerkId.Decoy, "Decoy", E, Mv, null, PerkId.ShadowDash, false, "Dashing leaves a shadow. Enemies attack it for 2 seconds.");
        Add(PerkId.FleetFoot, "Fleet Foot", C, Mv, "Move speed +0.7, day and night.", "Move speed +1.4 in total.", "Move speed +2.1 in total.");
        Add(PerkId.TrailOfEmbers, "Trail of Embers", R, Mv, "At night you leave burning embers behind: 8 damage per second.", "Embers burn for 14 damage per second.");
        Add(PerkId.HitAndRun, "Hit and Run", C, Mv, "Each kill makes you 30% faster for 2 seconds.");
        Add(PerkId.WarCry, "War Cry", R, Mv, "Q", null, false, "Press Q to shout. Nearby enemies run away for 2 seconds.");

        // Health and energy
        Add(PerkId.SecondWind, "Second Wind", R, Hp, "Once a night, below 25% health: heal 30 and push enemies away.");
        Add(PerkId.BattleAdrenaline, "Battle Adrenaline", C, Hp, "Energy fills 2 faster. Each kill gives 8 energy.", "Energy fills 4 faster. Each kill gives 16 energy.", "Energy fills 6 faster. Each kill gives 24 energy.");
        Add(PerkId.ToughHide, "Tough Hide", C, Hp, "Max health +25, healed right away.", "Max health +25 again.", "Max health +25 again.");
        Add(PerkId.PhoenixFeather, "Phoenix Feather", E, Hp, "The first time you die, you rise again with 50 health.");
        Add(PerkId.HeartyMeal, "Hearty Meal", C, Hp, "At camp, 5 meat heals 20 health instead of 10.");
        Add(PerkId.MorningArmor, "Morning Armor", C, Hp, "Each night starts with 25 armor that takes hits for you.", "Each night starts with 40 armor.");

        // Towers
        Add(PerkId.Captain, "Captain", R, Tw, null, null, true, "Towers near you shoot twice as fast.");
        Add(PerkId.MarkedPrey, "Marked Prey", C, Tw, null, null, true, "Enemies hit by your sword take +50% arrow damage for 3 seconds.");
        Add(PerkId.FireArrows, "Fire Arrows", R, Tw, null, null, true, "Every 5th arrow explodes: 20 damage around the target.");
        Add(PerkId.MasterBuilder, "Master Builder", R, Tw, null, null, true, "Each new tower costs 1.3 times more, not 1.5.");
        Add(PerkId.SplitShot, "Split Shot", R, Tw, null, null, true, "Towers shoot one more arrow at another enemy.", "Towers shoot two more arrows.");
        Add(PerkId.FrostArrows, "Frost Arrows", R, Tw, null, null, true, "Arrows slow enemies by 40% for 2 seconds.", "Arrows slow enemies by 55%.");
        Add(PerkId.WarDrum, "War Drum", C, Tw, null, null, true, "Towers shoot 18% faster and reach 1 farther.", "Towers shoot faster and reach farther again.", "Towers shoot faster and reach farther again.");
        Add(PerkId.BeaconRepair, "Beacon Repair", E, Tw, null, null, true, "Near a tower you heal 2 health and 5 energy per second.");

        // Day work
        Add(PerkId.EarlyBird, "Early Bird", C, Dy, "The day lasts 20 seconds longer.", "The day lasts 40 seconds longer in total.");
        Add(PerkId.Lumberjack, "Lumberjack", C, Dy, "The last chop of a tree gives 3 extra wood.");
        Add(PerkId.DoubleYield, "Double Yield", C, Dy, "Chopping and mining: 50% chance of 1 extra.", "75% chance of 1 extra.", "Always 1 extra.");
        Add(PerkId.SharpTools, "Sharp Tools", C, Dy, "Chop and mine 30% faster.", "Chop and mine 60% faster in total.");
        Add(PerkId.ButchersHaul, "Butcher's Haul", R, Dy, "Sheep give 2 more meat and run away slower.", "Sheep give 4 more meat in total.");
        Add(PerkId.SpoilsOfWar, "Spoils of War", R, Dy, "Defeated enemies have a 35% chance to drop 3 gold.", "50% chance to drop 3 gold.");
    }
}
