# Makes XpFill.png (blue version of the health bar fill) and TowerArea.png (dashed pixel ring around a tower).
# Run from the project folder: py -3 AgentScripts/make_level_sprites.py
import colorsys
import math
from PIL import Image

fill = Image.open('Assets/Sprites/UI Elements/UI Elements/Bars/BigBar_Fill.png').convert('RGBA')
for y in range(fill.height):
    for x in range(fill.width):
        r, g, b, a = fill.getpixel((x, y))
        if a == 0:
            continue
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        r, g, b = colorsys.hsv_to_rgb(0.56 if v > 0.9 else 0.60, s * 0.95, v)
        fill.putpixel((x, y), (round(r * 255), round(g * 255), round(b * 255), a))
fill.save('Assets/Sprites/Menu/XpFill.png')

# drawn small and scaled up 4 times, so the pixels match the art of the game
size, dashes = 64, 16
ring = Image.new('RGBA', (size, size), (255, 255, 255, 0))
for y in range(size):
    for x in range(size):
        dx, dy = x - size / 2 + 0.5, y - size / 2 + 0.5
        distance = math.hypot(dx, dy)
        dash = (math.atan2(dy, dx) / (2 * math.pi) * dashes) % 1 < 0.62
        if 30.5 <= distance <= 32 and dash:
            ring.putpixel((x, y), (255, 255, 255, 255))
        elif distance < 30.5:
            ring.putpixel((x, y), (255, 255, 255, 46))
ring.resize((size * 4, size * 4), Image.NEAREST).save('Assets/Sprites/Menu/TowerArea.png')
