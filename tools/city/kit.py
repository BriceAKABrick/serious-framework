"""Things the city is put together from: walls with openings, whole buildings, furniture and stations."""
import math, random, terrain
from scene import Scene, Mesh, WORLD, vec, yaw, cross, sub, size_of, flat_uv

S = lambda n: f'materials/serious/{n}.vmat'
B = lambda n: f'materials/sbox/{n}.vmat'
P = lambda n: f'models/sbox/{n}.vmdl'
C = lambda n: f'models/citizen_props/{n}.vmdl'
for n in 'asphalt grass dirt limestone'.split(): WORLD[S(n)] = 256
for n in 'paving stucco_cream stucco_grey stucco_teal stucco_ochre stucco_white'.split(): WORLD[S(n)] = 192
for n in ('ceiling/ceiling_tiles_a', 'roof/roof_bitumen_panels'): WORLD[B(n)] = 64
for n in 'metal_dark metal_grey metal_green metal_white wood_dark counter_top lamp strip_light hedge_core cloth_blue cloth_white rubber screen gold red blue orange leather carpet rug_red water grow_light sacking'.split(): WORLD[S(n)] = 64
for n in 'red green blue'.split(): WORLD[S('awning_' + n)] = 96

GLASS, DARK, GREY, WHITE, WOOD, TOP, STONE = B('glass/glass_a'), S('metal_dark'), S('metal_grey'), S('metal_white'), S('wood_dark'), S('counter_top'), S('limestone')
PLASTER, PAINTED, TILE, PANELLED, BLOCK = B('wall/plaster_b'), B('wall/concrete_painted_a'), B('wall/tile_a'), B('wall/plaster_panelled_01'), B('wall/block_a')
OAK, HERRING, FTILE, FTILE2, CONC = B('floor/wooden_flooring_a'), B('floor/wooden_floor_herringbone_a'), B('floor/tile_a'), B('floor/tile_c'), B('wall/concrete_rough_a')
CTILE, CPLASTER, ROOF = B('ceiling/ceiling_tiles_a'), B('ceiling/ceiling_plaster_01'), B('roof/roof_bitumen_panels')
FLOOR, CEIL = 8, 158       # heights of the ground floor's floor and ceiling
TURN = dict(e=0, n=90, w=180, s=270)
sc = Scene(); rnd = random.Random(4)

def poly(m, p, mat, t=None):
    b = len(m.v); m.v += p; n = cross(sub(p[1], p[0]), sub(p[2], p[0])); m.f.append((list(range(b, b + len(p))), mat, t or [flat_uv(c, n, size_of(mat)) for c in p]))

def beam(m, a, b, w, h, mat):
    """A square bar between two points."""
    d = sub(b, a); L = math.sqrt(sum(v * v for v in d)) or 1; d = [v / L for v in d]; s = (-d[1], d[0], 0) if abs(d[2]) < .99 else (0, 1, 0); q = math.sqrt(sum(v * v for v in s)); s = [v / q for v in s]; u = cross(d, s)
    at = lambda c, i, j: tuple(c[k] + s[k] * i * w / 2 + u[k] * j * h / 2 for k in range(3))
    m.hexa([at(a, -1, -1), at(b, -1, -1), at(b, 1, -1), at(a, 1, -1), at(a, -1, 1), at(b, -1, 1), at(b, 1, 1), at(a, 1, 1)], mat)

def wall(m, x0, y0, x1, y1, z0, z1, mats, holes=()):
    """An upright wall, with holes given as (from, to, bottom, top) along its longer side."""
    along = abs(x1 - x0) > abs(y1 - y0); lo, hi = (min(x0, x1), max(x0, x1)) if along else (min(y0, y1), max(y0, y1))
    def put(a, b, c, d):
        if b - a > .05 and d - c > .05: m.box(a, y0, c, b, y1, d, mats) if along else m.box(x0, a, c, x1, b, d, mats)
    at = lo
    for a, b, c, d in sorted(holes):
        put(at, a, z0, z1); put(a, b, z0, c); put(a, b, d, z1); at = b
    put(at, hi, z0, z1)

def around(m, hole, x0, y0, z0, x1, y1, z1, mats):
    """A flat box with a hole (x0, y0, x1, y1) through it, for stairs."""
    y0, y1 = sorted((y0, y1))
    if not hole: return m.box(x0, y0, z0, x1, y1, z1, mats)
    a, b, c, d = hole
    for q in ((x0, y0, a, y1), (c, y0, x1, y1), (a, y0, c, b), (a, d, c, y1)): m.box(q[0], q[1], z0, q[2], q[3], z1, mats)

