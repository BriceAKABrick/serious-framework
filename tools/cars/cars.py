"""Makes the city's vehicles and writes them to Assets/vehicles. Run: python3 cars.py
Units are inches. The front is +X, the ground is at z 3, and wheels are 14 in radius with their middles at z 17."""
import os, struct, sys, math, numpy as np
from shape import *

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/vehicles')
lerp = lambda a, b, t: a + (b - a) * t
def curve(points, x):
    """A smooth line through points, that doesn't overshoot."""
    P = np.array(points, float); X, Y = P[:, 0], P[:, 1]; h = np.diff(X); d = np.diff(Y) / h; m = np.zeros(len(X)); m[1:-1] = np.where(d[:-1] * d[1:] > 0, 2 * d[:-1] * d[1:] / (d[:-1] + d[1:] + 1e-12), 0); m[0], m[-1] = d[0], d[-1]
    x = np.clip(x, X[0], X[-1]); i = np.clip(np.searchsorted(X, x) - 1, 0, len(h) - 1); t = (x - X[i]) / h[i]; return (2 * t ** 3 - 3 * t * t + 1) * Y[i] + (t ** 3 - 2 * t * t + t) * h[i] * m[i] + (-2 * t ** 3 + 3 * t * t) * Y[i + 1] + (t ** 3 - t * t) * h[i] * m[i + 1]

def body(c, S):
    """The lower body: everything under the windows."""
    L, W = S['length'] / 2, S['width'] / 2; ends = S.get('round', 17); n = S.get('square', 2.7)
    e = np.sin(np.linspace(-math.pi / 2, math.pi / 2, 21)); a = np.linspace(-(L - ends), L - ends, 57); x = np.concatenate([-(L - ends) - ends * np.sin(np.linspace(math.pi / 2, 0, 15))[:-1], a, (L - ends) + ends * np.sin(np.linspace(0, math.pi / 2, 15))[1:]])
    over = np.clip((np.abs(x) - (L - ends)) / ends, 0, 1); plan = np.clip(1 - over ** n, 0, 1) ** (1 / n); w = curve(S['plan'], x / L) * W * plan
    top = curve(S['top'], x); zs = S.get('sill', 12); sh = S.get('shoulder', 5.5); crease = S.get('crease', 27)
    rows = []; ref = None
    for xi, wi, ti in sorted(zip(x, w, top), key=lambda r: -r[1]):
        side = ti - sh; k = min(1, wi / 25)
        pts = [(wi * .90, zs - .6), (wi - 1.3 * k, zs + 1.2), (wi - .55 * k, lerp(zs, side, .28)), (wi - .1 * k, crease - 3.2), (wi, crease), (wi - .75 * k, crease + 1.5), (wi - 1.0 * k, lerp(crease, side, .62)), (wi - 1.7 * k, side + .4), (wi - 3.2 * k, side + sh * .55), (wi - 6.6 * k, side + sh * .86), (wi * .62, ti + S.get('crown', 1.3) * .62), (wi * .3, ti + S.get('crown', 1.3) * .92), (0, ti + S.get('crown', 1.3))]
        q = np.array(pts); ref = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))] if ref is None else ref; d = ref; s = np.linspace(0, 1, 34) * d[-1]; rows.append(np.stack([np.full(34, xi), curve(np.c_[d, q[:, 0]], s), curve(np.c_[d, q[:, 1]], s)], 1))
    g = np.array(sorted(rows, key=lambda r: r[0, 0]))
    # Bumpers stand out in the middle and tuck in at the top and bottom
    lo = zs; hi = np.maximum(top[:, None] + S.get('crown', 1.3), zs + 10); f = np.clip((g[..., 2] - lo) / (hi - lo), 0, 1); reach = over[:, None] ** 2
    g[..., 0] -= np.sign(x)[:, None] * reach * (S.get('tuck', 3.2) * (1 - f) ** 3 + S.get('rake', 7) * np.clip(f - .42, 0, 1) ** 1.7 * 2)
    return g, x

