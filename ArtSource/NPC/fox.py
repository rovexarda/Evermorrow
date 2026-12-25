"""The fox trader.  Body, hands, feet and shadow are the pack's own worker (Pawn_Idle, first frame); the head and the tail are
drawn for the same three-quarter view: seen a little from above, face turned to the right, eye line rising to the right.
Animated in layers on the worker's own breathing: idle, blink, coin toss, weighing the purse.
py -3 ArtSource/NPC/fox.py [preview folder]"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True; sys.path.insert(0, HERE + "/../Chicken")
from gold import *; from gif import save_gif; from chicken import smooth
R = HERE + "/../../Assets/Sprites/"
FUR, FSH, FHI = h('be7a42'), h('855044'), h('d39a5c'); CR, CSH = h('efe1ab'), h('c8a876'); TIP, INN = h('474144'), h('5e3f45')
SHIRT = {h('485884'): h('3f5f58'), h('4697ac'): h('688c78')}
P = lambda *p: poly(smooth(list(p), 6)); A = lambda *p: poly(list(p))
PAWN = load(R + "Units/Blue Units/Pawn/Pawn_Idle.png"); 
# how the worker's own head moves in each frame (measured): it leans right, then left, and bobs twice; the shirt does the same
LEAN = (0, 1, 2, 1, 0, -1, -2, -1); LIFT = (0, -1, -2, -1, 0, -1, -2, -1); SWAY = (-1, 0, 1, 2, 1, 0, -1, -2)
NEAR = {"open": ("..HHHH..", "O.......", "OOOOOOO.", ".OWGOOWO", "..WGOOW.", "...GOO..", "...SSS.."), "half": ("........", "..HHHH..", "O.......", "OOOOOOO.", ".OGOOOO.", "..SSSS.."),
        "shut": ("........", "........", "..HHHH..", "........", "O.....O.", ".OOOOO..", "..SSS..."), "up": (".HHHH...", "O.......", "OOOOOOO.", ".OWWGOOO", "..WWGOO.", "...WWW..", "...SSS.."),
        "purse": ("..HHHH..", "O.......", "OOOOOOO.", ".OGOOWWO", "..GOOWW.", "..GOO...", "...SSS..")}
FAR = {"open": (".HHH...", "......O", ".OOOOOO", "OWGOOO.", ".WGOO..", "..SSS.."), "half": (".......", ".HHH...", "......O", ".OOOOOO", ".OGOOO.", "..SSS.."),
       "shut": (".......", ".......", ".HHH...", ".......", ".O....O", "..OOOO.", "..SSS.."), "up": ("HHH....", "......O", ".OOOOOO", "OWWGOO.", ".WWGO..", "..SSS..", "......."), "purse": (".HHH...", "......O", ".OOOOOO", "OGOOWO.", ".GOOW..", "..SSS..")}
def fox(k=0, eyes="open", head=0, ear=0, bag=0, bagx=0, grip=0, paw=0, coin=(0, 0), turn=0, glint=0):
    """k: breathing frame; head, bag, grip, paw: extra height of that part; coin: offset from the paw; turn: 0 face on .. 2 edge on"""
    src = PAWN.crop(192 * k, 0, 192, 192); im = out = Img(192, 192); by = LIFT[k]; hy = by + head; lean = LEAN[k]; arm = round(lean / 2 + .01)
    def layer():
        nonlocal im; im = Img(192, 192)
    def drop(dx=0, dy=0, shear=0):
        nonlocal im
        for i, c in enumerate(im.px):
            if c[3]: out.put(i % 192 + dx + (round(shear * max(0, 112 - i // 192) / 28) if shear else 0), i // 192 + dy, c)
        im = out
    def part(m, c):
        fill(im, grow(grow(m)), OUT); fill(im, m, c); return m
    on = lambda m, inside, c: fill(im, m & inside, c)
    px = lambda c, *pts: fill(im, set(pts), c)
    for y in range(118, 140):
        for x in range(192):
            if 0 < src.get(x, y)[3] < 255: im.put(x, y, src.get(x, y))
    layer()
    # tail, behind everything
    tail = P((84, 117), (75, 116), (66, 110), (61, 101), (61, 92), (65, 84), (70, 81), (72, 86), (74, 93), (79, 99), (87, 103))
    part(tail, FUR); on(P((58, 98), (64, 102), (70, 109), (80, 112), (90, 112), (88, 124), (56, 122)), tail, FSH)
    on(A((56, 76), (78, 76), (78, 89), (74, 91), (72, 89), (69, 93), (67, 90), (64, 94), (62, 92), (56, 96)), tail, CR); on(A((56, 80), (65, 84), (64, 95), (56, 97)), tail, CSH); px(FHI, (72, 97), (73, 98), (73, 99), (74, 100), (69, 98), (70, 99), (70, 100))
    drop(0, by, SWAY[k])
    for y in range(106, 140):
        for x in range(192):
            c = src.get(x, y)
            if c[3] == 255 and (c in SHIRT or (c == OUT and (y > 119 and x > 81 or 84 < x < 115 and y > 111 + by))): im.put(x, y, SHIRT.get(c, c))
    fill(im, {(x, y) for x in range(80 + lean, 115 + lean) for y in range(108 + hy, 113 + by)}, OUT); fill(im, stroke((84, 114 + by), (81, 114 + by), (79 + arm, 115 + by + grip), 4, 4) | stroke((114, 113 + by), (116, 113 + by), (119 + arm, 114 + by + paw), 3, 3), OUT)
    layer()
    # head: skull, cheek ruffs and both ears are one shape, so no line cuts the ears off
    skull = P((82, 98), (84, 89), (92, 84), (102, 81), (112, 81), (119, 86), (121, 94), (120, 102), (113, 108), (103, 110), (92, 110), (85, 106)) | A((86, 96), (77, 101), (86, 103)) | A((84, 101), (79, 108), (90, 108)) | A((118, 95), (123, 98), (119, 102))
    near = P((82, 95), (80, 86), (80 - ear, 77 + ear), (82 - 2 * ear, 70 + 2 * ear), (85 - 2 * ear, 70 + 2 * ear), (91 - ear, 75 + ear), (97, 81), (102, 86), (95, 93)); far = P((104, 86), (105, 78), (108, 71), (111, 68), (114, 71), (118, 78), (120, 88), (113, 90))
    hd = part(skull | near | far, FUR)
    on(P(*[(x - 2 * ear, y + 2 * ear) for x, y in ((79, 78), (81, 68), (85, 68), (91, 74), (88, 76), (85, 75), (82, 79))]), hd, TIP); on(P((105, 77), (108, 70), (111, 66), (115, 70), (118, 77), (114, 75), (111, 73), (108, 75)), hd, TIP)
    on(P((84, 89), (83, 83), (85, 78), (89, 80), (94, 85), (91, 87), (87, 90)), hd, INN); on(A((85, 92), (86, 86), (88, 88), (90, 84), (92, 87), (95, 85), (94, 88), (90, 91)), hd, CSH)
    on(P((108, 83), (109, 78), (112, 76), (115, 80), (116, 84), (112, 85)), hd, INN); on(A((109, 86), (110, 81), (112, 84), (114, 81), (115, 86)), hd, CSH)
    on(A((76, 80), (82, 80), (83, 90), (86, 93), (78, 100)), hd, FSH)
    on(A((74, 92), (85, 90), (89, 96), (88, 99), (91, 101), (90, 104), (94, 106), (93, 112), (74, 112)), hd, FSH)
    on(A((98, 88), (102, 85), (107, 85), (105, 88), (100, 90)), hd, FHI);
    # pale mask: cheeks left and right of the orange bridge, like the lit and the shaded side of the worker's face
    on(A((89, 104), (93, 102), (95, 105), (98, 102), (102, 101), (105, 99), (114, 97), (118, 95), (120, 98), (127, 97), (120, 106), (112, 112), (92, 112)), hd, CSH)
    on(A((99, 105), (103, 102), (108, 99), (114, 98), (118, 97), (121, 99), (118, 105), (112, 112), (99, 112)), hd, CR)
    # muzzle: a short snout that comes towards us and to the right, orange on top, pale below
    mz = P((102, 101), (106, 96), (113, 94), (118, 97), (119, 101), (115, 105), (108, 107), (103, 105)); on({p for p in grow(mz) if p[1] > 101}, hd, CSH); on(mz, hd, CR)
    on(A((100, 88), (116, 88), (115, 95), (118, 98), (113, 99), (107, 101), (103, 100), (101, 97)), hd, FUR); on(A((107, 93), (111, 91), (112, 94), (109, 97)), hd, FHI)
    on({(x, y) for x, y in mz if y > 101 and ((x - 1, y) not in mz or (x, y + 1) not in mz)}, hd, CSH)
    px(OUT, *[(x, 96) for x in range(114, 118)], *[(x, y) for x in range(113, 119) for y in (97, 98)], *[(x, 99) for x in range(114, 118)], (115, 100), (116, 100)); px(h('8a9a94'), (115, 97), (116, 97))
    px(OUT, (115, 101), (115, 102), (114, 103), (113, 103), (112, 104), (111, 104), (110, 104), (109, 103), (108, 103), (107, 102), (107, 101), (116, 103), (117, 103))
    # eyes: narrow and bright, the outer corner drawn up, a soft shade below
    def eye(x, y, rows):
        for b, row in enumerate(rows):
            for a, c in enumerate(row):
                if c != ".": im.put(x + a, y + b, {"O": OUT, "W": W, "G": h('dab667'), "S": FSH, "H": FHI}[c])
    eye(93, 91, NEAR[eyes]); eye(112, 88, FAR[eyes]); drop(lean, hy)
    # left hand: a leather purse on a cord; right hand: a gold coin
    BR, BS, BH = h('9e6c48'), h('704936'), h('c8946a')
    rows = ("..sb..bb..bh..", "..sbb.bbb.bh..", "...sbbsbbsb...", "....sbsbsb....", "....gggyyg....", "....sbbbbb....", "...sbbbbbbb...", "..ssbbbbbbhb..", ".ssbbbggbbbhb.", ".ssbbgyygbbhb.", ".ssbbgygGbbbb.", ".sssbbGGbbbbb.", ".ssssbbbbbbbb.", "..ssssbbbbbb..", "...sssssbbb...")
    X, Y = 64, 110; K = {"s": BS, "b": BR, "h": BH, "g": h('dab667'), "y": h('f0e792'), "G": h('9a6a3c')}
    cells = {(X + a, Y + b): K[c] for b, r in enumerate(rows) for a, c in enumerate(r) if c != "."}
    layer(); hand = part(P((76, 114), (79, 111), (83, 113), (83, 117), (80, 119), (76, 117)), h('6d5e51')); on(P((77, 112), (81, 112), (82, 115), (78, 115)), hand, h('8a7663')); drop(arm, by + grip)
    layer(); part(set(cells), BS); [im.put(*p, c) for p, c in cells.items()]
    if glint: px(W, *[(75 + a, 117 + b) for a, b in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1))])
    drop(bagx + arm, by + grip + bag)
    layer(); pw = part(P((117, 113), (120, 111), (124, 112), (124, 116), (120, 118), (117, 117)), h('6d5e51')); on(P((119, 112), (123, 112), (123, 114), (119, 115)), pw, h('8a7663')); drop(arm, by + paw)
    layer(); wd = (4.6, 3, 1)[turn]; cn = part(disc(125, 107, wd, 5), h('dab667'))
    if turn < 2: on(cn - disc(126, 106.2, wd - .2, 4.6), cn, h('9a6a3c'))
    px(h('f0e792'), *{0: ((126, 103), (127, 104), (128, 105), (128, 106), (125, 106), (125, 107), (125, 108)), 1: ((126, 104), (126, 105), (126, 106)), 2: ((125, 104), (125, 105), (125, 106), (125, 107))}[turn])
    drop(*(coin if coin[1] < -5 else (coin[0] + arm, by + coin[1])))   # in the air it no longer moves with the body
    # crumbs left between the moving parts: tiny islands of shirt or tail, tiny holes
    def islands(ok, most, top):
        left = {(x, y) for x in range(56, 132) for y in range(top, 126) if ok(out.get(x, y))}
        while left:
            isle = {left.pop()}; edge = set(isle)
            while edge: edge = (grow(edge) & left); isle |= edge; left -= edge
            if len(isle) <= most and all(56 < x < 131 and top < y < 125 for x, y in isle): fill(out, isle, OUT)
    islands(lambda c: c in SHIRT.values(), 8, 104); islands(lambda c: c in (FSH, FUR), 8, 107); islands(lambda c: c[3] == 0, 5, 84)
    return out

# time runs in ticks of 1/24 s: the breathing moves on every 3 ticks (8 a second, the worker does 12), the actions every 2 (12 a second)
BREATH, ACT = 3, 2
IDLE = [dict()]
BLINK = [dict(eyes=e) for i, e in enumerate(("open", "open", "half", "shut", "shut", "half", "open", "open"))]
EAR = [dict(ear=e) for i, e in enumerate((0, 0, 1, 0, 1, 0, 0, 0))]
# the coin: a dip, a throw, a slow top, the catch; the eyes follow it
_paw = (1, 2, 3, -2, -4, -3, -1, 0, 0, 0, -1, -2, 2, 3, 1, 0); _coin = (1, 2, 3, -8, -20, -29, -35, -38, -38, -35, -29, -19, -4, 3, 1, 0); _turn = (0, 0, 0, 1, 2, 1, 0, 1, 2, 1, 0, 1, 0, 0, 0, 0)
COIN = [dict(paw=_paw[i], coin=(2 if 3 <= i <= 11 else 0, _coin[i]), turn=_turn[i], eyes="up" if 4 <= i <= 11 else "half" if i == 13 else "open") for i in range(16)]
# the purse: two short bounces in the hand, the weight follows a little later
_grip = (0, 1, 2, -3, -5, -3, 1, 2, -3, -5, -3, 1, 2, 1, 0, 0); _bag = (0, 0, 0, 1, 0, -3, -2, 1, 1, 0, -3, -2, 1, 0, 0, 0); _bagx = (0, 0, 0, 0, -1, -1, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0)
PURSE = [dict(grip=_grip[i], bag=_bag[i], bagx=_bagx[i], eyes="purse" if 1 <= i <= 12 else "half" if i == 13 else "open", glint=i in (5, 10)) for i in range(16)]
CLIPS = {"Idle": IDLE, "Blink": BLINK, "Ear": EAR, "Coin": COIN, "Purse": PURSE}
REST = dict(k=0, eyes="open", head=0, ear=0, bag=0, bagx=0, grip=0, paw=0, coin=(0, 0), turn=0, glint=0)
def timeline(clip):
    """Drawings with their length in ticks; always whole breaths, so every clip starts and ends in the same pose"""
    total = 8 * BREATH * math.ceil(len(clip) * ACT / (8 * BREATH)); r = []
    for tick in range(total):
        a = {**REST, **(clip[tick // ACT] if tick // ACT < len(clip) else {}), "k": tick // BREATH % 8}
        if r and r[-1][0] == a: r[-1][1] += 1
        else: r.append([a, 1])
    return r
def frame(a): return fox(**a)
if __name__ == "__main__":
    from concurrent.futures import ProcessPoolExecutor
    f = fox(); save(f, HERE + "/Fox_Trader.png"); done = {}
    import json; lines = {n: timeline(c) for n, c in CLIPS.items()}; length = {n: [d for _, d in l] for n, l in lines.items()}
    with ProcessPoolExecutor(6) as pool: drawn = iter(list(pool.map(frame, [a for l in lines.values() for a, _ in l], chunksize=4)))
    for name, l in lines.items():                       # sheets are eight wide; the lengths go to Fox_Timing.json (ticks of 1/24 s)
        fr = done[name] = [next(drawn) for _ in l]; s = Img(192 * 8, 192 * math.ceil(len(fr) / 8)); [s.paste(m, 192 * (i % 8), 192 * (i // 8), False) for i, m in enumerate(fr)]; save(s, HERE + f"/Fox_{name}.png"); print(name, len(fr), "frames", sum(length[name]) / 24, "s")
    json.dump({"ticksPerSecond": 24, "clips": length}, open(HERE + "/Fox_Timing.json", "w"))
    if len(sys.argv) > 1:
        S = sys.argv[1]; bg = load(S + "/pm_place.png").crop(1480, 380, 170, 110); ticks = [(n, i) for n in ("Idle", "Blink", "Coin", "Ear", "Purse") for i, d in enumerate(length[n]) for _ in range(d)]; gs, cs, last = [], [], None
        for q, key in enumerate(ticks):
            now = key, q // 2 % 8
            if now == last: cs[-1] += 4; continue
            last = now; g = Img(170, 110, list(bg.px)); g.paste(PAWN.crop(192 * now[1], 0, 192, 192), 130 - 96, 92 - 126); g.paste(done[key[0]][key[1]], 55 - 96, 92 - 126); gs.append(g.scale(3)); cs.append(4)
        save_gif(gs, HERE + "/Fox_Preview.gif", cs)
        for n in ("Coin", "Purse", "Blink"):
            fr = done[n]; w = 11; z = Img(w * 84, 100 * math.ceil(len(fr) / w), [(110, 140, 90, 255)] * (w * 84 * 100 * math.ceil(len(fr) / w))); [z.paste(m.crop(54, 38, 84, 98), i % w * 84, i // w * 100) for i, m in enumerate(fr)]; save(z.scale(2), S + f"/npc/{n}.png")
