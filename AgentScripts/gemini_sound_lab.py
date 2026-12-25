"""Lets Gemini listen to every game sound, design better ones and choose the winner blind.

Gemini cannot make sound effects itself. It writes a recipe (plain numbers), and the small synth below turns the
recipe into a sound. Recipes are data only: nothing that Gemini writes is ever run as code.

  py -3 AgentScripts/gemini_sound_lab.py review [sound ...]     scores the sounds as they are
  py -3 AgentScripts/gemini_sound_lab.py redo sound [sound ...] new designs, blind comparison, keeps the best
  py -3 AgentScripts/gemini_sound_lab.py install [sound ...]    copies the winners into the game

Results: ArtSource/Audio/gemini_review.json and gemini_recipes.json. Needs the gemini-medya skill for the key.
"""
import base64, concurrent.futures, glob, io, json, math, os, random, re, struct, sys, threading, time, wave

sys.path.insert(0, os.path.expanduser("~/.claude/skills/gemini-medya/scripts"))
sys.dont_write_bytecode = True
import gemini_media as gemini

RATE = 44100
SFX = "Assets/Audio/SFX/"
OUT = "ArtSource/Audio/"
WORK = os.environ.get("SOUND_LAB_WORK", "Library/SoundLab/")
GAME = ("a cozy-dark 2D pixel-art roguelike (Tiny Swords style). By day a small worker gathers wood, gold and meat; "
        "at night a knight fights skeletons, gnolls and minotaurs next to a castle.")

# what each sound is for; the text goes to Gemini
USES = {
    "step": "footstep on grass, repeats every 0.27 s while the player walks; must stay very discreet",
    "chop": "an axe hits a tree trunk; the player hears it many times by day",
    "tree_fall": "a tree cracks and falls to the ground; also used for a leap slam on the ground and for placing a wooden tower",
    "pick": "a pickaxe hits a gold ore rock; also a small counting tick on the reward screen",
    "gold_break": "a gold ore rock breaks apart and gives gold; also played when something is bought in the shop",
    "knife": "a quick swing of a small knife at a sheep",
    "sheep_hit": "a sheep bleats when it is hit (real recording)",
    "sheep_die": "a sheep's last bleat (real recording)",
    "sword": "the knight's sword swing, heard on every attack; the impact is a separate sound",
    "hit_thud": "short weight under every sword hit, played together with the skull_hit sound",
    "shield": "an enemy blow is blocked by the metal shield; also a shield bash and a war cry",
    "player_hurt": "the knight takes damage; must be noticed at once",
    "heartbeat": "one heartbeat (lub-dub), repeats about once per second while the player's health is low",
    "skull_swing": "an enemy skeleton swings its sword, quieter than the player's own swing",
    "skull_hit": "an enemy is struck: bones clatter; heard very often in fights",
    "skull_die": "an enemy is defeated and falls apart into bones; must feel satisfying",
    "bow_shot": "an archer tower fires an arrow; heard often and from a distance",
    "bone_throw": "a gnoll throws a spinning bone at the player",
    "minotaur_growl": "a minotaur growls while it winds up for a charge: a warning to the player",
    "hammer_slam": "the minotaur's huge hammer slams into the ground",
    "button_click": "a wooden menu button is pressed",
    "heal": "the player is healed, gains a level or picks a reward card: warm and positive",
    "menu_open": "the wooden evening camp menu slides open at the end of the day",
    "night_start": "night falls and enemies come: a short ominous sting",
    "day_start": "the sun rises after a survived night: a short hopeful sting",
    "game_over": "the player has died: a sad ending jingle",
}
MUSIC = {
    "day_loop": "music by day, a calm loop while the player gathers and builds. The file holds 24 s from the loop, a pause, then the seam: the last 5 s followed by the first 5 s",
    "night_loop": "music at night while enemies attack, a tense loop. The file holds 24 s from the loop, a pause, then the seam: the last 5 s followed by the first 5 s",
}
MODELS = os.environ.get("SOUND_LAB_MODELS", "gemini-helium,gemini-3.6-flash").split(",")
RECORDED = ("sheep_hit", "sheep_die")          # real voices: may be repaired, not replaced
lock = threading.Lock()