def side_y(g):
    """How far out the body is at a point seen from the side."""
    from scipy.interpolate import griddata
    q = g[:, :24].reshape(-1, 3); return lambda x, z: griddata(q[:, [0, 2]], q[:, 1], (x, z), method='linear', fill_value=q[:, 1].max() - 2)

def cabin(S):
    """The upper part: pillars, roof and glass, as one skin."""
    xf, xt, xr, xb = S['screen'], S['roof_front'], S['roof_rear'], S['back']; zb = S['belt']; H = S['roof'] - zb; wb = S['width'] / 2 - S.get('inset', 4.6); lean = S.get('lean', .30); R = S.get('soft', 5)
    x = np.unique(np.concatenate([np.linspace(xb, xr, 20), np.linspace(xr, xt, 30), np.linspace(xt, xf, 22)])); rows = []
    for xi in x:
        a = np.clip((xf - xi) / (xf - xt), 0, 1); b = np.clip((xi - xb) / (xr - xb), 0, 1) if xr > xb else 1
        h = H * min(1, 1 - (1 - a) ** S.get('screen_curve', 1.12)) * (1 - (1 - b) ** S.get('back_curve', 1.35)); t = np.clip((xi - xr) / (xt - xr), 0, 1); h += S.get('arch', 1.2) * math.sin(math.pi * t) if 0 < t < 1 else 0; h = max(h, .02)
        w0 = wb * curve(S.get('cabin_plan', [(-1, .93), (-.2, 1), (.4, .99), (1, .9)]), (xi - (xf + xb) / 2) / ((xf - xb) / 2)); r = min(R, h * .5); y1 = w0 - (h - r) * lean * .72; y2 = w0 - h * lean - r * .7; cr = S.get('roof_crown', 1.5) * min(1, h / H)
        pts = [(w0, -min(h, S.get('skirt', 1.5))), (w0 - h * .22 * lean * .55, h * .22), (w0 - h * .5 * lean * .66, h * .5), (y1, h - r), (lerp(y1, y2, .38), h - r * .36), (y2, h), (y2 * .6, h + cr * .7), (y2 * .28, h + cr * .95), (0, h + cr)]
        q = np.array(pts); d = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]; seg = np.concatenate([np.linspace(0, d[3], 12), np.linspace(d[3], d[5], 7)[1:], np.linspace(d[5], d[8], 12)[1:]]); Y, Z = curve(np.c_[d, q[:, 0]], seg), curve(np.c_[d, q[:, 1]], seg)
        bow = S.get('bow', 6) * (1 - (Y / wb) ** 2); X = xi + bow * (np.clip((xi - xt) / (xf - xt), 0, 1) ** .7 if xi > xt else 0) - bow * .7 * (np.clip((xr - xi) / max(xr - xb, 1), 0, 1) ** .7 if xi < xr else 0)
        rows.append(np.stack([X, Y, Z + zb, np.full(len(Y), xi), seg / d[-1], np.full(len(Y), h)], 1))
    return np.array(rows)

def both(c, mat, t):
    """Adds triangles, and their mirror image on the other side."""
    if not len(t): return
    c.add(mat, t[..., :3], t[..., 3:6]); m = t[:, ::-1].copy(); m[..., 1] *= -1; m[..., 4] *= -1; c.add(mat, m[..., :3], m[..., 3:6])

def outward(t):
    """Makes sure faces look the way their normals do."""
    f = np.cross(t[:, 1, :3] - t[:, 0, :3], t[:, 2, :3] - t[:, 0, :3]); return t[:, ::-1].copy() if (f * t[..., 3:6].mean(1)).sum() < 0 else t

def line(t, axis, at, w=.22, where=None):
    """A thin dark gap, like the edge of a door."""
    keep = np.empty((0,) + t.shape[1:])
    if where is not None: m = where(t); keep, t = t[~m], t[m]
    a, lo = split(t, lambda q: q[..., axis] - (at - w)); hi, gap = split(a, lambda q: q[..., axis] - (at + w)); return gap, np.concatenate([keep, lo, hi])

