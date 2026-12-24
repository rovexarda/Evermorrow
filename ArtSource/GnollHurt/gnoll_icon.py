"""Cuts the Gnoll's head out of its idle frame for the kill counters: HudGnoll.png. Run from the project root."""
from px import Img, load, save
K = (22, 28, 46, 255)
POLY = [(68, 58), (68, 87), (79, 87), (88, 80), (90, 85), (93, 91), (111, 104), (120, 104), (126, 93), (126, 58)]
def inside(x, y):
    r = False
    for (x1, y1), (x2, y2) in zip(POLY, POLY[1:] + POLY[:1]):
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1: r = not r
    return r
src = load("Assets/Sprites/Enemy Pack/Gnoll/Gnoll_Idle.png").crop(0, 0, 192, 192); cut = Img(192, 192)
for y in range(192):
    for x in range(192):
        c = src.get(x, y)
        if c[3] == 255 and inside(x + .5, y + .5): cut.put(x, y, c)
YEL = (239, 224, 84, 255)
for y in range(192):                              # slivers of the back under the mane
    for x in range(88):
        if cut.get(x, y) == YEL: cut.put(x, y, (0, 0, 0, 0))
keep, todo = set(), [(105, 85)]                   # drop loose pixels: keep what is joined to the face
while todo:
    x, y = todo.pop()
    if (x, y) in keep or not cut.get(x, y)[3]: continue
    keep.add((x, y)); todo += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
for y in range(192):
    for x in range(192):
        if (x, y) not in keep: cut.put(x, y, (0, 0, 0, 0))
edge = [(x, y) for y in range(192) for x in range(192) if cut.get(x, y)[3] and cut.get(x, y) != K and any(not cut.get(x + i, y + j)[3] for i, j in ((1,0),(-1,0),(0,1),(0,-1)))]
for x, y in edge: cut.put(x, y, K)
on = [(x, y) for y in range(192) for x in range(192) if cut.get(x, y)[3]]
x0, x1, y0, y1 = min(p[0] for p in on), max(p[0] for p in on), min(p[1] for p in on), max(p[1] for p in on)
icon = cut.crop(x0, y0, x1 - x0 + 1, y1 - y0 + 1); save(icon, "Assets/Sprites/UI Elements/Hud/HudGnoll.png"); print(icon.w, icon.h)
import sys
if len(sys.argv) > 1:
    v = Img(120, 60, [(60, 80, 70, 255)] * 7200); v.paste(load("Assets/Sprites/UI Elements/Hud/HudSkull.png"), 4, 8); v.paste(icon, 56, 4); save(v.scale(8), sys.argv[1])