# ---------------------------------------------------------------- sound files
def load(path):
    with wave.open(path) as w:
        n, c = w.getnframes(), w.getnchannels()
        if w.getsampwidth() != 2 or w.getframerate() != RATE: raise ValueError(path)
        data = struct.unpack(f"<{n * c}h", w.readframes(n))
    return [sum(data[i:i + c]) / c / 32768 for i in range(0, n * c, c)]

def wav_bytes(x):
    f = io.BytesIO()
    with wave.open(f, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, v)) * 32767)) for v in x))
    return f.getvalue()

def files(name): return sorted(p for p in glob.glob(SFX + name + "_*.wav") if re.fullmatch(name + r"_\d+\.wav", os.path.basename(p)))

def audition(clips):
    """All variants one after another with silence between them: very short sounds are hard to judge alone."""
    x = [0.0] * int(.3 * RATE)
    for c in clips: x += c + [0.0] * int(.5 * RATE)
    if len(clips) == 1 and len(clips[0]) < RATE: x += clips[0] + [0.0] * int(.5 * RATE)
    return wav_bytes(x)

def loudness(x):
    """RMS of the loudest 60 ms"""
    n = min(int(.06 * RATE), len(x)); s = best = sum(v * v for v in x[:n])
    for i in range(n, len(x)): s += x[i] ** 2 - x[i - n] ** 2; best = max(best, s)
    return math.sqrt(max(best, 0) / n)

def match(x, target):
    """Same loudness as the sound it replaces, so the balance of the game stays"""
    g = target / max(loudness(x), 1e-6); peak = max(abs(v) for v in x) * g
    if peak > .95:                                    # round the tips off instead of turning everything down
        return [.95 * math.tanh(v * g / .95) for v in x]
    return [v * g for v in x]


# ---------------------------------------------------------------- the synth
def num(d, key, default, low, high):
    try: v = float(d.get(key, default))
    except (TypeError, ValueError): v = default
    return min(high, max(low, v if math.isfinite(v) else default))

def filtered(x, low0, low1, res, high):
    if low0 < 19000 or low1 < 19000:                  # state variable filter, the cutoff may glide
        a = b = 0.0; k = 1 / (.6 + 6 * res); n = max(1, len(x)); out = []
        for i, v in enumerate(x):
            if i % 32 == 0:
                g = math.tan(math.pi * min(.45, low0 * (low1 / low0) ** (i / n) / RATE)); d = 1 / (1 + g * (g + k))
            hp = (v - (g + k) * a - b) * d; bp = g * hp + a; lp = g * bp + b
            a = g * hp + bp; b = g * bp + lp; out.append(lp)
        x = out
    if high > 25:
        r = math.exp(-2 * math.pi * high / RATE)
        for _ in range(2):
            px = py = 0.0; out = []
            for v in x: py = r * (py + v - px); px = v; out.append(py)
            x = out
    return x

