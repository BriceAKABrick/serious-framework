"""How high the ground is. Everything in the city is laid out flat and then lifted onto this."""
import math, bisect

WEST = 44            # the west end of Main Street
NORTH = 140          # North Road and the homes
SMOOTH = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (v - a) / (b - a))))
ramp_x = [-1490 + 265 * i / 8 for i in range(9)]
ramp_y = [1500 + 800 * i / 12 for i in range(13)]

def along(nodes, f, v):
    """f, but straight between the nodes, so everything laid on a slope agrees about where it is."""
    if v <= nodes[0]: return f(nodes[0])
    if v >= nodes[-1]: return f(nodes[-1])
    i = bisect.bisect_right(nodes, v); a, b = nodes[i - 1], nodes[i]; t = (v - a) / (b - a); return f(a) * (1 - t) + f(b) * t

west = lambda x: along(ramp_x, lambda v: WEST * (1 - SMOOTH(ramp_x[0], ramp_x[-1], v)), x)
climb = lambda y: along(ramp_y, lambda v: SMOOTH(ramp_y[0], ramp_y[-1], v), y)
def step(v, a, b): return min(1, max(0, (v - a) / (b - a)))

FOUNTAIN, BANDSTAND = (-1870, -1740), (-740, -1440)

def town(x, y):
    w = west(x); a = abs(x)
    if y > 1500:
        road = w + (NORTH - w) * climb(y)                                      # the three roads climb steadily
        t = max(step(y, 1530, 1536) * step(a, 700, 706), step(y, 1776, 1782))  # the lots between them are terraces
        lot = w + (NORTH - w) * t
        k = step(a, 255, 261) * (1 - step(a, 3470, 3476)); return road + (lot - road) * k
    if y < -1175 and x < -290:
        d = math.dist((x, y), FOUNTAIN); w -= 58 * (1 - SMOOTH(290, 565, d)); w += 26 * (1 - SMOOTH(200, 268, math.dist((x, y), BANDSTAND)))
    return w

# Flat places out past the ring road: the scrapyard, the back room, and the roads to them
FLAT = [(4000, -3990, 6070, -2380), (-5450, 2380, -4000, 3560)]
SPOTS = []           # hidden spots, filled in by city.py: level ground on a hillside

def hills(x, y):
    dx, dy = max(0, abs(x) - 4130), max(0, abs(y) - 2870); d = math.hypot(dx, dy)
    if d <= 0: return 0
    m = min([1] + [SMOOTH(0, 520, math.hypot(max(a - x, 0, x - c), max(b - y, 0, y - e))) for a, b, c, e in FLAT])
    n = math.sin(x / 640 + 1.3) * math.cos(y / 710 - .4) * .6 + math.sin((x + y) / 930 + 2) * .4
    return SMOOTH(0, 1100, d) * (150 + 125 * n) * m + SMOOTH(1500, 4500, d) * 420 * m

def raw(x, y): return town(max(-4125, min(4125, x)), max(-2865, min(2865, y))) + hills(x, y)

_flat = {}
def height(x, y):
    h = raw(x, y)
    if abs(x) > 4130 or abs(y) > 2870:
        for s in SPOTS:
            d = math.dist((x, y), s)
            if d < 720:
                if s not in _flat: _flat[s] = raw(*s)
                h += (_flat[s] - h) * (1 - SMOOTH(200, 720, d))
    return h

# Where flat faces are cut so they can bend
XS = set(ramp_x) | {s * v for s in (-1, 1) for v in (255, 261, 700, 706, 3470, 3476, 4000, 4130)} | {-290, -3500, -2560, -2480, -1260, -1180} | set(range(-2430, -1290, 57)) | set(range(-1010, -460, 45))
YS = set(ramp_y) | {1530, 1536, 1776, 1782, -1175, -1160, -2320, -1780, -1700} | set(range(-2310, -1170, 57)) | {-2870, 2870}
XS |= set(range(-9500, -4130, 215)) | set(range(4130, 9501, 215)) | set(range(-4130, 4131, 236)); YS |= set(range(-7500, -2870, 215)) | set(range(2870, 7501, 215))
YS |= set(range(-945, 1500, 215)) | {-2735, -2600, -2460, 2460, 2660}
XS, YS = sorted(XS), sorted(YS)

def cuts(a, b, lines): return [a] + [v for v in lines[bisect.bisect_right(lines, a):bisect.bisect_left(lines, b)] if v - a > .5 and b - v > .5] + [b]
