"""Armor, shields and swords for the warrior, frame by frame.
Body, hands, feet and swing trails are the pack's own pixels, the helmets come from the pack's archer, lancer and warrior,
and every color is one the pack already uses.   py -3 ArtSource/Gear/gear.py [preview folder] [--still]   (--still leaves the animations alone)"""
import os, sys
from collections import Counter
HERE = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True; sys.path.insert(0, HERE + "/../Chicken")
from gold import *
UNITS = HERE + "/../../Assets/Sprites/Units/"
S_, T_, C_, D_, WH, INSIDE = h('efe1ab'), h('c8a876'), h('4697ac'), h('485884'), h('ffffff'), h('41425b')
M, L, K = h('9cbeaa'), h('d4edc2'), h('688c8a'); BLADE = (M, L, K); NONE = (0, 0, 0, 0)
N4 = ((1, 0), (-1, 0), (0, 1), (0, -1)); FRAMES = {"Idle": 8, "Run": 6, "Attack1": 4, "Attack2": 4}
SHEETS = {n: load(UNITS + f"Blue Units/Warrior/Warrior_{n}.png") for n in FRAMES}
def near(m, n):
    for _ in range(n): m = grow(m)
    return m
def shrink(m, n):
    for _ in range(n): m = {p for p in m if all((p[0] + a, p[1] + b) in m for a, b in N4)}
    return m

# ---------------------------------------------------------------- what is where in each frame
# blade root and direction, and the middle of the shield, for the frames where they cannot be measured
SWING = {("Attack1", 0): ((111, 80), (-.41, -.91)), ("Attack1", 1): ((111, 73), (-.42, -.9)), ("Attack1", 2): ((82, 119), (-38, 11)), ("Attack1", 3): ((84, 121), (-40, 10)),
         ("Attack2", 0): ((80, 111), (-38, -13)), ("Attack2", 1): ((77, 107), (-35, -21)), ("Attack2", 2): ((119, 93), (-15, -30)), ("Attack2", 3): ((119, 93), (-15, -32)),
         ("Run", 1): ((117, 102), (15, -35)), ("Run", 2): ((117, 106), (15, -35))}
SHIELD = {("Attack1", 2): (75, 101, "back"), ("Attack1", 3): (74, 99, "back"), ("Attack2", 0): (70, 97, "back"), ("Attack2", 1): (73, 104, "front")}
SMEAR = (("Attack1", 2), ("Attack2", 2))              # the blade melts into the trail here

# feet that stand right next to the old shield
FEET = {("Attack1", 0): lambda x, y: x >= 77, ("Attack1", 1): lambda x, y: x >= 77, ("Attack2", 1): lambda x, y: x >= 80, ("Run", 0): lambda x, y: x >= 86, ("Run", 3): lambda x, y: x >= 86,
        ("Attack2", 2): lambda x, y: y >= 126 and x <= 82 or x >= 97, ("Attack2", 3): lambda x, y: y >= 126 and x <= 82 or x >= 97}

