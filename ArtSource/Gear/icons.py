"""A small picture of every piece for the shop, swords and shields 56x56 px, armor 80x80 px, taken from the standing warrior's layers."""
from layers import *
if __name__ == "__main__":
    out = HERE + "/Icons"; os.makedirs(out, exist_ok=True); ls = layers("Idle", 0); f = pose("Idle", 0)
    for (slot, kind, side), m in ls.items():
        grip = {"bronze": h('6e5a5a'), "iron": h('506a69'), "knight": D_, "guard": h('886049')}
        px = {(x, y): m.get(x, y) for x in range(192) for y in range(192) if m.get(x, y)[3] == 255}
        if slot == "sword": px = {p: grip[kind] if c == T_ or c == S_ and p in f.hilt else c for p, c in px.items()}
        n = 80 if slot == "armor" else 56
        if slot == "armor":                              # the side that the shield covers: the other shoulder, mirrored
            low = [p for p in f.body]; mid = max(p[0] for p in low) - 17; top = f.chin + 1
            for (x, y), c in list(px.items()):
                if x > mid and y >= top and (2 * mid - x, y) not in px or x > mid and y >= top + 3: px[(2 * mid - x, y)] = c
        if slot == "armor":                              # no gap between chin and collar
            for x in range(70, 115):
                ys = sorted(y for q, y in px if q == x and f.chin - 8 <= y <= f.chin + 12)
                for u, v in zip(ys, ys[1:]):
                    if 1 < v - u < 6: px.update({(x, y): OUT for y in range(u + 1, v)})
        big = max(islands(set(px), N8), key=len); xs = [p[0] for p in big]; ys = [p[1] for p in big]; ox, oy = (min(xs) + max(xs) + 1) // 2 - n // 2, (min(ys) + max(ys) + 1) // 2 - n // 2
        im = Img(n, n, [NONE] * (n * n)); print(slot, kind, max(xs) - min(xs) + 1, max(ys) - min(ys) + 1)
        for x, y in big:
            if 0 <= x - ox < n and 0 <= y - oy < n: im.put(x - ox, y - oy, px[(x, y)])
        save(im, f"{out}/{slot.title()}_{kind.title()}.png")