def hidden(id, x, y, z, title, area, parent=None):
    """A permanent hidden place. x, y, z is somewhere to stand. Its stations go inside the object this gives back."""
    o = sc.object(title, (0, 0, 0), parent=parent); h = 0 if parent and parent['__guid'] in sc.lifted else terrain.height(x, y); sc.lifted.add(o['__guid'])
    o['Position'] = vec(x, y, z + h); o['Components'] = [{'__type': 'Serious.HiddenPlace', '__guid': o['__guid'][:-1] + ('0' if o['__guid'][-1] != '0' else '1'), '__enabled': True, 'Flags': 0, 'PlaceId': id, 'Title': title, 'Area': area}]
    o['origin'] = (x, y, z); return o

def inside(place, kind, id, title, icon, hint, x0, y0, z0, x1, y1, z1, **more):
    """A station in a hidden place."""
    a, b, c = place['origin']; station(kind, id, title, icon, hint, x0 - a, y0 - b, z0 - c, x1 - a, y1 - b, z1 - c, place, **more)

class Building:
    """An enterable building. side is 1 on the north of the street (its front faces south) and -1 on the south of it."""
    def __init__(self, name, x0, x1, side, depth, skin, inner=PLASTER, floor=OAK, ceil=CPLASTER, at=None, trim=STONE, pit=None):
        self.name, self.x0, self.x1, self.side, self.depth, self.skin, self.inner, self.trim = name, x0, x1, side, depth, skin, inner, trim
        self.front = side * 350 if at is None else at; self.back = self.front + side * depth; self.cx, self.w = (x0 + x1) / 2, x1 - x0
        lo, hi = sorted((self.front, self.back)); self.h = terrain.height(self.cx, (lo + hi) / 2); self.o = sc.object(name, (0, 0, self.h)); sc.lifted.add(self.o['__guid'])
        drop = max(self.h - terrain.height(x, y) for x in (x0, self.cx, x1) for y in (lo, (lo + hi) / 2, hi))
        self.m = Mesh(name + ' walls'); self.t = Mesh(name + ' trim', solid=False); self.g = Mesh(name + ' glass'); self.f = Mesh(name + ' fittings')
        self.floor, self.ceil = floor, ceil
        for q in (self.m, self.t, self.g, self.f): q.bends = False
        if drop > 1: self.m.box(x0, self.front, -drop - 30, x1, self.back, 2, S('stucco_grey'))      # a foundation, down to the low side
        self.fdir, self.bdir = ('s', 'n') if side > 0 else ('n', 's'); self.fn, self.bn = ('south', 'north') if side > 0 else ('north', 'south')
        around(self.m, pit, x0, self.front, 2, x1, self.back, FLOOR, {'all': trim, 'up': floor}); self.top = CEIL + 12; self.hide = None
    def y(self, v): return self.front + self.side * v
    def shell(self, door, holes=(), side_holes=(), back_holes=()):
        s, k = self.skin, self.inner; T = 12
        self.door = door; d = [(self.cx + door[0] - door[1] / 2, self.cx + door[0] + door[1] / 2, FLOOR, FLOOR + door[2])]
        wall(self.m, self.x0, self.y(0), self.x1, self.y(T), FLOOR, CEIL, {'all': s, self.bn: k, 'up': k, 'down': k}, d + list(holes))
        wall(self.m, self.x0, self.y(self.depth - T), self.x1, self.y(self.depth), FLOOR, CEIL, {'all': s, self.fn: k}, back_holes)
        wall(self.m, self.x0, self.y(T), self.x0 + T, self.y(self.depth - T), FLOOR, CEIL, {'all': s, 'east': k}, side_holes)
        wall(self.m, self.x1 - T, self.y(T), self.x1, self.y(self.depth - T), FLOOR, CEIL, {'all': s, 'west': k}, side_holes)
        self.m.box(self.x0, self.front, CEIL, self.x1, self.back, CEIL + 12, {'all': s, 'down': self.ceil, 'up': ROOF})
        # Skirting, a plinth outside, and a surround for the door
        for a, b in ((self.x0 + T, d[0][0]), (d[0][1], self.x1 - T)): self.t.box(a, self.y(T), FLOOR, b, self.y(T + 1.5), FLOOR + 6, self.trim if self.inner == PAINTED else WHITE)
        self.t.box(self.x0 + T, self.y(self.depth - T), FLOOR, self.x1 - T, self.y(self.depth - T - 1.5), FLOOR + 6, WHITE)
        for x, q in ((self.x0 + T, 1.5), (self.x1 - T, -1.5)): self.t.box(x, self.y(T + 2), FLOOR, x + q, self.y(self.depth - T - 2), FLOOR + 6, WHITE)
        for x, q in ((self.x0, -3), (self.x1, 3)): self.t.box(x, self.y(-3), 5, x + q, self.y(self.depth + 3), 26, self.trim)
        self.t.box(self.x0, self.y(self.depth), 5, self.x1, self.y(self.depth + 3), 26, self.trim)
        a, b = d[0][:2]; h = d[0][3]
        for x, q in ((a, -7), (b, 7)): self.t.box(x, self.y(-4), 6, x + q, self.y(0), h + 7, self.trim); self.t.box(x, self.y(T), FLOOR, x + q, self.y(T + 2), h + 7, WHITE)
        self.t.box(a, self.y(-4), h, b, self.y(0), h + 7, self.trim); self.t.box(a, self.y(T), h, b, self.y(T + 2), h + 7, WHITE)
        self.t.box(a, self.y(-22), 6, b, self.y(-2), 6.8, DARK)
    def glazing(self, a, b, z0, z1, bars=1, frame=DARK, plinth=True):
        """A shop window in a hole in the front."""
        v = 6; m = self.t
        self.g.box(a, self.y(v - 1), z0, b, self.y(v + 1), z1, GLASS)
        for x0, x1, c, d in [(a, b, z0, z0 + 4), (a, b, z1 - 4, z1), (a, a + 4, z0, z1), (b - 4, b, z0, z1)] + [(a + (b - a) * k / (bars + 1) - 1.5, a + (b - a) * k / (bars + 1) + 1.5, z0, z1) for k in range(1, bars + 1)]: m.box(x0, self.y(v - 3), c, x1, self.y(v + 3), d, frame)
        if plinth: m.box(a - 6, self.y(-5), z0 - 5, b + 6, self.y(3), z0, self.trim)
    def shopfront(self, door, z0=30, z1=122, sill=28, bars=None, frame=DARK, margin=26):
        dl, dr = self.cx + door[0] - door[1] / 2 - 18, self.cx + door[0] + door[1] / 2 + 18; spans = [(self.x0 + margin, dl), (dr, self.x1 - margin)]; spans = [q for q in spans if q[1] - q[0] > 50]
        self.shell(door, [(a, b, z0, z1) for a, b in spans])
        for a, b in spans: self.glazing(a, b, z0, z1, bars if bars is not None else max(0, round((b - a) / 95) - 1), frame)
        self.open_doors(frame)
    def open_doors(self, frame=DARK):
        """Glass doors, held open."""
        a, b = self.cx + self.door[0] - self.door[1] / 2, self.cx + self.door[0] + self.door[1] / 2; h = FLOOR + self.door[2] - 2; L = min(46, self.door[1] / 2)
        for x, q in ((a, 1), (b, -1)):
            x0, x1 = x + q * 1, x + q * 4; ya, yb = self.y(12), self.y(12 + L)
            for c, d, e, f in ((12, 16, FLOOR + 1, h), (12 + L - 4, 12 + L, FLOOR + 1, h), (16, 8 + L, FLOOR + 1, FLOOR + 11), (16, 8 + L, h - 5, h)): self.f.box(x0, self.y(c), e, x1, self.y(d), f, frame)
            self.g.box(x + q * 2, self.y(16), FLOOR + 11, x + q * 3, self.y(8 + L), h - 5, GLASS); self.t.box(x0 + q * 3, self.y(6 + L), 44, x0 + q * 5, self.y(7.5 + L), 64, GREY)
    def upper(self, floors, win=(0, 1), high=118, spacing=98, size=(48, 72), band=True, parapet=26, inset=0, skip_back=False, cornice=10, seed=0):
        """Floors above the ground floor. They're solid: only the ground floor can be entered."""
        r = random.Random(self.name + str(seed)); x0, x1, ya, yb = self.x0 + inset, self.x1 - inset, self.y(inset), self.y(self.depth - inset); z = self.top
        if band:
            for q in ((self.x0 - 4, self.y(-4), self.x1 + 4, self.y(0)), (self.x0 - 4, self.y(self.depth), self.x1 + 4, self.y(self.depth + 4)), (self.x0 - 4, self.y(0), self.x0, self.y(self.depth)), (self.x1, self.y(0), self.x1 + 4, self.y(self.depth))): self.t.box(q[0], q[1], z - 9, q[2], q[3], z, self.trim)
        if floors:
            t = z + floors * high; self.m.box(x0, ya, z, x1, yb, t, {'all': self.skin, 'up': ROOF})
            for n in range(floors):
                b = z + n * high + 24
                self.windows(self.fdir, x0, x1, ya, b, win, spacing, size, r)
                if not skip_back: self.windows(self.bdir, x0, x1, yb, b, win, spacing * 1.25, size, r, .85)
                lo, hi = sorted((ya, yb)); self.windows('w', lo, hi, x0, b, win, spacing * 1.35, size, r, .8); self.windows('e', lo, hi, x1, b, win, spacing * 1.35, size, r, .8)
            z = t
        self.roof_z = z; p = parapet; lo, hi = sorted((ya, yb))
        for q in ((x0, lo, x1, lo + 9), (x0, hi - 9, x1, hi), (x0, lo + 9, x0 + 9, hi - 9), (x1 - 9, lo + 9, x1, hi - 9)): self.m.box(q[0], q[1], z, q[2], q[3], z + p, self.skin)
        e = 4
        for q in ((x0 - e, lo - e, x1 + e, lo + 9 + e), (x0 - e, hi - 9 - e, x1 + e, hi + e), (x0 - e, lo + 9 + e, x0 + 9 + e, hi - 9 - e), (x1 - 9 - e, lo + 9 + e, x1 + e, hi - 9 - e)): self.t.box(q[0], q[1], z + p, q[2], q[3], z + p + 5, self.trim)
        if cornice:
            c = 9
            for q in ((x0 - c, lo - c, x1 + c, lo), (x0 - c, hi, x1 + c, hi + c), (x0 - c, lo, x0, hi), (x1, lo, x1 + c, hi)): self.t.box(q[0], q[1], z - cornice, q[2], q[3], z, self.trim)
    def windows(self, face, a, b, at, z, win, spacing, size, r, keep=1):
        w, h = size; n = int((b - a - 40) / spacing)
        for k in range(n):
            c = (a + b) / 2 + (k - (n - 1) / 2) * spacing; v = r.choice(win); p = r.random()
            if p > keep or (self.hide and face == self.fdir and abs(c - self.cx) < self.hide[0] and z < self.hide[1]): continue
            window(self.t, face, c, z, at, w, h, v, self.trim)
            if r.random() < .09 and face != self.fdir: aircon(face, c, z - 34, at, self.o)
    def sign(self, name, high=34, off=0, z=None, ratio=8, wide=None):
        w = min(high * ratio, self.w * .8); h = w / ratio; z = z or (FLOOR + self.door[2] + 8); x = self.cx + off
        if wide: self.t.box(self.x0 + 6, self.y(-3), z - 4, self.x1 - 6, self.y(0), z + h + 4, wide)
        self.t.box(x - w / 2 - 2, self.y(-6), z - 2, x + w / 2 + 2, self.y(-2.9), z + h + 2, DARK); self.t.panel(self.fdir, x - w / 2, x + w / 2, z, z + h, self.y(-6.3), S('sign_' + name))
        for q in (-.3, 0, .3): self.t.box(x + q * w - 1, self.y(-20), z + h + 5, x + q * w + 1, self.y(0), z + h + 6.5, DARK); self.t.box(x + q * w - 6, self.y(-24), z + h + 1, x + q * w + 6, self.y(-17), z + h + 6, DARK)
    def awning(self, a, b, color, z=126, out=44, drop=20):
        m = self.t; y0, y1 = self.y(0), self.y(-out); q = [(a, y1, z - drop - 1), (b, y1, z - drop - 1), (b, y0, z - 1), (a, y0, z - 1)]
        if self.side < 0: q = [q[3], q[2], q[1], q[0]]
        m.hexa(q + [(x, y, c + 1.5) for x, y, c in q], S('awning_' + color)); m.box(a, y1, z - drop - 10, b, y1 + self.side * .8, z - drop, S('awning_' + color))
    def lights(self, nx=2, ny=2, radius=430, color='1.5,1.42,1.25,1', fixture=True, power=1, zone=None):
        x0, x1, v0, v1 = zone or (self.x0 + 12, self.x1 - 12, 12, self.depth - 12)
        for i in range(nx):
            for j in range(ny):
                x, y = x0 + (x1 - x0) * (i + .5) / nx, self.y(v0 + (v1 - v0) * (j + .5) / ny)
                if fixture: self.t.box(x - 30, y - 5, CEIL - 5, x + 30, y + 5, CEIL - 1.5, S('strip_light')); self.t.box(x - 31, y - 7, CEIL - 1.5, x + 31, y + 7, CEIL, WHITE)
                light(x, y, CEIL - 22, radius, color, self.o)
    def rooftop(self, vents=3, tank=False, hut=True):
        r = random.Random(self.name + 'roof'); z = self.roof_z; lo, hi = sorted((self.y(50), self.y(self.depth - 50))); x0, x1 = self.x0 + 60, self.x1 - 60; m = self.m
        if hut:
            x, y = x0 + 60, self.y(self.depth - 90); m.box(x - 50, y - 45, z, x + 50, y + 45, z + 92, {'all': self.skin, 'up': ROOF}); self.t.box(x - 56, y - 51, z + 92, x + 56, y + 51, z + 97, self.trim); door_panel(self.t, self.fdir, x, z, y - self.side * 45)
        for k in range(vents):
            x, y = r.uniform(x0 + 140, x1), r.uniform(lo, hi)
            if k % 2 == 0:
                m.box(x - 34, y - 26, z, x + 34, y + 26, z + 6, CONC); m.box(x - 30, y - 22, z + 6, x + 30, y + 22, z + 46, WHITE); self.t.cylinder(x, y, z + 46, 17, 4, DARK, 14)
                for q in range(5): self.t.box(x - 26, y - 22.6, z + 12 + q * 6, x + 26, y + 22.6, z + 14 + q * 6, GREY)
            else: self.t.cylinder(x, y, z, 7, 34, GREY, 10); self.t.cylinder(x, y, z + 34, 13, 5, GREY, 10, 3)
        if tank:
            x, y = x1 - 60, self.y(self.depth * .55)
            for a in (-28, 28):
                for b in (-28, 28): m.box(x + a - 3, y + b - 3, z, x + a + 3, y + b + 3, z + 60, DARK)
            m.box(x - 36, y - 36, z + 60, x + 36, y + 36, z + 65, DARK); m.cylinder(x, y, z + 65, 42, 84, S('wood_dark'), 16); m.cylinder(x, y, z + 149, 46, 26, DARK, 16, 4)
    def back_door(self, off=0, light_on=True):
        x = self.cx + off; y = self.y(self.depth); door_panel(self.t, self.bdir, x, 8, y); self.m.box(x - 36, y, 2, x + 36, y + self.side * 34, 8, CONC); self.t.box(x - 34, y, 118, x + 34, y + self.side * 26, 122, DARK)
        self.t.box(x - 7, y, 106, x + 7, y + self.side * 6, 112, S('lamp'))
    def done(self):
        for q in (self.m, self.f, self.t, self.g): sc.mesh(q, self.o)

