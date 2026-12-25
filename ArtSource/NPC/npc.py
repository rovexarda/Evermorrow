"""Draws 20 NPC designs (one still picture each, 96x96) in the style of the game's own units, and one sheet with all of them.
Only the standard library.  py -3 ArtSource/NPC/npc.py"""
import os, sys, random
HERE = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True; sys.path.insert(0, HERE + "/../Chicken")
from gold import *; from chicken import smooth
SHA = (22, 28, 46, 80)
# colours: (base, shadow, light), mostly taken from the pack
SKIN = h('efe1ab'), h('c8a876'), h('fff4cf'); SKIN2 = h('c8946a'), h('9a6a4c'), h('dcae84')
BLUE = h('4697ac'), h('485884'), h('9cdcd0'); NAVY = h('485884'), h('353f66'), h('6474a4')
BROWN = h('977b6b'), h('5e5455'), h('b8a08a'); WOOD = h('9e6c48'), h('704936'), h('c8946a')
GREY = h('a0b3b6'), h('69777f'), h('daf3ee'); WHITE = h('ffffff'), h('a9c4c2'), h('ffffff'); COAL = h('3e4151'), h('2b2f42'), h('667279')
RED = h('d9534f'), h('945656'), h('ff8f78'); ORANGE = h('e88a3c'), h('be5f3c'), h('ffb870'); GOLD_ = h('f0c04c'), h('b8803a'), h('fff0a0')
GREEN = h('7fa650'), h('52734a'), h('b4cf78'); PURPLE = h('8a6aa8'), h('5b4a80'), h('b898cc'); STRAW = h('dcb860'), h('b07c4a'), h('f4e08c')
PINK = h('e8a0a0'), h('b87080'), h('ffd0c8'); CREAM = h('f6ecc8'), h('d4b898'), h('ffffff')

def clean(m):
    """Takes single pixels off the top and bottom of round shapes"""
    if len(m) < 60: return m
    for y in (min(p[1] for p in m), max(p[1] for p in m)):
        if sum(p[1] == y for p in m) <= 2: m = {p for p in m if p[1] != y}
    return m

class Npc:
    def __init__(s, seed=1): s.im = Img(96, 96); s.r = random.Random(seed)
    def shadow(s, cx=48, rx=20, ry=6): fill(s.im, clean(disc(cx, 81, rx, ry)), SHA)
    def part(s, m, col, left=3, down=2, rim=2, light=None):
        """A filled shape with a dark rim; the shade lies left and below, like on the game's units"""
        m = clean(m); g = m
        for _ in range(rim): g = grow(g)
        fill(s.im, g, OUT); fill(s.im, m, col[0])
        fill(s.im, {p for p in m if (p[0] - left, p[1]) not in m or (p[0], p[1] + down) not in m}, col[1])
        if light: fill(s.im, light & m, col[2])
        return m
    def on(s, m, inside, c): fill(s.im, m & inside, c)
    def dots(s, *pts, c=OUT): fill(s.im, set(pts), c)
    def legs(s, *xs, top=73, c=OUT):
        for x in xs: fill(s.im, {(x + a, y) for a in (0, 1) for y in range(top, 81)} | {(x + a, 80 + b) for a in range(-1, 4) for b in (0, 1)}, c)
    def face(s, x=56, y=52, mouth=True, gap=8, big=False):
        for e in (x - gap, x + 1): s.dots((e, y), (e + 1, y), (e, y + 1), (e + 1, y + 1), *(((e, y + 2), (e + 1, y + 2)) if big else ()))
        if mouth: s.dots((x - 4, y + 4), (x - 3, y + 5), (x - 2, y + 5), (x - 1, y + 4))
P = lambda *pts: poly(smooth(list(pts)))
def box(x0, y0, x1, y1, r=4): return {(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1) if max(0, x0 + r - x, x - x1 + r) ** 2 + max(0, y0 + r - y, y - y1 + r) ** 2 <= r * r + 1}
def line(x0, y0, x1, y1, r=1.0): return stroke((x0, y0), ((x0 + x1) / 2, (y0 + y1) / 2), (x1, y1), r, r)
HEAD = box(35, 42, 62, 63, 7)
def body(n, col, belt=None, skirt=False):
    m = P((32, 64), (48, 61), (65, 64), (66, 70), (60, 76), (48, 78), (37, 76), (31, 70)) if not skirt else P((36, 60), (60, 60), (66, 74), (67, 79), (48, 81), (29, 79), (31, 73))
    if not skirt: n.legs(41, 54)
    n.part(m, col, 4, 3); n.on(box(50, 65, 62, 69, 2), m, col[2] if col is not BLUE else h('62b4c0'))
    if belt: n.on({(x, y) for x in range(28, 70) for y in (72, 73)}, m, belt)
    return m
def head(n, skin=SKIN):
    n.part(HEAD, skin, 8, 2); n.face(); return HEAD
def hand(n, x, y, skin=SKIN): n.part(disc(x, y, 3.2), skin, 2, 1)

