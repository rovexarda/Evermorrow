"""Makes every game sound: effects and two seamless music loops.
Run from the project root:  py -3 AgentScripts/make_game_audio.py
Sheep voices are real recordings by Friendly Free Sounds ("Sheep Sound Effects (Baa)"), credited in the game.
"""
import json, os, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(7)
SFX_DIR, MUSIC_DIR = "Assets/Audio/SFX", "Assets/Audio/Music"
SHEEP = "ArtSource/Audio/sheep_source.wav"

def t_axis(d): return np.arange(int(d * SR)) / SR
def midi(m): return 440.0 * 2 ** ((m - 69) / 12)

def env(d, a=0.005, r=0.1, sustain=1.0):
    t = t_axis(d); e = np.ones_like(t) * sustain
    if a > 0: e = np.minimum(e, t / a)
    rel = np.clip((d - t) / max(r, 1e-4), 0, 1)
    return e * rel

def expdec(d, k): return np.exp(-t_axis(d) * k)

def lowpass(x, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x); acc = 0.0
    for i in range(len(x)):
        acc = (1 - a) * x[i] + a * acc; y[i] = acc
    return y

def lp_fft(x, cutoff, slope=2):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(X / (1 + (f / cutoff) ** (2 * slope)) ** 0.5, len(x))

def hp_fft(x, cutoff, slope=2):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR) + 1e-6
    return np.fft.irfft(X / (1 + (cutoff / f) ** (2 * slope)) ** 0.5, len(x))

def bp_fft(x, lo, hi): return hp_fft(lp_fft(x, hi), lo)

def noise(d): return rng.uniform(-1, 1, int(d * SR))

def pluck(freq, d, bright=0.5, decay=0.996):
    p = int(SR / freq); n = int(d * SR)
    y = np.zeros(n + p); y[:p] = lp_fft(rng.uniform(-1, 1, p), 2000 + 6000 * bright)
    for s in range(p, n + p, p):
        prev = y[s - p:s]
        y[s:s + p] = (0.5 * (prev + np.roll(prev, 1)) * decay)[: len(y[s:s + p])]
    out = y[p:]
    return out / (np.abs(out).max() + 1e-9) * env(d, 0.001, 0.05)

def pulse(freq, d, duty=0.25):
    ph = (t_axis(d) * freq) % 1.0
    return np.where(ph < duty, 1.0, -1.0) - (2 * duty - 1)

def saw(freq, d, detune=0.0):
    t = t_axis(d)
    return 2 * ((t * freq * (1 + detune)) % 1.0) - 1

def tri(freq, d):
    ph = (t_axis(d) * freq) % 1.0
    return 4 * np.abs(ph - 0.5) - 1

# ---------------- drums ----------------
def kick(gain=1.0):
    d = 0.35; t = t_axis(d)
    f = 50 + 110 * np.exp(-t * 30)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * expdec(d, 9) * gain

def snare():
    d = 0.22
    return (bp_fft(noise(d), 1500, 7000) * expdec(d, 18) * 0.7
            + np.sin(2 * np.pi * 190 * t_axis(d)) * expdec(d, 25) * 0.5)

def hat(d=0.05): return hp_fft(noise(d), 7000) * expdec(d, 60)

def tom(freq=90, d=0.6):
    t = t_axis(d); f = freq * (1 + 0.6 * np.exp(-t * 18))
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * expdec(d, 5)
    return body + lp_fft(noise(d), 900) * expdec(d, 20) * 0.4

def boom(d=3.0):
    t = t_axis(d); f = 32 + 60 * np.exp(-t * 6)
    return (np.sin(2 * np.pi * np.cumsum(f) / SR) * expdec(d, 1.6)
            + lp_fft(noise(d), 300) * expdec(d, 3) * 0.6)


