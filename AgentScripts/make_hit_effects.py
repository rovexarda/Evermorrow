"""Draws the flash of a sword hit (5 frames of 80x80) and makes the low thud under it.
Only the standard library. Run from the project root:  py -3 AgentScripts/make_hit_effects.py"""
import math, random, struct, wave, zlib
N, F = 80, 5
WHITE, CREAM, GOLD, ORANGE = (255, 255, 255, 255), (255, 244, 200, 255), (250, 208, 92, 255), (222, 130, 54, 255)
img = [[(0, 0, 0, 0)] * (N * F) for _ in range(N)]
c = N / 2 - .5

def spike(f, angle, start, length, width, colors):
    """A thin diamond that points away from the middle; colors from the core to the rim."""
    dx, dy = math.cos(angle), math.sin(angle)
    for y in range(N):
        for x in range(N):
            px, py = x - c, y - c
            along = px * dx + py * dy - start
            if not 0 <= along <= length: continue
            t = along / length
            w = width * (t / .25 if t < .25 else (1 - t) / .75)
            side = abs(px * dy - py * dx)
            if side <= max(w, .5): img[y][f * N + x] = colors[min(len(colors) - 1, int(side / max(w, .5) * len(colors)))]

def disc(f, r, color):
    for y in range(N):
        for x in range(N):
            if math.hypot(x - c, y - c) <= r: img[y][f * N + x] = color

RAYS = [(-.45, 1.0), (.35, .85), (1.25, .6), (2.1, .55), (2.85, .75), (3.6, .6), (4.4, .7), (5.25, .65)]
CUT = -.95                                                  # the long diagonal of the blade
for a in (CUT, CUT + math.pi): spike(0, a, -4, 40, 6.5, (WHITE, CREAM, GOLD, ORANGE))
for a, s in RAYS: spike(0, a, 0, 30 * s, 5, (WHITE, CREAM, GOLD, ORANGE))
disc(0, 5, WHITE)
for a in (CUT, CUT + math.pi): spike(1, a, 0, 39, 4.2, (WHITE, CREAM, GOLD))
for a, s in RAYS: spike(1, a, 5, 27 * s, 3, (WHITE, CREAM, GOLD))
disc(1, 6, CREAM); disc(1, 4, WHITE)
for a in (CUT, CUT + math.pi): spike(2, a, 9, 30, 2.6, (CREAM, GOLD))
for a, s in RAYS: spike(2, a, 15 * s + 3, 19 * s, 2.2, (CREAM, GOLD, ORANGE))
for a in (CUT, CUT + math.pi): spike(3, a, 21, 17, 1.6, (GOLD, ORANGE))
for a, s in RAYS: spike(3, a, 25 * s + 3, 10 * s, 1.4, (GOLD, ORANGE))
for a, s in RAYS: spike(4, a, 31 * s + 3, 4, .8, (ORANGE,))

raw = b"".join(b"\0" + b"".join(bytes(p) for p in row) for row in img)
ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
open("Assets/Sprites/Units/Blue Units/Warrior/Hit_Flash.png", "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", N * F, N, 8, 6, 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 9)) + ch(b"IEND", b""))

RATE = 44100
for number, (high, low, length) in enumerate(((330, 98, .15), (300, 90, .17)), 1):
    random.seed(number); phase = noise = 0.0; out = []
    for i in range(int(RATE * length)):
        t = i / RATE
        phase += 2 * math.pi * (low + (high - low) * math.exp(-t * 38)) / RATE
        noise += .45 * (random.uniform(-1, 1) - noise)       # the smack at the very start
        knock = math.sin(2 * math.pi * (high + 90) * t) * math.exp(-t * 55)      # the hard middle of the blow
        v = .8 * math.sin(phase) * math.exp(-t * 26) + .8 * knock + 1.5 * noise * math.exp(-t * 110)
        out.append(math.tanh(1.6 * v) * min(1, i / 20) * min(1, (length - t) / .02))
    top = max(abs(v) for v in out)
    with wave.open(f"Assets/Audio/SFX/hit_thud_{number}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(v / top * 29000)) for v in out))
