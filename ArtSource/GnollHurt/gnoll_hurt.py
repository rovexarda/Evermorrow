"""Draws Gnoll_Hurt.png (4 frames: white flash, recoil, two steps back to normal) over the pack's own idle frame,
and Particles_GnollHit.png (three fur tufts, two sparks). Run from the project root: py -3 ArtSource/GnollHurt/gnoll_hurt.py"""
from px import Img, load, save
PACK = "Assets/Sprites/Enemy Pack/"
K = (22, 28, 46, 255); MANE = (109, 94, 81, 255); DARK = (81, 71, 68, 255); LIGHT = (177, 161, 116, 255)
YEL = (239, 224, 84, 255); TAN = (175, 140, 88, 255); PINK = (180, 146, 167, 255); WHITE = (255, 255, 255, 255); CREAM = (255, 244, 200, 255)
TONGUE = (214, 110, 124, 255); SHADOW = (22, 28, 46, 69); N = 192
idle = load(PACK + "Gnoll/Gnoll_Idle.png").crop(0, 0, N, N)

def squint(m):
    for y in range(84, 93):                       # wipe the open eye
        for x in range(102, 111):
            if m.get(x, y)[3] == 255: m.put(x, y, YEL if y < 91 else TAN)
    for x, y in ((102,84),(103,84),(104,85),(105,85),(106,86),(107,86),(108,87),(109,87),   # a tight ">"
                 (102,85),(103,85),(104,86),(105,86),(106,87),(107,87),(108,88),(109,88),
                 (107,88),(106,89),(105,89),(104,90),(103,90),(106,88),(105,90),(104,91),(103,91),(102,91)): m.put(x, y, K)
    for y in range(82, 88):                       # far eye shut
        for x in range(118, 124):
            if m.get(x, y) == WHITE: m.put(x, y, K)

def yelp(m):                                      # the mouth opens: dark gap with a tongue under the teeth
    for y, a, b in ((98,109,114),(99,109,115),(100,110,115),(101,111,115)):
        for x in range(a, b):
            if m.get(x, y)[3] == 255 and m.get(x, y) != WHITE: m.put(x, y, TONGUE if y > 98 else K)

def bristle(m, spikes):                           # tufts of the mane stand up
    for cx, h in spikes:
        for dx in range(-3, 4):
            rise = max(0, round(h * (1 - abs(dx) / 3.5))); x = cx + dx
            top = next((y for y in range(N) if m.get(x, y)[3] == 255), None)
            if top is None or rise == 0: continue
            col = [m.get(x, y) for y in range(top, top + 4)]
            for i, c in enumerate(col): m.put(x, top + i - rise, c)
            for y in range(top + 4 - rise, top + 4): m.put(x, y, MANE)

def pose(m, lean, flash=False):                   # feet stay, the body leans back; the shadow does not move
    out = Img(N, N)
    for y in range(N):
        xs = [x for x in range(N) if m.get(x, y) == SHADOW]
        if xs:
            for x in range(min(xs), max(xs) + 1): out.put(x, y, SHADOW)
    for y in range(N):
        s = round(lean * min(1, max(0, 114 - y) / 50))
        for x in range(N):
            c = m.get(x, y)
            if c[3] < 255: continue
            if flash and c != K: c = CREAM if c in (MANE, DARK, TAN) else WHITE
            out.put(x - s, y, c)
    return out

def dots(m, pts):
    for x, y, c in pts:
        for i, j in ((0,0),(1,0),(0,1)): m.put(x + i, y + j, c)
        m.put(x + 1, y + 1, K)

a = idle.crop(0, 0, N, N); squint(a); yelp(a); bristle(a, ((76, 5), (88, 7), (101, 6), (112, 5)))
b = idle.crop(0, 0, N, N); squint(b); bristle(b, ((88, 3), (101, 3)))
frames = [pose(a, 4, True), pose(a, 8), pose(b, 4), pose(idle, 1)]
dots(frames[1], ((128, 66, MANE), (134, 78, YEL), (122, 56, LIGHT)))
dots(frames[2], ((133, 72, MANE), (138, 88, YEL)))
sheet = Img(N * 4, N)
for i, f in enumerate(frames): sheet.paste(f, i * N, 0, False)
save(sheet, PACK + "Gnoll/Gnoll_Hurt.png")

TUFTS = (("..kk....", ".kmmkk..", "kmmlmmk.", ".kdmmmmk", "..kddmk.", "...kkk.."),
         ("...kk...", ".kkyyk..", "kyyyyyk.", ".kttyyyk", "..kkttk.", "....kk.."),
         (".kk.....", "kmmkkk..", ".kmmmmk.", "..kddk..", "...kk..."))
bits = Img(80, 16); old = load(PACK + "Skull/Particles_SkullHit.png")
for i, t in enumerate(TUFTS):
    for j, row in enumerate(t):
        for x, ch in enumerate(row):
            if ch != ".": bits.put(i * 16 + 4 + x, 5 + j, dict(k=K, m=MANE, d=DARK, l=LIGHT, y=YEL, t=TAN)[ch])
bits.paste(old.crop(48, 0, 32, 16), 48, 0, False)
save(bits, PACK + "Gnoll/Particles_GnollHit.png")

view = Img(N * 4, 100, [(128, 146, 95, 255)] * (N * 4 * 100)); view.paste(sheet.crop(0, 44, N * 4, 100), 0, 0); view.paste(bits, 0, 0)
save(view.scale(3), "ArtSource/GnollHurt/preview.png")
