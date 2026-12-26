"""Leather set in motion at the game's own speed (12 images a second): idle, run, two-hit combo.  py -3 ArtSource/Gear/preview.py"""
from gear import *
from gif import save_gif
A = {n: load(f"{HERE}/Leather_{n}.png") for n in FRAMES}; get = lambda n, i: A[n].crop(192 * i, 0, 192, 192)
frames = []
for t in range(48):
    g = Img(350, 118, [(124, 148, 92, 255)] * (350 * 118)); k = t % 16
    g.paste(get("Idle", k // 2).crop(48, 44, 100, 112), 0, 3); g.paste(get("Run", t % 6).crop(48, 44, 100, 112), 100, 3)
    a = get("Attack1", k) if k < 4 else get("Attack2", k - 4) if k < 8 else get("Idle", (k - 8) // 2)
    g.paste(a.crop(30, 40, 140, 118), 206, 0); frames.append(g.scale(3))
save_gif(frames, HERE + "/Leather_Preview.gif", 8)
save(frames[2], HERE + "/_check.png")
