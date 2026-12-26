"""All 64 mixes in all 68 frames: enclosed one-pixel holes, loose dark or colored specks close to the body, and what the cell edge cuts."""
from layers import *
def cells(name):
    im = load(HERE + f"/../../Assets/Resources/Gear/{name}.bytes"); return im
def look(key):
    ls = layers(*key); bad = []
    for a in ARMORS:
        for s in SHIELD_KINDS:
            for w in SWORD_KINDS:
                m = compose(ls, a, s, w); px = m.px; holes = 0; solid = {(q % 192, q // 192) for q, c in enumerate(px) if c[3] == 255}
                hole = [(x + 1, y) for x, y in solid if (x + 1, y) not in solid and (x + 2, y) in solid and (x + 1, y - 1) in solid and (x + 1, y + 1) in solid]
                specks = [min(r) for r in islands(solid, N8) if len(r) < 5]
                bad.append((len(hole), len(specks), (a, s, w), hole[:4], specks[:4]))
    o = SHEETS[key[0]].crop(192 * key[1], 0, 192, 192); so = {(x, y) for x in range(192) for y in range(192) if o.get(x, y)[3] == 255}
    oh = sum((x + 1, y) not in so and (x + 2, y) in so and (x + 1, y - 1) in so and (x + 1, y + 1) in so for x, y in so); os_ = sum(len(r) < 5 for r in islands(so, N8))
    return key, max(b[0] for b in bad), max(b[1] for b in bad), oh, os_, max(bad)[2:], max(bad, key=lambda b: b[1])[2:]
if __name__ == "__main__":
    with Pool(8) as p:
        for r in sorted(p.imap_unordered(look, list(INDEX)), key=lambda r: INDEX[r[0]]):
            if r[1] > r[3] or r[2] > r[4]: print(r[0], "holes", r[1], "(pack", r[3], ") specks", r[2], "(pack", r[4], ")", r[5] if r[1] > r[3] else "", r[6] if r[2] > r[4] else "")
    print("checked", len(INDEX) * 64)
