"""Draws the bright sword arc, the pieces that fly off each enemy and the digits of the damage numbers.
Only the standard library. Run from the project root:  py -3 AgentScripts/make_hit_details.py"""
import math, os, random, struct, zlib
DARK = (22, 28, 46, 255); CLEAR = (0, 0, 0, 0)

def save(path, img):
    w = len(img[0]); raw = b"".join(b"\0" + b"".join(bytes(p) for p in row) for row in img)
    ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f: f.write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, len(img), 8, 6, 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 9)) + ch(b"IEND", b""))

def strip(size, frames, height=None): return [[CLEAR] * (size * frames) for _ in range(height or size)]

# ---- sword arc: 5 frames of 192x192, where the blade passes: swing 1 falls from the top to the lower left,
# swing 2 rises from the lower left to the top (drawn falling, the picture is turned over at the end)
N = 192; TAIL, WIDTH = (0, .22, .45, .66, .82), (.21, .18, .13, .08, .04)
random.seed(4); gaps = [random.random() for _ in range(64)]
for swing, start, end in ((1, -100, 150), (2, -150, 95)):
    img = strip(N, 5); A0, A1 = math.radians(start), math.radians(end)
    for f in range(5):
        grow = 1 + .035 * f
        for y in range(N):
            for x in range(N):
                dx, dy = (x - 95.5) / 66 / grow, (y - 95.5) / 59 / grow
                r, a = math.hypot(dx, dy), math.atan2(dy, dx)
                if a < A0: a += 2 * math.pi
                u = (a - A0) / (A1 - A0)
                if not TAIL[f] <= u <= 1 or r > 1: continue
                s = (u - TAIL[f]) / (1 - TAIL[f])                          # 0 at the thin tail, 1 at the blade
                w = WIDTH[f] * s ** .7 * min(1, (1 - s) / .12) ** .5
                depth = (1 - r) / w if w > 0 else 2
                if depth > 1: continue
                if f >= 2 and gaps[int(u * 40)] < .16 * f and depth > .25: continue      # breaks up into streaks
                if f == 4 and gaps[int(u * 40) + 9] < .5: continue
                img[y][f * N + x] = (255, 255, 255, 255) if depth < .42 else (255, 244, 196, 255) if depth < .75 else (246, 205, 104, 255)
    if swing == 2: img = img[::-1]
    save(f"Assets/Sprites/Units/Blue Units/Warrior/Slash_Arc_{swing}.png", img)

# ---- pieces: 3 frames of 24x24 for each enemy
P = 24
def capsule(img, f, x0, y0, x1, y1, r0, r1, color, light=None):
    for y in range(P):
        for x in range(P):
            px, py = x - x0, y - y0; vx, vy = x1 - x0, y1 - y0; t = max(0, min(1, (px * vx + py * vy) / (vx * vx + vy * vy or 1)))
            d = math.hypot(px - vx * t, py - vy * t); r = r0 + (r1 - r0) * t
            if d <= r: img[y][f * P + x] = light if light and (py - vy * t) < -r * .15 else color
def outline(img):
    old = [row[:] for row in img]
    for y in range(P):
        for x in range(len(img[0])):
            if old[y][x][3]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= y + dy < P and 0 <= x + dx < len(img[0]) and (x + dx) // P == x // P and old[y + dy][x + dx][3]: img[y][x] = DARK

BONE, BONE_LIGHT = (200, 168, 118, 255), (239, 225, 171, 255)
img = strip(P, 3)
capsule(img, 0, 6, 16, 17, 7, 1.6, 1.6, BONE, BONE_LIGHT)                                  # a long bone with knobs
for x, y in ((4.5, 15.5), (6.5, 18), (16.5, 5), (19, 7.5)): capsule(img, 0, x, y, x, y, 2.1, 2.1, BONE, BONE_LIGHT)
for i in range(12):                                                                       # a rib
    a = math.radians(200 + i * 13); capsule(img, 1, 12 + 8 * math.cos(a), 16 + 8 * math.sin(a), 12 + 8 * math.cos(a), 16 + 8 * math.sin(a), 1.7, 1.7, BONE, BONE_LIGHT)
capsule(img, 2, 8, 9, 15, 12, 3.4, 2.6, BONE, BONE_LIGHT); capsule(img, 2, 15, 12, 17, 16, 2, .8, BONE, BONE_LIGHT)   # a chip with a tooth
outline(img); save("Assets/Sprites/Enemy Pack/Skull/Pieces_Skull.png", img)

FUR, FUR_LIGHT, MANE = (109, 94, 81, 255), (175, 140, 88, 255), (239, 224, 84, 255)
img = strip(P, 3)
for f, hairs in enumerate((((5, 5, FUR), (9, 3, FUR_LIGHT), (14, 4, FUR), (18, 8, FUR_LIGHT)), ((4, 9, MANE), (8, 4, FUR_LIGHT), (13, 4, MANE)), ((8, 4, FUR), (13, 3, FUR), (17, 7, FUR_LIGHT)))):
    for x, y, c in hairs: capsule(img, f, 11, 17, x, y, 2.6, .5, c)                       # hairs from one root
outline(img); save("Assets/Sprites/Enemy Pack/Gnoll/Pieces_Gnoll.png", img)

DUST = ((207, 187, 133, 255), (233, 229, 178, 255), (159, 151, 106, 255))
img = strip(P, 3)
for f, balls in enumerate((((8, 14, 5), (15, 13, 5.5), (12, 9, 4.5)), ((9, 13, 5), (15, 11, 4)), ((12, 12, 4.5), (17, 14, 2.5)))):
    for x, y, r in balls: capsule(img, f, x, y + 1.2, x, y + 1.2, r, r, DUST[2])
    for x, y, r in balls: capsule(img, f, x, y, x, y, r, r, DUST[0])
    for x, y, r in balls: capsule(img, f, x - 1, y - 1.2, x - 1, y - 1.2, r * .55, r * .55, DUST[1])
save("Assets/Sprites/Enemy Pack/Minotaur/Pieces_Minotaur.png", img)

# ---- digits 0-9: 5x7 dots drawn double, dark rim of 2 pixels
FONT = ("01110 10001 10011 10101 11001 10001 01110", "00100 01100 00100 00100 00100 00100 01110", "01110 10001 00001 00110 01000 10000 11111", "11110 00001 00001 01110 00001 00001 11110",
        "00010 00110 01010 10010 11111 00010 00010", "11111 10000 11110 00001 00001 10001 01110", "00110 01000 10000 11110 10001 10001 01110", "11111 00001 00010 00100 01000 01000 01000",
        "01110 10001 10001 01110 10001 10001 01110", "01110 10001 10001 01111 00001 00010 01100")
W, H = 14, 18; img = strip(W, 10, H)
for n, rows in enumerate(FONT):
    dots = {(2 + c * 2 + i, 2 + r * 2 + j) for r, row in enumerate(rows.split()) for c, on in enumerate(row) if on == "1" for i in (0, 1) for j in (0, 1)}
    for x, y in dots:
        for i in range(-2, 3):
            for j in range(-2, 3):
                if abs(i) + abs(j) < 4 and 0 <= x + i < W and 0 <= y + j < H: img[y + j][n * W + x + i] = DARK
    for x, y in dots: img[y][n * W + x] = (255, 255, 255, 255)
save("Assets/Resources/Fx/DamageDigits.png", img)
