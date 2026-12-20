"""Light and shade of the sunrise screen. Run from the project root: py -3 AgentScripts/make_sunrise_sprites.py"""
import numpy as np
from PIL import Image

OUT = 'Assets/Sprites/Menu/'


def save(name, rgb, alpha):
    image = np.zeros(alpha.shape + (4,), 'uint8')
    image[..., :3] = np.clip(rgb, 0, 255)
    image[..., 3] = np.clip(alpha * 255, 0, 255)
    Image.fromarray(image).save(OUT + name + '.png')


# dark top and bottom, so the ribbon and the results are readable
y = np.arange(270)[:, None] * 4 + np.zeros((1, 4))
shade = np.where(y < 380, .45 * (1 - y / 380), np.where(y > 680, .66 * np.minimum((y - 680) / 160, 1), 0))
save('SunriseShade', np.array([20, 14, 26]), shade)

# cool shadow on the left, warm light from the top right
yy, xx = np.mgrid[0:270, 0:480] * 4.
t = np.clip(1.1 - np.hypot((xx - 1920) / 2100, (yy + 60) / 1500), 0, 1)
rgb = np.array([38, 34, 92]) * (1 - t[..., None]) + np.array([255, 176, 74]) * t[..., None]
save('SunriseGlow', rgb, .34 * np.abs(t - .42) / .58 + .06)

# sun rays, starting in the top right corner
n = 512
yy, xx = np.mgrid[0:n, 0:n]
dx, dy = n - xx, yy + 1
angle = np.degrees(np.arctan2(dy, dx))
distance = np.hypot(dx, dy) / n
rays = np.zeros((n, n))
for centre, width, power in ((20, 4, .8), (31, 2.2, .55), (42, 5.5, 1), (54, 2.6, .6), (66, 4, .8)):
    rays = np.maximum(rays, power * np.clip(1.4 * (1 - np.abs(angle - centre) / width), 0, 1))
save('SunriseRays', np.array([255, 226, 150]), .30 * rays * np.clip(1.05 - distance, 0, 1) * np.clip(distance * 5, 0, 1))
