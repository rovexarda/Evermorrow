"""Draws over the pack's own Minotaur frames: Minotaur_Stunned.png (8 frames, loops), Minotaur_Hurt.png (4 frames),
Particles_MinotaurHit.png and the kill counter icon HudMinotaur.png. Run from the project root."""
import math
from px import Img, load, save
PACK = "Assets/Sprites/Enemy Pack/"; OUT = PACK + "Minotaur/"; N = 320
K = (22, 28, 46, 255); GREY = (102, 114, 121, 255); TEAL = (120, 167, 171, 255); DEEP = (87, 96, 100, 255); SHADOW = (22, 28, 46, 69)
WHITE = (255, 255, 255, 255); PALE = (212, 226, 224, 255); STAR = (255, 249, 119, 255); GOLD = (232, 176, 72, 255); NONE = (0, 0, 0, 0)

def frame(sheet, k): return load(OUT + sheet).crop(k * N, 0, N, N)

def wipe_eyes(m, dx, dy):                         # smooth both eye sockets
    for x0, x1, y0, y1 in ((160, 174, 129, 143), (176, 188, 131, 141)):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if m.get(x + dx, y + dy)[3] == 255: m.put(x + dx, y + dy, GREY if y < 141 else TEAL)

def eyeball(m, cx, cy, r, angle):                 # wide open, the pupil rolls around
    for y in range(cy - r - 1, cy + r + 2):
        for x in range(cx - r - 1, cx + r + 2):
            d = math.hypot(x - cx, y - cy)
            if d <= r + 1.1: m.put(x, y, K if d > r + .1 else WHITE)
    px, py = round(cx + math.cos(angle) * (r - 1.6)), round(cy + math.sin(angle) * (r - 1.6))
    for i in (0, 1):
        for j in (0, 1): m.put(px + i - (px > cx), py + j - (py > cy), K)

def star(m, cx, cy, size):
    shape = {(x, y) for x in range(-size, size + 1) for y in range(-size, size + 1) if abs(x) + abs(y) <= size and min(abs(x), abs(y)) <= 1}
    for x, y in shape:
        for i, j in ((1,0),(-1,0),(0,1),(0,-1)):
            if (x + i, y + j) not in shape: m.put(cx + x + i, cy + y + j, K)
    for x, y in shape: m.put(cx + x, cy + y, GOLD if y > 0 and abs(x) + abs(y) >= size - 1 else STAR)

def shadow_of(m):
    out = Img(N, N)
    for y in range(N):
        xs = [x for x in range(N) if m.get(x, y) == SHADOW]
        if xs:
            for x in range(min(xs), max(xs) + 1): out.put(x, y, SHADOW)
    return out

def bend(m, lean, feet, fixed=lambda x, y: False, recolor=None):   # the feet stay, the body leans to the left
    out = Img(N, N)
    for y in range(N):
        s = round(lean * max(0, feet - y) / 100)
        for x in range(N):
            c = m.get(x, y)
            if c[3] < 255: continue
            out.put(x if fixed(x, y) else x - s, y, recolor(c) if recolor else c)
    return out

# ---------- stunned: the hammer lies on the ground, the head sways, stars circle around the horns ----------
base = frame("Minotaur_Attack.png", 5)
EDGE = [(68, 170), (64, 178), (61, 186), (60, 193), (63, 201)]   # the hammer's left edge; the swoosh of the attack is cut off
for x in range(48, 70):
    for y in range(140, 170):
        if x < 66: base.put(x, y, NONE)
last = None
for (xa, ya), (xb, yb) in zip(EDGE, EDGE[1:]):
    for y in range(ya, yb):
        x = round(xa + (xb - xa) * (y - ya) / (yb - ya))
        for i in range(48, x): base.put(i, y, NONE)
        for i in range(x, max(x, last if last is not None else x) + 1): base.put(i, y, K)   # unbroken outline
        for i in range(x + 1, 74):                                   # fill the gap between the edge and the block
            if base.get(i, y)[3] < 255: base.put(i, y, (120, 158, 156, 255))
        last = x
