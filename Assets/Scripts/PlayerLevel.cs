using UnityEngine;

// The player's level in this run. Defeated enemies give XP during the night;
// the sunrise screen adds it to the bar when the night is over.
public class PlayerLevel : MonoBehaviour
{
    public static PlayerLevel Instance;

    [SerializeField] private int firstLevelXp = 100;   // XP from level 1 to 2
    [SerializeField] private int xpStep = 50;          // the price grows by 50, then 100, then 150: 100, 150, 250, 400...

    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }                // towards the next level
    public int NightXp { get; private set; }           // earned this night, not added yet

    void Awake() => Instance = this;

    public int XpNeeded(int level) => firstLevelXp + xpStep * level * (level - 1) / 2;

    // Called when an enemy is defeated
    public void CollectXp(int amount) => NightXp += amount;

    // Called by the sunrise screen
    public void AddNightXp()
    {
        Xp += NightXp;
        NightXp = 0;
        while (Xp >= XpNeeded(Level))
        {
            Xp -= XpNeeded(Level);
            Level++;
        }
    }
}
