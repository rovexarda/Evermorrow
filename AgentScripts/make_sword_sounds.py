"""Makes the hit sound of each of the four swords and the footsteps on grass (synth of gemini_sound_lab.py).

  py -3 AgentScripts/make_sword_sounds.py           writes the wav files into Assets/Audio/SFX
  py -3 AgentScripts/make_sword_sounds.py check [model ...]     sends them to Gemini and prints its answer
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gemini_sound_lab as lab

def noise(gain, length, decay, low0, low1, high, attack=.001, start=0, **more):
    return dict(type="noise", gain=gain, length=length, decay=decay, lowpass_start=low0, lowpass_end=low1, highpass=high, attack=attack, start=start, **more)
def body(gain, f0, f1, decay, drive=1.5, start=0):
    return dict(type="triangle", gain=gain, length=decay * 5, decay=decay, freq_start=f0, freq_end=f1, sweep_time=.025, drive=drive, attack=.001, start=start)
def metal(gain, base, decay, ratios, start=.002):
    return dict(type="modal", gain=gain, length=decay * 5, freq_start=base, freq_end=base, start=start,
                partials=[dict(ratio=r, gain=1 / (1 + i * .55), decay=decay / (1 + i * .45)) for i, r in enumerate(ratios)])

# length, variants, loudness of the loudest 60 ms, recipe
SOUNDS = {
    # a plain, short and dull knock: soft metal with a little grit
    "hit_bronze": (.22, 3, .20, [noise(.9, .05, .012, 6000, 1800, 500, drive=2), body(.6, 260, 150, .025), metal(.42, 1130, .06, [1, 1.37, 1.93, 2.71, 3.6])]),
    # heavier and lower, with a rough iron clank: this sword pushes far
    "hit_iron": (.34, 3, .22, [noise(1, .06, .014, 8000, 1500, 300, drive=3), body(1, 250, 105, .055, 2.5), metal(.42, 920, .07, [1, 1.34, 1.87, 2.63, 3.4, 4.7])]),
    # sharp steel: a slicing bite with weight under it and a short bright ring
    "hit_knight": (.4, 3, .23, [noise(1, .09, .024, 14000, 4000, 1500, attack=.002, drive=1), body(1.4, 240, 95, .065, 3), metal(.32, 1730, .075, [1, 1.36, 1.83, 2.41, 3.27, 4.4])]),
    # a broad blade cleaves: a long tearing slice over a deep chop
    "hit_guard": (.42, 3, .24, [noise(.85, .3, .06, 7000, 900, 600, attack=.005, resonance=.1), body(1.1, 210, 85, .08, 3), noise(.5, .05, .012, 3000, 900, 100),
                                metal(.2, 760, .08, [1, 1.33, 2.17, 3.1, 4.6], .01)]),
    # soft turf under the shoe, and a few blades of grass that brush it; nothing sharp
    "step": (.26, 4, .10, [body(.4, 135, 85, .03, .3), noise(.7, .16, .035, 650, 260, 80, attack=.014),
                           noise(.3, .2, .045, 1500, 700, 350, attack=.03, start=.015), noise(.16, .12, .03, 2200, 1100, 600, attack=.02, start=.08)]),
}
USES = {"hit_bronze": "hit of the simple starting bronze sword: the weakest", "hit_iron": "hit of the heavy iron sword that pushes enemies far away",
        "hit_knight": "hit of the fine steel knight sword", "hit_guard": "hit of the big falchion, the best and widest blade",
        "step": "footstep on grass, repeats every 0.27 s while walking, must stay discreet"}

def make():
    for name, (length, count, loud, layers) in SOUNDS.items():
        for v in range(count):
            x = lab.match(lab.render({"length": length, "pitch_spread": .05, "room": .06, "layers": layers}, None, v, 1), loud)
            with open(f"{lab.SFX}{name}_{v + 1}.wav", "wb") as f: f.write(lab.wav_bytes(x))
            print(name, v + 1, f"{len(x) / lab.RATE:.2f} s, loudness {lab.loudness(x):.3f}, peak {max(map(abs, x)):.2f}")

def check():
    bones = [lab.load(p) for p in lab.files("skull_hit")]
    def mixed(name):   # as heard in the game: together with the bones of the enemy
        clips = []
        for i, p in enumerate(lab.files(name)):
            a, b = lab.load(p), bones[i % len(bones)]
            clips.append([.6 * (a[k] if k < len(a) else 0) + .584 * (b[k] if k < len(b) else 0) for k in range(max(len(a), len(b)))])
        return clips
    def walk():
        clips, gap = [lab.load(p) for p in lab.files("step")], int(.27 * lab.RATE); out = [0.0] * (gap * 13)
        for i in range(12):
            for k, v in enumerate(clips[(i * 3 + i // 4) % 4]): out[i * gap + k] += v
        return lab.wav_bytes(out)
    parts = [f"You are a strict senior game sound designer. The game is {lab.GAME}\nEach file plays the variants of one sound with silence between them. For the four sword hits you first hear the hit alone, then mixed with the enemy's bone sound as in the game."]
    for n in SOUNDS:
        parts += [f"Sound '{n}'. Use: {USES[n]}.", walk() if n == "step" else lab.audition([lab.load(p) for p in lab.files(n)])]
        if n != "step": parts += [f"'{n}' mixed with the bones:", lab.audition(mixed(n))]
    parts.append('Answer with JSON only: {"<sound id>": {"score": 1-10, "hear": "max 12 words", "fault": "clicks, clipping, cut off end, harshness or none", "fix": "max 20 words"}, ..., '
                 '"swords_differ": {"score": 1-10, "why": "can a player tell the four swords apart in the mix, and do they get stronger from bronze to guard"}}')
    ask = lab.Ask()
    for model in sys.argv[2:] or lab.MODELS:
        answer = ask.json(parts, model)
        if answer: print(model, json.dumps(answer, indent=1, ensure_ascii=False))

if __name__ == "__main__": check() if "check" in sys.argv else make()