# ---------------------------------------------------------------- people
def elder():
    n = Npc(); n.shadow(); body(n, NAVY, skirt=True); n.part(line(72, 38, 71, 79, 1.2), WOOD, 1, 1); n.part(disc(72, 35, 4.4), BLUE, 2, 2, light=disc(73, 34, 1.6)); head(n)
    hood = P((31, 60), (30, 46), (36, 34), (49, 29), (62, 34), (67, 45), (66, 58), (61, 50), (57, 43), (47, 41), (39, 45), (37, 58)); n.part(hood, BLUE, 4, 2, light=P((50, 31), (60, 35), (63, 42), (56, 37)))
    n.part(P((38, 58), (46, 57), (51, 59), (56, 57), (63, 58), (62, 66), (56, 73), (51, 78), (46, 73), (40, 67)), WHITE, 4, 2); [n.dots((x, y), (x, y + 1), (x + 1, y + 2), c=WHITE[1]) for x, y in ((47, 65), (53, 66), (50, 70), (57, 63))]
    n.dots(*[(x, 49) for x in range(45, 51)], *[(x, 49) for x in range(55, 61)], *[(x, 50) for x in range(46, 50)], *[(x, 50) for x in range(56, 60)], c=WHITE[0]); hand(n, 71, 62); return n
def smith():
    n = Npc(); n.shadow(rx=22); m = body(n, RED); n.part(P((41, 63), (62, 63), (64, 77), (52, 80), (40, 77)), BROWN, 3, 2); n.dots(*[(x, 69) for x in range(44, 60)], c=BROWN[1])
    n.part(HEAD, SKIN2, 8, 2, light=disc(54, 45, 3, 1.4)); n.face(y=50, mouth=False); n.part(P((35, 53), (42, 56), (49, 55), (57, 56), (63, 53), (63, 62), (57, 69), (49, 71), (40, 68), (34, 61)), (h('704936'), h('4a302e'), h('9e6c48')), 4, 2)
    n.dots(*[(x, 59) for x in range(47, 53)], c=h('4a302e')); n.dots(*[(x, 48) for x in range(46, 51)], *[(x, 48) for x in range(55, 60)], c=h('4a302e')); n.part(line(27, 72, 21, 47, 1.4), WOOD, 1, 1); n.part(box(12, 38, 30, 48, 2), GREY, 4, 3, light=box(22, 39, 28, 41, 1)); hand(n, 26, 67, SKIN2); hand(n, 69, 69, SKIN2); return n
def merchant():
    n = Npc(); n.shadow(44, 24); pack = P((13, 38), (24, 31), (37, 34), (40, 50), (38, 70), (24, 74), (13, 68), (10, 52)); n.part(pack, WOOD, 5, 3, light=P((26, 36), (34, 38), (35, 44), (28, 42))); n.part(box(11, 28, 37, 35, 3), RED, 5, 2); n.dots(*[(x, 54) for x in range(12, 36)], *[(x, 55) for x in range(12, 36)], c=WOOD[1]); n.part(box(20, 52, 25, 58, 1), GOLD_, 2, 2, 1)
    body(n, PURPLE, h('f0c04c')); head(n); n.part(P((43, 57), (49, 56), (53, 58), (57, 56), (62, 57), (58, 60), (53, 60), (47, 60)), WOOD, 1, 1, 1)
    n.part(P((29, 43), (37, 41), (60, 41), (69, 43), (66, 47), (48, 46), (32, 47)), GREEN, 5, 1); n.part(P((36, 41), (38, 30), (49, 27), (60, 30), (63, 41), (49, 43)), GREEN, 5, 2, light=box(52, 31, 58, 35, 2)); n.dots(*[(x, y) for x in range(36, 64) for y in (39, 40)], c=GOLD_[1]); n.part(stroke((38, 38), (28, 32), (27, 19), 2.4, 1), RED, 2, 1); hand(n, 70, 66); n.part(disc(74, 60, 3.6), GOLD_, 2, 2, light=disc(75, 59, 1)); return n
def witch():
    n = Npc(); n.shadow(); n.part(P((32, 44), (38, 40), (60, 42), (66, 52), (65, 66), (33, 68), (30, 56)), ORANGE, 4, 2); body(n, PURPLE, skirt=True); head(n); n.part(P((36, 44), (44, 42), (42, 49), (37, 54)), ORANGE, 2, 1, 1); n.part(P((62, 43), (55, 42), (58, 47), (62, 51)), ORANGE, 2, 1, 1)
    n.dots((44, 57), (45, 57), (60, 57), (61, 57), c=PINK[0]); n.part(P((22, 44), (35, 39), (62, 39), (76, 44), (66, 48), (48, 46), (32, 48)), PURPLE, 6, 1); n.part(P((34, 41), (39, 28), (36, 16), (25, 12), (43, 7), (55, 22), (63, 41), (49, 43)), PURPLE, 5, 2, light=P((48, 18), (52, 24), (56, 33), (51, 28))); n.dots(*[(x, y) for x in range(35, 63) for y in (37, 38, 39) if y < 41], c=PURPLE[1]); n.part(box(46, 35, 52, 41, 1), GOLD_, 2, 2, 1); n.dots(*[(x, y) for x in (48, 49, 50) for y in (37, 38, 39)], c=PURPLE[1])
    hand(n, 69, 67); n.part(disc(74, 60, 5.4), GREEN, 3, 2, light=disc(76, 58, 1.6)); n.part(box(72, 49, 76, 53, 1), GREY, 2, 1); n.part(box(72, 46, 76, 47, 0), WOOD, 1, 1, 1); return n