def load_clip(path, start, end):
    w = wave.open(path); sr = w.getframerate(); ch = w.getnchannels()
    w.setpos(int(start * sr)); raw = w.readframes(int((end - start) * sr))
    x = np.frombuffer(raw, "<i2").reshape(-1, ch).mean(1) / 32768
    x = np.interp(np.arange(int(len(x) * SR / sr)) * sr / SR, np.arange(len(x)), x)
    f = int(0.03 * SR); x[:f] *= np.linspace(0, 1, f); x[-int(0.12 * SR):] *= np.linspace(1, 0, int(0.12 * SR))
    return x / (np.abs(x).max() + 1e-9)

def step():
    d = 0.08
    return bp_fft(noise(d), 300, 2500) * expdec(d, 45)

def thunk(freq, d, k):
    t = t_axis(d); f = freq * (1 + 0.5 * np.exp(-t * 40))
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * expdec(d, k)

def chop():
    return (thunk(170, 0.25, 22) + bp_fft(noise(0.25), 800, 4000) * expdec(0.25, 35) * 0.8
            + bp_fft(noise(0.25), 2500, 9000) * expdec(0.25, 90) * 0.5)

def clink():
    d = 0.45; t = t_axis(d)
    ring = sum(np.sin(2 * np.pi * f * t) * expdec(d, k) for f, k in ((1850, 14), (2730, 18), (4110, 24), (5390, 30)))
    return ring * 0.35 + thunk(120, d, 30) * 0.6 + hp_fft(noise(d), 3000) * expdec(d, 80) * 0.5

def tree_fall():
    d = 1.4; t = t_axis(d)
    creak = lp_fft(saw(90, d) * (1 + 0.5 * np.sin(2 * np.pi * 7 * t)), 1200) * env(d, 0.05, 0.3) * np.clip(1 - t / 0.6, 0, 1) * 0.25
    leaves = bp_fft(noise(d), 2000, 9000) * np.exp(-((t - 0.45) / 0.3) ** 2) * 0.35
    impact = np.zeros_like(t); i = int(0.35 * SR); th = thunk(70, d - 0.35, 7)
    impact[i:i + len(th)] = th + lp_fft(noise(d - 0.35), 400)[:len(th)] * expdec(d - 0.35, 8) * 0.6
    c = chop()
    return np.pad(c, (0, len(t) - len(c))) + creak + leaves + impact

def sparkle(d=1.0):
    out = np.zeros(int(d * SR))
    for j in range(7):
        s = int(j * 0.09 * SR); f = midi(86 + [0, 4, 7, 12, 7, 12, 16][j]); dd = d - j * 0.09
        tone = np.sin(2 * np.pi * f * t_axis(dd)) * expdec(dd, 7)
        out[s:s + len(tone)] += tone * 0.25
    return out

def gold_break():
    d = 1.0; t = t_axis(d)
    rubble = sum(np.roll(lp_fft(noise(d), 1800) * expdec(d, 10), int(o * SR)) * g for o, g in ((0, 1), (0.06, 0.6), (0.14, 0.4)))
    return np.pad(clink(), (0, len(t) - len(clink()))) + rubble * 0.6 + sparkle(d) * 0.8

def whoosh(d=0.22, lo=600, hi=5000):
    t = t_axis(d); x = bp_fft(noise(d), lo, hi)
    return x * np.sin(np.pi * np.clip(t / d, 0, 1)) ** 2

def thud(): return thunk(110, 0.2, 25) + lp_fft(noise(0.2), 1500) * expdec(0.2, 40) * 0.6

def puff():
    d = 0.6; t = t_axis(d)
    return lp_fft(noise(d), 1200) * np.sin(np.pi * np.clip(t / d, 0, 1)) ** 0.5 * expdec(d, 4)

