"""Cuts the HUD sprites out of the Tiny Swords sheets. Run from the project root: py -3 AgentScripts/make_hud_sprites.py"""
import os
import numpy as np
from PIL import Image

UI = 'Assets/Sprites/UI Elements/UI Elements/'
OUT = 'Assets/Sprites/UI Elements/Hud/'
os.makedirs(OUT, exist_ok=True)
load = lambda path: Image.open(path).convert('RGBA')

def join(sheet, parts, name):
    image = Image.new('RGBA', (sum(p[2] - p[0] for p in parts), parts[0][3] - parts[0][1]))
    x = 0
    for part in parts:
        image.paste(sheet.crop(part), (x, 0))
        x += part[2] - part[0]
    image.save(OUT + name)

# wooden bar, stretched in the middle (border 24)
join(load(UI + 'Bars/BigBar_Base.png'), [(40, 9, 64, 60), (128, 9, 192, 60), (256, 9, 280, 60)], 'HudBar.png')

# yellow version of the red fill
fill = np.asarray(load(UI + 'Bars/BigBar_Fill.png').crop((0, 20, 64, 44))).copy()
shade = .62 + .38 * np.clip(fill[..., 1:2] / 255 * 2, 0, 1)
fill[..., :3] = np.array([255, 206, 84]) * shade
Image.fromarray(fill).save(OUT + 'HudEnergyFill.png')

# ribbons, stretched in the middle (border 64)
ribbons = load(UI + 'Ribbons/SmallRibbons.png')
for name, row in (('HudRibbonNight.png', 0), ('HudRibbonDay.png', 4)):
    y = row * 64
    join(ribbons, [(0, y, 64, y + 64), (128, y, 192, y + 64), (256, y, 320, y + 64)], name)

# the Skull's head
head = np.asarray(load('Assets/Sprites/Enemy Pack/Skull/Skull_Idle.png').crop((81, 58, 122, 92))).copy()
head[29:, :16] = 0
head[29:, 30:] = 0
head[26:, 36:] = 0
Image.fromarray(head).save(OUT + 'HudSkull.png')
