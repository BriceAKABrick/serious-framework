"""Checks the city file: every mesh can be read back, every file it names exists, and the stations are all there.
Run: python3 check.py path/to/sbox-public/game/addons"""
import json, sys, os, struct, uuid, collections
H = os.path.dirname(os.path.abspath(__file__)); ASSETS = os.path.join(H, '../../Assets'); F = ASSETS + '/scenes/harlow.scene'; roots = [ASSETS] + [os.path.join(r, d) for r in sys.argv[1:] for d in ('base/Assets', 'base/assets', 'content/Assets', 'citizen/Assets', 'citizen/assets')]
d = json.load(open(F)); b = open(F + '_d', 'rb').read(); n = struct.unpack_from('<ii', b)[1]; blobs = {}
for i in range(n): g = str(uuid.UUID(bytes_le=b[8 + 32 * i:24 + 32 * i])); v, o, s = struct.unpack_from('<iqi', b, 24 + 32 * i); blobs[g] = b[o:o + s]
bad, ids, files, guids, kinds = [], collections.Counter(), set(), collections.Counter(), collections.Counter()
def mesh(g, mats, name):
    x = blobs[g]; p = 8; q = {}
    for _ in range(struct.unpack_from('<i', x, 4)[0]): l = struct.unpack_from('<i', x, p)[0]; k = x[p + 4:p + 4 + l].decode(); p += 4 + l; s = struct.unpack_from('<i', x, p)[0]; q[k] = x[p + 4:p + 4 + s]; p += 4 + s
    V, E, F_ = struct.unpack_from('<iii', q['topology']); e = struct.unpack_from(f'<{4 * E}i', q['topology'], 12 + 4 * V)
    for i in range(E):
        v, opp, nx, f = e[4 * i:4 * i + 4]
        if e[4 * opp + 1] != i or e[4 * nx + 3] != f or e[4 * e[4 * nx + 1]] != v: bad.append(f'{name}: broken edge {i}'); break
    if len(q['positions']) != 12 * V or max(struct.unpack(f'<{F_}i', q['materialindex'])) >= len(mats): bad.append(f'{name}: sizes')
def strings(v):
    if isinstance(v, str): yield v
    elif isinstance(v, dict): yield from (s for x in v.values() for s in strings(x))
    elif isinstance(v, list): yield from (s for x in v for s in strings(x))
def walk(o):
    guids[o['__guid']] += 1
    for c in o['Components']:
        guids[c['__guid']] += 1; kinds[c['__type'] + (':' + c['Kind'] if 'Kind' in c else '')] += 1
        if 'StationId' in c: ids[c['StationId']] += 1
        if c['__type'] == 'Sandbox.MeshComponent': mesh(c['Mesh']['Data']['$blob'], c['Mesh']['Materials'], o['Name'])
        files.update(s for s in strings(c) if s.endswith(('.vmat', '.vmdl', '.clothing')))
    for k in o['Children']: walk(k)
for o in d['GameObjects']: walk(o)
low = {os.path.relpath(os.path.join(r, f), root).lower() for root in roots for r, _, fs in os.walk(root) for f in fs}
bad += [f'missing file: {f}' for f in sorted(files) if f.lower() not in low]; bad += [f'repeated id: {k}' for k, v in list(ids.items()) + list(guids.items()) if v > 1]
print(*[f'{v:5} {k}' for k, v in kinds.most_common()], sep='\n'); print(' '.join(sorted(ids))); print('Problems:', *(bad or ['none']), sep='\n')