def sword():
    """Steel 'shing': blade scrape plus long inharmonic metal ring."""
    d = 1.0; t = t_axis(d)
    swish = np.pad(whoosh(0.16, 2500, 10000), (0, len(t) - int(0.16 * SR)))[:len(t)] * 0.7
    scrape_len = 0.22; st = t_axis(scrape_len)
    scrape = bp_fft(noise(scrape_len), 3500, 12000) * (1 + np.sin(2 * np.pi * (2600 + 4000 * st) * st)) * np.sin(np.pi * st / scrape_len) * 0.5
    scrape = np.pad(scrape, (int(0.08 * SR), 0))
    scrape = np.pad(scrape, (0, max(0, len(t) - len(scrape))))[:len(t)]
    base = rng.uniform(1150, 1350)
    ring = sum(np.sin(2 * np.pi * base * m * t + 0.6 * np.sin(2 * np.pi * 7 * t)) * expdec(d, k) * g
               for m, k, g in ((1.0, 4.5, 1.0), (2.76, 6, 0.7), (5.40, 8, 0.5), (8.93, 11, 0.35), (13.3, 15, 0.2)))
    ring = ring * np.clip((t - 0.1) / 0.01, 0, 1) * 0.22
    click = np.zeros_like(t); c = hp_fft(noise(0.02), 4000) * expdec(0.02, 200); i = int(0.1 * SR); click[i:i + len(c)] = c
    return swish + scrape + ring + click * 0.6

def shield():
    d = 0.7; t = t_axis(d)
    ring = sum(np.sin(2 * np.pi * f * t) * expdec(d, k) for f, k in ((520, 6), (780, 8), (1130, 10), (1610, 14)))
    th = thud()
    return ring * 0.3 + np.pad(th, (0, len(t) - len(th)))

def shimmer(d=2.5):
    t = t_axis(d); out = np.zeros_like(t)
    for f in (1318, 1760, 2093, 2637):
        out += np.sin(2 * np.pi * f * t + 3 * np.sin(2 * np.pi * 4 * t)) * np.sin(np.pi * t / d) ** 2
    return out * 0.1

def bone_clack(n=3, spread=0.035):
    """Dry bony knocks: short high resonances with a noisy tick."""
    d = spread * n + 0.08; out = np.zeros(int(d * SR))
    for j in range(n):
        f = rng.uniform(1400, 2800); cd = 0.05
        c = np.sin(2 * np.pi * f * t_axis(cd)) * expdec(cd, 90) + bp_fft(noise(cd), 1500, 6000) * expdec(cd, 130) * 0.7
        i = int((j * spread + rng.uniform(0, 0.01)) * SR); out[i:i + len(c)] += c * rng.uniform(0.6, 1.0)
    return out

def skull_hit():
    th = thud(); bc = bone_clack(3)
    n = max(len(th), len(bc)); a = np.zeros(n); a[:len(th)] += th * 0.8; a[:len(bc)] += bc * 0.7
    return a

def skull_die():
    rattle = bone_clack(9, 0.045)
    pf = puff(); n = max(len(rattle), len(pf) + int(0.05 * SR)); a = np.zeros(n)
    a[:len(rattle)] += rattle * 0.8; i = int(0.05 * SR); a[i:i + len(pf)] += pf * 0.9
    th = thud(); a[:len(th)] += th * 0.6
    return a


# ---------------- extra game effects ----------------
def padded(*parts):
    """Mix (signal, start seconds, gain) parts together."""
    n = max(int(s * SR) + len(x) for x, s, _ in parts); out = np.zeros(n)
    for x, s, g in parts: i = int(s * SR); out[i:i + len(x)] += x * g
    return out

def hurt():
    d = 0.28; t = t_axis(d); f = 230 * np.exp(-t * 5)
    ph = np.cumsum(f) / SR
    return padded((thud(), 0, 1.0), (lp_fft(np.where(ph % 1 < 0.5, 1.0, -1.0), 1400) * expdec(d, 14), 0, 0.35))

def click(): return padded((thunk(420, 0.07, 60), 0, 0.8), (bp_fft(noise(0.04), 1500, 6000) * expdec(0.04, 120), 0, 0.5))

def heal():
    out = [(np.sin(2 * np.pi * midi(m) * t_axis(0.5)) * expdec(0.5, 8) + 0.3 * np.sin(4 * np.pi * midi(m) * t_axis(0.5)) * expdec(0.5, 12), k * 0.08, 0.4)
           for k, m in enumerate((74, 78, 81, 86))]
    return padded(*out)

