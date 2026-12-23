"""Writes s&box scenes: editable meshes, props, lights and components."""
import terrain
import struct, uuid, json, math, hashlib

NS = uuid.UUID('6f1f2b1e-5e0a-4c55-9a53-000000000001')
WORLD = {}   # material -> how many units one repeat of its texture covers

def size_of(mat):
    return WORLD.get(mat, 128)

def guid(*parts):
    """The same name always gets the same id, so making the city again doesn't change every line of the file."""
    return str(uuid.uuid5(NS, '/'.join(map(str, parts))))

def num(v):
    return f'{v:.4f}'.rstrip('0').rstrip('.') if v else '0'

def vec(*v):
    return ','.join('0' if abs(x) < 5e-5 else num(x) for x in v)

def yaw(deg):
    a = math.radians(deg) / 2
    return vec(0, 0, math.sin(a), math.cos(a))

def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])

def flat_uv(p, n, s):
    """World space texture coordinates, with up as up on walls."""
    x, y, z = p
    k = max(range(3), key=lambda i: abs(n[i]))
    if k == 2: return (x / s, -y / s)
    if k == 1: return ((x if n[1] < 0 else -x) / s, -z / s)
    return ((y if n[0] > 0 else -y) / s, -z / s)

class Mesh:
    """A set of faces. Corners go counter-clockwise seen from outside."""
    def __init__(self, name, tags='world', solid=True):
        self.name, self.tags, self.solid = name, tags, solid
        self.v, self.f = [], []
        self.bends, self.anchors = True, []      # follows the ground, unless it's part of a building

    def at(self, x=None, y=None):
        """What's added next stays upright and stands on the ground at this point. With nothing, it bends with the ground."""
        self.anchors.append((len(self.v), None if x is None else terrain.height(x, y)))

    def level(self, z):
        """What's added next is at exactly the height it says, plus this."""
        self.anchors.append((len(self.v), z))

    def lift(self):
        """Puts everything on the ground."""
        spans = [(0, None)] + self.anchors + [(len(self.v), None)]
        for (a, h), (b, _) in zip(spans, spans[1:]):
            for i in range(a, b): x, y, z = self.v[i]; self.v[i] = (x, y, z + (terrain.height(x, y) if h is None else h))

    def hexa(self, p, mats, uv=None, skip=()):
        """Eight corners: the bottom four counter-clockwise from above, then the four over them."""
        b = len(self.v); self.v += p
        sides = dict(down=(3, 2, 1, 0), up=(4, 5, 6, 7), south=(0, 1, 5, 4), east=(1, 2, 6, 5), north=(2, 3, 7, 6), west=(3, 0, 4, 7))
        for k, idx in sides.items():
            if k in skip: continue
            m = mats.get(k, mats.get('all')) if isinstance(mats, dict) else mats
            q = [p[i] for i in idx]; n = cross(sub(q[1], q[0]), sub(q[2], q[0])); s = size_of(m)
            if uv and k in uv: t = [(0, 1), (1, 1), (1, 0), (0, 0)]
            else: t = [flat_uv(c, n, s) for c in q]
            self.f.append(([b + i for i in idx], m, t))

    def box(self, x0, y0, z0, x1, y1, z1, mats, uv=None):
        x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1)); z0, z1 = sorted((z0, z1))
        if min(x1 - x0, y1 - y0, z1 - z0) < .01: return
        whole = lambda a, b, c, d, m, skip=(): self.hexa([(a, b, z0), (c, b, z0), (c, d, z0), (a, d, z0), (a, b, z1), (c, b, z1), (c, d, z1), (a, d, z1)], m, uv, skip)
        if not self.bends or (self.anchors and self.anchors[-1][1] is not None) or max(x1 - x0, y1 - y0) < 30: return whole(x0, y0, x1, y1, mats)
        xs, ys = terrain.cuts(x0, x1, terrain.XS), terrain.cuts(y0, y1, terrain.YS); h = [[terrain.height(x, y) for y in ys] for x in xs]
        if all(abs(a - b) < .05 for p, q in zip(h, h[1:]) for a, b in zip(p, q)): xs, h = [x0, x1], [h[0], h[-1]]
        if all(abs(a - b) < .05 for p in h for a, b in zip(p, p[1:])): ys, h = [y0, y1], [[p[0], p[-1]] for p in h]
        for i in range(len(xs) - 1):
            for j in range(len(ys) - 1):
                skip = {s for s, inside in (('west', i), ('east', i < len(xs) - 2), ('south', j), ('north', j < len(ys) - 2)) if inside}
                if len(xs) + len(ys) > 4: skip.add('down')
                c = [h[i + a][j + b] for a in (0, 1) for b in (0, 1)]; steep = max(abs(c[2] - c[0]), abs(c[3] - c[1])) > 1.2 * (xs[i + 1] - xs[i]) or max(abs(c[1] - c[0]), abs(c[3] - c[2])) > 1.2 * (ys[j + 1] - ys[j])
                whole(xs[i], ys[j], xs[i + 1], ys[j + 1], 'materials/sbox/wall/block_a.vmat' if steep else mats, skip)

    def cbox(self, cx, cy, z, w, d, h, mats, uv=None):
        self.box(cx - w / 2, cy - d / 2, z, cx + w / 2, cy + d / 2, z + h, mats, uv)

    def quad(self, p, mat, t=None):
        b = len(self.v); self.v += p; n = cross(sub(p[1], p[0]), sub(p[2], p[0]))
        self.f.append(([b, b + 1, b + 2, b + 3], mat, t or [flat_uv(c, n, size_of(mat)) for c in p]))

    def panel(self, face, a0, a1, z0, z1, at, mat):
        """An upright picture filling a rectangle. face is n, s, e or w: the way it looks. at is where the wall is."""
        p = dict(s=[(a0, at), (a1, at)], n=[(a1, at), (a0, at)], e=[(at, a0), (at, a1)], w=[(at, a1), (at, a0)])[face]
        self.quad([(*p[0], z0), (*p[1], z0), (*p[1], z1), (*p[0], z1)], mat, [(0, 1), (1, 1), (1, 0), (0, 0)])

    def cylinder(self, cx, cy, z, r, h, mat, sides=10, r2=None):
        r2 = r if r2 is None else r2; b = len(self.v); s = size_of(mat); ring = [(math.cos(i / sides * math.tau), math.sin(i / sides * math.tau)) for i in range(sides)]
        self.v += [(cx + c * r, cy + d * r, z) for c, d in ring] + [(cx + c * r2, cy + d * r2, z + h) for c, d in ring]
        for i in range(sides):
            j = (i + 1) % sides; u0, u1 = i / sides * math.tau * r / s, (i + 1) / sides * math.tau * r / s
            self.f.append(([b + i, b + j, b + sides + j, b + sides + i], mat, [(u0, h / s), (u1, h / s), (u1, 0), (u0, 0)]))
        self.f.append(([b + sides + i for i in range(sides)], mat, [(c * r2 / s, d * r2 / s) for c, d in ring]))
        self.f.append(([b + i for i in reversed(range(sides))], mat, [(c * r / s, d * r / s) for c, d in reversed(ring)]))

    def encode(self, o):
        """Turns the faces into the half edge format that s&box's map editor uses."""
        E, uv, half, vedge, face, mats = [], [], {}, [-1] * len(self.v), [], []
        def edge(a, b):
            if (a, b) not in half:
                i = len(E); half[(a, b)], half[(b, a)] = i, i + 1
                E.extend([[b, i + 1, -1, -1], [a, i, -1, -1]]); uv.extend([(0., 0.), (0., 0.)])
                if vedge[a] < 0: vedge[a] = i
                if vedge[b] < 0: vedge[b] = i + 1
            return half[(a, b)]
        for fi, (idx, m, t) in enumerate(self.f):
            if m not in mats: mats.append(m)
            es = [edge(idx[k - 1], idx[k]) for k in range(len(idx))]
            for k, e in enumerate(es):
                assert E[e][3] == -1, f'{self.name}: two faces use the same edge'
                E[e][2], E[e][3], uv[e] = es[(k + 1) % len(es)], fi, t[k]
            face.append(es[0])
        out = {E[e ^ 1][0]: e for e in range(len(E)) if E[e][3] == -1}   # start corner of each open edge
        for e in range(len(E)):
            if E[e][3] == -1: E[e][2] = out[E[e][0]]
        nv, ne, nf = len(self.v), len(E), len(face)
        topo = struct.pack('<iii', nv, ne, nf) + struct.pack(f'<{nv}i', *vedge) + struct.pack(f'<{4 * ne}i', *[x for e in E for x in e]) + struct.pack(f'<{nf}i', *face)
        secs = [('topology', topo), ('positions', b''.join(struct.pack('<fff', p[0] - o[0], p[1] - o[1], p[2] - o[2]) for p in self.v)), ('blends', bytes(4 * ne)), ('colors', bytes(4 * ne)),
                ('texcoord', b''.join(struct.pack('<ff', *t) for t in uv)), ('materialindex', struct.pack(f'<{nf}i', *[mats.index(m) for _, m, _ in self.f])), ('edgeflags', bytes(4 * ne))]
        d = struct.pack('<ii', 1, len(secs))
        for n, b in secs: d += struct.pack('<i', len(n)) + n.encode() + struct.pack('<i', len(b)) + b
        return d, mats

    def middle(self):
        lo = [min(p[i] for p in self.v) for i in range(3)]; hi = [max(p[i] for p in self.v) for i in range(3)]
        return (round((lo[0] + hi[0]) / 2), round((lo[1] + hi[1]) / 2), round(lo[2]))