def light(x, y, z, radius, color, parent=None): sc.object('Light', (x, y, z), comps=[('Sandbox.PointLight', {'LightColor': color, 'Radius': radius, 'Attenuation': 1, 'Shadows': False})], parent=parent, tags='light')

OUTDIR = dict(n=(0, 1), s=(0, -1), e=(1, 0), w=(-1, 0))
def slab(m, face, a, b, z0, z1, at, thick, mat):
    """A box lying against a wall, standing out from it by thick."""
    dx, dy = OUTDIR[face]
    if dx: m.box(at, a, z0, at + dx * thick, b, z1, mat)
    else: m.box(a, at, z0, b, at + dy * thick, z1, mat)

def window(m, face, c, z, at, w, h, v, trim=STONE):
    k = OUTDIR[face][0] or OUTDIR[face][1]; m.panel(face, c - w / 2, c + w / 2, z, z + h, at + k * .8, S(f'window_{v}'))
    slab(m, face, c - w / 2 - 5, c + w / 2 + 5, z - 5, z, at, 5, trim); slab(m, face, c - w / 2 - 6, c + w / 2 + 6, z + h, z + h + 8, at, 3, trim)
    slab(m, face, c - w / 2 - 4, c - w / 2, z, z + h, at, 2.5, trim); slab(m, face, c + w / 2, c + w / 2 + 4, z, z + h, at, 2.5, trim)

