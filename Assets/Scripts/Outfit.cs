using Unity.Collections;
using UnityEngine;

public enum ArmorKind { Leather, Iron, Knight, Guard }
public enum ShieldKind { Wood, Iron, Knight, Guard }
public enum SwordKind { Bronze, Iron, Knight, Guard }

// The warrior's picture with the gear that Gear says. Every piece is an atlas with all animation frames
// (Resources/Gear, made by ArtSource/Gear/layers.py); the worn pieces are laid over each other
// into one texture, and WarriorOutfit shows its cells in place of the pack's frames.
public static class Outfit
{
    static ArmorKind Armor = ArmorKind.Leather;
    static ShieldKind Shield = ShieldKind.Wood;
    static SwordKind Sword = SwordKind.Bronze;

    const int Cell = 192, Columns = 12, Size = Cell * Columns, FrameCount = 68;
    const int BackCells = 72;                 // the half of a piece that is behind the body sits this many cells later
    const int IdleFrames = 8, FirstDash = 32, GhostShift = 24;

    // Same order as ANIMS in layers.py
    static readonly (string sheet, int frames)[] Sheets =
    {
        ("Warrior_Idle", 8), ("Warrior_Run", 6), ("Warrior_Attack1", 4), ("Warrior_Attack2", 4), ("Warrior_Guard", 6), ("Warrior_Hurt", 4),
        ("Warrior_Dash", 8), ("Warrior_HeavyAttack", 8), ("Warrior_ShieldBash", 6), ("Warrior_WarCry", 6), ("Warrior_Whirlwind", 8)
    };

    static readonly System.Collections.Generic.Dictionary<Sprite, Sprite> dressed = new();   // pack frame -> our frame
    static Texture2D texture;
    static Sprite[] sprites;
    static int drawnFrames;                    // 0, only the standing ones, or all
    static bool keepLoaded;
    static readonly Texture2D[] pieces = new Texture2D[3];     // armor, shield, sword: opened files
    static readonly string[] pieceNames = new string[3];

    static bool IsPackLook => Armor == ArmorKind.Knight && Shield == ShieldKind.Knight && Sword == SwordKind.Knight;

    // onlyIdle: just the standing frames, quick enough for trying things on in the shop
    public static void Show(ArmorKind armor, ShieldKind shield, SwordKind sword, bool onlyIdle = false)
    {
        int frames = onlyIdle ? IdleFrames : FrameCount;
        if (drawnFrames >= frames && armor == Armor && shield == Shield && sword == Sword) return;
        Armor = armor;
        Shield = shield;
        Sword = sword;
        Draw(frames);
        if (!keepLoaded) Unload();
    }

    // While the shop is open the opened pieces stay in memory, so only a changed one is read again
    public static void KeepLoaded(bool keep)
    {
        keepLoaded = keep;
        if (!keep) Unload();
    }

