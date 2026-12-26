"""Every frame of the warrior as layers, one atlas for each piece of gear, so the game can wear any mix of them.
Order: shield back, sword back, armor, shield, sword.  py -3 ArtSource/Gear/layers.py [preview folder]"""
import gear
from gear import *
from multiprocessing import Pool
ANIMS = {"Idle": 8, "Run": 6, "Attack1": 4, "Attack2": 4, "Guard": 6, "Hurt": 4, "Dash": 8, "HeavyAttack": 8, "ShieldBash": 6, "WarCry": 6, "Whirlwind": 8}
for n in ANIMS: SHEETS.setdefault(n, load(UNITS + f"Blue Units/Warrior/Warrior_{n}.png"))
ARMORS, SHIELD_KINDS, SWORD_KINDS = ("leather", "iron", "knight", "guard"), ("wood", "iron", "knight", "guard"), ("bronze", "iron", "knight", "guard")
INDEX = {}; k = 0
for n, c in ANIMS.items():
    for i in range(c): INDEX[(n, i)] = k; k += 1
COLS, BACK = 12, 72                                     # cells of 192 px; the back half of a layer sits 72 cells later
UP, RAISED, RIGHT, LEFT = (-24, -33), (-.42, -.9), (36, -14), (-35, -13)
ROOTS = {("HeavyAttack", 0): ((116, 85), RAISED), ("HeavyAttack", 1): ((112, 59), (-.5, -.86)), ("HeavyAttack", 2): ((112, 54), (-.5, -.86)), ("HeavyAttack", 3): ((133, 97), (1, 0)),
         ("HeavyAttack", 4): ((130, 120), (1, 1)), ("HeavyAttack", 5): ((130, 120), (1, 1)), ("HeavyAttack", 6): ((130, 120), (1, 1)), ("HeavyAttack", 7): ((132, 114), (.89, -.45)),
         ("Whirlwind", 0): ((83, 107), (-1, -.14)), ("Whirlwind", 1): ((128, 108), RIGHT), ("Whirlwind", 2): ((130, 102), RIGHT), ("Whirlwind", 3): ((71, 102), LEFT), ("Whirlwind", 4): ((72, 106), LEFT),
         ("Whirlwind", 5): ((127, 108), RIGHT), ("Whirlwind", 6): ((124, 91), (-13, -36)), ("WarCry", 1): ((117, 71), (-13, -36)), ("WarCry", 2): ((117, 69), (-13, -36)), ("WarCry", 3): ((118, 69), (-13, -36)), ("WarCry", 4): ((120, 91), (-13, -36)),
         ("ShieldBash", 0): ((102, 78), UP), ("ShieldBash", 1): ((98, 81), UP), ("ShieldBash", 2): ((112, 75), UP), ("ShieldBash", 3): ((113, 76), UP), ("ShieldBash", 4): ((107, 79), UP)}
BEHIND = {("Attack1", 0), ("Attack1", 1), ("HeavyAttack", 0), ("HeavyAttack", 1), ("HeavyAttack", 2), ("Whirlwind", 0)} | {("Guard", i) for i in range(6)} | {("ShieldBash", i) for i in range(5)}
MIRROR = {("Guard", i) for i in range(6)} | {("ShieldBash", i) for i in range(5)} | {("Whirlwind", 3), ("Whirlwind", 4)}
TURNED = {("Whirlwind", 2): "back", ("Whirlwind", 3): "back flip", ("Whirlwind", 4): "flip"}
MELT = set(SMEAR) | {("HeavyAttack", 3)}
# helmet (left, right, chin) and shield middle, measured by hand where an effect runs into them
HELMS = {("HeavyAttack", 3): (78, 112, 103), ("ShieldBash", 4): (81, 115, 111), ("Whirlwind", 2): (79, 112, 107), ("Whirlwind", 4): (76, 110, 107), ("Whirlwind", 5): (78, 112, 107)}
MIDDLES = {("HeavyAttack", 3): (77, 100.5), ("ShieldBash", 2): (133, 96), ("ShieldBash", 3): (134, 96), ("ShieldBash", 4): (115.5, 102.5), ("WarCry", 1): (66, 109.5), ("Whirlwind", 1): (68, 108), ("Whirlwind", 2): (69, 106), ("Whirlwind", 4): (123, 101.5), ("Whirlwind", 5): (69.5, 109.5)}
ROOTS[("Dash", 5)] = ((121, 112), (18, -31))
def box(m, n): return {(x + a, y + b) for x, y in m for a in range(-n, n + 1) for b in range(-n, n + 1)}

