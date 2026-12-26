"""The four sets on the standing frame and the pieces' small pictures in one image, plus one frame of each set."""
from layers import *
if __name__ == "__main__":
    ls = layers("Idle", 0); g = Img(4 * 100, 168, [(124, 148, 92, 255)] * (400 * 168)); SET = (("Leather", "Wood", "Bronze"),) + tuple((k,) * 3 for k in ("Iron", "Knight", "Guard"))
    for i, (a, s, w) in enumerate(SET):
        m = compose(ls, a.lower(), s.lower(), w.lower()); save(m, f"{HERE}/Warrior_{a}.png"); g.paste(m.crop(52, 34, 100, 100), i * 100, 0)
        for j, (n, k) in enumerate((("Sword", w), ("Shield", s))):
            c = load(f"{HERE}/Icons/{n}_{k}.png"); g.paste(c, i * 100 - 2 + j * 46, 110 + 0)
    save(g.scale(4), HERE + "/Gear_Sheet.png")
