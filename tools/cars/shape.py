"""Curved surfaces cut into pieces. A car body is one smooth skin, and windows, doors and lights are cut out of it."""
import math, numpy as np

class Part:
    """Triangles of one material. Each corner has a position and a normal."""
    def __init__(self): self.p, self.n = [], []

class Car:
    def __init__(self): self.parts = {}
    def add(self, mat, tris, normals):
        q = self.parts.setdefault(mat, Part()); q.p.append(np.asarray(tris, float).reshape(-1, 3, 3)); q.n.append(np.asarray(normals, float).reshape(-1, 3, 3))
    def quad(self, mat, a, b, c, d, uvless=None):
        P = np.array([[a, b, c], [a, c, d]], float); n = np.cross(P[0, 1] - P[0, 0], P[0, 2] - P[0, 0]); n /= np.linalg.norm(n) + 1e-9; self.add(mat, P, np.broadcast_to(n, P.shape))
    def box(self, mat, c, s, r=0, turn=0, pitch=0):
        """A box with its edges rounded off."""
        c, s = np.array(c, float), np.array(s, float) / 2; r = min(r, *(s * .98)) if r else 0; k = 2 if r else 0; ca, sa = math.cos(math.radians(turn)), math.sin(math.radians(turn)); cp, sp = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
        R = np.array([[ca, -sa, 0], [sa, ca, 0], [0, 0, 1]]) @ np.array([[cp, 0, sp], [0, 1, 0], [-sp, 0, cp]])
        for ax in range(3):
            for sg in (-1, 1):
                u, v = (ax + 1) % 3, (ax + 2) % 3
                def line(h): return [-h, h] if not r else [-h + r * (1 - math.cos(math.pi / 4 + math.pi / 4 * i / k) / math.cos(math.pi / 4)) for i in range(k + 1)] + [h - r * (1 - math.cos(math.pi / 4 + math.pi / 4 * i / k) / math.cos(math.pi / 4)) for i in reversed(range(k + 1))]
                U, V = line(s[u]), line(s[v]); g = np.zeros((len(U), len(V), 3)); g[..., ax] = sg * s[ax]; g[..., u] = np.array(U)[:, None]; g[..., v] = np.array(V)[None]
                if r:
                    core = np.clip(g, -(s - r), s - r); n = g - core; n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-9; g = core + n * r
                else: n = np.zeros_like(g); n[..., ax] = sg
                self.grid(mat, g @ R.T + c, n @ R.T, flip=sg < 0)
    def grid(self, mat, g, n, flip=False):
        a, b, c, d = g[:-1, :-1], g[1:, :-1], g[1:, 1:], g[:-1, 1:]; A, B, C, D = n[:-1, :-1], n[1:, :-1], n[1:, 1:], n[:-1, 1:]
        q = [(a, b, c), (a, c, d)]; w = [(A, B, C), (A, C, D)]
        if flip: q = [(x, z, y) for x, y, z in q]; w = [(x, z, y) for x, y, z in w]
        self.add(mat, np.concatenate([np.stack(t, 2).reshape(-1, 3, 3) for t in q]), np.concatenate([np.stack(t, 2).reshape(-1, 3, 3) for t in w]))
    def tube(self, mat, pts, r, sides=8):
        pts = np.array(pts, float); r = np.broadcast_to(r, len(pts)); rows, ns = [], []
        for i, p in enumerate(pts):
            d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d) + 1e-9; a = np.cross(d, [0, 0, 1] if abs(d[2]) < .9 else [1, 0, 0]); a /= np.linalg.norm(a); b = np.cross(d, a); t = np.linspace(0, math.tau, sides + 1)[:, None]; n = a * np.cos(t) + b * np.sin(t); rows.append(p + n * r[i]); ns.append(n)
        self.grid(mat, np.array(rows), np.array(ns), flip=True)
    def spin(self, mat, profile, center=(0, 0, 0), sides=32, smooth=True):
        """Turns a (radius, y) outline round the Y axis."""
        pr = np.array(profile, float); t = np.linspace(0, math.tau, sides + 1)
        def ring(q, nr, ny): return np.stack([np.cos(t)[None] * q[:, :1], np.broadcast_to(q[:, 1:], (len(q), len(t))), np.sin(t)[None] * q[:, :1]], 2) + center, np.stack([np.cos(t)[None] * nr[:, None], np.broadcast_to(ny[:, None], (len(q), len(t))), np.sin(t)[None] * nr[:, None]], 2)
        for a, b in zip(pr, pr[1:]) if not smooth else [(None, None)]:
            q = pr if smooth else np.array([a, b]); d = np.gradient(q, axis=0) if smooth else np.array([b - a, b - a]); L = np.hypot(d[:, 0], d[:, 1]) + 1e-9; g, n = ring(q, d[:, 1] / L, -d[:, 0] / L); self.grid(mat, g, n)
    def merge(self, other, at=(0, 0, 0)):
        for m, q in other.parts.items():
            for p, n in zip(q.p, q.n): self.add(m, p + np.array(at, float), n)