for x in range(48, 63): base.put(x, 201, NONE)
wipe_eyes(base, 0, 0)
stunned = Img(N * 8, N)
for k in range(8):
    turn = 2 * math.pi * k / 8; m = base.crop(0, 0, N, N)
    eyeball(m, 167, 136, 4, turn); eyeball(m, 183, 136, 3, turn + 2.4)
    lean = 5 * math.sin(turn); body = bend(m, lean, 165)
    f = shadow_of(base); front = []
    for n in range(3):
        a = 2 * math.pi * (n / 3 + k / 24); at = (round(170 - lean + 33 * math.cos(a)), round(98 + 8 * math.sin(a)), 5 if math.sin(a) > 0 else 4)
        front.append(at) if math.sin(a) > 0 else star(f, *at)
    f.paste(body, 0, 0)
    for at in front: star(f, *at)
    stunned.paste(f, k * N, 0, False)
save(stunned, OUT + "Minotaur_Stunned.png")

# ---------- hurt ----------
idle = frame("Minotaur_Idle.png", 0); ouch = idle.crop(0, 0, N, N); wipe_eyes(ouch, 5, -3)
for cx, side in ((172, 1), (188, -1)):            # > <
    for i in range(-4, 5):
        for t in (0, 1): ouch.put(cx + side * (3 - abs(i)) , 132 + i + t, K)
def flash(c): return K if c == K else WHITE if sum(c[:3]) > 380 else PALE
poses = [bend(ouch, 4, 195, recolor=flash), bend(ouch, 9, 195), bend(ouch, 5, 195), bend(idle, 1, 195)]
hurt = Img(N * 4, N)
for k, p in enumerate(poses):
    f = shadow_of(idle); f.paste(p, 0, 0); hurt.paste(f, k * N, 0, False)
save(hurt, OUT + "Minotaur_Hurt.png")

TUFTS = (("..kk....", ".kttkk..", "kttgttk.", ".kdttttk", "..kddtk.", "...kkk.."),
         ("...kk...", ".kkggk..", "kgggggk.", ".kdgggdk", "..kkddk.", "....kk.."), (".kk.....", "kttkkk..", ".kttttk.", "..kddk..", "...kk..."))
bits = Img(80, 16)
for i, t in enumerate(TUFTS):
    for j, row in enumerate(t):
        for x, ch in enumerate(row):
            if ch != ".": bits.put(i * 16 + 4 + x, 5 + j, dict(k=K, t=TEAL, g=GREY, d=DEEP)[ch])
bits.paste(load(PACK + "Skull/Particles_SkullHit.png").crop(48, 0, 32, 16), 48, 0, False); save(bits, OUT + "Particles_MinotaurHit.png")

# ---------- icon ----------
POLY = [(141, 90), (141, 124), (139, 127), (150, 141), (158, 151), (172, 153), (175, 170), (197, 170), (202, 150), (201, 141), (205, 128), (209, 118), (209, 90)]
def inside(x, y):
    r = False
    for (x1, y1), (x2, y2) in zip(POLY, POLY[1:] + POLY[:1]):
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1: r = not r
    return r
cut = Img(N, N); keep, todo = set(), [(172, 120)]
while todo:
    x, y = todo.pop()
    if (x, y) in keep or idle.get(x, y)[3] < 255 or not inside(x + .5, y + .5): continue
    keep.add((x, y)); todo += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
for x, y in keep: cut.put(x, y, K if any((x + i, y + j) not in keep for i, j in ((1,0),(-1,0),(0,1),(0,-1))) else idle.get(x, y))
x0, y0 = min(p[0] for p in keep), min(p[1] for p in keep); w, h = max(p[0] for p in keep) - x0 + 1, max(p[1] for p in keep) - y0 + 1
icon = cut.crop(x0, y0, w, h); save(icon, "Assets/Sprites/UI Elements/Hud/HudMinotaur.png"); print("icon", w, h)

view = Img(190 * 4, 180 * 3, [(128, 146, 95, 255)] * (190 * 4 * 180 * 3))
for k in range(8): view.paste(stunned.crop(k * N + 45, 75, 190, 175), k % 4 * 190, k // 4 * 180)
for k in range(4): view.paste(hurt.crop(k * N + 45, 75, 190, 140), k * 190, 360)
view.paste(bits, 0, 360); view.paste(icon, 118, 400 + 60)
save(view.scale(3), "ArtSource/Minotaur/preview.png")