class Frame:
    def __init__(s, anim, i):
        s.key = (anim, i); f = s.im = SHEETS[anim].crop(192 * i, 0, 192, 192); G = f.get
        s.solid = {(x, y) for x in range(192) for y in range(192) if G(x, y)[3] == 255}; s.line = {p for p in s.solid if G(*p) == OUT}
        s.shadow = {(x, y) for x in range(192) for y in range(192) if 0 < G(x, y)[3] < 255}
        s.steel, s.head, s.shield, s.hilt, cloth, faces = set(), set(), set(), set(), [], []
        left = s.solid - s.line
        while left:
            q = [left.pop()]; r = set()
            while q:
                p = q.pop(); r.add(p)
                for a, b in N4:
                    t = (p[0] + a, p[1] + b)
                    if t in left: left.remove(t); q.append(t)
            c = Counter(G(*p) for p in r); steel = {p for p in r if G(*p) in BLADE}; n = len(r)
            if len(steel) > n * .3 and n > 100 or steel and len(steel) > n * .5 or (c[WH] and c[WH] == n):
                if INSIDE in c or c[S_]: s.steel |= steel; s.shield |= r - steel        # the sword lies on the shield
                else: s.steel |= {p for p in r if G(*p) in BLADE + (WH,)}; s.hilt |= {p for p in r if G(*p) in (C_, D_, T_)}
                continue
            if INSIDE in c or (c[WH] and c[C_]): s.shield |= r; continue
            if anim in ('Idle', 'Run') and n < 6 and max(p[0] for p in r) < 105: continue
            if c[T_] == n and n <= 40: s.hilt |= r; continue
            if c[S_] + c[T_]: (faces.append(r) if c[S_] + c[T_] > 60 or max(p[0] for p in r) > 90 else s.shield.update(r)); continue
            cloth.append(r)
        s.head = set().union(*faces)
        if s.key == ("Attack1", 1): grip = {p for p in s.head if G(*p) in (C_, D_) and p[0] >= 103 and p[1] >= 66}; s.head -= grip; s.hilt |= grip
        face = {p for p in s.head if G(*p) in (S_, T_)}
        s.right, s.chin = max(p[0] for p in face), max(p[1] for p in face)
        low = [r for r in cloth if max(p[1] for p in r) > 100]; s.body = max(low, key=len)
        for r in cloth:
            if r is s.body: continue
            (s.hilt if max(p[1] for p in r) > 100 or min(p[0] for p in r) > s.right - 6 else s.head).update(r)
        if s.key in SWING: s.root, d = SWING[s.key]
        else:
            x0, x1, y0, y1 = min(p[0] for p in s.steel), max(p[0] for p in s.steel), min(p[1] for p in s.steel), max(p[1] for p in s.steel)
            s.root = (x0 + 5, y1 - 2); d = (x1 - s.root[0], y0 + 1 - s.root[1])
        m = math.hypot(*d); s.dir = (d[0] / m, d[1] / m)
        if s.key in SHIELD: s.sx, s.sy, s.side = SHIELD[s.key]
        else: s.sx, s.sy, s.side = (min(p[0] for p in s.shield) + max(p[0] for p in s.shield)) / 2, (min(p[1] for p in s.shield) + max(p[1] for p in s.shield)) / 2, "front"
        # swing trails: every steel pixel that is not the sword itself
        a = lambda p: ((p[0] - s.root[0]) * s.dir[0] + (p[1] - s.root[1]) * s.dir[1], (p[1] - s.root[1]) * s.dir[0] - (p[0] - s.root[0]) * s.dir[1])
        s.trail = set() if anim in ("Idle", "Run") or i < 2 else set(s.steel) if s.key in SMEAR else {p for p in s.steel if not (-6 < a(p)[0] < 43 and abs(a(p)[1]) < 7.5)}

# ---------------------------------------------------------------- helmets
def cut(path, x0, y0, x1, y1, drop=lambda x, y, c: False):
    a = load(UNITS + path); return {(x, y): a.get(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1) if a.get(x, y)[3] == 255 and not drop(x, y, a.get(x, y))}
def leather_cap():
    # the archer's helmet without the plume, in the brown of the pack's leather
    r = cut("Blue Units/Archer/Archer_Idle.png", 75, 62, 114, 105, lambda x, y, c: (y > 91 and x < 76) or c == C_ and y < 100 or c == WH)
    r = {p: c for p, c in r.items() if not (p[1] < 66)}; brown = {M: h('977b6b'), K: h('5e5455'), L: h('ada081')}
    for x in range(84, 106):                            # close the hole the plume sat in, with a rounded top
        for y in range(60, 76):
            top = 61 + (x - 94.5) ** 2 * .068
            if y >= top and ((x, y) not in r or r[(x, y)] in (C_, D_, OUT) and 87 <= x <= 99): r[(x, y)] = K if x < 91 or y < top + 1.2 or x > 100 else M
    for (x, y) in list(r):
        if (x - 1, y) not in r and y < 76 and x < 96: r[(x, y)] = OUT
    r = {p: brown.get(c, c) for p, c in r.items()}
    for x, y in ((96, 64), (96, 67), (97, 70), (97, 71), (98, 74), (98, 75), (98, 78), (98, 79)): r[(x, y)] = h('5e5455')     # the seam, as on the worker's hat
    return r, (112, 104)
def lancer_helmet():
    r = cut("Blue Units/Lancer/Lancer_Idle.png", 138, 116, 179, 169, lambda x, y, c: c == C_ and y > 166); return r, (176, 166)