def render(recipe, clips, variant, limit):
    rnd = random.Random(100 + variant); spread = num(recipe, "pitch_spread", .05, 0, .3)
    pitch = 1 + spread * ((variant + 1) // 2) * (1 if variant % 2 else -1) if variant else 1
    n = int(num(recipe, "length", .3, .03, limit) * RATE); mix = [0.0] * n
    layers = recipe.get("layers")
    for layer in (layers if isinstance(layers, list) else [])[:8]:
        if not isinstance(layer, dict): continue
        kind = layer.get("type", "sine"); size = int(num(layer, "length", .2, .004, limit) * RATE); size = min(size, n)
        attack, decay = num(layer, "attack", .001, 0, 2), num(layer, "decay", .08, .002, 6)
        f0, f1 = num(layer, "freq_start", 200, 20, 16000) * pitch, num(layer, "freq_end", 200, 20, 16000) * pitch
        sweep = num(layer, "sweep_time", .05, .001, 5); vh, vd = num(layer, "vibrato_hz", 0, 0, 60), num(layer, "vibrato_depth", 0, 0, .5)
        x = []; phase = 0.0
        if kind == "original":
            src = clips[variant % len(clips)]; step = num(layer, "pitch", 1, .5, 2); pos = num(layer, "from", 0, 0, 5) * RATE
            while len(x) < size and pos < len(src) - 1:
                i = int(pos); x.append(src[i] + (src[i + 1] - src[i]) * (pos - i)); pos += step
        elif kind == "noise": x = [rnd.uniform(-1, 1) for _ in range(size)]
        else:
            ratios = layer.get("partials") if kind == "modal" and isinstance(layer.get("partials"), list) else [{"ratio": 1, "gain": 1}]
            parts = [(num(p, "ratio", 1, .1, 20), num(p, "gain", 1, 0, 1), num(p, "decay", decay, .002, 6)) for p in ratios[:10] if isinstance(p, dict)]
            for i in range(size):
                t = i / RATE; f = (f1 + (f0 - f1) * math.exp(-t / sweep)) * (1 + vd * math.sin(2 * math.pi * vh * t))
                phase += f / RATE; q = phase % 1
                if kind == "modal": x.append(sum(g * math.sin(2 * math.pi * phase * r) * math.exp(-t / d) for r, g, d in parts if f * r < 18000))
                elif kind == "triangle": x.append(4 * abs(q - .5) - 1)
                elif kind == "square": x.append(1.0 if q < .5 else -1.0)
                elif kind == "saw": x.append(2 * q - 1)
                else: x.append(math.sin(2 * math.pi * phase))
        if not x: continue
        x = filtered(x, num(layer, "lowpass_start", 20000, 60, 20000), num(layer, "lowpass_end", num(layer, "lowpass_start", 20000, 60, 20000), 60, 20000),
                     num(layer, "resonance", 0, 0, 1), num(layer, "highpass", 0, 0, 12000))
        fade = min(len(x), int(.006 * RATE)); drive = num(layer, "drive", 0, 0, 8); gain = num(layer, "gain", .5, 0, 1.5) * rnd.uniform(.94, 1.06)
        for i in range(len(x)):
            t = i / RATE; e = t / attack if t < attack else 1.0 if kind in ("original", "modal") else math.exp(-(t - attack) / decay)
            v = x[i] * e * min(1, i / 20) * min(1, (len(x) - i) / fade)
            x[i] = gain * (math.tanh(v * (1 + drive)) if drive else v)
        for r in range(int(num(layer, "repeat", 1, 1, 8))):
            at = int((num(layer, "start", 0, 0, limit) + r * num(layer, "repeat_gap", .05, .005, 2) * (rnd.uniform(.85, 1.15) if r else 1)) * RATE); fall = num(layer, "repeat_fall", .8, .1, 1) ** r
            for i in range(max(0, min(len(x), n - at))): mix[at + i] += x[i] * fall
    drive = num(recipe, "drive", 0, 0, 6)
    if drive: mix = [math.tanh(v * (1 + drive)) for v in mix]
    room = num(recipe, "room", 0, 0, .5)              # a few soft early echoes
    if room:
        dry = filtered(mix, 3500, 3500, 0, 150)
        for ms, g in ((23, .6), (37, .45), (59, .3), (83, .2)):
            d = int(ms * RATE / 1000)
            for i in range(d, n): mix[i] += dry[i - d] * g * room
    for i in range(min(n, 260)): mix[n - 1 - i] *= i / 260
    if max(map(abs, mix)) < 1e-4: raise ValueError("silent recipe")
    return mix


# ---------------------------------------------------------------- talking to Gemini
class Ask:
    """The free tier allows about 20 requests per day and model, so every request carries several sounds."""
    def __init__(self):
        self.key = gemini.read_key(); self.count = {}; self.empty = set()

    def cached(self, parts, model, name):
        """Answers are kept in the work folder: after a lost connection the same command goes on where it stopped."""
        path = f"{WORK}answers/{name}_{model}.json"
        if os.path.exists(path): return json.load(open(path, encoding="utf-8"))
        answer = self.json(parts, model)
        if answer:
            os.makedirs(WORK + "answers", exist_ok=True)
            with open(path, "w", encoding="utf-8") as f: json.dump(answer, f)
        return answer

    def json(self, parts, model):
        content = [{"type": "text", "text": p} if isinstance(p, str) else {"type": "audio", "mime_type": "audio/wav", "data": base64.b64encode(p).decode()} for p in parts]
        for attempt in range(3):
            if model in self.empty: return None
            start = time.time()
            try:
                with lock: self.count[model] = self.count.get(model, 0) + 1
                _, data = gemini.request(self.key, "POST", gemini.API + "/v1beta/interactions", {"model": model, "store": False, "input": content}, timeout=150)
                text = "".join(c["text"] for s in data.get("steps", []) if s.get("type") == "model_output" for c in s.get("content", []) if c.get("type") == "text")
                print(f"  {model}: answered in {time.time() - start:.0f} s", flush=True)
                return json.loads(re.search(r"[\[{].*[\]}]", text, re.S)[0])
            except gemini.GeminiError as e:
                print(f"  {model}: {str(e)[:170]!r}", flush=True)
                if "per day" in str(e): self.empty.add(model)
                elif e.code in (0, 429, 500, 503): time.sleep(8 * (attempt + 1))
                else: return None
            except (ValueError, TypeError): print(f"  {model}: answer was not JSON", flush=True)
        return None

def store(name, data):
    path = OUT + name; old = json.load(open(path, encoding="utf-8")) if os.path.exists(path) else {}
    old.update(data); json.dump(old, open(path, "w", encoding="utf-8", newline="\n"), indent=1, ensure_ascii=False)

def saved(name): return json.load(open(OUT + name, encoding="utf-8")) if os.path.exists(OUT + name) else {}

def music(name):
    """30 s from the middle of the loop, then the seam where it starts again; mono at 22 kHz keeps the request small"""
    with wave.open(f"Assets/Audio/Music/{name}.wav") as w:
        n, c = w.getnframes(), w.getnchannels(); d = struct.unpack(f"<{n * c}h", w.readframes(n))
    x = [sum(d[i:i + 2 * c]) / (2 * c) for i in range(0, n * c - 2 * c, 2 * c)]; r = RATE // 2; mid = len(x) // 3
    x = x[mid:mid + 24 * r] + [0] * (r // 2) + x[-5 * r:] + x[:5 * r]
    f = io.BytesIO()
    with wave.open(f, "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(r); w.writeframes(struct.pack(f"<{len(x)}h", *map(int, x)))
    return f.getvalue()

def review(ask, names):
    """Two models judge every sound on their own, in another order, because single scores jump around."""
    jobs = []
    for turn, model in enumerate(MODELS):
        order = list(names); random.Random(turn).shuffle(order); jobs += [(model, order[i:i + 10]) for i in range(0, len(order), 10)]
    sounds = {n: music(n) if n in MUSIC else audition([load(p) for p in files(n)]) for n in names}
    def run(job):
        model, group = job
        parts = [f"You are a strict senior game sound designer. The game is {GAME}\nBelow are {len(group)} sounds of the game. A sound effect's file plays all variants of ONE sound one after another, with silence between them. "
                 "Judge only what you really hear. Loudness is set in the game, so ignore the level."]
        for n in group: parts += [f"Sound id '{n}'. Use: {MUSIC.get(n) or USES[n]}.", sounds[n]]
        parts.append('Answer with a JSON list only: [{"id": "...", "hear": "what it sounds like, max 12 words", "fault": "technical fault or none", "score": 1-10 how well it fits its use, "fix": "the most useful change, max 20 words"}]')
        return model, ask.json(parts, model)
    result = {n: [] for n in names}
    with concurrent.futures.ThreadPoolExecutor(4) as pool:
        for model, answer in pool.map(run, jobs):
            for a in answer or []:
                if isinstance(a, dict) and a.get("id") in result and isinstance(a.get("score"), (int, float)): result[a["id"]].append({"model": model, **{k: a.get(k) for k in ("hear", "fault", "score", "fix")}})
    store("gemini_review.json", result)
    for n in sorted(names, key=lambda n: sum(r["score"] for r in result[n]) / max(1, len(result[n]))):
        print(f"{n:15} {[r['score'] for r in result[n]]}  {' | '.join(str(r['hear']) + ' -> ' + str(r['fix']) for r in result[n])}  fault: {[r['fault'] for r in result[n]]}")

RECIPE_HELP = """A recipe is JSON: {"idea": "max 10 words", "length": seconds, "pitch_spread": 0-0.3 between variants, "drive": 0-6 soft clipping, "room": 0-0.5 early echoes, "layers": [up to 8 layers]}
A layer: {"type": "sine|triangle|square|saw|noise|modal|original", "start": s, "length": s, "gain": 0-1.5, "attack": s, "decay": s (time constant: level falls to 37% in this time),
 "freq_start": Hz, "freq_end": Hz, "sweep_time": s (time constant of the glide), "vibrato_hz": 0-60, "vibrato_depth": 0-0.5,
 "lowpass_start": Hz, "lowpass_end": Hz (the cutoff glides over the layer), "resonance": 0-1, "highpass": Hz, "drive": 0-8,
 "repeat": 1-8, "repeat_gap": s, "repeat_fall": 0.1-1}
"modal" rings like wood, metal, bone or a bell: freq_start is the base and "partials": [{"ratio": x, "gain": 0-1, "decay": s}, ...] up to 10; use inharmonic ratios for metal and bone.
"original" plays the current sound as a layer, with "pitch": 0.5-2 and "from": s, so it can be repaired or thickened with filters and more layers.
Swooshes are noise with an attack of 0.03-0.1 s and gliding cutoffs. Impacts need a 1-10 ms noise transient, a body at 150-500 Hz and a tail. The sound must also work on laptop speakers, so do not rely on energy below 100 Hz."""

def redo(ask, names):
    """For a few sounds per request: one model designs, then both models judge old and new without knowing which is which."""
    past, done = saved("gemini_review.json"), saved("gemini_recipes.json")
    def run(numbered):
        number, group = numbered; info = {}; designer = MODELS[number % len(MODELS)]
        tag = '-'.join(group) + f"_{sum('scores' in done.get(n, {}) for n in group)}"
        parts = [f"You are a senior game sound designer with a software synth. The game is {GAME}\n{RECIPE_HELP}\nBelow are {len(group)} sounds that should become better."]
        for n in group:
            clips = [load(p) for p in files(n)]; long = max(map(len, clips)) / RATE; old = done.get(n, {})
            limit = min(7, max(.35, long * 1.4)); info[n] = {"clips": clips, "limit": limit, "target": sum(map(loudness, clips)) / len(clips), "options": {"old": clips}, "recipes": {}}
            notes = [{k: r[k] for k in ("hear", "fault", "fix")} for r in past.get(n, [])]
            text = f"Sound '{n}'. Use: {USES[n]}. It is {long:.2f} s long, a new one may be at most {limit:.2f} s. Critics said: {json.dumps(notes)}."
            if old.get("scores"): text += f" Earlier designs were judged blind: {json.dumps(old['scores'])}, their recipes: {json.dumps(old.get('tried'))}. Do clearly better."
            if n in RECORDED: text += " It is a REAL recorded voice: every recipe must keep an 'original' layer as the main sound and only repair it."
            parts += [text, audition(clips)]
        parts.append('Design 3 different recipes for EACH sound, rich and natural rather than like a plain beep. Answer with JSON only: {"<sound id>": [recipe, recipe, recipe], ...}')
        made = ask.cached(parts, designer, 'design_' + tag) or ask.cached(parts, MODELS[(number + 1) % len(MODELS)], 'design_' + tag)
        if not isinstance(made, dict): print("NO DESIGN for", group, flush=True); return
        for n in group:
            i = info[n]
            for k, r in enumerate((made.get(n) or [])[:3]):
                try:
                    if n in RECORDED and not any(l.get("type") == "original" for l in r["layers"]): continue
                    i["options"][f"new{k + 1}"] = [match(render(r, i["clips"], v, i["limit"]), i["target"]) for v in range(len(i["clips"]))]; i["recipes"][f"new{k + 1}"] = r
                except (ValueError, AttributeError, TypeError, KeyError) as e: print(n, "bad recipe:", repr(e), flush=True)
            os.makedirs(f"{WORK}{n}", exist_ok=True)
            for k, clips in i["options"].items():
                for v, x in enumerate(clips):
                    with open(f"{WORK}{n}/{k}_{v + 1}.wav", "wb") as f: f.write(wav_bytes(x))
        def judge(model):
            parts, orders = [f"You are a strict senior game sound designer. The game is {GAME}\nFor each sound below, compare the candidates. Each file plays all variants of one candidate one after another. The levels are matched."], {}
            for n in group:
                orders[n] = list(info[n]["options"]); random.Random(f"{n}{model}{len(done.get(n, {}))}").shuffle(orders[n]); parts.append(f"SOUND '{n}'. Use: {USES[n]}.")
                for k, option in enumerate(orders[n]): parts += [f"'{n}' candidate {'ABCD'[k]}:", audition(info[n]["options"][option])]
            parts.append('Judge realism, fit for the use and whether it stays pleasant when repeated. Use the whole scale. Answer with JSON only: {"<sound id>": {"A": {"score": 1-10, "why": "max 12 words"}, "B": ...}, ...}')
            answer = ask.cached(parts, model, 'judge_' + tag); votes = {}
            for n in group:
                a = answer.get(n) if isinstance(answer, dict) else None
                votes[n] = {o: a["ABCD"[k]] for k, o in enumerate(orders[n]) if isinstance(a.get("ABCD"[k]), dict) and isinstance(a["ABCD"[k]].get("score"), (int, float))} if isinstance(a, dict) else {}
            return votes
        with concurrent.futures.ThreadPoolExecutor(2) as judges: votes = list(judges.map(judge, MODELS))
        with lock:
            for n in group:
                scores = {o: {"score": [v[n][o]["score"] for v in votes], "why": [v[n][o].get("why") for v in votes]} for o in info[n]["options"] if all(o in v[n] for v in votes)}
                if "old" not in scores: print(n, "NOT JUDGED by both", flush=True); continue
                mean = lambda o: sum(scores[o]["score"]) / len(MODELS)
                best = max(scores, key=lambda o: (mean(o), o == "old"))
                # both judges must agree that it is not worse, and together prefer it clearly; otherwise the old sound stays
                if best != "old" and (mean(best) < mean("old") + 1 or any(a < b for a, b in zip(scores[best]["score"], scores["old"]["score"]))): best = "old"
                store("gemini_recipes.json", {n: {"chosen": best, "scores": scores, "loudness": round(info[n]["target"], 4), "limit": round(info[n]["limit"], 3), "recipe": info[n]["recipes"].get(best), "tried": info[n]["recipes"]}})
                print(f"{n:15} -> {best:5} " + "  ".join(f"{o}={v['score']}" for o, v in scores.items()) + f"  | {scores[best]['why']}", flush=True)
    groups = [names[i:i + 4] for i in range(0, len(names), 4)]
    with concurrent.futures.ThreadPoolExecutor(2) as pool:
        for job in [pool.submit(run, g) for g in enumerate(groups)]:
            try: job.result()
            except Exception as e: print("FAILED:", type(e).__name__, str(e)[:200], flush=True)

def install(names):
    """Copies the winners over the game's files; the names stay, so Unity keeps every link."""
    done = saved("gemini_recipes.json")
    for n in names or done:
        best = done.get(n, {}).get("chosen", "old")
        if best == "old": continue
        for v, p in enumerate(files(n)):
            with open(f"{WORK}{n}/{best}_{v + 1}.wav", "rb") as made: data = made.read()
            with open(p, "wb") as f: f.write(data)
        print("installed", n, best)

if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    command, names = sys.argv[1] if len(sys.argv) > 1 else "", sys.argv[2:]
    if command == "review": ask = Ask(); review(ask, names or list(USES) + list(MUSIC)); print("requests:", ask.count)
    elif command == "redo" and names: ask = Ask(); redo(ask, names); print("requests:", ask.count)
    elif command == "install": install(names)
    else: print(__doc__)
