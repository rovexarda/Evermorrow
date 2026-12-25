"""Icons of the fox's shop, 48x48, in the game's palette.  py -3 ArtSource/NPC/shop_icons.py"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True; sys.path.insert(0, HERE + "/../Chicken")
from gold import *; from chicken import smooth
P = lambda *p: poly(smooth(list(p), 6)); A = lambda *p: poly(list(p))
def new():
    im = Img(48, 48)
    def part(m, c, sh=None, left=3, down=3):
        fill(im, grow(grow(m)), OUT); fill(im, m, c)
        if sh: fill(im, {p for p in m if (p[0] - left, p[1]) not in m or (p[0], p[1] + down) not in m}, sh)
        return m
    return im, part
def potion(liquid, dark, light):
    im, part = new(); glass, gs = h('d4edc2'), h('9cbeaa')
    body = part(P((20, 18), (28, 18), (30, 22), (38, 29), (39, 37), (33, 43), (15, 43), (9, 37), (10, 29), (18, 22)), glass, gs)
    liq = {p for p in body if p[1] > 28 + (1 if p[0] % 9 < 4 else 0)}; fill(im, liq, liquid); fill(im, {p for p in liq if p[0] < 15 or p[1] > 39}, dark); fill(im, {(x, y) for x, y in liq if y in (29, 30)}, light)
    part({(x, y) for x in range(20, 29) for y in range(12, 18)}, glass, gs); part({(x, y) for x in range(18, 31) for y in range(11, 14)}, h('c8a876'), h('977b6b')); part({(x, y) for x in range(20, 29) for y in range(4, 10)}, h('9e6c48'), h('704936'))
    fill(im, {(33, 31), (34, 32), (35, 33), (35, 34), (35, 35), (25, 14), (25, 15), (25, 16)}, W); fill(im, disc(20, 35, 1.6) | disc(26, 38, 1.2) | disc(28, 33, 1), light); return im
def bag():
    im, part = new(); BR, BS, BH = h('9e6c48'), h('704936'), h('c8946a')
    part(A((14, 5), (18, 9), (22, 4), (26, 9), (30, 4), (34, 9), (37, 6), (32, 17), (17, 17)), BR, BS)
    b = part(P((18, 19), (31, 19), (40, 28), (41, 37), (34, 43), (15, 43), (7, 37), (8, 28)), BR, BS, 5, 4); fill(im, P((31, 22), (36, 27), (37, 32), (34, 29)) & b, BH)
    part({(x, y) for x in range(16, 34) for y in range(16, 19)}, h('dab667'), h('9a6a3c'), 2, 1); Q = ("..####..", ".##..##.", ".....##.", "....##..", "...##...", "........", "...##...", "...##...")
    mark = {(17 + a * 2 + i, 24 + b_ * 2 + j) for b_, r in enumerate(Q) for a, c in enumerate(r) if c == "#" for i in (0, 1) for j in (0, 1)}; fill(im, {(x + 1, y + 1) for x, y in mark}, BS); fill(im, mark, h('f0e792')); return im
def swap():
    im, part = new()
    def card(x, y, c, d):
        m = part({(x + a, y + b) for a in range(18) for b in range(25) if not ((a in (0, 17)) and (b in (0, 24)))}, h('efe1ab'), h('c8a876'), 2, 2); fill(im, {(x + a, y + b) for a in range(4, 15) for b in range(4, 14)}, c); fill(im, {(x + a, y + b) for a in range(4, 15) for b in range(11, 14)}, d); fill(im, {(x + a, y + b) for a in range(4, 15) for b in (17, 20)}, h('977b6b')); fill(im, disc(x + 9, y + 8, 2.6), h('efe1ab'))
    card(5, 4, h('4697ac'), h('485884')); card(25, 18, h('8a6aa8'), h('5b4a80'))
    G, GD = h('f0c04c'), h('b8803a'); part(A((28, 5), (35, 5), (35, 1), (43, 8), (35, 14), (35, 10), (28, 10)), G, GD, 1, 2); part(A((20, 38), (13, 38), (13, 34), (5, 40), (13, 47), (13, 43), (20, 43)), G, GD, 1, 2); return im
ALL = {"Potion_Heal": potion(h('d9534f'), h('945656'), h('ff8f78')), "Potion_Rage": potion(h('e88a3c'), h('be5f3c'), h('ffd070')), "Potion_Fear": potion(h('8a6aa8'), h('5b4a80'), h('c8a8dc')), "Mystery_Bag": bag(), "Card_Swap": swap()}
if __name__ == "__main__":
    os.makedirs(HERE + "/Shop", exist_ok=True); z = Img(48 * 5, 48, [(239, 225, 171, 255)] * (240 * 48))
    for i, (n, m) in enumerate(ALL.items()): save(m, f"{HERE}/Shop/{n}.png"); z.paste(m, 48 * i, 0)
    save(z.scale(6), sys.argv[1] if len(sys.argv) > 1 else HERE + "/Shop/All.png")
