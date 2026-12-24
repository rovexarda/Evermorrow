"""Makes the Minotaur's sounds: a snort and low growl before the charge, and the hammer hitting the ground.
Only the standard library. Run from the project root:  py -3 AgentScripts/make_minotaur_sounds.py"""
import json, math, random, struct, wave
SR = 44100; random.seed(51)

def low(x, hz):
    a = 1 - math.exp(-2 * math.pi * hz / SR); s = 0.0; out = []
    for v in x: s += a * (v - s); out.append(s)
    return out
def high(x, hz): return [v - l for v, l in zip(x, low(x, hz))]
def norm(x): p = max(map(abs, x)) or 1; return [v / p for v in x]
def noise(n): return [random.uniform(-1, 1) for _ in range(n)]

def growl(pitch):
    n = int(0.8 * SR); breath = norm(high(low(low(noise(n), 1900), 1900), 350)); ph = 0.0; raw = []
    for i in range(n):
        t = i / SR; f = pitch * (1 + 0.35 * math.sin(math.pi * min(1, t / 0.7))) * (1 + 0.05 * math.sin(2 * math.pi * 27 * t))
        ph += f / SR; saw = 2 * (ph % 1) - 1
        raw.append(saw * (0.6 + 0.4 * math.sin(2 * math.pi * 31 * t)))
    voice = norm([a + 0.7 * b for a, b in zip(low(low(raw, 420), 700), high(low(raw, 1100), 500))]); out = []
    for i in range(n):
        t = i / SR; snort = math.exp(-((t - 0.07) / 0.045) ** 2); body = min(1, max(0, t - 0.1) / 0.12) * min(1, (0.8 - t) / 0.3)
        out.append(breath[i] * (0.8 * snort + 0.22 * body) + voice[i] * body * 0.9)
    return out

def slam(pitch):
    n = int(0.7 * SR); rubble = norm(low(noise(n), 1300)); crack = norm(high(noise(n), 1500)); ph = 0.0; out = []
    for i in range(n):
        t = i / SR; ph += pitch * (1 + 1.6 * math.exp(-t * 28)) / SR
        out.append(math.sin(2 * math.pi * ph) * math.exp(-t * 7) + rubble[i] * math.exp(-t * 9) * 0.55 + crack[i] * math.exp(-t * 60) * 0.5
                   + rubble[(i * 2) % n] * 0.25 * math.exp(-max(0, t - 0.16) * 14) * (t > 0.16))
    return out

path = "ArtSource/Audio/volumes.json"; volumes = json.load(open(path))
for name, clips, volume in (("minotaur_growl", [growl(62), growl(56)], 0.5), ("hammer_slam", [slam(52), slam(47)], 0.6)):
    for k, c in enumerate(clips):
        c = norm(c); L = len(c); c = [v * 0.9 * min(1, i / 60) * min(1, (L - 1 - i) / 900) for i, v in enumerate(c)]
        with wave.open(f"Assets/Audio/SFX/{name}_{k + 1}.wav", "wb") as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(b"".join(struct.pack("<h", int(v * 32767)) for v in c))
        print(name, k + 1, "rms", round(math.sqrt(sum(v * v for v in c) / L), 3))
    volumes[name] = volume
json.dump(volumes, open(path, "w"), indent=1)
