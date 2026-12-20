"""Dark left-to-right shade behind the pause menu. Run from the project root: py -3 AgentScripts/make_pause_shade.py"""
import numpy as np
from PIL import Image

x = np.arange(480) * 4 + 2
alpha = np.where(x < 560, .86 - .36 * x / 560, np.maximum(.50 - .22 * (x - 560) / 700, .28))
image = np.zeros((4, 480, 4), 'uint8')
image[...] = (11, 16, 28, 0)
image[..., 3] = (alpha * 255).astype('uint8')
Image.fromarray(image).save('Assets/Sprites/Menu/PauseShade.png')