class Scene:
    def __init__(self):
        self.root, self.blobs, self.meshes, self.props, self.count = [], {}, [], [], {}
        self.lifted = set()      # objects whose children are already at the right height

    def object(self, name, pos=(0, 0, 0), rot='0,0,0,1', comps=(), tags='', parent=None, scale='1,1,1', net=2, lift=True):
        if lift and comps and not (parent and parent['__guid'] in self.lifted): pos = (pos[0], pos[1], pos[2] + terrain.height(pos[0], pos[1]))
        n = self.count[name] = self.count.get(name, 0) + 1; g = guid(name, n)
        o = {'__guid': g, '__version': 2, 'Flags': 0, 'Name': name, 'Position': vec(*pos), 'Rotation': rot, 'Scale': scale, 'Tags': tags, 'Enabled': True, 'NetworkMode': net, 'NetworkFlags': 0, 'NetworkOrphaned': 0, 'NetworkTransmit': True, 'OwnerTransfer': 1,
             'Components': [{'__type': t, '__guid': guid(g, i, t), '__enabled': True, 'Flags': 0, **v} for i, (t, v) in enumerate(comps)], 'Children': []}
        (parent['Children'] if parent else self.root).append(o)
        return o

    def mesh(self, m, parent=None, at=None, turn=0):
        """Adds a mesh. With at, the mesh was made around 0,0,0 and gets moved there and turned."""
        if not m.f: return
        own = parent and parent['__guid'] in self.lifted
        if m.bends and not own and not at: m.lift()
        self.meshes.append((m, at, turn)); o = (0, 0, 0) if at else m.middle(); data, mats = m.encode(o); b = str(uuid.UUID(bytes=hashlib.sha1(data).digest()[:16], version=5)); self.blobs[b] = data
        self.object(m.name, at or o, yaw(turn), lift=bool(at), comps=[('Sandbox.MeshComponent', {'Collision': 'Mesh' if m.solid else 'None', 'Color': '1,1,1,1', 'HideInGame': False, 'IsTrigger': False, 'Mesh': {'Data': {'$blob': b}, 'Materials': mats}, 'RenderType': 'On', 'SmoothingAngle': 40, 'Static': True})], tags=m.tags, parent=parent)

    def prop(self, model, x, y, z, turn=0, parent=None, tint='1,1,1,1', solid=True, scale=1):
        c = [('Sandbox.ModelRenderer', {'Model': model, 'RenderType': 'On', 'Tint': tint})]
        if solid: c.append(('Sandbox.ModelCollider', {'Model': model, 'Static': True, 'IsTrigger': False}))
        self.props.append((model, x, y, z, turn, scale)); self.object(model.split('/')[-1][:-5], (x, y, z), yaw(turn), c, parent=parent, scale=vec(scale, scale, scale))

    def save(self, path, title):
        def tidy(o): o.pop('origin', None); [tidy(k) for k in o['Children']]
        for o in self.root: tidy(o)
        used = {'SceneProperties': {'NetworkInterpolation': True, 'PhysicsMode': 'Physics3D', 'TimeScale': 1, 'WantsSystemScene': True, 'Metadata': {}, 'NavMesh': {'Enabled': False}}, 'ResourceVersion': 3, 'Title': title, 'Description': None, '__references': [], '__version': 3}
        with open(path, 'w', newline='\n') as f: json.dump({'__guid': guid('scene', title), 'GameObjects': self.root, **used}, f, indent=1)
        off = 8 + 32 * len(self.blobs); head = struct.pack('<ii', 1, len(self.blobs)); body = b''
        for g, d in sorted(self.blobs.items()):
            head += uuid.UUID(g).bytes_le + struct.pack('<iqi', 1, off + len(body), len(d)); body += d
        open(path + '_d', 'wb').write(head + body)