def guard_shield():
    q = Pose("Guard", 0); return {(round(x - q.sx), round(y - q.sy)) for x, y in q.shield}

class Pose:
    """where everything is in one frame of the newer animations"""
    def __init__(s, anim, i):
        s.key = (anim, i); im = s.im = SHEETS[anim].crop(192 * i, 0, 192, 192); G = im.get; grid = [(x, y) for x in range(192) for y in range(192)]
        s.solid = {p for p in grid if G(*p)[3] == 255}; s.line = {p for p in s.solid if G(*p) == OUT}; thin = {p for p in grid if 0 < G(*p)[3] < 255}
        s.shadow = {p for p in thin if max(G(*p)[:3]) < 60}; s.dim = Counter(G(*p) for p in s.shadow).most_common(1)[0][0]
        parts = [(r, Counter(G(*p) for p in r)) for r in islands(s.solid - s.line, N4)]
        shield = [r for r, c in parts if c[T_] >= 15 and c[C_] >= 60 and c[WH] >= 10 and c[S_] >= 60]; 
        hand = s.key in MIDDLES; s.turn0 = TURNED.get(s.key, '')
        if hand:
            s.sx, s.sy = MIDDLES[s.key]; m = box(guard_shield() if anim == 'ShieldBash' else {(-x if s.key in MIRROR else x, y) for x, y in gear.pack_shield()}, 2)
            s.shield = {p for p in {(x + round(s.sx), y + round(s.sy)) for x, y in m} if p in s.solid and p not in s.line}
            parts = [(q, Counter(G(*p) for p in q)) for q in islands(s.solid - s.line - s.shield, N4)]
        else: s.shield = max(shield, key=len)
        if s.key in HELMS:
            a, b, e = HELMS[s.key]; zone = {p for p in s.solid - s.shield if G(*p) in (S_, T_, C_, D_) and (a - 3 <= p[0] <= b + 17 if 'flip' in s.turn0 else a - 20 <= p[0] <= b + 1) and e - 58 <= p[1] <= e and (G(*p) in (S_, T_) or p[1] < e - 12) and (a <= p[0] <= b or G(*p) in (C_, D_))}
            face = max(islands(zone, N4), key=lambda q: sum(G(*p) in (S_, T_) for p in q)); parts = [(face, Counter())] + [(q, Counter(G(*p) for p in q)) for q in islands(s.solid - s.line - s.shield - face, N4)]
        else:
            face = None
        if face is None: face = max((r for r, c in parts if r is not s.shield), key=lambda r: sum(G(*p) == T_ for p in r) + .3 * sum(G(*p) == S_ for p in r))
        st = {p for p in face if G(*p) in (S_, T_)}
        x0, x1 = min(p[0] for p in st), max(p[0] for p in st); s.chin = max(p[1] for p in st); s.left = x0
        if s.key in HELMS: x0, x1, s.chin = HELMS[s.key]; s.left = x0
        s.flip = s.key in MIRROR; s.turn = TURNED.get(s.key, ""); s.right = x0 + 34 if s.flip and not s.turn else x1
        if s.turn: s.right = round((x0 + x1) / 2) + 17
        if s.key in ROOTS: s.root, d = ROOTS[s.key]
        else:
            r = {p for p in s.solid if G(*p) in BLADE} if anim == "Guard" else max((r for r, c in parts if sum(c[q] for q in BLADE) > len(r) * .8 and len(r) < 600), key=len); bx, by = min(p[0] for p in r), min(p[1] for p in r)
            if anim == "Guard": s.root, d = (bx + 24, by + 33), UP
            else: s.root = (bx + 5, max(p[1] for p in r) - 2); d = (max(p[0] for p in r) - s.root[0], by + 1 - s.root[1])
        m = math.hypot(*d); s.dir = ux, uy = d[0] / m, d[1] / m; rx, ry = s.root
        if not hand: s.sx, s.sy = (min(p[0] for p in s.shield) + max(p[0] for p in s.shield)) / 2, (min(p[1] for p in s.shield) + max(p[1] for p in s.shield)) / 2
        s.side = "front"
        blade = lambda p: -5 < (p[0] - rx) * ux + (p[1] - ry) * uy < 44 and abs((p[1] - ry) * ux - (p[0] - rx) * uy) < 12
        s.steel = {p for p in s.solid if G(*p) in BLADE and blade(p)}
        if s.key not in ROOTS and anim != 'Guard': s.steel = {p for p in r if G(*p) in BLADE}
        s.steel -= s.shield; s.head, s.hilt, s.body, fx, lost = {p for p in face if G(*p) not in BLADE + (WH,)}, set(), set(), set(), set()
        cloth = [r for r, c in parts if c[C_] + c[D_] == len(r) and max(p[1] for p in r) > s.chin]; torso = max(cloth, key=lambda r: len(r) if abs(sum(p[0] for p in r) / len(r) - s.right + 16) < 22 else 0); s.body |= torso
        for r, c in parts:
            if r is face or r is s.shield or r is torso or not c: continue
            a, b, e, f = min(p[0] for p in r), max(p[0] for p in r), min(p[1] for p in r), max(p[1] for p in r); n = len(r); far = min(math.hypot(p[0] - rx, p[1] - ry) for p in r)
            if c[C_] + c[D_] + c[T_] + c[S_] == n and n < 160:
                if far < (15 if c[T_] == n else 18 if n < 45 and a > x0 + 25 else 10) and s.key not in {("ShieldBash", q) for q in range(5)}: s.hilt |= r; continue
                if a >= x0 - 3 and b <= s.right + 3 and s.chin - 42 <= e and f <= s.chin + 2 and c[S_] + c[T_]: s.head |= r; continue
                if c[C_] + c[D_] == n and a >= x0 - 20 and b <= s.right + 4 and f < s.chin - 6: s.head |= r; continue
                if c[C_] + c[D_] == n and a >= x0 - 9 and b <= s.right + 5 and e > s.chin - 14 and f <= max(p[1] for p in torso) + 1 and anim != 'Whirlwind': s.body |= r; continue
                if anim in ("WarCry", "Whirlwind") and (c[T_] or c[D_] or n < 25) and n < 80 or anim in ("Guard", "ShieldBash") and not c[S_]: lost |= r; continue
            if c[C_] and any(p in s.steel for p in r) and n < 700: s.hilt |= {p for p in r if G(*p) in (C_, D_, T_) and math.hypot(p[0] - rx, p[1] - ry) < 14}; fx |= {p for p in r if p not in s.steel and p not in s.hilt}; continue
            fx |= r - s.steel
        blue = lambda p: G(*p) in (C_, D_)
        if anim == "HeavyAttack": grip = {p for p in fx | s.head | s.body if blue(p) and math.hypot(p[0] - rx, p[1] - ry) < (17 if i > 3 else 13) and (i > 3 or p[0] > s.right - 4)}; s.head -= grip; s.body -= grip; fx -= grip; s.hilt |= grip
        if anim == "Whirlwind":
            bits = {p for q in islands({p for p in s.head if blue(p)}, N4) if len(q) < 40 and min(p[0] for p in q) > s.right - 14 for p in q} if not s.turn else set(); s.head -= bits | ({p for p in s.head if blue(p) and p[0] > s.right - 9} if i == 6 else set())
            if "flip" in s.turn: s.head -= {p for p in s.head if blue(p) and p[0] < x0 + 9}
            fx -= {p for p in fx if G(*p) == D_}
        if s.key in MELT: fx |= s.steel
        if anim == "Guard": grip = {p for p in s.head if G(*p) in (C_, D_) and p[0] >= x0 + 30}; s.head -= grip; s.hilt |= grip
        if s.key in ROOTS and s.key not in MELT and anim in ("HeavyAttack", "Whirlwind"): s.hilt = {p for p in s.hilt if p not in s.body}
        figure = s.head | s.body | s.shield | s.hilt | s.steel | lost; b1 = max(p[1] for p in s.body)
        s.lines = set() if anim != 'HeavyAttack' or i < 4 else s.line - box(figure, 3) - {p for p in s.line if p[1] >= b1 - 2 and s.right - 45 < p[0] < s.right + 8 and p[1] < b1 + 16}
        gray = lambda c: max(c[:3]) - min(c[:3]) < 40 and min(c[:3]) > 110
        s.fx = {p: G(*p) for p in fx | s.lines}; s.fx.update({p: G(*p) for p in thin - s.shadow if anim != "Dash" or gray(G(*p))}); s.trail = set(s.fx)
        s.fx_back = anim in ("WarCry", "Whirlwind")
