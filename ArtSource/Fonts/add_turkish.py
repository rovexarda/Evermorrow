"""Adds the 12 Turkish letters to Righteous.ttf on the font's own pixel grid (one pixel = 128 units).
Reads Righteous_original.ttf, writes Assets/Fonts/Righteous.ttf. Run from the project root."""
import sys; sys.path.insert(0, "ArtSource/Fonts"); sys.path.insert(0, "ArtSource/GnollHurt")
from ttf import Font
P = 128; f = Font("ArtSource/Fonts/Righteous_original.ttf")

def pixels(ch): return {(min(p[0] for p in c) // P, min(p[1] for p in c) // P) for c in f.contours(ch)}
def rows(x, y, *lines): return {(x + i, y - j) for j, l in enumerate(lines) for i, c in enumerate(l) if c == "#"}   # top row first
def dots(a, b, y): return rows(a, y, "##", "##") | rows(b, y, "##", "##")
def breve(x, y): return rows(x, y, "##..##", ".####.")
def cedilla(x): return rows(x, -2, ".##.", "..##", "###.")

low, cap = 7, 11                                        # top row of the marks over small and capital letters
new = {"ü": ("u", dots(2, 6, low)), "ö": ("o", dots(2, 5, low)), "Ü": ("U", dots(3, 7, cap)), "Ö": ("O", dots(3, 7, cap)),
       "ğ": ("g", breve(2, low)), "Ğ": ("G", breve(3, cap)), "İ": ("I", rows(4, cap, "##.", "###")),
       "ç": ("c", cedilla(3)), "ş": ("s", cedilla(3)), "Ç": ("C", cedilla(4)), "Ş": ("S", cedilla(4))}
shapes = {ch: (pixels(base) | mark, f.advance(base)) for ch, (base, mark) in new.items()}
shapes["ı"] = ({p for p in pixels("i") if p[1] < 6}, f.advance("i"))
for ch, (px, adv) in shapes.items():
    f.add(ch, [[(x * P, y * P + P, 1), (x * P + P, y * P + P, 1), (x * P + P, y * P, 1), (x * P, y * P, 1)] for x, y in sorted(px, key=lambda p: (-p[1], p[0]))], adv)
f.save("Assets/Fonts/Righteous.ttf")

from px import Img, save
g = Font("Assets/Fonts/Righteous.ttf"); lines = ["Gün 3 Gece 10", "ç Ç ğ Ğ ı i İ I", "ö Ö ş Ş ü Ü"]; v = Img(130, 60, [(90, 110, 90, 255)] * 7800)
f = g
for n, line in enumerate(lines):
    at = 3
    for ch in line:
        for x, y in pixels(ch): v.put(at + x, 14 + n * 18 - y, (255, 255, 255, 255))
        at += g.advance(ch) // P
save(v.scale(8), "ArtSource/Fonts/preview.png")