def door_panel(m, face, c, z, at, w=48, h=96, trim=STONE):
    k = OUTDIR[face][0] or OUTDIR[face][1]; m.panel(face, c - w / 2, c + w / 2, z, z + h, at + k * .8, S('door'))
    for a, b, d, e in ((-w / 2 - 6, -w / 2, z, z + h + 6), (w / 2, w / 2 + 6, z, z + h + 6), (-w / 2, w / 2, z + h, z + h + 6)): slab(m, face, c + a, c + b, d, e, at, 4, trim)

def aircon(face, c, z, at, parent):
    dx, dy = OUTDIR[face]; x, y = (at, c) if dx else (c, at); sc.prop(P('industrial/aircon_unit_wall/aircon_unit_' + rnd.choice(['small', 'medium']) + '_wall'), x, y, z, TURN[face] - 90, parent, solid=False)

# Stations and markers -------------------------------------------------------------------------------------------------

def station(kind, id, title, icon, hint, x0, y0, z0, x1, y1, z1, parent=None, **more):
    """Something you press E at. The box is what you have to look at."""
    x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1))
    sc.object(title, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), comps=[(f'Serious.{kind}Station', {'StationId': id, 'Title': title, 'Icon': icon, 'Hint': hint, **more}),
        ('Sandbox.BoxCollider', {'Center': '0,0,0', 'Scale': vec(x1 - x0 + 2, y1 - y0 + 2, z1 - z0 + 1), 'IsTrigger': False, 'Static': True})], parent=parent)