def pose(anim, i):
    if anim not in FRAMES: return Pose(anim, i)
    f = Frame(anim, i); f.dim = SHADOW; f.flip = False; f.turn = ""; f.fx = {p: f.im.get(*p) for p in f.trail}; f.fx_back = False; f.lines = set(); f.left = f.right - 34; return f

def seen_from_behind(kind):
    st, a = HEADS[kind]; cap, hem, mid = (h('977b6b'), 91, 88) if kind == "leather" else (M, 156, 153); r = {}
    inner = shrink(set(st), 2)
    for p, c in st.items():
        if p in inner:
            if p[1] > hem: c = D_ if p[1] < hem + 9 or p[0] < a[0] - 22 else C_ if hem + 11 < p[1] else D_
            elif p[1] > mid: c = OUT
            elif c in (S_, T_) or kind == "leather" and c == OUT or kind == "leather" and p[0] > 90 and p[1] > 78: c = cap
        r[p] = c
    return r, a
STILL = {}
def layers(anim, i):
    """{(slot, kind, 'front' or 'back'): image} for one frame"""
    if (anim, i) == ("Hurt", 0):                        # the hit itself: the next pose, higher, flashing white
        out = {}
        for key, m in layers("Hurt", 1).items():
            n = Img(192, 192, [NONE] * (192 * 192))
            for y in range(192):
                for x in range(192):
                    c = m.get(x, y)
                    if c[3] == 255: n.put(x + 3, y - 6, c if c == OUT else tuple(int(v + (255 - v) * .6) for v in c[:3]) + (255,)) if 0 <= y - 6 and x < 189 else None
            out[key] = n
        f = SHEETS["Hurt"].crop(0, 0, 192, 192)
        for a in ARMORS:
            n = out[("armor", a, "front")]
            for y in range(192):
                for x in range(192):
                    if 0 < f.get(x, y)[3] < 255 and n.get(x, y)[3] == 0: n.put(x, y, f.get(x, y))
        return out
    f = pose(anim, i); G = f.im.get; out = {}; new = lambda: Img(192, 192, [NONE] * (192 * 192)); ink = f.line; key = (anim, i); behind = key in BEHIND
    # ---- shields
    for kind in SHIELD_KINDS:
        im = new()
        if f.side == "back":
            if kind == "wood": put(im, wood("back"), f.sx, f.sy)
            else:
                fill(im, near(f.shield, 2) & ink, OUT); [im.put(*p, BACKS.get(kind, {}).get(G(*p), G(*p))) for p in f.shield]
            out[("shield", kind, "back")] = im
        else:
            if kind == "knight": fill(im, near(f.shield, 2) & ink, OUT); [im.put(*p, G(*p)) for p in f.shield]
            else:
                st = SHIELDS[kind]("front"); put(im, {(-x, y): c for (x, y), c in st.items()} if f.flip else st, f.sx, f.sy)
            out[("shield", kind, "front")] = im
    # ---- swords
    for kind in SWORD_KINDS:
        im = new()
        if f.fx and not f.fx_back and not behind: [im.put(*p, c) for p, c in f.fx.items()]
        if kind == "knight":
            if behind: gear.SWORDS["knight"] = ([(-3, -4.4), (30, -4.6), (40, 3), (38, 4.8), (-3, 4.4)], ('d4edc2', '9cbeaa', '688c8a'), ('4697ac', '485884')); blade(im, f, "knight", 0)
            else:
                st = f.steel - (set() if anim not in FRAMES else f.trail); fill(im, near(st, 2) & ink - near(f.body, 1), OUT); [im.put(*p, G(*p)) for p in st]
            a, b = C_, D_
        else: blade(im, f, kind, 40 if key in MELT else 0); a, b = map(h, SWORDS[kind][2])
        grip = im
        if behind and anim in ("Attack1", "HeavyAttack", "Whirlwind"): grip = out[("sword", kind, "front")] = new()
        fill(grip, near(f.hilt, 2) & ink, OUT)
        for p in f.hilt: grip.put(*p, {C_: a, D_: b, L: a, M: a, K: b}.get(G(*p), G(*p)))
        if f.fx and not f.fx_back and behind:
            top = out.setdefault(("sword", kind, "front"), new()); [top.put(*p, c) for p, c in f.fx.items()]
        out[("sword", kind, "back" if behind else "front")] = im
    # ---- armor
    low = max(p[1] for p in f.shadow); xs = [p[0] for p in f.shadow if p[1] == low]; mid = min(xs) + max(xs); whole = f.shadow | {(mid - x, y) for x, y in f.shadow}
    r, l, b0, b1 = max(p[0] for p in f.body), min(p[0] for p in f.body), min(p[1] for p in f.body), max(p[1] for p in f.body); hid = set()
    if f.side == "front":
        for y in range(b0 + 5, b1 + 1):
            cut_ = max(0, y - b1 + 3) * 2; hid |= {(x, y) for x in (range(l + 8, l + (34 if anim == 'Guard' else 28) - cut_) if f.flip else range(r - 27 + cut_, r - 8))}
        hid -= f.body; gone = near(f.shield | f.head, 2); hid = {p for p in hid if p in gone or p not in f.solid}
    cloth = f.body | hid; hide = near(f.shield, 2) if f.side == "front" else set()
    if anim in FRAMES:
        foot = FEET.get(key, lambda x, y: False); legs = {p for p in ink if p[1] >= b1 and (foot(*p) or p not in near(f.shield, 5) | near(f.hilt | f.steel, 2))}
    else: legs = {p for p in ink if b1 <= p[1] <= b1 + 14 and l - 8 < p[0] < r + 10 and p not in box(f.shield, 2) | near(f.hilt | f.steel, 2)} - f.lines
    if anim == "Idle": legs |= {(x, y) for x in range(87, 91) for y in range(b1, 126)} | {(x, y) for x in range(86, 92) for y in (124, 125)}
    base = new()
    for y in range(low - 14, low + 1):
        row_ = [p[0] for p in whole if p[1] == y]
        if row_: fill(base, {(x, y) for x in range(min(row_), max(row_) + 1)}, f.dim)
    if f.fx_back: [base.put(*p, c) for p, c in f.fx.items()]
    fill(base, {p for p in near(hid, 2) if p[1] > b0 + 4} | legs | (near(f.body, 2) & ink - hide), OUT)
    for kind in ARMORS:
        im = Img(192, 192, list(base.px))
        for x, y in cloth:
            c = G(x, y) if (x, y) in f.body else (C_ if y < b0 + 7 else D_)
            if kind == "leather" and c == D_: c = h('5e5455') if y > b1 - 4 or x > r - 4 else h('977b6b')
            if kind == "iron" and c == D_: c = K if y < b1 - 4 and x < r - 5 else h('506a69')
            if kind == "guard": c = RED.get(c, c)
            im.put(x, y, c)
        if kind in HEADS:
            st, (hx, hy) = seen_from_behind(kind) if "back" in f.turn else HEADS[kind]
            if "flip" in f.turn: st = {(2 * (hx - 17) - x, y): c for (x, y), c in st.items()}
            put(im, st, f.right - hx, f.chin - hy)
        else:
            fill(im, {p for p in near(f.head, 6) if p[0] < f.right - 4} & ink - hide - near(f.steel | f.hilt, 2) - f.lines - legs | near(f.head, 2) & ink, OUT); steel = {S_: M, T_: K}
            for p in f.head: im.put(*p, G(*p) if kind == "knight" else RED.get(G(*p), steel.get(G(*p), G(*p))))
            dark = T_ if kind == "knight" else K
            if f.side == "front":                                              # the corner the big shield hid
                ox, oy = f.right - 112, f.chin - 106
                if f.flip: c = {(x, y) for x in range(f.left + 6, f.right + 1) for y in range(f.chin - 24, f.chin + 1) if y <= f.chin - max(0, x - f.right + 8) * .9} & (box(f.shield, 3)) - f.head
                else: c = {(x + ox, y + oy) for x in range(78, 95) for y in range(93, 104) if y <= 103 - max(0, 84 - x) * .7} - f.head
                fill(im, {p for p in near(c, 2) - f.head - c if p not in cloth and im.get(*p)[3] < 255}, OUT); fill(im, c, dark)
        out[("armor", kind, "front")] = tidy(im, set(f.fx))
    return out