def build(S):
    c = Car(); L, W = S['length'] / 2, S['width'] / 2; wx = S['length'] * .32; g, xs = body(c, S); sy = side_y(g); n = welded(g); n = -n if n[len(n) // 2, 12, 1] < 0 else n; t = outward(soup(g, n)); A = S.get('arch_radius', 17.6)
    zs = S.get('sill', 12); belt = S['belt']
    for x0 in (wx, -wx):
        ring = lambda q, x0=x0: A - np.hypot(q[..., 0] - x0, q[..., 2] - 17); m = t[..., 1].mean(1) > W * .5; hole, rest = split(t[m], ring); t = np.concatenate([t[~m], rest])
        a = np.linspace(-.32, math.pi + .32, 30); X, Z = x0 + np.cos(a) * A, 17 + np.sin(a) * A; keep = Z > zs + 1.5; X, Z, a = X[keep], Z[keep], a[keep]; Y = np.array([float(sy(p, q)) for p, q in zip(X, Z)]); Y = np.convolve(np.pad(Y, 1, 'edge'), [.25, .5, .25], 'valid'); inn = np.stack([-np.cos(a), 0 * a, -np.sin(a)], 1)
        r = lambda k, d: np.stack([x0 + np.cos(a) * (A + k), Y + d, 17 + np.sin(a) * (A + k)], 1); lip = np.array([r(1.1, -.06), r(.85, .24), r(.2, .3), r(-.12, .02), r(-.1, -.5)]); ln = normals(lip); s = np.sign((ln[1] * [0, 1, 0]).sum(1).mean() or 1); T = outward(soup(lip, ln * s)); both(c, S.get('lip', 'paint'), T)
        well = np.array([r(-.1, -.5), r(-.1, -.5) * [1, 0, 1] + [0, W * .42, 0]]); both(c, 'under', outward(soup(well, np.array([inn, inn])))); disc = np.array([[(x0, W * .42, 17)] * len(a), r(0, 0) * [1, 0, 1] + [0, W * .42, 0]]); both(c, 'under', outward(soup(disc, np.broadcast_to([0., 1, 0], disc.shape).copy())))
    # Sills and bumpers' lower edges in plain plastic
    low, t = split(t, lambda q: (zs + S.get('plastic', 3.4)) - q[..., 2]); both(c, 'plastic', low)
    front, back, side = (lambda q: q[..., 0].mean(1) > L - 46), (lambda q: q[..., 0].mean(1) < -L + 40), (lambda q: (np.abs(q[..., 4]).mean(1) > .3) & (np.abs(q[..., 0]).mean(1) < L - 9))
    F = lambda q: front(q) & (q[..., 3].mean(1) > .004); K = lambda q: back(q) & (q[..., 3].mean(1) < -.004)
    for s, where, polys, wrap in ((1, F, S.get('front', []), S.get('front_wrap', 19)), (-1, K, S.get('rear', []), S.get('rear_wrap', 15))):
        for mat, poly in polys:
            near, far = split(t, lambda q: s * q[..., 0] - (L - wrap) - (q[..., 2] - 30) * (.5 if s > 0 else .12)); cut, near = convex(near, rounded(poly, S.get('light_round', 1.3)), 1, 2, where); t = np.concatenate([near, far]); lens(c, mat, cut, poly)
    for mat, poly in S.get('sides', []): cut, t = convex(t, poly, 0, 2, side); both(c, mat, cut)
    gaps = []
    for x in S.get('doors', []): cut, t = line(t, 0, x, where=lambda q, x=x: side(q) & (q[..., 2].mean(1) > zs + 4)); gaps.append(cut)
    if S.get('doors'): lo, hi = min(S['doors']), max(S['doors']); cut, t = line(t, 2, zs + 5, where=lambda q: side(q) & (q[..., 0].min(1) > lo) & (q[..., 0].max(1) < hi)); gaps.append(cut)
    if 'hood' in S: up = lambda q: (q[..., 5].mean(1) > .6) & (q[..., 0].mean(1) > S['screen'] - 12); cut, t = line(t, 1, W - 8.5, where=lambda q: up(q) & (q[..., 0].mean(1) < S['hood'])); gaps.append(cut); cut, t = line(t, 0, S['hood'], where=lambda q: (q[..., 5].mean(1) > .35) & (q[..., 1].max(1) < W - 8.2) & (q[..., 0].mean(1) > 0)); gaps.append(cut)
    if 'boot' in S: cut, t = line(t, 1, W - 9, where=lambda q: (q[..., 5].mean(1) > .5) & (q[..., 0].mean(1) < S['back'] + 6)); gaps.append(cut); cut, t = line(t, 2, S['boot'], where=lambda q: K(q) & (q[..., 1].max(1) < W - 8)); gaps.append(cut)
    for q in gaps: both(c, 'gap', q)
    both(c, 'paint', t)
    # Cabin
    q = cabin(S); P, X0, sg, h = q[..., :3], q[..., 3:4], q[..., 4:5], q[..., 5:6]; n = normals(P); n = -n if n[len(n) // 2, 4, 1] < 0 else n; n[:, -1, 1] = 0; u = np.concatenate([P, X0, sg, h], 2); t = soup(u, n); t = np.concatenate([t[..., :3], t[..., 6:9], t[..., 3:6]], 2); t = outward(t); xf, xt, xr, xb = S['screen'], S['roof_front'], S['roof_rear'], S['back']; H = S['roof'] - belt; edge = 17 / 28
    sideways = lambda q: np.abs(q[..., 4]).mean(1) > .62
    pil = S.get('pillar', 2.6)
    for poly in S['windows']:
        cut, t = convex(t, rounded(poly, S.get('window_round', 2.2)), 0, 2, sideways); both(c, 'glass', cut)
    if S.get('black_pillars', True) and S['windows']:
        lo = min(p[0] for w in S['windows'] for p in w); hi = max(p[0] for w in S['windows'] for p in w); a = min(p[1] for w in S['windows'] for p in w); b = max(p[1] for w in S['windows'] for p in w)
        for p, w in zip(S['windows'], S['windows'][1:]): m, k = sorted(sorted(w, key=lambda v: -v[0])[:2], key=lambda v: v[1]), sorted(sorted(p, key=lambda v: v[0])[:2], key=lambda v: v[1]); cut, t = convex(t, [(m[0][0] - 2, m[0][1]), (k[0][0] + 2, k[0][1]), (k[1][0] + 2, k[1][1]), (m[1][0] - 2, m[1][1])], 0, 2, sideways); both(c, 'gloss', cut)
    # Windscreen and rear window: between the pillars, cut on the slope
    for on, x0, x1 in ((S.get('front_glass', True), xt, xf), (S.get('rear_glass', True), xr, xb)):
        if not on: continue
        s = 1 if x1 > x0 else -1; m = (s * (t[..., 6].mean(1) - x0) > 0) & (np.abs(t[..., 3]).mean(1) > .18); z, rest = t[m], t[~m]; lean = S.get('lean', .3); wb = W - S.get('inset', 4.6)
        fs = [lambda q: (wb - q[..., 8] * lean - pil - S.get('soft', 5) * .45 * np.clip(q[..., 8] / 6, 0, 1)) - q[..., 1], lambda q: q[..., 8] - 1.4, lambda q: (H - 1.6) - q[..., 8]]
        for f in fs: z, o = split(z, f); rest = np.concatenate([rest, o])
        both(c, 'glass', z); t = rest
    for poly in S.get('back_windows', []): cut, t = convex(t, rounded(poly, 2.4), 1, 2, lambda q: (q[..., 0].mean(1) < xb + 16) & (q[..., 3].mean(1) < -.35)); both(c, 'glass', cut)
    for x, z in S.get('cabin_lines', []): cut, t = line(t, 0, x, where=lambda q: sideways(q) & (q[..., 2].mean(1) < z)); both(c, 'gap', cut)
    for x0, x1, z in S.get('cabin_rails', []): cut, t = line(t, 2, z, w=.4, where=lambda q: sideways(q) & (q[..., 0].min(1) > x0) & (q[..., 0].max(1) < x1)); both(c, 'gap', cut)
    if S.get('back_split'): cut, t = split(t, lambda q: .25 - np.abs(q[..., 1]) if xb < 0 else q[..., 0] * 0 - 1); keep = cut[..., 0].mean(1) < xb + 6; both(c, 'gap', cut[keep]); t = np.concatenate([t, cut[~keep]])
    both(c, S.get('roof_mat', 'paint'), t); u = t[t[..., 2].min(1) > belt + .2][:, ::-1].copy(); u[..., :3] -= u[..., 3:6] * .5; u[..., 3:6] *= -1; both(c, 'lining', u); trim(c, S, sy); return c

def lens(c, mat, t, poly):
    """Lamps get a dark housing with bright bulbs inside, and grilles get bars."""
    ys, zs = [p[0] for p in poly], [p[1] for p in poly]; y0, y1, z0, z1 = min(ys), max(ys), min(zs), max(zs)
    if mat in ('headlight', 'taillight') and y1 - y0 > 6:
        tall = z1 - z0 > y1 - y0; mid = lambda v: (np.interp(v, [y0, y1], [(poly[0][1] + poly[-1][1]) / 2, (poly[1][1] + poly[2][1]) / 2]) if not tall else 0)
        if mat == 'headlight':
            for f in (.3, .68): y, r = lerp(y0, y1, f), min(2.3, (z1 - z0) * .27); cut, t = convex(t, [(y + r * math.cos(a), mid(y) + r * math.sin(a)) for a in np.linspace(0, math.tau, 15)[:-1]], 1, 2); both(c, 'headlight', cut)
            both(c, 'lamp', t)
        else:
            m = .8; cut, t = convex(t, rounded([(lerp(p[0], (y0 + y1) / 2, .16), lerp(p[1], (z0 + z1) / 2, .5)) for p in poly], .5), 1, 2); both(c, 'taillight', cut); both(c, 'red_glass', t)
    elif mat == 'grille' and z1 - z0 > 4:
        for z in np.arange(z0 + 1.1, z1 - .5, 1.75): cut, t = line(t, 2, z, w=.32); both(c, 'trim', cut)
        both(c, 'grille', t)
    else: both(c, mat, t)

def trim(c, S, sy):
    """Everything bolted on: floor, seats, mirrors, handles, grille bars, plates."""
    L, W, belt, zs = S['length'] / 2, S['width'] / 2, S['belt'], S.get('sill', 12); xf, xb = S['screen'], S['back']; wx = S['length'] * .32
    r = S.get('round', 17) + 1
    for x0, x1, w in ((-L + 5, -L + r, W * .6), (-L + r, L - r, W * .86), (L - r, L - 5, W * .6)): c.add('under', [[(x0, w, zs), (x1, w, zs), (x1, -w, zs)], [(x0, w, zs), (x1, -w, zs), (x0, -w, zs)]], np.broadcast_to([0., 0, -1], (2, 3, 3)))
    if S.get('inside', True):
        x0, x1 = max(xb, -L + 22), min(xf - 8, S.get('floor_front', 999)); c.box('cloth', ((x0 + x1) / 2, 0, zs + 1.6), (x1 - x0, W * 2 - 12, 1.4)); [c.box('cloth', ((x0 + x1) / 2, s * (W - 7.4), (zs + belt) / 2 - 2), (x1 - x0, 1.4, belt - zs - 5)) for s in (-1, 1)]; sz = S.get('seat_z', 0)
        for x, ys in S.get('seats', [(0, 1), (-34, 0)]):
            for y in ((-W * .47, W * .47) if ys else (0,)):
                w = 19 if ys else W * 2 - 17; c.box('leather', (x, y, zs + 9 + sz), (20, w, 8), 2.6); c.box('leather', (x - 12.5, y, zs + 23 + sz), (6.5, w - 1, 25), 2.6, pitch=-13); [c.box('leather', (x - 17, k, zs + 38.5 + sz), (4, 9.5, 6), 1.8, pitch=-8) for k in ((y,) if ys else (-W * .47, W * .47))]
        c.box('plastic', (xf - 15, 0, belt - 5), (17, W * 2 - 19, 9), 3); c.box('plastic', (xf - 20, W * .47, belt - .6), (6, 15, 3.5), 1.4); a = np.linspace(0, math.tau, 21); o = np.array([xf - 22, W * .47, belt - 1.5]); c.tube('plastic', [o + [math.sin(t) * 7.1 * -.42, math.cos(t) * 7.1, math.sin(t) * 7.1 * .9] for t in a], .62, 6); c.box('plastic', o, (1.6, 11.5, 2.2), .7, pitch=-25); c.box('plastic', (xf - 24 - 6, 0, zs + 6), (26, 7, 8), 1.6)
    for s in (-1, 1):
        # Mirrors
        x, y, z = S.get('mirror', (xf - 15, W + 3.6, belt + 2.6)); c.box('paint', (x, s * y, z), (5.4, 8.2, 5.6), 2.4, turn=s * -9); c.box('chrome', (x - 2.75, s * y, z), (.5, 6.6, 4.3), .22, turn=s * -9); c.box('gloss', (x + 1, s * (y - 5.6), z - 2), (2.6, 6, 1.6), .7)
        for hx in S.get('handles', []): c.box('paint' if not S.get('dark_handles') else 'plastic', (hx, s * (float(sy(hx, belt - 7.4)) + .55), belt - 7.4), (6.4, 1.3, 1.25), .55)
    px = S.get('plates', (L - 1, L - 1)); c.box('plastic', (px[0], 0, S.get('plate_front', 17.8)), (1, 13.4, 5.6), .4); c.box('plate', (px[0] + .5, 0, S.get('plate_front', 17.8)), (.5, 12.4, 5), .2); c.box('plastic', (-px[1], 0, S.get('plate_rear', 25)), (1, 13.4, 6.2), .4); c.box('plate', (-px[1] - .5, 0, S.get('plate_rear', 25)), (.5, 12.4, 5.6), .2)
    if S.get('exhaust', True): [c.tube('chrome', [(-L + 12, s, zs + .8), (-L + S.get('pipe_end', 3.2), s, zs + .8)], 1.35, 12) or c.tube('gap', [(-L + 8, s, zs + .8), (-L + S.get('pipe_end', 3.2) - .02, s, zs + .8)], [1.1, 0], 12) for s in S.get('pipes', (W * .55,))]

def tidy(p, n):
    """Joins corners that are the same, and packs everything small."""
    p, n = p.reshape(-1, 3), n.reshape(-1, 3); n = n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-9); k = np.round(np.c_[p * 64, n * 40]).astype(np.int32); _, first, idx = np.unique(k, axis=0, return_index=True, return_inverse=True); idx = idx.reshape(-1, 3); ok = (idx[:, 0] != idx[:, 1]) & (idx[:, 1] != idx[:, 2]) & (idx[:, 0] != idx[:, 2]); return p[first], n[first], idx[ok]

# Plain colours all share one small picture, so a whole car only takes five materials. Colour, roughness, metalness.
PALETTE = {
    'white': ((.80, .80, .81), .3, 0), 'blue_paint': ((.05, .16, .52), .3, 0), 'red_glass': ((.30, .012, .012), .1, 0), 'orange_glass': ((.95, .42, .02), .12, 0),
    'gloss': ((.018, .018, .02), .12, 0), 'plastic': ((.045, .045, .048), .62, 0), 'gap': ((.006, .006, .006), 1, 0), 'under': ((.018, .018, .018), .95, 0),
    'grille': ((.012, .012, .013), .55, 0), 'trim': ((.33, .33, .34), .28, 1), 'lamp': ((.34, .35, .37), .12, .8), 'taillight_white': ((.72, .72, .72), .12, 0),
    'chrome': ((.82, .82, .84), .08, 1), 'steel': ((.46, .46, .48), .35, 1), 'cloth': ((.055, .055, .06), .95, 0), 'leather': ((.075, .066, .062), .6, 0),
    'lining': ((.30, .29, .27), .95, 0), 'plate': ((.86, .86, .83), .5, 0), 'rubber': ((.028, .028, .029), .88, 0), 'rim': ((.62, .63, .65), .24, 1),
    'rim_dark': ((.10, .10, .11), .28, .8), 'hazard': ((.85, .58, .03), .5, 0), 'taxi_light': ((1, .85, .35), .3, 0)}
OWN = ('paint', 'glass', 'headlight', 'taillight')

def save(name, c):
    """Each part: name, corner count, index count, corners (position in 1/64 in, normal, palette square), then indices."""
    os.makedirs(OUT, exist_ok=True); groups = {}
    for m, q in sorted(c.parts.items()):
        p, n, i = tidy(np.concatenate(q.p), np.concatenate(q.n)); assert abs(p).max() < 500, (name, m)
        groups.setdefault(m if m in OWN else 'body', []).append((p, n, i, 0 if m in OWN else list(PALETTE).index(m)))
    d, tris, count = b'', 0, 0
    for g, items in groups.items():
        while items:
            take, size = [], 0
            while items and size + len(items[0][0]) < 65000: take.append(items.pop(0)); size += len(take[-1][0])
            v = np.zeros(size, dtype=[('p', '<i2', 3), ('n', 'i1', 3), ('x', 'u1')]); at, ix = 0, []
            for p, n, i, cell in take: s = slice(at, at + len(p)); v['p'][s] = np.round(p * 64); v['n'][s] = np.round(n * 127); v['x'][s] = cell; ix.append(i + at); at += len(p)
            i = np.concatenate(ix); tris += len(i); count += 1; d += struct.pack('<i', len(g)) + g.encode() + struct.pack('<ii', size, i.size) + v.tobytes() + i.astype('<u2').tobytes()
    open(f'{OUT}/{name}.car', 'wb').write(b'SCAR' + struct.pack('<i', count) + d); print(f'{name:14} {tris:6} triangles {len(d) // 1024:4} KB')

def materials():
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../city')); from PIL import Image; import textures as T
    for kind, pick in (('color', lambda c, r, m: c), ('rough', lambda c, r, m: (r,) * 3), ('metal', lambda c, r, m: (m,) * 3)):
        a = np.zeros((64, 64, 3))
        for k, v in enumerate(PALETTE.values()): x, y = k % 8 * 8, k // 8 * 8; a[y:y + 8, x:x + 8] = pick(*v)
        a = np.where(a <= .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055) if kind == 'color' else a; Image.fromarray(np.round(a.clip(0, 1) * 255).astype('uint8')).save(f"{T.OUT}/{'car' if kind == 'color' else 'car_' + kind}.png")
    P = 'materials/serious/'; T.vmat('car', 64, rough=True, normals=False, surface='metal'); T.vmat('car_paint', 64, roughness=.2, normals=False, surface='metal', color='materials/default/default_color.tga'); T.vmat('car_light', 64, roughness=.12, normals=False, surface='glass', glow=.35, color='materials/default/default_color.tga'); T.vmat('car_glass', 64, roughness=.05, normals=False, surface='glass', color='materials/default/default_color.tga')
    def edit(n, *rs):
        q = open(f'{T.OUT}/{n}.vmat').read().replace('tools/city/textures.py', 'tools/cars/cars.py')
        for a, b in rs: assert a in q, a; q = q.replace(a, b)
        open(f'{T.OUT}/{n}.vmat', 'w').write(q)
    white = ('TextureColor "materials/default/default_color.tga"', 'TextureColor "[1.000000 1.000000 1.000000 0.000000]"'); spec = ('\tshader "shaders/standard.shader"\n', '\tshader "shaders/standard.shader"\n\n\tF_SPECULAR 1\n')
    edit('car', spec, ('\tF_SPECULAR 1\n', '\tF_SPECULAR 1\n\tF_METALNESS_TEXTURE 1\n'), ('\tg_flMetalness "0.000"', f'\tTextureMetalness "{P}car_metal.png"')); edit('car_paint', spec, white); edit('car_light', spec, white)
    edit('car_glass', spec, white, ('\tF_SPECULAR 1\n', '\tF_SPECULAR 1\n\tF_TRANSLUCENT 1\n'), ('g_vColorTint "[1.000000 1.000000 1.000000 0.000000]"', 'g_vColorTint "[0.020000 0.026000 0.030000 0.000000]"'), ('\tg_vTexCoordOffset "[0.000 0.000]"', '\tg_flOpacityScale "1.000"\n\tTextureTranslucency "[0.620000 0.620000 0.620000 0.000000]"\n\n\tg_vTexCoordOffset "[0.000 0.000]"'))

def wheel(style, width=8.6, R=14.0):
    """A wheel round the Y axis, with its outside at +Y."""
    c = Car(); h = width / 2; r = S_RIM[style]['r']
    c.spin('rubber', [(r - .5, -h + 1.0), (r + .4, -h + .25), (r + 1.8, -h), (R - 1.6, -h + .2), (R - .5, -h + .9), (R - .05, -h + 1.9), (R, -h + 3), (R, h - 3), (R - .05, h - 1.9), (R - .5, h - .9), (R - 1.6, h - .2), (r + 1.8, h), (r + .4, h - .25), (r - .5, h - 1.0)], sides=40)
    for y in (-1.7, 0, 1.7): c.spin('gap', [(R + .03, y - .22), (R + .03, y + .22)], sides=40, smooth=False)
    rim = S_RIM[style]['mat']; c.spin(rim, [(r - 1.0, -h + 1.2), (r - 1.5, 0), (r - .9, h - 1.6), (r - .1, h - .75), (r + .35, h - .5)], sides=40); c.spin(rim, [(r + .35, h - .5), (r - .1, h - .4), (r - .8, h - .9), (r - 1.0, h - 1.8)][::-1], sides=40)
    c.spin('steel', [(0, h - 4.6), (r - 3.2, h - 4.6), (r - 3.0, h - 5.0)][::-1], sides=32, smooth=False); c.spin('gap', [(0, h - 6), (r - 1.2, h - 6)][::-1], sides=24, smooth=False)
    n = S_RIM[style]['spokes']
    if n:
        for k in range(n):
            for side in S_RIM[style].get('twin', (0,)):
                a = k / n * math.tau + side; d = np.array([math.cos(a), 0, math.sin(a)]); q = np.array([-math.sin(a), 0, math.cos(a)]); w0, w1 = S_RIM[style]['w']; y0, y1 = h - 1.7, h - .95; rows, ns = [], []
                for t in np.linspace(0, 1, 7):
                    rr = lerp(1.6, r - .6, t); w = lerp(w0, w1, t) / 2; y = lerp(y0, y1, t) + .55 * math.sin(math.pi * t); rows.append([d * rr + q * s * w + [0, y - e, 0] for s, e in ((-1, 2.2), (-1, .25), (-.72, 0), (.72, 0), (1, .25), (1, 2.2))]); ns.append([-q, -q * .7 + [0, .7, 0], [0, 1, 0], [0, 1, 0], q * .7 + [0, .7, 0], q])
                T = outward(soup(np.array(rows, float), np.array(ns, float))); c.add(rim, T[..., :3], T[..., 3:6])
        c.spin(rim, [(0, h - .75), (1.7, h - .8), (2.35, h - 1.1), (2.6, h - 1.7), (2.6, h - 3)][::-1], sides=20); c.spin('gloss', [(0, h - .62), (1.2, h - .66), (1.3, h - .85)][::-1], sides=16)
    else:
        c.spin(rim, [(0, h - 2.4), (2.6, h - 2.4), (3.4, h - 1.7), (5.4, h - 1.5), (6.4, h - 2.2), (r - 1.0, h - 2.3)][::-1], sides=32)
        for k in range(10): a = k / 10 * math.tau; T = Car(); T.spin('gap', [(0, h - 1.78), (.62, h - 1.78)][::-1], sides=10, smooth=False); c.merge(T, (math.cos(a) * 6.7, -.42, math.sin(a) * 6.7))
        for k in range(5): a = k / 5 * math.tau; c.box('chrome', (math.cos(a) * 1.8, h - 2.1, math.sin(a) * 1.8), (.8, .7, .8), .2)
    return c
S_RIM = {'five': dict(r=9.4, spokes=5, w=(2.9, 2.3), mat='rim'), 'sport': dict(r=10.4, spokes=5, w=(1.15, .85), twin=(-.13, .13), mat='rim_dark'), 'steel': dict(r=8.8, spokes=0, w=(0, 0), mat='rim'), 'work': dict(r=9, spokes=0, w=(0, 0), mat='rim_dark')}

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'models.py')).read())
