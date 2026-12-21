# Makes the level-up card sprites: rarity ribbons, glow, badge and one picture per perk.
import os
from PIL import Image, ImageDraw, ImageFilter
A = "C:/Users/emira_2o6dr8x/Evermorrow/Assets/Sprites/"
U = A + "UI Elements/"; W = A + "Units/Blue Units/"; OUT = A + "Menu/"

def tint(img, col, k=1.2):
    g = img.convert("LA").convert("RGBA"); c = Image.new("RGBA", img.size, col + (255,))
    m = Image.blend(g, c, min(1, 0.55 * k)); m.putalpha(img.getchannel("A")); return m

rib = Image.open(U + "Sliced/RedRibbon_Sliced.png").convert("RGBA")
for name, col in [("Common", (150, 150, 150)), ("Rare", (70, 140, 220)), ("Epic", (170, 90, 220))]:
    tint(rib, col).save(OUT + f"CardRibbon{name}.png")

# soft glow: a rounded white box, blurred
g = Image.new("RGBA", (360, 440), (255, 255, 255, 0)); d = ImageDraw.Draw(g)
d.rounded_rectangle((70, 70, 290, 370), 30, fill=(255, 255, 255, 255))
g = g.filter(ImageFilter.GaussianBlur(26)); g.save(OUT + "CardGlow.png")

b = Image.new("RGBA", (48, 48), (0, 0, 0, 0)); ImageDraw.Draw(b).rounded_rectangle((0, 0, 47, 47), 12, fill=(255, 255, 255, 255)); b.save(OUT + "CardBadge.png")

def frame(path, i, size=192, tintc=None):
    im = Image.open(path).convert("RGBA").crop((i * size, 0, i * size + size, size))
    im = im.crop(im.getbbox())
    if tintc: im = tint(im, tintc, 0.8)
    return im

def icon(n): return Image.open(U + f"UI Elements/Icons/Icon_{n:02d}.png").convert("RGBA")

Wr = lambda n: W + "Warrior/Warrior_" + n + ".png"
Ar = lambda n: W + "Archer/Archer_" + n + ".png"
Pw = lambda n: W + "Pawn/Pawn_" + n + ".png"
FX = A + "Particle FX/"; PE = A + "Effects/Perks/"
art = {
 "WideArc": frame(Wr("Attack2"), 1), "ThirdEdge": frame(Wr("Attack1"), 2, tintc=(255, 230, 120)),
 "VampiricEdge": frame(Wr("Attack2"), 2, tintc=(220, 60, 60)), "LeapSlam": frame(Wr("HeavyAttack"), 5),
 "Whirlwind": frame(Wr("Whirlwind"), 3), "SwordWave": frame(PE + "Effect_SwordWave.png", 1, 128),
 "Momentum": frame(Wr("Run"), 2), "BoneBurst": frame(FX + "Explosion_01.png", 3),
 "GlassBlade": tint(icon(5), (170, 220, 255), 0.6), "BerserkBlood": frame(Wr("Attack1"), 1, tintc=(230, 50, 50)),
 "PerfectParry": frame(Wr("Guard"), 2, tintc=(255, 255, 230)), "SpikedRim": frame(Wr("Guard"), 1),
 "IronWall": frame(Wr("Guard"), 3, tintc=(150, 160, 175)), "ShieldBash": frame(Wr("ShieldBash"), 3),
 "StoredAnger": frame(Wr("Guard"), 4, tintc=(240, 120, 60)), "FullGuard": icon(6), "Bulldozer": frame(Wr("ShieldBash"), 2),
 "ShadowDash": frame(Wr("Dash"), 3), "GhostBlade": frame(Wr("Dash"), 4, tintc=(200, 230, 255)),
 "Decoy": frame(Wr("Idle"), 0, tintc=(70, 60, 140)), "FleetFoot": frame(Wr("Run"), 3), "TrailOfEmbers": frame(FX + "Fire_02.png", 3, 64),
 "HitAndRun": frame(Wr("Run"), 1, tintc=(255, 220, 120)), "WarCry": frame(Wr("WarCry"), 2),
 "SecondWind": frame(Wr("Idle"), 2, tintc=(110, 220, 120)), "BattleAdrenaline": frame(Wr("Attack1"), 3, tintc=(255, 220, 60)),
 "ToughHide": frame(Wr("Idle"), 1), "PhoenixFeather": frame(PE + "Effect_FireBurst.png", 3, 128),
 "HeartyMeal": icon(4), "MorningArmor": frame(Wr("Guard"), 0, tintc=(120, 180, 255)),
 "Captain": frame(Ar("Idle"), 0), "MarkedPrey": frame(Ar("Shoot"), 4, tintc=(255, 200, 120)),
 "FireArrows": frame(PE + "Effect_FireBurst.png", 2, 128), "MasterBuilder": icon(1),
 "SplitShot": frame(Ar("Shoot"), 5), "FrostArrows": frame(Ar("Shoot"), 3, tintc=(120, 190, 255)),
 "WarDrum": frame(Ar("Shoot"), 2), "BeaconRepair": frame(Ar("Idle"), 2, tintc=(110, 220, 120)),
 "EarlyBird": frame(Pw("Idle"), 0, tintc=(255, 220, 150)), "Lumberjack": frame(Pw("Interact Axe"), 3),
 "DoubleYield": icon(3), "SharpTools": frame(Pw("Interact Pickaxe"), 3), "ButchersHaul": frame(Pw("Interact Knife"), 3),
 "SpoilsOfWar": None,
}
sk = Image.open(U + "Hud/HudSkull.png").convert("RGBA"); sk = sk.crop(sk.getbbox()); sk = sk.resize((sk.width * 34 // sk.height, 34), Image.NEAREST)
co = icon(3); co = co.crop(co.getbbox()); sp = Image.new("RGBA", (co.width + 18, co.height + 14)); sp.alpha_composite(co, (0, 0)); sp.alpha_composite(sk, (sp.width - sk.width, sp.height - sk.height))
art["SpoilsOfWar"] = sp
os.makedirs(OUT + "CardArt", exist_ok=True)
for k, im in art.items():
    s = 4 if max(im.size) <= 40 else 3 if max(im.size) <= 64 else 2 if max(im.size) <= 110 else 1
    im.resize((im.width * s, im.height * s), Image.NEAREST).save(OUT + f"CardArt/{k}.png")
print(len(art), "pictures")