HEADS = {"leather": leather_cap(), "iron": lancer_helmet()}
RED = {D_: h('924159'), C_: h('e76161')}

# ---------------------------------------------------------------- shields, centered on 0,0
def put(im, m, ox, oy):
    for (x, y), c in m.items(): im.put(x + round(ox), y + round(oy), c)
def ringed(m, n=2):
    return {**{p: OUT for p in near(set(m), n)}, **m}
def wood(side):
    lt, md, dk, dp = h('dab570'), h('b48355'), h('866353'), h('5a4646'); r = {}
    if side == "back":
        o, i = disc(0, 0, 11.5, 15), disc(1.5, 0, 8.5, 11.6)
        for x, y in o: r[(x, y)] = lt if x < -4 and y < 2 else md if y < 8 else dk
        for x, y in i: r[(x, y)] = dk if (x + (y > 1)) % 6 in (1, 2, 3) and y < 7 else dp
        for p in i - shrink(i, 1): r[p] = OUT
        return ringed(r)
    edge, o, i = disc(2, .5, 13.4, 14.6), disc(-1, 0, 13.4, 14.6), disc(-1, .5, 10.2, 11.2)
    for p in edge - o: r[p] = dk if p[1] < 6 else dp
    for x, y in o: r[(x, y)] = lt if y + x * .5 < 3 else md
    for x, y in o:
        if (x + 1, y + 1) not in o and y > 4: r[(x, y)] = dk
    planks = {-10: 0, -6: 1, -1: 0, 4: 1, 8: 0}
    for x, y in i:
        k = max(q for q in list(planks) + [-99] if q <= x + (y > 3) - (y < -6)) if x > -11 else -10
        r[(x, y)] = md if planks.get(k, 0) == 0 else dk
        if x - k == 0 and k > -10 and not -3 < y < 1: r[(x, y)] = dp
        if y - x * .3 > 7: r[(x, y)] = dk if r[(x, y)] == md else dp
        if planks.get(k, 0) == 0 and x - k in (1, 2) and -8 < y < -3: r[(x, y)] = lt
    for x, y in i:
        if (x, y - 1) not in i or (x - 1, y) not in i: r[(x, y)] = dp
    b = disc(-1, .5, 3.7, 4)
    for p in grow(b): r[p] = OUT
    for x, y in b: r[(x, y)] = L if x < -1 and y < 0 else M if y < 3 and x < 2 else K
    return ringed(r)
def pack_shield():
    """the pack's own shield, centered on 0,0: its tilt, lip and thick right side are the model for every new one"""
    f = Frame("Idle", 0); own = f.shield; r = {}
    for y in range(90, 130):
        xs = [p[0] for p in own if p[1] == y]
        for x in range(min(xs), max(xs) + 1): r[(x - 77, y - 110)] = f.im.get(x, y)
    return r
def boss(r, x, y, a, b, c):
    m = disc(x, y, 3.6, 4)
    for p in grow(m): r[p] = OUT
    for p in m: r[p] = a if p[0] < x and p[1] < y else b if p[1] < y + 2.4 and p[0] < x + 2.4 else c
def iron(side):
    r = {p: {WH: L, S_: M, T_: h('82aba0'), C_: h('506a69') if p[0] > 11 or p[0] > 9 and p[1] > 4 else K}.get(c, c) for p, c in pack_shield().items()}
    boss(r, -1, -1, L, M, K); return ringed(r)
def tower(side):
    red, dark, gold, bronze = h('e76161'), h('924159'), h('dcaa46'), h('886049'); base = pack_shield(); r = {}
    top = {x: min(y for a, y in base if a == x) for x in range(-13, 14)}; edge = lambda x: 11.5 + 7 * (1 - ((x - 2) / 15.5) ** 2) + (x + 13) * .06     # flat, slightly round foot
    face = {(x, y) for x in range(-13, 12) for y in range(-22, 24) if top[x] <= y <= edge(x)}; lip = {p for p, c in base.items() if c == WH and p[1] < -5}
    for x, y in face:
        low = y > 0 + x * .3; r[(x, y)] = (h('efe1ab') if not low else h('c8a876')) if -4 <= x <= 1 else dark if low else red
    rim = face - shrink(face, 2)
    for x, y in rim: r[(x, y)] = gold if y < 6 else bronze
    for p in lip & face: r[p] = WH
    for x in (11, 12, 13):
        for y in range(top[min(x, 13)] + (1 if x > 11 else 0), int(edge(x)) + 1): r[(x, y)] = bronze if x > 11 else gold if y < 6 else bronze
    boss(r, -1, 0, h('fffaba'), gold, bronze); return ringed(r)