def fisher():
    n = Npc(); n.shadow(); n.part(stroke((26, 70), (20, 34), (30, 10), 1.3, .7), WOOD, 1, 1, 1); body(n, BLUE); n.part(P((40, 64), (58, 64), (60, 77), (39, 77)), (h('6a7f4c'), h('4a5c44'), h('8fa468')), 3, 2, 1); head(n, SKIN2); n.dots(*[(x, 57 + (x % 2)) for x in range(37, 62)], *[(x, 61 - (x % 3 == 0)) for x in range(37, 61)], c=SKIN2[1])
    n.part(P((24, 45), (36, 40), (62, 40), (74, 45), (62, 48), (36, 48)), STRAW, 6, 1); n.part(P((35, 42), (39, 30), (49, 27), (59, 30), (63, 42), (49, 44)), STRAW, 5, 2, light=box(50, 31, 57, 34, 1)); [n.dots(*[(x + k // 2, 31 + k) for k in range(9)], c=STRAW[1]) for x in (43, 49, 56)]; n.dots(*[(x, y) for x in range(36, 62) for y in (40, 41)], c=RED[1]); hand(n, 26, 67, SKIN2)
    n.part(line(30, 10, 31, 22, .6), GREY, 0, 0, 0); hand(n, 70, 66, SKIN2); n.part(P((70, 61), (76, 57), (81, 63), (79, 72), (75, 78), (70, 72)), (h('78a7ab'), h('576064'), h('daf3ee')), 3, 2, light=P((75, 60), (78, 63), (77, 70), (75, 66))); n.part(P((75, 77), (81, 83), (71, 84)), (h('78a7ab'), h('576064'), W), 2, 1); n.dots((76, 62), (77, 62), (76, 63), (77, 63)); return n
def farmer():
    n = Npc(); n.shadow(); body(n, GREEN, skirt=True); n.part(P((42, 63), (58, 63), (61, 79), (39, 79)), CREAM, 3, 2, 1); head(n); n.dots((43, 57), (44, 57), (60, 57), (61, 57), c=PINK[0]); n.part(P((36, 46), (45, 41), (62, 45), (61, 49), (52, 46), (44, 48), (38, 55)), WOOD, 2, 1, 1)
    n.part(P((31, 58), (31, 42), (39, 32), (50, 30), (61, 34), (64, 45), (52, 41), (42, 43), (37, 52), (36, 62)), RED, 4, 2, light=P((50, 33), (58, 36), (60, 40), (53, 37))); n.dots(*[(x + a, y + b) for x, y in ((40, 38), (48, 35), (55, 39), (34, 48), (35, 56)) for a in (0, 1) for b in (0, 1)], c=CREAM[0]); n.part(P((31, 58), (24, 60), (22, 66), (29, 65), (34, 62)), RED, 2, 1)
    for x, a in ((64, -1), (70, 0), (76, 1)): n.part(line(x, 66, x + a * 2, 58, 2.2), ORANGE, 2, 1, 1); n.part(line(x + a * 2, 56, x + a * 3, 51, 1.2), GREEN, 1, 1, 1)
    n.part(P((58, 65), (82, 65), (79, 77), (62, 77)), STRAW, 3, 2); n.dots(*[(x, y) for x in range(60, 81) for y in range(67, 77) if (x // 3 + y // 3) % 2 and (x, y) in P((60, 66), (80, 66), (78, 76), (63, 76))], c=STRAW[1]); hand(n, 60, 68); return n
def bard():
    n = Npc(); n.shadow(); n.part(P((31, 48), (38, 41), (62, 43), (64, 52), (58, 47), (43, 48), (40, 64), (31, 62)), STRAW, 3, 2); body(n, RED, h('f0c04c')); head(n); n.part(P((35, 46), (44, 41), (50, 43), (44, 48), (38, 59), (33, 60)), STRAW, 3, 1, 1)
    n.part(P((31, 43), (33, 33), (46, 28), (60, 31), (69, 40), (62, 44), (46, 42)), GREEN, 5, 2, light=P((50, 32), (58, 34), (61, 38), (53, 36))); n.part(stroke((38, 36), (24, 32), (18, 18), 2.8, 1), WHITE, 2, 1)
    lute = disc(48, 71, 9, 7.4); n.part(line(55, 67, 78, 53, 1.6), WOOD, 1, 1); n.part(box(76, 48, 82, 54, 1), WOOD, 2, 1); n.part(lute, WOOD, 3, 2, light=disc(50, 68, 4, 2)); fill(n.im, disc(50, 71, 2.6), OUT); n.dots(*[(54 + k, 69 - round(k * .6)) for k in range(22)], c=CREAM[0]); hand(n, 41, 74); hand(n, 70, 60); return n
def child():
    n = Npc(); n.shadow(rx=15, ry=5); n.legs(43, 52, top=76); n.part(P((40, 65), (56, 65), (61, 77), (48, 79), (36, 77)), PINK, 3, 2); HD = box(36, 47, 60, 66, 7); n.part(HD, SKIN, 7, 2); n.face(55, 56, gap=7, big=True); n.dots((42, 61), (43, 61), (59, 61), (60, 61), c=PINK[0])
    hair = P((33, 58), (33, 46), (41, 39), (53, 39), (62, 46), (62, 54), (56, 49), (47, 52), (39, 52), (37, 62)); n.part(hair, WOOD, 3, 2, light=P((48, 41), (56, 44), (57, 47), (49, 44)))
    for x, d in ((30, -1), (65, 1)): n.part(disc(x, 52, 3.4), WOOD, 2, 1); n.part(P((x - 3, 55), (x + 3, 55), (x + 3 + d, 63), (x + d, 68), (x - 3 + d, 63)), WOOD, 2, 1); n.part(box(x - 2, 54, x + 2, 56, 0), BLUE, 1, 1, 1)
    hand(n, 62, 70); n.part(line(65, 72, 67, 62, .7), GREEN, 0, 0, 1)
    for a, b in ((0, -4), (4, -1), (3, 4), (-3, 4), (-4, -1)): n.part(disc(68 + a, 59 + b, 2.2), CREAM, 1, 1, 1)
    n.part(disc(68, 59, 2), GOLD_, 1, 1, 0); return n
def miner():
    n = Npc(); n.shadow(); n.part(line(27, 77, 19, 42, 1.4), WOOD, 1, 1); n.part(stroke((5, 49), (17, 30), (35, 44), 1.4, 1.2) | stroke((9, 43), (17, 36), (28, 40), 2.6, 2.6), GREY, 2, 2); body(n, (h('b08d57'), h('7a6756'), h('cfbb85')), h('3e4151')); head(n); n.part(P((35, 57), (42, 59), (49, 58), (57, 59), (63, 57), (63, 65), (55, 73), (48, 75), (40, 71), (34, 63)), COAL, 4, 2); n.dots(*[(x, 63) for x in range(47, 53)], c=PINK[1])
    n.part(P((31, 45), (33, 34), (42, 28), (54, 28), (64, 34), (67, 45), (49, 43)), STRAW, 5, 2, light=P((52, 33), (59, 36), (61, 41), (55, 38))); n.part(box(29, 43, 68, 46, 1), STRAW, 6, 1); n.face(y=51, mouth=False); n.part(box(54, 28, 60, 36, 1), CREAM, 2, 1); n.part(P((57, 15), (61, 22), (57, 27), (53, 22)), ORANGE, 2, 1, 1); fill(n.im, disc(57, 23, 1.6, 2.4), GOLD_[2]); hand(n, 26, 67); hand(n, 70, 68); return n
def cook():
    n = Npc(); n.shadow(rx=22); m = P((30, 65), (48, 61), (67, 65), (69, 72), (61, 78), (48, 80), (35, 78), (28, 72)); n.legs(40, 55); n.part(m, WHITE, 5, 3); n.dots(*[(x + a, y + b) for x in (46, 55) for y in (67, 72) for a in (0, 1) for b in (0, 1)], c=NAVY[0]); n.part(HEAD, SKIN, 8, 2); n.dots((41, 56), (42, 56), (61, 56), c=PINK[0])
    n.part(P((41, 57), (47, 54), (52, 56), (57, 54), (64, 57), (60, 61), (52, 59), (45, 61)), (h('4a302e'), h('2f2230'), WOOD[0]), 2, 1, 1); n.part(box(41, 61, 60, 65, 2), RED, 4, 1)
    n.part(disc(37, 29, 8) | disc(49, 23, 10) | disc(61, 29, 8) | box(36, 27, 62, 40, 2), WHITE, 5, 1); n.part(box(35, 38, 63, 45, 1), WHITE, 5, 2); n.dots(*[(x, y) for x in (44, 53) for y in range(29, 37)], c=WHITE[1]); n.part(line(72, 68, 77, 42, 1.2), WOOD, 1, 1); n.part(disc(78, 39, 5.4, 4), GREY, 3, 2, light=disc(79, 38, 2, 1)); n.face(y=49, mouth=False); hand(n, 71, 67); hand(n, 26, 70); return n

# ---------------------------------------------------------------- animals
def owl():
    n = Npc(); n.shadow(); [n.part(line(x, 78, x, 81, 1.6), ORANGE, 1, 1, 1) for x in (41, 45, 53, 57)]; b = P((29, 58), (31, 40), (36, 33), (61, 33), (66, 40), (68, 58), (62, 74), (49, 79), (35, 74)); n.part(b, BROWN, 4, 3); belly = P((38, 60), (49, 56), (62, 60), (59, 73), (49, 77), (40, 73)); n.on(belly, b, CREAM[1]); n.on(P((45, 59), (60, 60), (58, 71), (50, 75)), b, CREAM[0]); [n.dots((x, y), (x + 1, y + 1), (x + 2, y), c=BROWN[0]) for x, y in ((45, 63), (52, 63), (49, 67), (56, 67), (45, 71), (52, 71))]
    n.part(P((30, 41), (29, 26), (39, 33)), BROWN, 3, 1); n.part(P((67, 41), (69, 26), (59, 33)), BROWN, 3, 1); n.on(P((33, 38), (40, 33), (60, 33), (65, 40), (49, 46)), b | set(), BROWN[2]); n.part(P((29, 50), (24, 60), (27, 72), (33, 66), (34, 54)), (BROWN[1], h('474144'), BROWN[0]), 2, 2)
    for x in (41, 57): n.part(disc(x, 46, 8), GOLD_, 0, 0, 1); fill(n.im, disc(x, 46, 6.4), CREAM[0]); fill(n.im, disc(x + 1, 46, 3), OUT); n.dots((x + 2, 44), (x + 2, 45), (x + 3, 45), c=W)
    n.part(P((46, 50), (53, 50), (50, 57)), ORANGE, 2, 1); n.part(poly([(52, 62), (66, 65), (80, 62), (80, 78), (66, 81), (52, 78)]), RED, 2, 1); L_, R_ = poly([(54, 61), (65, 64), (65, 78), (54, 75)]), poly([(67, 64), (78, 61), (78, 75), (67, 78)]); n.part(L_, CREAM, 0, 1, 1); n.part(R_, CREAM, 2, 1, 1); n.dots(*[(x, y + (x - 54) // 4) for x in range(56, 64) for y in (64, 67, 70)], *[(x, y - (x - 69) // 4) for x in range(69, 77) for y in (66, 69, 72)], c=BROWN[0]); n.part(P((46, 64), (54, 65), (57, 70), (52, 74), (45, 71)), BROWN, 2, 2); return n
def fox():
    import fox as f; n = Npc(); n.im = f.fox().crop(48, 46, 96, 90); return n
def frog():
    n = Npc(); n.shadow(rx=23); [n.part(P((x, 70), (x + 8 * d, 68), (x + 11 * d, 75), (x + 14 * d, 81), (x + 2 * d, 81)), GREEN, 3, 2) for x, d in ((36, -1), (62, 1))]; b = P((29, 58), (33, 48), (49, 45), (66, 48), (70, 58), (67, 73), (50, 80), (32, 73)); n.part(b, GREEN, 5, 3, light=P((52, 48), (62, 50), (65, 55), (56, 52)))
    n.on(P((36, 66), (50, 63), (66, 65), (62, 75), (50, 78), (38, 75)), b, STRAW[2]); n.on(P((36, 66), (44, 64), (46, 77), (38, 75)), b, STRAW[0]); [n.part(disc(x, 45, 6.4), GREEN, 3, 1) for x in (39, 60)]; [fill(n.im, disc(x + 1, 45, 4), CREAM[0]) or fill(n.im, disc(x + 2, 45, 2, 2.6), OUT) or n.dots((x + 3, 43), c=W) for x in (39, 60)]
    n.dots(*[(x, 59 + (1 if 40 < x < 62 else 0) + (1 if 45 < x < 58 else 0)) for x in range(36, 67)], *[(x, 60 + (1 if 40 < x < 62 else 0) + (1 if 45 < x < 58 else 0)) for x in range(38, 65)]); n.dots((49, 53), (54, 53)); [n.dots((x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1), c=GREEN[1]) for x, y in ((33, 55), (36, 52), (64, 52))]
    crown = poly([(40, 38), (38, 24), (45, 31), (50, 21), (55, 31), (62, 24), (60, 38)]); n.part(crown, GOLD_, 4, 2, light=box(52, 32, 57, 34, 0)); [n.part(disc(x, y, 1.6), RED, 1, 1, 1) for x, y in ((38, 23), (50, 20), (62, 23))]; n.part(disc(50, 34, 2), BLUE, 1, 1, 0); return n
def hedgehog():
    n = Npc(4); n.shadow(46, 24); n.legs(37, 57, top=74); spikes = P((18, 73), (18, 56), (26, 43), (40, 38), (53, 43), (60, 54), (58, 74), (36, 78)); s2 = set(spikes)
    for k in range(11):
        a = math.radians(168 + k * 15.5); x, y = 39 + 21 * math.cos(a), 59 + 21 * math.sin(a); s2 |= poly([(39 + 31 * math.cos(a - .1), 59 + 29 * math.sin(a - .1)), (x - 5 * math.sin(a), y + 5 * math.cos(a)), (x + 5 * math.sin(a), y - 5 * math.cos(a))])
    n.part(s2, BROWN, 5, 3); [n.dots((x, y), (x + 1, y + 1), (x + 1, y + 2), (x + 2, y + 3), c=c) for x, y, c in [(n.r.randint(20, 52), n.r.randint(40, 70), n.r.choice((BROWN[1], BROWN[2], BROWN[1]))) for _ in range(34)] if (x, y) in spikes and (x + 2, y + 3) in spikes]
    f = P((47, 57), (56, 49), (66, 53), (77, 64), (72, 71), (60, 77), (47, 75)); n.part(f, SKIN, 5, 2); n.part(disc(77, 64, 2.6), COAL, 1, 1, 1); fill(n.im, {(59, 59), (60, 59), (59, 60), (60, 60), (59, 61), (60, 61), (68, 59), (69, 59), (68, 60), (69, 60)}, OUT); n.dots((66, 69), (67, 70), (68, 70), (69, 69)); n.dots((57, 66), (58, 66), (57, 67), c=PINK[0]); n.part(disc(51, 52, 4), BROWN, 2, 1); n.dots((51, 52), (52, 52), (51, 53), c=PINK[1]); hand(n, 58, 74)
    n.part(line(33, 36, 33, 29, 2.4), CREAM, 2, 1); cap = P((22, 30), (26, 21), (34, 18), (42, 22), (45, 30), (33, 32)); n.part(cap, RED, 3, 1); [n.on(disc(x, y, 1.6), cap, W) for x, y in ((30, 23), (38, 24), (34, 28), (26, 28))]; n.part(disc(22, 46, 4.4), RED, 2, 2, light=disc(23, 45, 1)); n.part(line(22, 41, 23, 38, .7), GREEN, 0, 0, 1); return n
def rabbit():
    n = Npc(); n.shadow(); [n.part(P(*e), WHITE, 2, 2) for e in (((38, 42), (33, 24), (34, 11), (41, 13), (46, 40)), ((51, 40), (54, 14), (62, 9), (65, 20), (60, 41)))]; fill(n.im, P((39, 38), (36, 24), (37, 16), (40, 19), (43, 38)), PINK[0]); fill(n.im, P((55, 37), (57, 19), (61, 14), (62, 21), (58, 38)), PINK[0])
    m = body(n, BLUE); n.on(P((46, 62), (56, 62), (53, 77), (48, 77)), m, CREAM[0]); n.dots((51, 67), (51, 68), (51, 72), (51, 73), c=GOLD_[1]); hd = P((33, 51), (38, 40), (49, 37), (61, 40), (66, 50), (63, 60), (50, 64), (37, 60)); n.part(hd, WHITE, 5, 2); n.on(disc(57, 56, 6.4, 4.4), hd, CREAM[0]); n.face(57, 48, mouth=False, gap=11, big=True); n.part(P((53, 53), (59, 53), (56, 56)), PINK, 1, 1, 0); n.dots((56, 57), (54, 59), (55, 59), (57, 59), (58, 59), (56, 58)); fill(n.im, box(55, 60, 58, 62, 0), W); n.dots((43, 55), (44, 55), (45, 55), c=PINK[2])
    n.part(P((49, 63), (41, 60), (41, 68)), RED, 2, 1, 1); n.part(P((51, 63), (59, 60), (59, 68)), RED, 2, 1, 1); hand(n, 70, 65, WHITE); n.dots(*[(62 - k // 3, 72 + k // 4) for k in range(0)], c=GOLD_[0]); n.part(disc(76, 60, 5.4), GOLD_, 2, 2); fill(n.im, disc(76, 60, 3.4), CREAM[0]); n.dots((76, 60), (76, 59), (76, 58), (77, 60), (78, 60)); hand(n, 28, 70, WHITE); return n
def cat():
    n = Npc(); n.shadow(47, 21); n.part(stroke((36, 76), (14, 78), (18, 48), 3, 2.2), COAL, 2, 2); b = P((36, 80), (35, 66), (42, 56), (57, 56), (64, 68), (64, 80)); n.part(b, COAL, 4, 2); n.part(P((46, 60), (54, 60), (56, 70), (50, 74), (45, 69)), CREAM, 2, 1, 0); [n.part(box(x, 76, x + 7, 81, 2), CREAM, 2, 1) for x in (41, 53)]
    [n.part(poly(e), COAL, 2, 1) for e in ([(33, 44), (32, 25), (46, 37)], [(54, 37), (67, 25), (67, 44)])]; fill(n.im, poly([(36, 39), (36, 31), (42, 37)]), PINK[1]); fill(n.im, poly([(58, 37), (63, 31), (63, 39)]), PINK[1]); hd = P((31, 50), (34, 40), (50, 36), (65, 40), (69, 50), (64, 60), (50, 63), (36, 60)); n.part(hd, COAL, 5, 2, light=P((52, 38), (61, 41), (63, 45), (55, 42)))
    for x in (42, 59): n.part(disc(x, 49, 4.6, 4), GOLD_, 0, 0, 1, light=disc(x + 1, 48, 2.4, 1.6)); fill(n.im, box(x, 46, x + 1, 52, 0), OUT)
    n.on(disc(51, 57, 6, 3.6), hd, CREAM[0]); n.dots((50, 54), (51, 54), (52, 54), (51, 55), c=PINK[1]); n.dots((49, 57), (50, 58), (51, 57), (52, 58), (53, 57)); n.dots(*[(x, 55) for x in range(27, 38)], *[(x, 58) for x in range(29, 38)], *[(x, 55) for x in range(64, 74)], *[(x, 58) for x in range(64, 72)], c=GREY[0]); n.part(box(39, 62, 62, 65, 1), PURPLE, 3, 1); n.part(disc(51, 68, 3), GOLD_, 2, 1); n.dots((51, 69), (51, 70)); return n
def mole():
    n = Npc(); n.shadow(rx=23); [n.part(P((x - 5, 78), (x + 5, 78), (x + 7, 82), (x - 6, 82)), PINK, 2, 1) for x in (40, 58)]; b = P((29, 62), (32, 44), (42, 35), (56, 35), (66, 44), (69, 62), (64, 76), (49, 79), (34, 76)); n.part(b, COAL, 5, 3, light=P((54, 38), (62, 44), (63, 50), (57, 44))); n.part(P((31, 66), (48, 69), (68, 66), (66, 76), (49, 79), (33, 76)), WOOD, 4, 2, 1); [n.part(P((x - 2, 60), (x + 2, 60), (x + 2, 70), (x - 2, 70)), WOOD, 1, 1, 1) for x in (39, 59)]; n.dots((39, 68), (40, 68), (59, 68), (60, 68), c=GOLD_[0])
    n.part(P((47, 54), (56, 49), (69, 53), (73, 58), (66, 63), (53, 63)), SKIN, 4, 2); n.part(disc(73, 56, 3.6, 3), PINK, 2, 1); n.dots((60, 60), (61, 61), (62, 61), (63, 60)); n.part(P((59, 61), (62, 61), (62, 64), (59, 64)), WHITE, 0, 0, 0); n.part(box(30, 44, 66, 48, 1), WOOD, 4, 1, 1); [(n.part(disc(x, 46, 6), GREY, 0, 0), fill(n.im, disc(x, 46, 4.4), BLUE[1]), fill(n.im, disc(x + 1, 46, 3.4), BLUE[0]), fill(n.im, disc(x + 2, 44, 1.4), BLUE[2])) for x in (43, 58)]
    n.part(P((32, 37), (36, 28), (49, 24), (61, 28), (66, 37), (49, 39)), STRAW, 5, 2, light=box(52, 28, 58, 31, 1)); [n.part(P((x, 62), (x + 9 * d, 64), (x + 10 * d, 73), (x + 2 * d, 72)), PINK, 2, 2) for x, d in ((27, -1), (71, 1))]; [n.part(line(x, 72, x, 76, 1), CREAM, 0, 0, 1) for x in (17, 21, 25, 73, 77, 81)]; return n
def duck():
    n = Npc(); n.shadow(46, 22); [n.part(P((x, 76), (x + 3, 76), (x + 8, 81), (x - 1, 82)), ORANGE, 1, 1) for x in (40, 51)]; b = P((18, 58), (27, 62), (40, 58), (56, 57), (66, 63), (62, 74), (48, 79), (32, 77), (22, 69)); n.part(b, WHITE, 4, 3); n.part(P((30, 65), (45, 62), (54, 66), (48, 73), (36, 73)), WHITE, 3, 2, 1); n.dots(*[(x, 70) for x in range(38, 47)], c=WHITE[1])
    neck = P((46, 62), (44, 48), (48, 38), (58, 35), (68, 40), (68, 50), (62, 56), (65, 64), (55, 68)); n.part(neck, WHITE, 4, 1); n.part(P((65, 45), (74, 46), (83, 50), (80, 54), (68, 54), (64, 51)), ORANGE, 3, 2, light=box(70, 47, 75, 48, 0)); n.dots(*[(x, 51) for x in range(68, 80)], c=ORANGE[1]); n.dots(*[(x, y) for x in (56, 57, 58) for y in (44, 45, 46, 47)]); n.dots((58, 44), c=W); n.part(P((45, 58), (55, 61), (66, 57), (67, 62), (55, 66), (44, 63)), BLUE, 3, 1); n.part(P((46, 62), (51, 63), (48, 74), (42, 72)), BLUE, 2, 1)
    n.part(box(44, 25, 70, 37, 3), GREY, 5, 2, light=box(58, 27, 66, 28, 0)); n.part(box(42, 36, 72, 39, 1), GREY, 5, 1); n.part(line(43, 30, 32, 27, 1.6), WOOD, 1, 1); n.dots((49, 31), (50, 32), (50, 33), c=GREY[1]); return n
def cub():
    n = Npc(); n.shadow(rx=22); [n.part(box(x, 72, x + 10, 81, 3), WOOD, 3, 2) for x in (34, 53)]; b = P((31, 64), (37, 56), (60, 56), (67, 64), (65, 76), (49, 79), (33, 76)); n.part(b, WOOD, 5, 3); [(n.part(disc(x, 36, 6), WOOD, 3, 1), fill(n.im, disc(x + 1, 36, 3), SKIN[1])) for x in (35, 62)]; hd = P((29, 50), (32, 39), (48, 34), (64, 39), (69, 50), (64, 61), (49, 64), (34, 61)); n.part(hd, WOOD, 6, 2, light=P((52, 36), (61, 40), (63, 44), (55, 40)))
    n.part(disc(55, 55, 8, 6), SKIN, 4, 2, 0); n.part(disc(56, 51, 3, 2), COAL, 1, 1, 0); n.dots((56, 54), (56, 55), (53, 57), (54, 58), (55, 57), (57, 57), (58, 58), (59, 57)); n.face(61, 46, mouth=False, gap=16); pot = P((38, 66), (62, 66), (65, 73), (60, 80), (40, 80), (35, 73)); n.part(pot, ORANGE, 4, 2, light=box(53, 70, 58, 72, 1)); n.part(box(38, 62, 62, 66, 1), CREAM, 4, 1); hon = P((40, 61), (60, 61), (59, 68), (55, 72), (52, 66), (47, 70), (43, 66)); n.part(hon, GOLD_, 2, 1, 1); hand(n, 34, 72, WOOD); hand(n, 66, 72, WOOD); n.dots((62, 59), (63, 60), (62, 60), (49, 60), (50, 61), c=GOLD_[0]); return n
def crow():
    n = Npc(); n.shadow(46, 20); [(n.part(line(x, 72, x, 80, .8), ORANGE, 0, 0, 1), n.part(line(x - 2, 81, x + 4, 81, .7), ORANGE, 0, 0, 1)) for x in (42, 52)]; n.part(P((26, 66), (12, 74), (9, 80), (20, 80), (34, 74)), COAL, 3, 2); b = P((24, 64), (30, 50), (42, 40), (60, 42), (66, 56), (62, 70), (49, 77), (34, 75)); n.part(b, COAL, 5, 3); n.part(P((25, 58), (38, 52), (50, 58), (46, 68), (30, 75), (20, 73)), (h('485884'), h('353f66'), W), 3, 2); n.dots(*[(28 + k, 70 - k // 2) for k in range(14)], c=h('353f66'))
    hd = disc(56, 40, 12, 11); n.part(hd, COAL, 4, 2, light=P((55, 31), (62, 33), (64, 37), (58, 34))); n.part(P((65, 36), (75, 38), (83, 46), (72, 46), (65, 45)), GREY, 3, 2, light=box(70, 39, 74, 40, 0)); n.part(disc(60, 39, 5.4), GOLD_, 0, 0, 1); fill(n.im, disc(60, 39, 3.8), CREAM[0]); fill(n.im, disc(61, 39, 1.8), OUT); n.dots((62, 38), c=W); n.dots(*[(57 - k // 3, 45 + k) for k in range(12)], c=GOLD_[0])
    n.part(box(44, 20, 63, 30, 1), NAVY, 4, 1); n.part(box(39, 29, 68, 32, 1), NAVY, 5, 1); n.dots(*[(x, y) for x in range(44, 64) for y in (26, 27)], c=RED[0]); n.part(disc(76, 52, 4.4), GOLD_, 2, 2, light=disc(77, 51, 1.4)); n.part(P((50, 53), (58, 56), (65, 52), (65, 58), (58, 58), (51, 60)), RED, 2, 1, 1); return n

ALL = [("Elder", elder), ("Blacksmith", smith), ("Merchant", merchant), ("Witch", witch), ("Fisherman", fisher), ("Farmer", farmer), ("Bard", bard), ("Child", child), ("Miner", miner), ("Cook", cook),
       ("Owl_Scholar", owl), ("Fox_Trader", fox), ("Frog_King", frog), ("Hedgehog", hedgehog), ("Rabbit_Watch", rabbit), ("Cat", cat), ("Mole_Digger", mole), ("Duck_Pot", duck), ("Bear_Cub", cub), ("Crow_Collector", crow)]
if __name__ == "__main__":
    digits = load(HERE + "/../../Assets/Resources/Fx/DamageDigits.png"); W_, H_ = 104, 112; sheet = Img(W_ * 5, H_ * 4, [(118, 148, 96, 255)] * (W_ * 5 * H_ * 4))
    for i, (name, f) in enumerate(ALL):
        im = f().im; x, y = i % 5 * W_, i // 5 * H_; sheet.paste(im, x + (W_ - im.w) // 2, y + 108 - im.h)
        if name != "Fox_Trader": save(im, f"{HERE}/{name}.png")
        for k, c in enumerate(str(i + 1)): sheet.paste(digits.crop(int(c) * 14, 0, 14, 18), x + 4 + k * 12, y + 4)
    save(sheet.scale(3), HERE + "/NPC_Sheet.png"); print(len(ALL), "drawn")