def blocker(name, x0, y0, z0, x1, y1, z1, parent=None, lift=True):
    """Something you can't walk through and can't see."""
    sc.object(name, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), comps=[('Sandbox.BoxCollider', {'Center': '0,0,0', 'Scale': vec(x1 - x0, y1 - y0, z1 - z0), 'IsTrigger': False, 'Static': True})], parent=parent, lift=lift)

def marker(kind, x, y, z, turn=0, name=None, parent=None): sc.object(name or kind, (x, y, z), yaw(turn), [('Serious.Marker', {'Kind': kind})], parent=parent)
def clerk(x, y, face, seed, clothes=(), parent=None, z=FLOOR): sc.object('Clerk', (x, y, z), yaw(TURN[face]), [('Serious.Clerk', {'Seed': seed, 'Outfit': [f'models/clothing/{c}.clothing' for c in clothes]})], parent=parent)

# Furniture ------------------------------------------------------------------------------------------------------------

def counter(m, x0, y0, x1, y1, front=WOOD, top=TOP, h=42, z=FLOOR):
    x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1)); m.box(x0 + 3, y0 + 3, z, x1 - 3, y1 - 3, z + 5, DARK); m.box(x0, y0, z + 5, x1, y1, z + h - 4, front); m.box(x0 - 3, y0 - 3, z + h - 4, x1 + 3, y1 + 3, z + h, top)
    n = max(1, round((x1 - x0) / 50)); k = max(1, round((y1 - y0) / 50))
    for i in range(n):
        a, b = x0 + (x1 - x0) * i / n + 4, x0 + (x1 - x0) * (i + 1) / n - 4; m.box(a, y0 - 1.2, z + 10, b, y0, z + h - 9, front); m.box(a, y1, z + 10, b, y1 + 1.2, z + h - 9, front)
    for i in range(k if x1 - x0 < y1 - y0 else 0):
        a, b = y0 + (y1 - y0) * i / k + 4, y0 + (y1 - y0) * (i + 1) / k - 4; m.box(x0 - 1.2, a, z + 10, x0, b, z + h - 9, front); m.box(x1, a, z + 10, x1 + 1.2, b, z + h - 9, front)