def menu_open(): return padded((whoosh(0.3, 300, 2500), 0, 0.7), (thunk(95, 0.3, 14), 0.2, 0.9), (chop(), 0.2, 0.25))

# ---------------- write effects ----------------
def save(path, x):
    x = np.atleast_2d(x.T).T
    with wave.open(path, "wb") as w:
        w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())

hit_a, hit_b, dying = (load_clip(SHEEP, a, b) for a, b in ((1.47, 2.75), (8.79, 9.99), (4.13, 5.50)))
# name: (variations, loudness gain - same balance as the teaser)
effects = {
    "step": ([step() for _ in range(4)], 0.22), "chop": ([chop() for _ in range(3)], 0.55), "tree_fall": ([tree_fall()], 0.6),
    "pick": ([clink() for _ in range(3)], 0.5), "gold_break": ([gold_break()], 0.55), "knife": ([whoosh(0.18, 1200, 7000) for _ in range(2)], 0.5),
    "sheep_hit": ([padded((thud(), 0, 0.5), (h, 0.04, 0.95)) for h in (hit_a, hit_b)], 0.85),
    "sheep_die": ([padded((thud(), 0, 0.5), (dying, 0.03, 0.95), (puff(), 0.05, 0.5))], 0.95),
    "sword": ([sword() for _ in range(3)], 0.6), "shield": ([shield() for _ in range(2)], 0.5),
    "skull_swing": ([padded((whoosh(0.2, 700, 4500), 0.12, 1.0), (bone_clack(2), 0, 0.4)) for _ in range(2)], 0.35),
    "skull_hit": ([skull_hit() for _ in range(3)], 0.6), "skull_die": ([skull_die() for _ in range(2)], 0.7),
    "player_hurt": ([hurt()], 0.6), "button_click": ([click()], 0.4), "heal": ([heal()], 0.5), "menu_open": ([menu_open()], 0.5),
    "night_start": ([padded((boom(), 0, 0.55), (puff(), 0, 0.5), (shimmer(), 0, 0.6))], 0.9), "day_start": ([sparkle(0.9)], 0.45),
}
volumes = {}
for name, (clips, gain) in effects.items():
    peak = max(np.abs(c).max() for c in clips)
    volumes[name] = float(peak * gain)
    for k, c in enumerate(clips):
        c = c / peak * 0.9; f = min(len(c) // 4, int(0.01 * SR)); c[-f:] *= np.linspace(1, 0, f)   # no click at the end
        save(f"{SFX_DIR}/{name}_{k + 1}.wav", c)
# 0.65 leaves room for several sounds at once
top = max(volumes.values()); volumes = {k: round(v / top * 0.65, 3) for k, v in volumes.items()}
json.dump(volumes, open("ArtSource/Audio/volumes.json", "w"), indent=1)
print(volumes)

# ---------------- music: everything wraps around, so the end flows into the start ----------------
class Loop:
    def __init__(self, seconds): self.n = round(seconds * SR); self.buf = np.zeros((self.n, 2))
    def add(self, start, sig, gain=1.0, pan=0.0):
        idx = (int(start * SR) + np.arange(len(sig))) % self.n
        for c, g in enumerate((np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4))):
            np.add.at(self.buf[:, c], idx, sig * gain * g * 1.414)
    def finish(self, path, seconds, mix):
        n = int(seconds * SR); ir = rng.standard_normal(n) * np.exp(-np.arange(n) / SR * (6.9 / seconds))
        ir = lp_fft(ir, 5000); ir /= np.sqrt((ir ** 2).sum()); out = np.zeros_like(self.buf)
        for c in range(2):   # circular convolution: the echo tail wraps too
            wet = np.fft.irfft(np.fft.rfft(self.buf[:, c]) * np.fft.rfft(np.roll(ir, c * 37), self.n), self.n)
            out[:, c] = self.buf[:, c] * (1 - mix) + wet * mix * 3
        out *= 0.16 / np.sqrt((out ** 2).mean()); out = np.tanh(out * 1.2) / 1.2
        save(path, out); print(path, f"{self.n / SR:.2f}s peak {np.abs(out).max():.2f} seam {np.abs(out[0] - out[-1]).max():.3f} typical step {np.abs(np.diff(out, axis=0)).max():.3f}")

