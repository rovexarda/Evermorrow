"""Keyboard keys with rounded corners and brown letters: the prompt above the fox (E) and the potion on the screen (F).
py -3 ArtSource/NPC/key_caps.py [preview.png]"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True; sys.path.insert(0, HERE + "/../Chicken")
from gold import *
F_ = ("##########",) * 3 + ("###.......",) * 2 + ("########..",) * 3 + ("###.......",) * 2
LETTERS = {"E": F_ + ("##########",) * 3,
           "F": F_ + ("###.......",) * 3}
def rounded(x0, y0, w, hgt, r):
    cut = {4: (4, 2, 1, 1), 3: (3, 1, 1), 2: (2, 1)}[r]; out = set()
    for y in range(hgt):
        c = min(y, hgt - 1 - y); c = cut[c] if c < len(cut) else 0
        out |= {(x0 + x, y0 + y) for x in range(c, w - c)}
    return out
def key(letter):
    im = Img(28, 30); fill(im, rounded(1, 1, 26, 28, 4), OUT)
    fill(im, rounded(3, 3, 22, 24, 3), h('b08a5e')); top = rounded(3, 3, 22, 20, 3); fill(im, top, h('efe1ab'))      # side, then the top of the key
    fill(im, {p for p in top if (p[0], p[1] - 1) not in top}, h('fff6d6')); fill(im, {p for p in top if (p[0], p[1] + 1) not in top}, h('d6bd86'))
    fill(im, {(9 + x, 6 + y) for y, r in enumerate(LETTERS[letter]) for x, c in enumerate(r) if c == "#"}, h('704936')); return im
if __name__ == "__main__":
    os.makedirs(HERE + "/Shop", exist_ok=True); z = Img(60, 30, [(120, 150, 90, 255)] * 1800)
    for i, l in enumerate("EF"): save(key(l), f"{HERE}/Shop/Key_{l}.png"); z.paste(key(l), 31 * i, 0)
    if len(sys.argv) > 1: save(z.scale(12), sys.argv[1])