def shelf(m, face, a, b, at, deep=20, rows=3, z=FLOOR, goods=(0, 1, 2), frame=WHITE, first=6, step=26, back=True):
    """Shelving with goods on it, seen from the side it faces. at is the back of it."""
    k = OUTDIR[face][0] or OUTDIR[face][1]; top = z + first + rows * step
    if back: slab(m, face, a, b, z, top + 4, at, 2, frame)
    for q in (a, b - 2): slab(m, face, q, q + 2, z, top + 4, at + k * 2, deep - 2, frame)
    slab(m, face, a + 2, b - 2, z, z + first - 2, at + k * 2, deep - 4, DARK)
    for i in range(rows + 1): slab(m, face, a + 2, b - 2, z + first + i * step - 2, z + first + i * step, at + k * 2, deep - 1, frame)
    for i in range(rows):
        n = max(1, round((b - a) / 104)); g = rnd.choice(goods)
        for j in range(n):
            u0, u1 = a + 2 + (b - a - 4) * j / n, a + 2 + (b - a - 4) * (j + 1) / n; m.panel(face, u0, u1, z + first + i * step, z + first + (i + 1) * step - 2, at + k * (deep - 6), S(f'goods_{g}'))

def gondola(m, axis, c, a, b, **k):
    """A shop shelf with two sides."""
    f = ('s', 'n') if axis == 'x' else ('w', 'e'); shelf(m, f[0], a, b, c, **k); shelf(m, f[1], a, b, c, **k)