def lead(freq, d):
    t = t_axis(d); f = freq * (1 + np.sin(2 * np.pi * 5.5 * t) * 0.004 * np.clip(t / 0.15, 0, 1)); ph = np.cumsum(f) / SR
    return (lp_fft(np.where(ph % 1 < 0.5, 1.0, -1.0), 3200) + 0.3 * np.sin(2 * np.pi * ph)) * env(d, 0.02, 0.06, 0.9)

def make_day():
    BEAT, BAR, BARS = 0.5, 2.0, 32; m = Loop(BAR * BARS)
    chords = [(62, 66, 69), (57, 61, 64), (59, 62, 66), (55, 59, 62)]
    for bar in range(BARS):
        t0 = bar * BAR; ch = chords[bar % 4]; part = bar // 8   # 0 calm, 1 melody, 2 quiet, 3 melody
        notes = [ch[0], ch[1], ch[2], ch[0] + 12]
        for k, i in enumerate([0, 1, 2, 3, 2, 1, 3, 2]): m.add(t0 + k * BEAT / 2, pluck(midi(notes[i]), 0.6, 0.55), 0.16, -0.35 if k % 2 else 0.25)
        for k in range(4): m.add(t0 + k * BEAT, tri(midi(ch[0] - 24 + (7 if k == 2 else 0)), 0.45) * env(0.45, 0.005, 0.15), 0.2 if part == 2 else 0.28)
        pad = sum(saw(midi(n), BAR + 0.3, dt) for n in ch for dt in (-0.004, 0.004)); m.add(t0, lp_fft(pad, 1400) * env(BAR + 0.3, 0.3, 0.4), 0.035)
        if part != 2:
            for k in (0, 2): m.add(t0 + k * BEAT, kick(), 0.35)
            if part != 0:
                for k in (1, 3): m.add(t0 + k * BEAT, snare(), 0.15, 0.1)
            for k in range(8): m.add(t0 + k * BEAT / 2, hat(), 0.06 if k % 2 else 0.04, 0.4)
    A = [(74, 2), (76, 1), (78, 1), (76, 1), (74, 1), (73, 2), (73, 2), (74, 1), (76, 1), (74, 1), (73, 1), (69, 2)]
    B1 = [(71, 2), (73, 1), (74, 1), (76, 2), (78, 2), (79, 2), (78, 1), (76, 1), (74, 4)]
    B2 = [(71, 2), (73, 1), (74, 1), (76, 2), (78, 2), (76, 2), (73, 2), (74, 4)]
    C = [(78, 4), (74, 4), (73, 4), (69, 4), (71, 4), (74, 4), (74, 6), (71, 2)]   # slow answer for the quiet part
    for start, tune, g in ((8, A + B1 + A + B2, 0.07), (16, C + C, 0.05), (24, A + B1 + A + B2, 0.07)):
        t = start * BAR
        for n, l in tune: m.add(t, lead(midi(n), l * BEAT / 2), g, 0.05); t += l * BEAT / 2
    m.finish(f"{MUSIC_DIR}/day_loop.wav", 1.6, 0.22)

