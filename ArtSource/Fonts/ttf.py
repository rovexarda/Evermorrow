"""A tiny TrueType reader and writer for simple glyphs (standard library only)."""
import struct

def u16(d, o): return struct.unpack(">H", d[o:o + 2])[0]
def s16(d, o): return struct.unpack(">h", d[o:o + 2])[0]

class Font:
    def __init__(self, path):
        d = open(path, "rb").read(); self.tables = {}
        for i in range(u16(d, 4)):
            t, _, o, l = struct.unpack(">4sIII", d[12 + 16 * i:28 + 16 * i]); self.tables[t.decode()] = d[o:o + l]
        T = self.tables; n = u16(T["maxp"], 4); long = s16(T["head"], 50)
        loca = [struct.unpack(">I", T["loca"][4 * i:4 * i + 4])[0] if long else 2 * u16(T["loca"], 2 * i) for i in range(n + 1)]
        self.glyphs = [T["glyf"][loca[i]:loca[i + 1]] for i in range(n)]
        nh = u16(T["hhea"], 34); h = T["hmtx"]
        self.metrics = [(u16(h, 4 * min(i, nh - 1)), s16(h, 4 * i + 2) if i < nh else s16(h, 4 * nh + 2 * (i - nh))) for i in range(n)]
        self.cmap = self._cmap(T["cmap"])

    def _cmap(self, d):
        for i in range(u16(d, 2)):
            p, e, o = struct.unpack(">HHI", d[4 + 8 * i:12 + 8 * i])
            if p == 3 and u16(d, o) == 4: break
        else: raise ValueError("no Windows cmap")
        k = u16(d, o + 6) // 2; out = {}
        for i in range(k):
            end, st, dl, r = (u16(d, o + 14 + 2 * i), u16(d, o + 16 + 2 * k + 2 * i), u16(d, o + 16 + 4 * k + 2 * i), u16(d, o + 16 + 6 * k + 2 * i))
            for c in range(st, end + 1):
                g = (c + dl) & 65535 if r == 0 else u16(d, o + 16 + 6 * k + 2 * i + r + 2 * (c - st))
                if g and c != 65535: out[c] = g
        return out

    def contours(self, ch):
        """[[(x, y, on_curve), ...], ...]"""
        d = self.glyphs[self.cmap[ord(ch)]]
        if not d: return []
        n = s16(d, 0); assert n >= 0, "composite glyph"
        ends = [u16(d, 10 + 2 * i) for i in range(n)]; o = 10 + 2 * n; o += 2 + u16(d, o); total = ends[-1] + 1; flags = []
        while len(flags) < total:
            f = d[o]; o += 1; flags.append(f)
            if f & 8: flags += [f] * d[o]; o += 1
        axes = []
        for short, same in ((2, 16), (4, 32)):
            v = 0; vals = []
            for f in flags:
                if f & short: v += d[o] if f & same else -d[o]; o += 1
                elif not f & same: v += s16(d, o); o += 2
                vals.append(v)
            axes.append(vals)
        pts = [(x, y, f & 1) for x, y, f in zip(axes[0], axes[1], flags)]; out = []; s = 0
        for e in ends: out.append(pts[s:e + 1]); s = e + 1
        return out

    def advance(self, ch): return self.metrics[self.cmap[ord(ch)]][0]

    def add(self, ch, contours, advance):
        pts = [p for c in contours for p in c]; xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
        d = struct.pack(">5h", len(contours), min(xs), min(ys), max(xs), max(ys)); e = -1
        for c in contours: e += len(c); d += struct.pack(">H", e)
        d += struct.pack(">H", 0) + bytes(1 if p[2] else 0 for p in pts)
        for axis in (xs, ys):
            last = 0
            for v in axis: d += struct.pack(">h", v - last); last = v
        self.cmap[ord(ch)] = len(self.glyphs); self.glyphs.append(d + b"\0" * (-len(d) % 4)); self.metrics.append((advance, min(xs)))

    def save(self, path):
        T = dict(self.tables); T.pop("DSIG", None); n = len(self.glyphs); loca = [0]
        glyphs = [g + b"\0" * (-len(g) % 4) for g in self.glyphs]
        for g in glyphs: loca.append(loca[-1] + len(g))
        T["glyf"] = b"".join(glyphs); T["loca"] = struct.pack(f">{n + 1}I", *loca)
        T["hmtx"] = b"".join(struct.pack(">Hh", a, l) for a, l in self.metrics)
        T["hhea"] = T["hhea"][:34] + struct.pack(">H", n)
        pts = max((sum(len(c) for c in self._safe(g)) for g in range(n)), default=0)
        m = bytearray(T["maxp"]); m[4:6] = struct.pack(">H", n)
        m[6:8] = struct.pack(">H", max(u16(m, 6), pts)); m[8:10] = struct.pack(">H", max(u16(m, 8), max(max(0, s16(g, 0)) if g else 0 for g in self.glyphs))); T["maxp"] = bytes(m)
        box = [struct.unpack(">4h", g[2:10]) for g in self.glyphs if g]; h = bytearray(T["head"]); h[8:12] = b"\0" * 4
        h[36:44] = struct.pack(">4h", min(b[0] for b in box), min(b[1] for b in box), max(b[2] for b in box), max(b[3] for b in box)); h[50:52] = struct.pack(">h", 1); T["head"] = bytes(h)
        T["post"] = struct.pack(">I", 0x30000) + T["post"][4:32]
        segs = []                                        # cmap format 4: runs with the same delta
        for c in sorted(self.cmap):
            if segs and segs[-1][1] == c - 1 and (self.cmap[c] - c) == segs[-1][2]: segs[-1][1] = c
            else: segs.append([c, c, self.cmap[c] - c])
        segs.append([65535, 65535, 1]); k = len(segs); r = 1
        while r * 2 <= k: r *= 2
        P = lambda v: struct.pack(f">{k}H", *v); body = struct.pack(">4H", 2 * k, 2 * r, r.bit_length() - 1, 2 * k - 2 * r) + P([s[1] for s in segs]) + b"\0\0" + P([s[0] for s in segs]) + P([s[2] & 65535 for s in segs]) + P([0] * k)
        sub = struct.pack(">3H", 4, len(body) + 6, 0) + body; T["cmap"] = struct.pack(">HH", 0, 2) + struct.pack(">HHI", 0, 3, 20) + struct.pack(">HHI", 3, 1, 20) + sub
        def total(b): b += b"\0" * (-len(b) % 4); return sum(struct.unpack(f">{len(b) // 4}I", b)) & 0xFFFFFFFF
        k = len(T); r = 1
        while r * 2 <= k: r *= 2
        head = struct.pack(">I4H", 0x10000, k, 16 * r, r.bit_length() - 1, 16 * (k - r)); o = 12 + 16 * k; rec = data = b""; at = 0
        for t in sorted(T):
            if t == "head": at = o + len(data)
            rec += struct.pack(">4sIII", t.encode(), total(T[t]), o + len(data), len(T[t])); data += T[t] + b"\0" * (-len(T[t]) % 4)
        out = bytearray(head + rec + data); out[at + 8:at + 12] = struct.pack(">I", (0xB1B0AFBA - total(bytes(out))) & 0xFFFFFFFF); open(path, "wb").write(out)

    def _safe(self, i):
        g = self.glyphs[i]
        if not g or s16(g, 0) < 0: return []
        return [[0] * (u16(g, 10 + 2 * (s16(g, 0) - 1)) + 1)]