def compose(ls, a, s, w):
    im = Img(192, 192, [NONE] * (192 * 192)); px = list(im.px)
    for k in (("shield", s, "back"), ("sword", w, "back"), ("armor", a, "front"), ("shield", s, "front"), ("sword", w, "front")):
        if k in ls:
            for q, c in enumerate(ls[k].px):
                if c[3] == 255 or c[3] and px[q][3] == 0: px[q] = c
    return Img(192, 192, px)
def work(key):
    try: ls = layers(*key)
    except Exception as e: raise RuntimeError(f"{key}: line {e.__traceback__.tb_next.tb_lineno}, {e!r}")
    return key, {k: m.px for k, m in ls.items()}
def save_atlas(job):
    name, cells = job; W = 192 * COLS; px = [NONE] * (W * W)
    for q, m in cells.items():
        x, y = q % COLS * 192, q // COLS * 192
        for j in range(192): px[(y + j) * W + x:(y + j) * W + x + 192] = m[j * 192:j * 192 + 192]
    save(Img(W, W, px), name); return name
if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else HERE; only = [a for a in sys.argv[2:] if a in ANIMS]
    keys = [k for k in INDEX if not only or k[0] in only]; atlas = {}; SETS = (("leather", "wood", "bronze"), ("iron", "iron", "iron"), ("knight", "wood", "bronze"), ("guard", "guard", "guard"))
    with Pool(8) as pool:
        done = dict(pool.imap_unordered(work, keys))
        for n in {k[0] for k in keys}:
            fr = [compose({k: Img(192, 192, p) for k, p in done[(n, i)].items()}, *g) for g in SETS for i in range(ANIMS[n])]
            save(row(fr, 2, 140, 28, 34, 118, cols=ANIMS[n]), f"{out}/g_{n}.png")
        if not only:
            for key, ls in done.items():
                for (slot, kind, side), px in ls.items(): atlas.setdefault(f"{slot}_{kind}", {})[INDEX[key] + (BACK if side == "back" else 0)] = px
            dest = HERE + "/../../Assets/Resources/Gear"; os.makedirs(dest, exist_ok=True)
            pool.map(save_atlas, [(f"{dest}/{n.title()}.bytes", c) for n, c in atlas.items()])
