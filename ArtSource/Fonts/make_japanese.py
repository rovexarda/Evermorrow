"""Makes the two small Japanese fonts of the game from Fusion Pixel Font 10px (SIL Open Font License, see FusionPixel/):
EvermorrowJapanese.ttf holds only the characters of Japanese.txt plus all kana and the usual punctuation,
EvermorrowJapaneseTitle.ttf the ones of the big day and night title with thicker strokes. Run from the project root."""
import struct, sys; sys.path.insert(0, "ArtSource/Fonts"); sys.path.insert(0, "ArtSource/GnollHurt")
from ttf import Font
SOURCE = "ArtSource/Fonts/FusionPixel/fusion-pixel-10px-proportional-ja.ttf"; TEXT = "Assets/Resources/Localization/Japanese.txt"; P = 100
src = Font(SOURCE); lines = [l.rstrip("\n").split(" = ", 1)[1] for l in open(TEXT, encoding="utf-8") if " = " in l and l[0] != "#"]
title = [l.rstrip("\n").split(" = ", 1)[1] for l in open(TEXT, encoding="utf-8") if l.startswith(("Day {0} = ", "Night {0} = "))]

def pixels(ch):                                    # which squares of the 10 px grid are inside the outline (nonzero winding)
    cs = src.contours(ch); out = set()
    if not cs: return out
    ys = [p[1] for c in cs for p in c]; xs = [p[0] for c in cs for p in c]
    for y in range(min(ys) // P, max(ys) // P + 1):
        for x in range(min(xs) // P, max(xs) // P + 1):
            cx, cy, w = x * P + P / 2, y * P + P / 2, 0
            for c in cs:
                for (x1, y1, _), (x2, y2, _) in zip(c, c[1:] + c[:1]):
                    if (y1 > cy) != (y2 > cy) and x1 + (x2 - x1) * (cy - y1) / (y2 - y1) > cx: w += 1 if y2 > y1 else -1
            if w: out.add((x, y))
    return out

def squares(cells, unit): return [[(x * unit, (y + 1) * unit, 1), ((x + 1) * unit, (y + 1) * unit, 1), ((x + 1) * unit, y * unit, 1), (x * unit, y * unit, 1)] for x, y in sorted(cells)]

def bold(px):                                      # half-pixel grid: every stroke 1.5 px thick, so diagonal steps join
    return {(2 * x + i, 2 * y - j) for x, y in px for i in range(3) for j in range(-1, 2)}

# Drawn by hand for the title, where thickened strokes would run together. Top row first, two cells per font pixel.
box, inner, side = "#" * 15, "." * 9, "###"
DRAWN = {"目": [box] * 3 + [side + inner + side] * 3 + [box] * 2 + [side + inner + side] * 3 + [box] * 2 + [side + inner + side] * 3 + [box] * 3,
         "夜": """
.........###........
.........###........
####################
####################
####################
.....###...###......
....####...###......
....###...#########.
...####..##########.
..#####.####....###.
.######.###.....###.
###.###.##.##..###..
##..###....###.###..
....###.....#####...
....###.....####....
....###....######...
....###..####.####..
....###.####...#####
....###.##.......###""".split()}

def title_cells(ch):
    if ch not in DRAWN: return bold(pixels(ch))
    return {(x + 1, 15 - y) for y, row in enumerate(DRAWN[ch]) for x, c in enumerate(row) if c == "#"}

def names(family):
    rec, data = b"", b""; items = [(0, "Subset of Fusion Pixel Font, Copyright (c) 2022, TakWolf and the font's authors"), (1, family), (2, "Regular"), (4, family), (6, family.replace(" ", "")),
        (13, "This Font Software is licensed under the SIL Open Font License, Version 1.1."), (14, "https://openfontlicense.org")]
    for i, t in items: b = t.encode("utf-16-be"); rec += struct.pack(">6H", 3, 1, 0x409, i, len(b), len(data)); data += b
    return struct.pack(">3H", 0, len(items), 6 + len(rec)) + rec + data

def make(chars, family, path, thick):
    f = Font(SOURCE); empty = f.glyphs[0]; f.glyphs, metrics, f.cmap = [empty], f.metrics, {}; f.metrics = [metrics[0]]
    for t in ("GPOS", "GSUB", "vhea", "vmtx"): f.tables.pop(t, None)
    for ch in sorted(chars):
        px = pixels(ch); adv = src.advance(ch)
        if px: f.add(ch, squares(title_cells(ch), P // 2) if thick else squares(px, P), (max(x for x, _ in title_cells(ch)) + 3) * P // 2 if thick else adv)
        else: f.cmap[ord(ch)] = len(f.glyphs); f.glyphs.append(b""); f.metrics.append((adv, 0))
    f.tables["name"] = names(family); f.save(path); print(family, len(chars), "characters")

used = {c for l in lines for c in l.replace("\\n", "") if ord(c) > 127}
missing = [c for c in used if ord(c) not in src.cmap]
if missing: sys.exit("not in the font: " + "".join(missing))
kana = {chr(c) for c in [*range(0x3041, 0x3097), *range(0x30A1, 0x30FD), *range(0x3000, 0x3003)]} | set("「」『』・ー！？：；（）％＋")
make(used | {c for c in kana if ord(c) in src.cmap}, "Evermorrow Japanese", "Assets/Fonts/EvermorrowJapanese.ttf", False)
make({c for l in title for c in l if ord(c) > 127}, "Evermorrow Japanese Title", "Assets/Fonts/EvermorrowJapaneseTitle.ttf", True)

from px import Img, save
v = Img(110, 24, [(90, 110, 90, 255)] * 2640); at = 4
for ch in "日目の夜":
    for x, y in title_cells(ch): v.put(at + x, 19 - y, (255, 255, 255, 255))
    at += max(x for x, _ in title_cells(ch)) + 3
save(v.scale(9), "ArtSource/Fonts/japanese_title_preview.png")