def normals(g):
    """Smooth normals for a grid, from its own slope."""
    u, v = np.gradient(g, axis=0), np.gradient(g, axis=1); n = np.cross(u, v); return n / (np.linalg.norm(n, axis=2, keepdims=True) + 1e-9)

def welded(g):
    """Normals from the triangles round each point. Better than normals() where a grid pinches together."""
    f = soup(g, g)[..., :3]; F = np.cross(f[:, 1] - f[:, 0], f[:, 2] - f[:, 0]); k = np.round(np.concatenate([g.reshape(-1, 3), f.reshape(-1, 3)]) * 5).astype(int); _, i = np.unique(k, axis=0, return_inverse=True); i = i.ravel(); N = np.zeros((i.max() + 1, 3)); c = i[g.size // 3:].reshape(-1, 3)
    for j in range(3): np.add.at(N, c[:, j], F)
    n = N[i[:g.size // 3]].reshape(g.shape); n[np.abs(g[..., 1]) < .1, 1] = 0; return n / (np.linalg.norm(n, axis=2, keepdims=True) + 1e-9)

def soup(g, n):
    a, b, c, d = (slice(None, -1), slice(None, -1)), (slice(1, None), slice(None, -1)), (slice(1, None), slice(1, None)), (slice(None, -1), slice(1, None)); f = lambda x: np.concatenate([np.stack((x[a], x[b], x[c]), 2).reshape(-1, 3, x.shape[2]), np.stack((x[a], x[c], x[d]), 2).reshape(-1, 3, x.shape[2])])
    t = np.concatenate([f(g), f(n)], 2); area = np.linalg.norm(np.cross(t[:, 1, :3] - t[:, 0, :3], t[:, 2, :3] - t[:, 0, :3]), axis=1); return t[area > 1e-6]

def split(t, f):
    """Cuts triangles where f crosses zero. Gives back the side where it's positive, and the rest."""
    if len(t) == 0: return t, t
    v = f(t); s = v > 0; k = s.sum(1); inn, out = [t[k == 3]], [t[k == 0]]
    for want, a, b in ((1, inn, out), (2, out, inn)):
        q, w = t[k == want], v[k == want]
        if not len(q): continue
        lone = np.argmax(s[k == want] if want == 1 else ~s[k == want], 1); r = np.arange(len(q)); A, B, C = q[r, lone], q[r, (lone + 1) % 3], q[r, (lone + 2) % 3]; x, y, z = w[r, lone], w[r, (lone + 1) % 3], w[r, (lone + 2) % 3]
        P = A + (B - A) * (x / (x - y))[:, None]; Q = A + (C - A) * (x / (x - z))[:, None]; a.append(np.stack((A, P, Q), 1)); b.append(np.stack((P, B, C), 1)); b.append(np.stack((P, C, Q), 1))
    return np.concatenate(inn), np.concatenate(out)

def convex(t, poly, u, v, where=None):
    """Cuts out a convex outline drawn on axes u and v (0 x, 1 y, 2 z). Corners go counter-clockwise."""
    inside, rest = t, []
    if where is not None: m = where(t); inside, rest = t[m], [t[~m]]
    for (a, b), (c, d) in zip(poly, poly[1:] + poly[:1]):
        inside, o = split(inside, lambda q: (c - a) * (q[..., v] - b) - (d - b) * (q[..., u] - a)); rest.append(o)
    return inside, np.concatenate(rest)

def rounded(poly, r, k=4):
    """The same outline with its corners rounded."""
    out = []; n = len(poly)
    for i in range(n):
        p, a, b = (np.array(poly[j % n], float) for j in (i, i - 1, i + 1)); u, v = a - p, b - p; lu, lv = np.linalg.norm(u), np.linalg.norm(v); q = min(r, lu * .48, lv * .48); s, e = p + u / lu * q, p + v / lv * q
        for t in np.linspace(0, 1, k + 1): out.append(tuple((1 - t) ** 2 * s + 2 * t * (1 - t) * p + t * t * e))
    return out