def make_night():
    B = 60 / 90; BAR, BARS = B * 4, 24; m = Loop(BAR * BARS)
    chords = [(62, 65, 69), (58, 62, 65), (60, 64, 67), (57, 61, 64)]
    for bar in range(BARS):
        t0 = bar * BAR; ch = chords[bar % 4]; d = BAR + 0.6; part = bar // 8   # 0 low drums, 1 horn, 2 full
        pad = sum(saw(midi(n - 12), d, dt) for n in ch for dt in (-0.005, 0.0, 0.005))
        m.add(t0, lp_fft(pad, 900) * env(d, 0.6, 0.6), 0.04); m.add(t0, tri(midi(ch[0] - 24), d) * env(d, 0.2, 0.5), 0.25)
        for i in range(8):
            t = t0 + i * B / 2
            m.add(t, lp_fft(saw(midi(ch[0] - 12 + (12 if i % 4 == 3 else 0)), 0.25), 1200) * expdec(0.25, 10), 0.1, -0.2)
            if i in (0, 3, 6): m.add(t, tom(70), 0.3 if part == 0 else 0.42, -0.15)
            if i == 4 and part != 0: m.add(t, tom(110, 0.4), 0.32, 0.2)
            if i % 2 and part == 2: m.add(t, hat(0.04), 0.05, 0.4)
    H1 = [(74, 3), (72, 1), (70, 2), (69, 2), (67, 2), (69, 6)]
    H2 = [(69, 2), (70, 2), (74, 3), (72, 1), (72, 2), (76, 2), (73, 4)]
    for start, tune in ((8, H1 + H2), (16, H1 + H2)):
        t = start * BAR
        for n, l in tune:
            d = l * B; m.add(t, lp_fft(sum(saw(midi(n - 12), d, dt) for dt in (-0.003, 0.003)), 1500) * env(d, 0.12, 0.25, 0.85), 0.06, 0.1); t += d
    m.finish(f"{MUSIC_DIR}/night_loop.wav", 1.8, 0.25)

make_day()
make_night()

def game_over():
    """A low hit, then a slow falling D minor phrase on soft bells."""
    def bell(m, d=1.8): return sum(np.sin(2 * np.pi * midi(m) * h * t_axis(d)) * expdec(d, k) * g for h, k, g in ((1, 2.2, 1.0), (2, 3.5, 0.4), (3.01, 6, 0.2)))
    notes = [(bell(m), 0.25 + i * 0.38, 0.35) for i, m in enumerate((69, 65, 62))]
    return padded((boom(2.5), 0, 0.8), *notes, (bell(50, 2.2), 0.25 + 3 * 0.38, 0.45))

x = game_over(); x = x / np.abs(x).max() * 0.9; x[-int(0.3 * SR):] *= np.linspace(1, 0, int(0.3 * SR)); save(f"{SFX_DIR}/game_over_1.wav", x)
volumes["game_over"] = 0.6; json.dump(volumes, open("ArtSource/Audio/volumes.json", "w"), indent=1)

# ---------------- archer tower (added later: its own random numbers keep the older sounds unchanged) ----------------
def bow_shot(freq):
    """The string snaps and hums, then the arrow hisses away."""
    d = 0.32; t = t_axis(d)
    ph = 2 * np.pi * np.cumsum(freq * (1 + 0.55 * np.exp(-t * 45))) / SR                # pitch drops as the string relaxes
    string = sum(np.sin(ph * h) * g * np.exp(-t * k) for h, g, k in ((1, 1.0, 15), (2, 0.55, 22), (3, 0.35, 32), (5, 0.15, 45)))
    string *= 1 + 0.35 * np.sin(2 * np.pi * 38 * t)                                      # flutter
    snap = bp_fft(noise(0.03), 1800, 7500) * expdec(0.03, 160)
    air = t_axis(0.26); hiss = bp_fft(noise(0.26), 2200, 8500)[:len(air)] * np.minimum(air / 0.03, 1) * np.exp(-air * 15)
    return padded((string, 0, 0.6), (snap, 0, 0.9), (thunk(190, 0.08, 55), 0, 0.5), (hiss, 0.025, 0.75))

rng = np.random.default_rng(21)
bows = [bow_shot(f) for f in (172, 184, 161)]; peak = max(np.abs(b).max() for b in bows)
for k, b in enumerate(bows):
    b = b / peak * 0.9; b[-400:] *= np.linspace(1, 0, 400); save(f"{SFX_DIR}/bow_shot_{k + 1}.wav", b)
volumes["bow_shot"] = 0.3; json.dump(volumes, open("ArtSource/Audio/volumes.json", "w"), indent=1)
