"""Makes the Gnoll's bone throw: a short effort knock, then a heavy bone spinning away through the air.
Only the standard library. Run from the project root:  py -3 AgentScripts/make_bone_throw.py"""
import json, math, random, struct, wave
SR = 44100; random.seed(33)

def band(x, lo, hi):
    """Band-pass whose edges may move over time (lo and hi are functions of the time)."""
    out = []; l1 = l2 = h1 = h2 = 0.0
    for i, v in enumerate(x):
        t = i / SR
        a = 1 - math.exp(-2 * math.pi * hi(t) / SR); l1 += a * (v - l1); l2 += a * (l1 - l2)
        b = 1 - math.exp(-2 * math.pi * lo(t) / SR); h1 += b * (l2 - h1); y = l2 - h1; h2 += b * (y - h2); out.append(y - h2)
    return out

def bone_throw(spin, tone):
    d = 0.46; n = int(d * SR)
    swing = band([random.uniform(-1, 1) for _ in range(n)], lambda t: 350 + 900 * math.exp(-t * 7), lambda t: 1500 + 3500 * math.exp(-t * 6))
    peak = max(map(abs, swing)); out = []; ph = kph = 0.0
    for i in range(n):
        t = i / SR
        rise = min(1, t / 0.05); fall = math.exp(-max(0, t - 0.05) * 7.5)
        flutter = 0.35 + 0.65 * (0.5 + 0.5 * math.cos(2 * math.pi * spin * (t - 0.05))) ** 2      # each turn of the bone
        ph += tone * (1 - 0.35 * t / d) / SR; kph += 150 * (1 + 0.6 * math.exp(-t * 40)) / SR
        hollow = math.sin(2 * math.pi * ph) * 0.16                                                # hollow hum of the bone
        knock = math.sin(2 * math.pi * kph) * math.exp(-t * 32) * 0.45
        out.append((swing[i] / peak + hollow) * rise * fall * flutter + knock)
    return out

clips = [bone_throw(s, f) for s, f in ((13.5, 410), (15, 440), (12.5, 385))]
for k, c in enumerate(clips):
    peak = max(map(abs, c)); fade = 700
    c = [v / peak * 0.9 * min(1, (len(c) - 1 - i) / fade) for i, v in enumerate(c)]
    with wave.open(f"Assets/Audio/SFX/bone_throw_{k + 1}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(b"".join(struct.pack("<h", int(v * 32767)) for v in c))
    print(k + 1, len(c) / SR, "rms", round(math.sqrt(sum(v * v for v in c) / len(c)), 3), "start", round(c[0], 3), "end", round(c[-1], 3))
path = "ArtSource/Audio/volumes.json"; volumes = json.load(open(path)); volumes["bone_throw"] = 0.4; json.dump(volumes, open(path, "w"), indent=1)