def table(m, cx, cy, w, d, h=29, top=WOOD, leg=WOOD, z=FLOOR):
    m.cbox(cx, cy, z + h - 2, w, d, 2, top)
    for a in (-1, 1):
        for b in (-1, 1): m.cbox(cx + a * (w / 2 - 4), cy + b * (d / 2 - 4), z, 3, 3, h - 2, leg)

def round_table(m, cx, cy, r=20, h=29, z=FLOOR, top=WOOD): m.cylinder(cx, cy, z, 11, 2, DARK, 12); m.cylinder(cx, cy, z + 2, 2.5, h - 4, DARK, 8); m.cylinder(cx, cy, z + h - 2, r, 2, top, 16)

def desk(m, cx, cy, face, w=64, d=30, parent=None, pc=True, top=WOOD):
    """An office desk. face is the way the person at it looks."""
    dx, dy = OUTDIR[face]; W, D = (w, d) if dy else (d, w); m.cbox(cx, cy, FLOOR + 27, W, D, 2, top)
    for q in (-1, 1): m.cbox(cx + (q * (w / 2 - 2) if dy else 0), cy + (q * (w / 2 - 2) if dx else 0), FLOOR, 3 if dy else d - 4, d - 4 if dy else 3, 27, GREY)
    slab(m, face, (cx if dy else cy) - w / 2 + 4, (cx if dy else cy) + w / 2 - 4, FLOOR + 8, FLOOR + 26, (cy if dy else cx) + (dy or dx) * (d / 2 - 4), 1.5, GREY)
    if pc: monitor(m, cx + dx * 6, cy + dy * 6, face, FLOOR + 29)
    sc.prop(P('office/office_chair/office_chair'), cx - dx * (d / 2 + 14), cy - dy * (d / 2 + 14), FLOOR, TURN[face] + rnd.randint(-25, 25), parent)

def monitor(m, x, y, face, z):
    """A screen for somebody looking the way face points."""
    dx, dy = OUTDIR[face]; w = 22; W, D = (w, 1.5) if dy else (1.5, w); m.cbox(x, y, z, 9, 9, 1, DARK); m.cbox(x, y, z + 1, 2, 2, 6, DARK); m.cbox(x, y, z + 6, W, D, 14, DARK)
    k = dx or dy; f = {'n': 's', 's': 'n', 'e': 'w', 'w': 'e'}[face]; c = x if dy else y; m.panel(f, c - w / 2 + 1, c + w / 2 - 1, z + 7, z + 19, (y if dy else x) - k * 1.2, S('screen')); m.cbox(x - dx * 13, y - dy * 13, z, 15 if dy else 6, 6 if dy else 15, 1, DARK)

def till(m, x, y, face, z=FLOOR + 42):
    dx, dy = OUTDIR[face]; m.cbox(x, y, z, 17, 17, 5, DARK); m.cbox(x + dx * 3, y + dy * 3, z + 5, 13, 13, 4, GREY); monitor(m, x + dx * 4, y + dy * 4, face, z + 5)