    static void Unload()
    {
        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] != null) Object.Destroy(pieces[i]);
            pieces[i] = null;
            pieceNames[i] = null;
        }
    }

    // The same frame with the worn gear; pictures that are not the warrior stay as they are
    public static Sprite Dress(Sprite source)
    {
        if (source == null || source.texture == texture) return source;
        if (!dressed.TryGetValue(source, out Sprite ours))
        {
            int frame = FrameOf(source);
            ours = frame < 0 ? source : sprites != null ? sprites[frame] : null;
            if (ours == null) return source;
            dressed[source] = ours;
        }
        return IsPackLook ? source : ours;
    }

    static int FrameOf(Sprite source)
    {
        int first = 0;
        foreach (var (sheet, frames) in Sheets)
        {
            if (source.texture != null && source.texture.name == sheet) return first + (int)(source.rect.x / Cell);
            first += frames;
        }
        return -1;
    }

    static void Draw(int frames)
    {
        var armor = Load(0, "Armor_" + Armor);
        var shield = Load(1, "Shield_" + Shield);
        var sword = Load(2, "Sword_" + Sword);
        if (armor == null || shield == null || sword == null) return;

        if (texture == null)
        {
            texture = new Texture2D(Size, Size, armor.format, false) { name = "Outfit", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            sprites = new Sprite[FrameCount];
            for (int i = 0; i < FrameCount; i++)
            {
                var area = new Rect(i % Columns * Cell, Size - (i / Columns + 1) * Cell, Cell, Cell);
                sprites[i] = Sprite.Create(texture, area, new Vector2(0.5f, 60f / Cell), 64f, 0, SpriteMeshType.FullRect);
                sprites[i].name = "Outfit_" + i;
                sprites[i].hideFlags = HideFlags.HideAndDontSave;
            }
            dressed.Clear();
        }

        // the bytes of a pixel are ARGB or RGBA, so only the place of alpha differs
        bool alphaFirst = armor.format == TextureFormat.ARGB32;
        uint opaque = alphaFirst ? 0x000000FFu : 0xFF000000u;
        var to = texture.GetRawTextureData<uint>();
        var a = armor.GetRawTextureData<uint>();
        var s = shield.GetRawTextureData<uint>();
        var w = sword.GetRawTextureData<uint>();
        for (int i = 0; i < frames; i++)
        {
            Clear(to, i);
            Lay(to, s, i, i + BackCells, opaque);
            Lay(to, w, i, i + BackCells, opaque);
            Lay(to, a, i, i, opaque);
            Lay(to, s, i, i, opaque);
            Lay(to, w, i, i, opaque);
            FillPinholes(to, i, opaque, Pack(new Color32(22, 28, 46, 255), alphaFirst));
        }
        for (int i = 1; i <= 4 && frames == FrameCount; i++)
            AddGhost(to, FirstDash + i, opaque, Pack(new Color32(78, 178, 214, (byte)(125 - i * 18)), alphaFirst));
        texture.Apply(false);
        drawnFrames = frames;
    }

    static Texture2D Load(int slot, string piece)
    {
        if (pieces[slot] != null && pieceNames[slot] == piece) return pieces[slot];
        if (pieces[slot] != null) Object.Destroy(pieces[slot]);
        pieces[slot] = null;
        var file = Resources.Load<TextAsset>("Gear/" + piece);
        if (file == null) { Debug.LogError("Missing gear picture: " + piece); return null; }
        var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        picture.LoadImage(file.bytes);
        Resources.UnloadAsset(file);
        pieceNames[slot] = piece;
        return pieces[slot] = picture;
    }

    static uint Pack(Color32 c, bool alphaFirst) => alphaFirst
        ? c.a | (uint)c.r << 8 | (uint)c.g << 16 | (uint)c.b << 24
        : c.r | (uint)c.g << 8 | (uint)c.b << 16 | (uint)c.a << 24;

    static int Corner(int cell) => (Size - (cell / Columns + 1) * Cell) * Size + cell % Columns * Cell;

    static void Clear(NativeArray<uint> to, int cell)
    {
        for (int y = 0, row = Corner(cell); y < Cell; y++, row += Size)
            for (int x = 0; x < Cell; x++) to[row + x] = 0;
    }

    // Solid pixels cover what is below them, see-through ones (shadow, dust) only fill empty places
    static void Lay(NativeArray<uint> to, NativeArray<uint> from, int cell, int fromCell, uint opaque)
    {
        int target = Corner(cell), source = Corner(fromCell);
        for (int y = 0; y < Cell; y++, target += Size, source += Size)
            for (int x = 0; x < Cell; x++)
            {
                uint pixel = from[source + x], alpha = pixel & opaque;
                if (alpha == opaque || alpha != 0 && (to[target + x] & opaque) == 0) to[target + x] = pixel;
            }
    }

    static void FillPinholes(NativeArray<uint> to, int cell, uint opaque, uint ink)
    {
        int row = Corner(cell) + Size;
        for (int y = 1; y < Cell - 1; y++, row += Size)
            for (int p = row + 1; p < row + Cell - 1; p++)
                if ((to[p] & opaque) != opaque && (to[p - 1] & opaque) == opaque && (to[p + 1] & opaque) == opaque
                    && (to[p - Size] & opaque) == opaque && (to[p + Size] & opaque) == opaque) to[p] = ink;
    }

    // A dash leaves a pale copy of the warrior behind
    static void AddGhost(NativeArray<uint> to, int cell, uint opaque, uint color)
    {
        int row = Corner(cell);
        for (int y = 0; y < Cell; y++, row += Size)
            for (int x = 0; x < Cell - GhostShift; x++)
                if ((to[row + x] & opaque) == 0 && (to[row + x + GhostShift] & opaque) == opaque) to[row + x] = color;
    }
}