SHIELDS = {"wood": wood, "iron": iron, "guard": tower}
BACKS = {"iron": {S_: L, WH: L, T_: M, C_: K, D_: h('506a69'), INSIDE: h('40474c')}, "guard": {S_: h('dcaa46'), WH: h('fffaba'), T_: h('886049'), C_: h('e76161'), D_: h('924159'), INSIDE: h('5a4646')}}

# ---------------------------------------------------------------- swords
SWORDS = {  # outline of the blade as (along, across), colors light, middle, dark, hilt light, hilt dark
    "bronze": ([(-3, -3.6), (24, -4), (33, 2.6), (31, 4), (-3, 3.6)], ('e8ce91', 'cf9c71', '947467'), ('977b6b', '5e5455')),
    "iron": ([(-3, -3.6), (28, -4), (37, 2.4), (35, 4), (-3, 3.6)], ('b8c1c3', '8c9695', '5a6366'), ('688c8a', '506a69')),
    "guard": ([(-3, -3), (14, -3), (29, -5.4), (40, 3), (38, 6), (27, 7), (12, 3.6), (-3, 3)], ('d4edc2', '9cbeaa', '688c8a'), ('dcaa46', '886049'))}
def blade(im, f, kind, stretch):
    pts, cols, _ = SWORDS[kind]; lt, md, dk = map(h, cols); (bx, by), (ux, uy) = f.root, f.dir; end = max(p[0] for p in pts); k = stretch / end if stretch else 1
    m = poly([(bx + ux * a * k - uy * b, by + uy * a * k + ux * b) for a, b in pts]); at = lambda x, y: (((x - bx) * ux + (y - by) * uy) / k, (y - by) * ux - (x - bx) * uy)
    if ux < 0 and abs(ux) > .8: flip = -1                                 # light always falls on the upper side
    else: flip = 1
    for p in near(m, 2) - m:
        a, b = at(*p)
        if im.get(*p) in (L, WH) and p in f.trail: continue
        if a > end * .55 and b * flip < 2: continue                       # the pack leaves the lit tip without an outline
        im.put(*p, OUT)
    for p in m:
        a, b = at(*p); b *= flip; c = lt if b < -.4 + (a > end * .7) * 2 else md
        if a < end * .45 and b < -.4: c = md if b > -2.4 or a < end * .2 else lt
        if -.2 < b < 1 and a < end * .42: c = dk
        if end * .55 < a < end * .72 and -1.6 < b < .4: c = md
        if b > 2.7: c = dk
        im.put(*p, c)

N8 = N4 + ((1, 1), (1, -1), (-1, 1), (-1, -1))
def islands(px, n):
    px = set(px)
    while px:
        q = [px.pop()]; r = set(q)
        while q:
            x, y = q.pop()
            for a, b in n:
                t = (x + a, y + b)
                if t in px: px.remove(t); q.append(t); r.add(t)
        yield r
def tidy(im, trail):
    """no loose pixels, no pinholes (the swing trail keeps its own)"""
    box = [(x, y) for x in range(192) for y in range(192)]; full = {p for p in box if im.get(*p)[3] == 255}; air = near(trail, 1)
    for r in islands(full, N8):
        if len(r) < 12 and not r & trail: fill(im, r, NONE); full -= r
    for r in islands(set(box) - full, N4):
        if len(r) < 12 and not r & air: fill(im, r, OUT)
    return im

def row(ims, k, w=96, x0=56, y0=44, hh=100, bg=(124, 148, 92, 255), cols=99):
    """frames side by side on grass green, enlarged"""
    n = min(cols, len(ims)); q = (len(ims) + n - 1) // n; g = Img(w * n, hh * q, [bg] * (w * n * hh * q))
    for i, m in enumerate(ims): g.paste(m.crop(x0, y0, w, hh), w * (i % n), hh * (i // n))
    return g.scale(k)