def bed(m, x, y, face, w=40, d=80, cover='cloth_blue', frame=WHITE, wheels=False):
    """face points from the pillow to the feet."""
    dx, dy = OUTDIR[face]; F = lambda a, b, c, e, z0, z1, mat: m.box(x + a, y + (b if dy > 0 else -b), z0, x + c, y + (e if dy > 0 else -e), z1, mat) if dy else m.box(x + (b if dx > 0 else -b), y + a, z0, x + (e if dx > 0 else -e), y + c, z1, mat)
    z = FLOOR; F(-w / 2, 0, w / 2, d, z + 9, z + 13, frame); F(-w / 2 + 1, 1, w / 2 - 1, d - 1, z + 13, z + 20, S('cloth_white')); F(-w / 2 - .5, 25, w / 2 + .5, d - .4, z + 12, z + 21.5, S(cover)); F(-w / 2 + 6, 4, w / 2 - 6, 18, z + 20, z + 25, S('cloth_white')); F(-w / 2, -2, w / 2, 0, z + 4, z + 36, frame); F(-w / 2, d, w / 2, d + 2, z + 4, z + 26, frame)
    for a in (-w / 2 + 1, w / 2 - 4):
        for b in (1, d - 4): F(a, b, a + 3, b + 3, z, z + 9, DARK)

def picture(m, face, c, z, at, w, h, mat, frame=DARK, d=1.5):
    slab(m, face, c - w / 2 - 1.5, c + w / 2 + 1.5, z - 1.5, z + h + 1.5, at, d, frame); k = OUTDIR[face][0] or OUTDIR[face][1]; m.panel(face, c - w / 2, c + w / 2, z, z + h, at + k * (d + .3), mat)

def plant(m, x, y, parent=None, z=FLOOR, s=1): m.cylinder(x, y, z, 7 * s, 14 * s, S('stucco_ochre'), 10, 9 * s); m.cylinder(x, y, z + 14 * s - .5, 8 * s, .8, S('dirt'), 10); sc.object('Plant', (x, y, z + 12 * s), comps=[('Serious.Greenery', {'Kind': 'Plant', 'Height': 38 * s, 'Seed': rnd.randint(1, 5), 'Solid': False})], parent=parent)
def tree(x, y, h=None, kind=None, z=6, parent=None): sc.object('Tree', (x, y, z), yaw(rnd.randint(0, 359)), [('Serious.Greenery', {'Kind': kind or rnd.choice(['Oak', 'Oak', 'Lime']), 'Height': h or rnd.randint(230, 340), 'Seed': rnd.randint(1, 6), 'Solid': True})], parent=parent)

def hedge(m, x0, y0, x1, y1, h=40, z=6):
    """A solid green core with leafy cut-out faces standing off it."""
    x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1)); m.box(x0 + 3, y0 + 3, z, x1 - 3, y1 - 3, z + h - 3, S('hedge_core'))

def disc(m, face, c, z, at, r, thick, mat, sides=20):
    """A round plate on a wall."""
    dx, dy = OUTDIR[face]; k = dx or dy; q = [(math.cos(i / sides * math.tau) * r, math.sin(i / sides * math.tau) * r) for i in range(sides)]
    P3 = lambda a, b, o: (at + k * o, c + a, z + b) if dx else (c + a, at + k * o, z + b)
    if (dx > 0) or (dy < 0): order = q
    else: order = q[::-1]
    poly(m, [P3(a, b, thick) for a, b in order], mat)
    for i in range(sides): a, b = order[i], order[(i + 1) % sides]; poly(m, [P3(*a, 0), P3(*b, 0), P3(*b, thick), P3(*a, thick)], mat)

CAR_PAINT = {'red': '0.5,0.035,0.03,1', 'blue': '0.05,0.13,0.34,1', 'orange': '0.75,0.22,0.03,1', 'metal_white': '0.78,0.78,0.77,1', 'metal_dark': '0.03,0.032,0.036,1', 'metal_grey': '0.27,0.28,0.3,1', 'metal_green': '0.06,0.2,0.12,1'}
CAR_SIZE = {'sedan': '186,74,47', 'compact': '156,70,49', 'sport': '180,78,39', 'van': '206,80,80'}
def car(x, y, turn, color, z=FLOOR, parent=None, wrecked=False, van=False):
    """A car that's part of the scenery, with a body from tools/cars. The ones people drive are Vehicle."""
    body = 'van' if van else 'sport' if color == 'red' and not wrecked else 'compact' if color in ('orange', 'metal_green', 'metal_grey') else 'sedan'
    sc.object('Scenery car', (x, y, z), yaw(turn), [('Serious.SceneryCar', {'Body': body, 'Wheels': {'van': 'wheel_steel', 'sport': 'wheel_sport'}.get(body, 'wheel_five'), 'Paint': CAR_PAINT[color], 'Size': CAR_SIZE[body], 'Wrecked': wrecked})], parent=parent)
