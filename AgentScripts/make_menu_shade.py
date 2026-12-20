# Day (left) to night (right) shade with a soft vignette. 2560x1080 so 21:9 screens are covered too.
import numpy as np
from PIL import Image
w, h, s = 640, 270, 4
yy, xx = np.mgrid[0:h, 0:w].astype(float)
x = xx * s - 320; y = yy * s
night = np.clip((x - 760) / 620, 0, 1); night = (night * night * (3 - 2 * night))[..., None]
c = (1 - night) * np.ones(3) + night * np.array([.40, .50, .80])
v = np.clip(np.hypot((x - 960) / 1180, (y - 540) / 720) - .55, 0, 1)[..., None] * .9
c = c * (1 - v) + np.array([.10, .12, .20]) * v
b = np.exp(-((x - 960) / 260) ** 4) * np.clip((y - 560) / 140, 0, 1) * .4
c *= (1 - b)[..., None]
c = c * 255 + np.random.default_rng(1).uniform(-.5, .5, (h, w, 1))      # dither against banding
Image.fromarray(c.round().clip(0, 255).astype('uint8')).save('Assets/Sprites/Menu/MenuShade.png')
