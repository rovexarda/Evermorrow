"""Draws the parts of the half clock at the top of the screen: its day and night face, the sun and the moon.
Only the standard library. Run from the project root:  py -3 AgentScripts/make_half_clock.py"""
import math, random, struct, zlib
OUT = "Assets/Sprites/UI Elements/Hud/"
W, H, CX, CY, FACE, RIM = 108, 62, 53.5, -0.5, 40, 48          # the flat side is the top edge
h = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
INK, GOLD, GOLD2, GOLD3 = h("161C2E"), h("F2D15C"), h("D29A3A"), h("96642F")
W1, W2, W3 = h("E0A56A"), h("C07F4C"), h("9C5F3E")
B = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

def save(name, p):
    raw = b"".join(b"\0" + b"".join(bytes(c) for c in r) for r in p)
    ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(OUT + name + ".png", "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", len(p[0]), len(p), 8, 6, 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 9)) + ch(b"IEND", b""))

def face(night):
    p = [[(0, 0, 0, 0)] * W for _ in range(H)]
    sky = [h(c) for c in (("1B2440", "243056", "2E3E6B", "3C5183") if night else ("5BA9C9", "7DC0D2", "A6D6D6", "F1E3B0"))]
    hills = (h("22434A"), h("2C5757")) if night else (h("6E9A48"), h("8FB854"))
    for y in range(H):
        for x in range(W):
            d = math.hypot(x - CX, y - CY)
            if d <= FACE:
                k = y / 8.5; k = int(k) + (1 if k % 1 > .7 + .3 * B[y % 4][x % 4] / 16 else 0); p[y][x] = sky[min(3, k)]
                for c, base, am, ph in ((hills[0], 27, 2.6, 0.4), (hills[1], 31.5, 1.8, 2.6)):
                    if y >= base + am * math.sin(x * .13 + ph): p[y][x] = c
            elif d <= RIM:
                t = (d - FACE) / (RIM - FACE); lit = (-(x - CX) * .8 - (y - CY) * .6) / d * (1 if t > .5 else -1)
                p[y][x] = INK if t < .14 or t > .84 else GOLD if lit > .15 else GOLD3 if lit < -.6 else GOLD2
    if night:
        for x, y in ((24, 8), (31, 17), (40, 6), (46, 21), (60, 9), (68, 20), (77, 7), (82, 15), (36, 24), (55, 15), (72, 12), (20, 4), (88, 4)): p[y][x] = h("FFFAEB")
    else:
        for x, y, w in ((28, 9, 9), (30, 7, 5), (68, 16, 11), (71, 14, 5), (48, 5, 7)):
            for i in range(w): p[y][x + i] = p[y + 1][x + i] = h("E9F6F2")
    x0, x1, y0, y1 = 4, 103, 41, 60                                       # the wooden sign with the day
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            edge = x in (x0, x1) or y in (y0, y1)
            if (x in (x0, x1)) and (y in (y0, y1)): continue
            p[y][x] = INK if edge else W1 if y <= y0 + 2 else W3 if y >= y1 - 2 else W2
    random.seed(7)
    for _ in range(13):
        x, y = random.randint(x0 + 3, x1 - 14), random.randint(y0 + 5, y1 - 4)
        for i in range(random.randint(4, 10)): p[y][x + i] = W3
    for x in (x0 + 4, x1 - 5):
        for i in (0, 1): p[50][x + i] = p[51][x + i] = INK
    return p

def ball(night):
    n = 17; c = 8; p = [[(0, 0, 0, 0)] * n for _ in range(n)]
    for y in range(n):
        for x in range(n):
            d = math.hypot(x - c, y - c)
            if night:
                if d <= 6.4: p[y][x] = h("4A5478")
                if d <= 5.4: p[y][x] = h("7E8AB0") if math.hypot(x - c - 3.2, y - c + 2) <= 4.7 else h("E8E9F5")
            else:
                if d <= 5.6: p[y][x] = GOLD3
                if d <= 4.6: p[y][x] = GOLD
                if math.hypot(x - c + 1.4, y - c + 1.4) <= 2: p[y][x] = h("FFF0A8")
    if not night:
        for x, y in ((8, 0), (8, 1), (8, 15), (8, 16), (0, 8), (1, 8), (15, 8), (16, 8), (2, 2), (3, 3), (14, 2), (13, 3), (2, 14), (3, 13), (14, 14), (13, 13)): p[y][x] = GOLD
    return p

save("ClockDay", face(False)); save("ClockNight", face(True)); save("ClockSun", ball(False)); save("ClockMoon", ball(True))
