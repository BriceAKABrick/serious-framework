"""Builds the city and writes it to Assets/scenes/harlow.scene. The ground's height comes from terrain.py. Run: python3 city.py
North is up the Y axis and east is up the X axis. One unit is an inch."""
import os, sys, json
from kit import *

SCENES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/scenes'); SCENE = SCENES + '/harlow.scene'
R = rnd

PIT = (1725, -878, 1905, -826)      # the stairs down behind the diner's counter

# Ground and roads -----------------------------------------------------------------------------------------------------

def ground():
    m = Mesh('Ground'); road = S('asphalt')
    for q in ((-9500, 2800, 9500, 7500), (-9500, -7500, 9500, -2800), (-9500, -2800, -4000, 2800), (4000, -2800, 9500, 2800)): m.box(q[0], q[1], -60, q[2], q[3], -1, S('grass'))
    for q in ((-4000, 2400, 4000, 2800), (-4000, -2800, 4000, -2400), (-4000, -2400, -3600, 2400), (3600, -2400, 4000, 2400), (-3600, -200, 3600, 200), (-200, 200, 200, 2400), (-200, -2400, 200, -200),
              (4000, -2750, 5150, -2450), (4850, -2985, 5150, -2750), (-5050, 2450, -4000, 2750)): m.box(q[0], q[1], -8, q[2], q[3], 0, road)
    m.box(-5080, 2750, -8, -4920, 3108, -.4, S('dirt'))
    for a in (-1, 1):
        for b in (-1, 1):
            x0, x1 = sorted((a * 200, a * 3600)); y0, y1 = sorted((b * 200, b * 2400)); around(m, PIT if (a, b) == (1, -1) else None, x0 + 10, y0 + 10, -8, x1 - 10, y1 - 10, 6, S('paving'))
            for q in ((x0, y0, x1, y0 + 10), (x0, y1 - 10, x1, y1), (x0, y0 + 10, x0 + 10, y1 - 10), (x1 - 10, y0 + 10, x1, y1 - 10)): m.box(q[0], q[1], -8, q[2], q[3], 6, STONE)
    # Verges round the outside of the ring road
    for q in ((-4120, 2800, 4120, 2812), (-4120, -2812, 4120, -2800)): m.box(q[0], q[1], -8, q[2], q[3], 5, STONE)
    sc.mesh(m)

OVER = Mesh('Yards')       # everything laid on top of the pavement
def lay(x0, y0, x1, y1, mat, top=6.8): OVER.box(x0, y0, 1, x1, y1, top, S(mat))
def ramp(face, a, b, at, m=OVER, out=34):
    """A dropped kerb, so cars can get up. at is the edge of the pavement and face is the way down."""
    dx, dy = OUTDIR[face]; q = at + (dx or dy) * out; z = -2
    if dy: p = [(a, q), (b, q), (b, at), (a, at)] if dy < 0 else [(a, at), (b, at), (b, q), (a, q)]; low = [0, 0, 1, 1] if dy < 0 else [1, 1, 0, 0]
    else: p = [(q, a), (at, a), (at, b), (q, b)] if dx < 0 else [(at, a), (q, a), (q, b), (at, b)]; low = [0, 1, 1, 0] if dx < 0 else [1, 0, 0, 1]
    m.hexa([(*c, z) for c in p] + [(*c, 6.05 if k else .1) for c, k in zip(p, low)], S('paving'))

def markings():
    m = Mesh('Road markings', solid=False); W, Y = S('paint_white'), S('paint_yellow'); d = lambda x0, y0, x1, y1, mat=W: m.box(x0, y0, -1, x1, y1, .6, mat)
    for x in range(-3440, 3441, 200):
        if abs(x) > 380 and not any(abs(x - c) < 110 for c in (-1370, 1510)): d(x - 45, -3.5, x + 45, 3.5, Y)
    for y in range(-2240, 2241, 200):
        if abs(y) > 380: d(-3.5, y - 45, 3.5, y + 45, Y)
    for x in range(-3800, 3801, 240): d(x - 50, 2597, x + 50, 2603); d(x - 50, -2603, x + 50, -2597)
    for y in range(-2160, 2161, 240): d(-3803, y - 50, -3797, y + 50); d(3797, y - 50, 3803, y + 50)
    # Crossings: at the middle of town, and halfway down Main Street each way
    for k in range(9):
        q = -180 + k * 42
        for e in (-1, 1): d(e * 270 - 38, q, e * 270 + 38, q + 22); d(q, e * 270 - 38, q + 22, e * 270 + 38)
        for c in (-1370, 1510): d(c - 38, q, c + 38, q + 22)
    for e in (-1, 1): d(e * 330 - 6, 0 if e < 0 else -196, e * 330 + 6, 0 if e > 0 else 196) if False else None
    d(-342, -194, -330, -6); d(330, 6, 342, 194); d(6, -342, 194, -330); d(-194, 330, -6, 342)
    # Parking bays
    for s in (-1, 1):
        for x0, x1 in ((-2460, -1440), (1640, 2700), (-3400, -2700)) if s > 0 else ((-2440, -1500), (1020, 1420), (1600, 2560), (-3100, -2560)):
            n = int((x1 - x0) / 210)
            for i in range(n + 1): d(x0 + i * 210 - 2, s * 102, x0 + i * 210 + 2, s * 196)
            d(x0, s * 102 - 2, x0 + n * 210, s * 102 + 2)
    for x in (-2560, 1180): # staff bays outside the hospital and the police
        pass
    for sx, sy in ((-1, -1), (1, 1)):
        for y in range(1200, 1621, 210): d(sx * 102, sy * y - 2, sx * 196, sy * y + 2)
        d(sx * 102 - 2, min(sy * 1200, sy * 1620), sx * 102 + 2, max(sy * 1200, sy * 1620))
    # Drain covers
    for x in range(-3400, 3401, 850):
        for s in (-1, 1): m.box(x - 14, s * 186 - 9, -1, x + 14, s * 186 + 9, .5, DARK)
    sc.mesh(m)

# North side of Main Street --------------------------------------------------------------------------------------------

def hospital():
    b = Building('Hospital', -3450, -2550, 1, 700, S('stucco_white'), PLASTER, FTILE, CTILE); m, t = b.f, b.t
    b.shopfront((0, 130, 100), z0=34, z1=124, bars=3, frame=WHITE); b.upper(3, (2, 3), spacing=92, size=(66, 70), cornice=0); b.sign('hospital', 42); b.rooftop(6, tank=True); b.back_door(-260); b.back_door(200)
    m.box(-3090, 292, 118, -2910, 350, 126, WHITE); t.box(-3086, 296, 114, -2914, 346, 118, S('strip_light'))      # canopy
    for x in (-3084, -2916): b.t.cylinder(x, 298, 6, 4, 112, WHITE, 12)
    k = -2660; t.box(k - 46, 344, 226, k + 46, 350, 318, WHITE); t.box(k - 12, 340, 236, k + 12, 344, 308, S('red')); t.box(k - 36, 340.2, 260, k + 36, 344, 284, S('red'))
    for z, h in ((8, 40),): m.box(-3438, 566, z, -3436, 838, z + h, S('stucco_teal')); m.box(-2564, 362, z, -2562, 838, z + h, S('stucco_teal'))
    # Reception, waiting room, wards at the back, a store each side
    counter(m, -3110, 740, -2890, 780, WHITE, TOP); station('Clinic', 'clinic', 'Hospital reception', 'local_hospital', 'Treatment, $100', -3110, 740, 8, -2890, 780, 50, b.o); clerk(-3000, 812, 's', 11, ['jacket/fleece_jacket/fleece_jacket_white'], b.o)
    monitor(m, -3060, 764, 's', 50); monitor(m, -2935, 764, 's', 50); picture(m, 's', -3000, 106, 840, 220, 27.5, S('sign_hospital'))
    wall(b.m, -3438, 840, -2562, 848, FLOOR, CEIL, {'all': PLASTER}, [(-3300, -3230, 8, 108), (-2790, -2720, 8, 108)]); wall(b.m, -3190, 848, -3182, 1038, FLOOR, CEIL, PLASTER); wall(b.m, -2700, 848, -2692, 1038, FLOOR, CEIL, PLASTER, [(890, 950, 8, 108)])
    wall(b.m, -3438, 700, -3260, 708, FLOOR, CEIL, PLASTER, [(-3350, -3290, 8, 108)])
    for i in range(3): sc.prop(P('industrial/lockers/locker_group_01'), -3424, 866 + i * 60, 8, 0, b.o)
    station('Duty', 'duty_paramedic', 'Paramedic lockers', 'checkroom', 'Clock in or out', -3436, 858, 8, -3412, 1040, 81, b.o, JobId='paramedic'); m.box(-3340, 930, 8, -3280, 948, 25, S('wood_dark'))
    counter(m, -2690, 960, -2562, 990, WHITE, TOP); station('Shop', 'ems_supplies', 'Medical supplies', 'storefront', 'Staff only', -2690, 960, 8, -2562, 990, 50, b.o, ShopId='ems'); shelf(m, 's', -2690, -2564, 1037, goods=(0, 3), deep=14)
    for i, x in enumerate((-3120, -3000, -2880, -2760)):
        bed(m, x, 1034, 's', cover=('cloth_blue', 'cloth_white')[i % 2]); m.cbox(x + 34, 1022, 8, 18, 18, 26, WHITE); beam(m, (x - 30, 1034, 8), (x - 30, 1034, 78), 2, 2, GREY); m.cbox(x - 30, 1034, 60, 12, 6, 14, S('strip_light')); picture(m, 's', x, 72, 1038, 34, 14, S('screen'))
        if i: b.t.box(x - 60, 930, 14, x - 59, 1036, 96, S('cloth_blue')); t.box(x - 61, 926, 96, x - 58, 1038, 98, GREY)
    for i in range(5): sc.prop(P('home/plastic_chair/plastic_chair'), -3400, 400 + i * 32, 8, 0, b.o)
    for i in range(4): sc.prop(P('home/plastic_chair/plastic_chair'), -2600, 430 + i * 32, 8, 180, b.o)
    table(m, -3335, 465, 30, 60, 17); plant(m, -3415, 585, b.o, s=1.3); plant(m, -2590, 385, b.o, s=1.3); picture(m, 'w', 640, 56, -2562, 38, 50, S('poster_2')); picture(m, 'e', 640, 56, -3438, 38, 50, S('poster_2')); picture(m, 'w', 720, 60, -2562, 44, 34, S('poster_1'))
    m.box(-3260, 700, 8, -3255, 840, 100, PLASTER); sc.prop(P('home/dentist_chair/dentist_chair'), -3350, 790, 12, 270, b.o); sc.prop(P('bathroom/sink/sink_01'), -3426, 770, 40, 0, b.o, solid=False)
    b.lights(4, 1, 460, zone=(-3438, -2562, 12, 470)); b.lights(3, 1, 330, zone=(-3182, -2692, 500, 690)); b.lights(1, 1, 260, zone=(-3438, -3190, 500, 690)); marker('Hospital', -3000, 560, 9, 270); b.done()

def city_hall():
    b = Building('City Hall', -2310, -1490, 1, 660, STONE, PANELLED, HERRING, CPLASTER); m, t = b.f, b.t
    b.shopfront((0, 130, 108), z0=44, z1=130, bars=2, frame=WOOD); b.hide = (270, 300); b.upper(2, (0, 1), spacing=110, size=(54, 82), high=128, cornice=16, parapet=34); b.rooftop(2, hut=False); b.back_door(150)
    # Portico
    cx = b.cx; m.box(cx - 210, 276, 6, cx + 210, 350, 8, STONE); m.box(cx - 218, 268, 164, cx + 218, 350, 180, STONE); m.box(cx - 226, 262, 236, cx + 226, 350, 244, STONE); m.box(cx - 214, 272, 180, cx + 214, 350, 236, STONE)
    t.panel('s', cx - 150, cx + 150, 189, 226, 271.5, S('sign_cityhall')); g = 268; poly(m, [(cx - 226, g, 244), (cx + 226, g, 244), (cx, g, 308)], STONE); poly(m, [(cx - 226, g, 244), (cx, g, 308), (cx, 350, 308), (cx - 226, 350, 244)], STONE); poly(m, [(cx + 226, 350, 244), (cx, 350, 308), (cx, g, 308), (cx + 226, g, 244)], STONE); disc(m, 's', cx, 267, g, 15, 3, WHITE); m.box(cx - 1, g - 4, 267, cx + 1, g - 3, 279, DARK); m.box(cx, g - 4, 266, cx + 8, g - 3, 268, DARK)
    for x in (-186, -96, 96, 186): m.cbox(cx + x, 296, 8, 38, 38, 8, STONE); m.cylinder(cx + x, 296, 16, 15, 136, STONE, 18, 12.5); m.cbox(cx + x, 296, 152, 36, 36, 12, STONE)
    for x in (-330, 330): beam(t, (cx + x, 344, 200), (cx + x, 290, 236), 2.4, 2.4, WHITE); t.quad([(cx + x, 338, 146), (cx + x, 296, 174), (cx + x, 296, 230), (cx + x, 338, 202)], S('flag'), [(0, 1), (1, 1), (1, 0), (0, 0)]); t.quad([(cx + x - .4, 296, 174), (cx + x - .4, 338, 146), (cx + x - .4, 338, 202), (cx + x - .4, 296, 230)], S('flag'), [(1, 1), (0, 1), (0, 0), (1, 0)])
    # Hall: job center on the left, licenses on the right
    for x0, x1, k in ((-2140, -1940, 'Job center'), (-1825, -1695, 'Licenses')):
        counter(m, x0, 760, x1, 800, WOOD, STONE)
        for x in (x0 - 3, (x0 + x1) / 2, x1 + 3): t.box(x - 1.5, 778, 50, x + 1.5, 781, 96, S('gold'))
        b.g.box(x0, 779, 62, x1, 780, 94, GLASS); t.box(x0 - 4, 777, 94, x1 + 4, 782, 98, S('gold'))
    station('JobCenter', 'job_center', 'Job center', 'badge', 'Find work', -2140, 760, 8, -1940, 800, 60, b.o); clerk(-2040, 826, 's', 21, ['jacket/suit_jacket/suit_jacket_blue'], b.o); station('Shop', 'licenses', 'Licenses', 'storefront', 'Buy things', -1825, 760, 8, -1695, 800, 60, b.o, ShopId='city_hall'); clerk(-1760, 826, 's', 22, ['jacket/suit_jacket/suit_jacket_brown'], b.o)
    b.t.box(-2140, 779, 100, -1940, 780, 125, S('sign_mainstreet')) if False else None
    for x, y in ((-2120, 520), (-1680, 520), (-2120, 690), (-1680, 690)): m.cbox(x, y, 8, 40, 40, 14, STONE); m.cylinder(x, y, 22, 15, 122, STONE, 16, 13); m.cbox(x, y, 144, 38, 38, 14, STONE)
    for x in (-2210, -1590):
        for y in (450, 600): m.cbox(x, y, 22, 24, 74, 4, S('leather')); m.cbox(x, y, 8, 18, 66, 14, WOOD)
    for x in (-1990, -1810):
        for y in (560, 630, 700): m.cylinder(x, y, 8, 7, 1.5, S('gold'), 12); m.cylinder(x, y, 9, 1.4, 34, S('gold'), 8)
        for y in (560, 630): beam(m, (x, y, 39), (x, y + 35, 33), 1.6, 1.6, S('rug_red')); beam(m, (x, y + 35, 33), (x, y + 70, 39), 1.6, 1.6, S('rug_red'))
    t.box(-1960, 366, 8, -1840, 740, 8.6, S('rug_red')); picture(m, 'e', 640, 50, -2298, 120, 82, S('citymap'), WOOD); picture(m, 'w', 640, 60, -1502, 44, 58, S('poster_1'), WOOD); picture(m, 'w', 520, 60, -1502, 44, 58, S('poster_0'), WOOD)
    wall(b.m, -2298, 880, -1502, 888, FLOOR, CEIL, PANELLED, [(-1945, -1855, 8, 108)]); desk(m, -2180, 940, 'e', parent=b.o); desk(m, -2040, 940, 'e', parent=b.o); desk(m, -1640, 940, 'w', parent=b.o); shelf(m, 's', -1840, -1720, 997, goods=('books',), frame=WOOD, deep=16, rows=4)
    disc(m, 's', -1900, 126, 880, 12, 2, WHITE); m.box(-1901, 877, 126, -1899.6, 878, 135, DARK); m.box(-1900, 877, 125, -1894, 878, 126.4, DARK)
    for x in (-2280, -1520): plant(m, x, 400, b.o, s=1.5)
    b.lights(3, 2, 420, zone=(-2298, -1502, 12, 530)); b.lights(3, 1, 260, zone=(-2298, -1502, 540, 648)); b.done()

def bank():
    b = Building('Bank', -1220, -580, 1, 580, S('limestone'), PLASTER, FTILE2, CPLASTER, trim=S('stucco_grey')); m, t = b.f, b.t; cx = b.cx
    b.shopfront((0, 110, 104), z0=44, z1=128, bars=1, frame=S('gold')); b.upper(4, (3, 2), spacing=106, size=(58, 80), cornice=14); b.sign('bank', 38); b.rooftop(4); b.back_door(-180)
    for x in (b.x0 + 12, b.x1 - 12, cx - 84, cx + 84): m.box(x - 12, 338, 6, x + 12, 350, 160, S('stucco_grey')); m.box(x - 15, 335, 6, x + 15, 350, 26, S('stucco_grey'))
    counter(m, -1060, 740, -740, 780, WOOD, STONE, 44); station('Bank', 'bank_1', 'Bank teller', 'account_balance', 'Deposit and withdraw', -1060, 740, 8, -740, 780, 54, b.o)
    b.g.box(-1060, 760, 60, -740, 761, 112, GLASS); t.box(-1064, 757, 112, -736, 764, 116, S('gold'))
    for i in range(5): t.box(-1062 + i * 80, 758, 52, -1059 + i * 80, 763, 112, S('gold'))
    clerk(-980, 806, 's', 31, ['jacket/suit_jacket/suit_jacket_black'], b.o); clerk(-820, 806, 's', 32, ['jacket/suit_jacket/suit_jacket_blue'], b.o); monitor(m, -930, 772, 's', 52); monitor(m, -770, 772, 's', 52)
    wall(b.m, -1070, 784, -1064, 918, FLOOR, CEIL, PLASTER, [(816, 872, 8, 108)]); wall(b.m, -736, 784, -730, 918, FLOOR, CEIL, PLASTER); [b.m.box(x, 738, 8, x + 6, 784, 52, PLASTER) for x in (-1070, -736)]
    # The vault
    disc(m, 's', -900, 66, 918, 50, 5, GREY, 28); disc(m, 's', -900, 66, 913, 42, 4, WHITE, 28); disc(m, 's', -900, 66, 909, 12, 4, S('gold'), 16)
    for a in range(8): q = a / 8 * math.tau; m.cbox(-900 + math.cos(q) * 46, 912, 66 + math.sin(q) * 46 - 3, 6, 6, 6, DARK); beam(m, (-900, 904, 66), (-900 + math.cos(q) * 24, 904, 66 + math.sin(q) * 24), 2.5, 2.5, S('gold')) if a % 2 == 0 else None
    for x in (-1160, -640): m.cbox(x, 470, 22, 84, 30, 5, S('leather')); m.cbox(x, 470, 8, 76, 24, 14, WOOD)
    desk(m, -1160, 620, 's', parent=b.o); desk(m, -640, 620, 's', parent=b.o); clerk(-1160, 662, 's', 33, ['jacket/suit_jacket/suit_jacket_brown'], b.o); sc.prop(P('home/upholstered_armchair/upholstered_armchair'), -1160, 560, 8, 90, b.o); sc.prop(P('home/upholstered_armchair/upholstered_armchair'), -640, 560, 8, 90, b.o)
    t.box(-980, 366, 8, -820, 700, 8.6, S('carpet')); plant(m, -1195, 380, b.o, s=1.5); plant(m, -605, 380, b.o, s=1.5); picture(m, 'e', 560, 60, -1208, 70, 44, S('billboard_1'), S('gold')); picture(m, 'w', 560, 60, -592, 44, 58, S('poster_1'), S('gold'))
    sc.prop(P('street/cctv_globe/cctv_globe'), -900, 700, CEIL - 1, 0, b.o, solid=False); b.lights(2, 2, 430); b.done()

def police():
    b = Building('Police', 420, 1380, 1, 820, S('brick_brown'), PAINTED, FTILE, CTILE); m, t = b.f, b.t; cx = b.cx
    b.shopfront((0, 130, 100), z0=44, z1=122, bars=3); b.upper(2, (2, 3), spacing=104, size=(70, 62), cornice=0, parapet=34); b.sign('police', 40); b.rooftop(5); b.back_door(-330); b.back_door(330)
    z = b.roof_z; beam(m, (1240, 1000, z), (1240, 1000, z + 210), 6, 6, GREY); [beam(m, (1240 - 26, 1000, z + 90 + k * 28), (1240 + 26, 1000, z + 90 + k * 28), 2, 2, GREY) for k in range(4)]; m.cbox(1240, 1000, z + 210, 5, 5, 6, S('red'))
    for x in (760, 1040): t.box(x - 7, 332, 104, x + 7, 350, 122, S('blue')); t.box(x - 9, 330, 122, x + 9, 350, 125, DARK)
    # Front desk
    counter(m, 770, 757, 1030, 803, WOOD, TOP); monitor(m, 830, 786, 's', 50); monitor(m, 970, 786, 's', 50); clerk(900, 836, 's', 41, ['vest/police_vest/police_vest', 'trousers/tactical_trousers/tactical_trousers'], b.o); picture(m, 's', 900, 66, 905, 176, 22, S('sign_police'))
    wall(b.m, 760, 905, 1040, 913, FLOOR, CEIL, PAINTED)
    # Locker room on the left, armory on the right
    wall(b.m, 640, 362, 648, 700, FLOOR, CEIL, PAINTED, [(600, 664, 8, 108)]); wall(b.m, 432, 700, 648, 708, FLOOR, CEIL, PAINTED)
    for i in range(5): sc.prop(P('industrial/lockers/locker_group_0' + str(1 + i % 2)), 445, 376 + i * 60, 8, 0, b.o)
    station('Duty', 'duty_police', 'Police lockers', 'checkroom', 'Clock in or out', 433, 366, 8, 458, 668, 82, b.o, JobId='police'); m.box(530, 420, 24, 550, 620, 27, WOOD); [m.box(536, y, 8, 544, y + 8, 24, DARK) for y in (440, 590)]
    wall(b.m, 1160, 362, 1168, 700, FLOOR, CEIL, BLOCK, [(600, 664, 8, 108)]); wall(b.m, 1160, 700, 1368, 708, FLOOR, CEIL, BLOCK); counter(m, 1225, 540, 1355, 580, GREY, DARK) if False else counter(m, 1170, 470, 1366, 500, GREY, DARK)
    station('Shop', 'armory', 'Armory', 'storefront', 'Staff only', 1170, 470, 8, 1366, 500, 50, b.o, ShopId='police_armory'); picture(m, 'n', 1268, 50, 362, 170, 85, S('wall_guns')); clerk(1268, 436, 'n', 42, ['vest/tactical_armour/tactical_armour', 'trousers/tactical_trousers/tactical_trousers'], b.o)
    # Offices beside the desk
    for x, f in ((520, 'e'), (520, 'e'), (1280, 'w')): pass
    desk(m, 540, 780, 'n', parent=b.o); desk(m, 660, 860, 's', parent=b.o); desk(m, 1140, 780, 'n', parent=b.o); desk(m, 1270, 860, 's', parent=b.o); shelf(m, 'e', 770, 900, 432, goods=('books',), rows=4, deep=16, frame=GREY); picture(m, 'w', 800, 46, 1368, 110, 75, S('citymap'), WOOD)
    for i in range(4): sc.prop(P('home/plastic_chair/plastic_chair'), 672, 420 + i * 34, 8, 0, b.o)
    picture(m, 'e', 560, 60, 648, 38, 50, S('poster_0')); picture(m, 'w', 480, 60, 1160, 38, 50, S('poster_1')); plant(m, 1130, 390, b.o, s=1.3); plant(m, 680, 384, b.o, s=1.2)
    # Cells across the back, shut for good: the only way in is to be sent
    for zz in (8, 74, 150): m.box(432, 982, zz, 1368, 988, zz + 6, DARK)
    for x in range(440, 1366, 12): t.box(x, 983.5, 14, x + 2.5, 986.5, 150, DARK)
    blocker('Bars', 432, 984, 8, 1368, 988, CEIL, b.o)
    for x in (670, 890, 1110): m.box(x - 5, 988, 8, x + 5, 1158, CEIL, BLOCK)
    for x in (560, 780, 1000, 1220):
        m.box(x - 100, 1118, 22, x - 20, 1158, 26, GREY); m.box(x - 98, 1120, 26, x - 22, 1156, 31, S('cloth_blue')); m.box(x - 98, 1122, 31, x - 80, 1154, 35, S('cloth_white')); [m.box(q, 1120, 8, q + 4, 1158, 22, GREY) for q in (x - 98, x - 26)]; sc.prop(P('bathroom/toilet_a/toilet_a'), x + 66, 1138, 8, 270, b.o); m.box(x + 20, 984, 70, x + 34, 990.5, 90, GREY)
        marker('Cell', x, 1070, 9, 270)
    b.lights(3, 1, 420, zone=(660, 1150, 12, 560)); b.lights(1, 2, 300, zone=(432, 640, 12, 560)); b.lights(1, 2, 300, zone=(1168, 1368, 12, 560)); b.lights(4, 1, 330, '1.1,1.2,1.35,1', zone=(432, 1368, 640, 808)); marker('PoliceStation', 900, 640, 9, 270); marker('JailExit', 900, 262, 8, 270); b.done()

def cooler(b, face, x0, x1, at, deep=30):
    """Fridges with glass doors."""
    k = OUTDIR[face][0] or OUTDIR[face][1]; n = max(1, round((x1 - x0) / 44)); m = b.f; slab(m, face, x0, x1, 8, 100, at, 3, WHITE); slab(m, face, x0, x1, 8, 18, at + k * 3, deep - 3, DARK); slab(m, face, x0, x1, 92, 104, at + k * 3, deep - 3, S('blue')); slab(b.t, face, x0 + 4, x1 - 4, 89, 91, at + k * 6, deep - 12, S('strip_light'))
    for i in range(n):
        a, c = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
        for z in range(18, 90, 24): m.panel(face, a + 2, c - 2, z, z + 23, at + k * (deep - 8), S(f'goods_{R.choice([1, 3, 3])}'))
        slab(b.g, face, a + 3, c - 3, 20, 91, at + k * (deep - 1.5), 1, GLASS)
    for i in range(n + 1): q = x0 + (x1 - x0) * i / n; slab(m, face, max(x0, q - 2), min(x1, q + 2), 18, 92, at + k * 3, deep - 3, GREY)

def store():
    b = Building('Corner Store', 1640, 2260, 1, 540, S('brick_red'), PLASTER, FTILE, CTILE); m, t = b.f, b.t
    b.shopfront((0, 100, 98), z0=30, z1=122); b.upper(3, (0, 1), size=(44, 74)); b.sign('store', 36, wide=S('red')); b.rooftop(3, tank=True); b.back_door(-160)
    counter(m, 1785, 740, 2045, 780, S('red'), TOP); station('Shop', 'store_1', 'Store counter', 'storefront', 'Buy things', 1785, 740, 8, 1955, 780, 54, b.o, ShopId='convenience'); till(m, 2005, 764, 's'); station('Register', 'register_1', 'the 24/7 store', 'point_of_sale', 'Rob the register', 1984, 744, 50, 2026, 784, 78, b.o); clerk(1880, 812, 's', 51, ['jacket/puffer_gilet/puffer_gilet_red'], b.o)
    shelf(m, 's', 1780, 2050, 878, rows=4, goods=(1, 3, 0)); m.cbox(1815, 760, 50, 26, 18, 12, S('orange')); m.panel('s', 1803, 1827, 50, 61, 750.6, S('goods_0'))
    for x in (1750, 1950, 2150): 
        if x != 1950: gondola(m, 'y', x, 460, 680)
    gondola(m, 'y', 1862, 500, 660, rows=2); gondola(m, 'y', 2040, 500, 660, rows=2); cooler(b, 'w', 440, 860, 2248); shelf(m, 'e', 420, 860, 1652, rows=4)
    m.box(1700, 372, 8, 1790, 392, 44, WHITE); m.panel('n', 1702, 1788, 20, 42, 392.4, S('goods_0')); [sc.prop(P('shop/shopping_basket/shopping_basket'), 2085, 385, 8 + i * 5, i * 3, b.o, solid=False) for i in range(4)]
    # A clothes rail and a mirror by the window
    for x in (2128, 2232): m.cbox(x, 396, 8, 3, 3, 60, GREY); m.cbox(x, 396, 8, 4, 26, 3, GREY)
    m.box(2127, 394.6, 66, 2233, 397.4, 69, GREY); [m.cbox(2140 + i * 9.6, 396, 34 + (i % 3) * 3, 3.4, 17, 31 - (i % 3) * 3, S(c)) for i, c in enumerate(('cloth_blue', 'red', 'metal_dark', 'cloth_white', 'orange', 'metal_green', 'blue', 'sacking', 'cloth_white'))]
    station('Wardrobe', 'wardrobe_1', 'Clothes rail', 'checkroom', 'Change your hair and clothes', 2126, 384, 8, 2234, 408, 70, b.o)
    b.lights(2, 2, 400); b.done()

def hardware():
    b = Building('Hardware Store', 2560, 3240, 1, 540, S('brick_cream'), B('wall/plaster_c'), B('floor/wooden_flooring_c'), CPLASTER); m, t = b.f, b.t
    b.shopfront((0, 100, 98), z0=30, z1=118, frame=WOOD); b.upper(2, (0, 1)); b.sign('hardware', 40, z=122); b.rooftop(3); b.back_door(200)
    counter(m, 2730, 740, 3015, 780, WOOD, B('floor/wooden_flooring_a')); station('Shop', 'hardware', 'Hardware counter', 'storefront', 'Buy things', 2730, 740, 8, 2920, 780, 54, b.o, ShopId='hardware'); till(m, 2980, 764, 's'); station('Register', 'register_2', 'the hardware store', 'point_of_sale', 'Rob the register', 2959, 744, 50, 3001, 784, 78, b.o); clerk(2820, 812, 's', 52, ['vest/fishing_vest/fishing_vest'], b.o)
    picture(m, 's', 2800, 52, 878, 176, 88, S('wall_tools'), WOOD); picture(m, 's', 2992, 52, 878, 176, 88, S('wall_tools'), WOOD)
    for x in (2690, 3110): gondola(m, 'y', x, 450, 680, goods=(2,), frame=S('orange'))
    for x in (2815, 2985): gondola(m, 'y', x, 480, 660, goods=(2, 1), frame=S('orange'), rows=2)
    picture(m, 'e', 600, 44, 2572, 200, 100, S('wall_tools'), WOOD); shelf(m, 'w', 420, 860, 3228, goods=(2, 1), rows=4, frame=S('orange'))
    for i in range(3): sc.prop(P('industrial/metal_ladder_01/metal_ladder_01'), 2584, 760 + i * 30, 72, 8, b.o)
    sc.prop(P('construction/step_ladder/step_ladder_01'), 2620, 420, 8, 30, b.o); sc.prop(P('industrial/gas_cylinder_tall/gas_cylinder_tall'), 3195, 385, 8, 0, b.o); sc.prop(P('industrial/gas_cylinder_tall/gas_cylinder_tall_02'), 3170, 382, 8, 60, b.o)
    b.lights(2, 2, 420); b.done()

# South side ------------------------------------------------------------------------------------------------------------

def courier():
    b = Building('Courier Depot', -3330, -2570, -1, 580, S('stucco_grey'), PAINTED, CONC, CONC); m, t = b.f, b.t
    b.shopfront((0, 130, 106), z0=40, z1=122, bars=2); b.upper(1, (2, 3), size=(70, 54), high=108, cornice=0); b.sign('courier', 40); b.rooftop(4, hut=False); b.back_door(260)
    counter(m, -3060, -738, -2840, -782, S('orange'), TOP); station('CourierDepot', 'courier_depot', 'Parcel desk', 'package_2', 'Collect a parcel', -3060, -738, 8, -2840, -782, 54, b.o); clerk(-2950, -812, 'n', 61, ['hat/snapback/snapback_orange', 'jacket/puffer_gilet/puffer_gilet_orange'], b.o); monitor(m, -2890, -768, 'n', 50); sc.prop(P('warehouse/cardboard_carton_04/cardboard_carton_04'), -3020, -760, 58, 15, b.o, solid=False)
    for i in range(3): sc.prop(P('industrial/lockers/locker_group_02'), -3304, -640 + i * 60, 8, 0, b.o)
    station('Duty', 'duty_courier', 'Courier lockers', 'checkroom', 'Clock in or out', -3317, -650, 8, -3292, -466, 82, b.o, JobId='courier')
    # Racks of parcels
    for x0, x1, y in ((-3300, -3090, -905), (-2820, -2600, -905)):
        for z in (8, 56, 104):
            m.box(x0, y - 12, z + 4, x1, y + 34, z + 7, S('orange'))
            x = x0 + 24
            while x < x1 - 20: k = R.choice((1, 2, 4)); h = {1: 11.5, 2: 9.5, 4: 7.5}[k]; sc.prop(P(f'warehouse/cardboard_carton_0{k}/cardboard_carton_0{k}'), x, y + 10 + R.randint(-4, 4), z + 7 + h, R.randint(-12, 12), b.o, solid=False); x += R.randint(38, 56)
        for x in (x0, x1 - 4, (x0 + x1) / 2 - 2):
            for q in (y - 12, y + 30): m.box(x, q, 8, x + 4, q + 4, 150, S('blue'))
    # Conveyor
    m.box(-2700, -780, 34, -2650, -420, 38, S('rubber')); [m.box(x, -780, 32, x + 3, -420, 42, GREY) for x in (-2703, -2650)]; [m.box(x, y, 8, x + 4, y + 4, 32, GREY) for x in (-2702, -2652) for y in (-774, -600, -430)]
    for y in (-720, -610, -480): k = R.choice((1, 2)); sc.prop(P(f'warehouse/cardboard_carton_0{k}/cardboard_carton_0{k}'), -2675, y, 38 + (11.5 if k == 1 else 9.5), R.randint(-20, 20), b.o)
    for x, y in ((-3190, -420), (-3110, -430)): sc.prop(P('warehouse/wooden_pallet/pallet'), x, y - 30, 8, 0, b.o); [sc.prop(P('warehouse/cardboard_carton_01/cardboard_carton_01'), x + a, y - 30 + c, 16 + 11.5 + 23 * l, 0, b.o) for a in (-14,) for c in (-18, 17) for l in range(R.randint(1, 3))]
    picture(m, 's' if False else 'n', -2950, 60, -918, 110, 75, S('citymap')); b.lights(3, 2, 430, '1.25,1.35,1.5,1'); m.box(-3160, -365, 8.0, -3156, -363, 9, DARK); b.done()

def dealer():
    b = Building('Dealership', -2300, -1400, -1, 620, S('stucco_white'), PLASTER, FTILE2, CPLASTER, trim=GREY); m, t = b.f, b.t
    b.shopfront((0, 160, 112), z0=16, z1=136, bars=2, frame=GREY); b.upper(0, parapet=44, cornice=0); b.sign('dealer', 44, z=150); b.rooftop(5, hut=False); b.back_door(-300)
    counter(m, -1960, -738, -1740, -782, WHITE, TOP); station('Dealership', 'dealership', 'Car sales', 'directions_car', 'Buy a vehicle', -1960, -738, 8, -1740, -782, 54, b.o); clerk(-1850, -814, 'n', 62, ['jacket/suit_jacket/suit_jacket_blue'], b.o); monitor(m, -1800, -768, 'n', 50); picture(m, 'n', -1850, 74, -958, 220, 27.5, S('sign_dealer'), GREY)
    for x, y, a, c in ((-2130, -530, 62, 'red'), (-1570, -530, 118, 'blue')): m.cylinder(x, y, 8, 112, 7, GREY, 32); m.cylinder(x, y, 15, 108, 1, WHITE, 32); car(x, y, a, c, 16, b.o)
    car(-2170, -820, 90, 'metal_white', parent=b.o); desk(m, -1500, -780, 'n', parent=b.o, top=WHITE); desk(m, -1500, -900, 'n', parent=b.o, top=WHITE)
    sc.prop(P('home/sofa/sofa'), -1985, -905, 8, 0, b.o) if False else sc.prop(P('home/sofa/sofa'), -1440, -650, 8, 180, b.o); table(m, -1500, -650, 26, 44, 16, WHITE, GREY); picture(m, 'w', -760, 60, -1412, 132, 55, S('billboard_0')); picture(m, 'e', -640, 60, -2288, 132, 55, S('billboard_0')); [plant(m, x, -385, b.o, s=1.5) for x in (-2275, -1425)]
    b.lights(3, 2, 480, '1.5,1.5,1.5,1'); b.done()

def mechanic():
    b = Building('Mechanic', -1180, -420, -1, 620, S('brick_red'), PAINTED, CONC, CONC); m, t = b.f, b.t
    b.shell((-140, 240, 124), [(-700, -480, 48, 118)]); b.glazing(-700, -480, 48, 118, 2); b.upper(1, (2, 3), high=104, size=(74, 50), cornice=0); b.sign('mechanic', 40, off=-140, z=140) ; b.rooftop(4, hut=False); b.back_door(-280)
    t.box(-1064, -362, 130, -816, -376, 150, GREY); [t.box(-1060, -376, 128 - k * .5, -820, -377.5, 134 + k * 4, WHITE) for k in range(3)]     # rolled up door
    counter(m, -770, -855, -510, -905, WOOD, GREY, 38); station('Workshop', 'workbench', 'Workbench', 'build', 'Rebuild parts for pay', -770, -855, 8, -510, -905, 54, b.o); picture(m, 'n', -640, 58, -958, 190, 95, S('wall_tools'), WOOD); m.cbox(-560, -880, 46, 18, 14, 10, S('red')); m.cbox(-720, -880, 46, 22, 16, 9, DARK)
    for i in range(3): sc.prop(P('industrial/lockers/locker_group_01'), -444, -580 + i * 60, 8, 180, b.o)
    station('Duty', 'duty_mechanic', 'Mechanic lockers', 'checkroom', 'Clock in or out', -457, -640, 8, -432, -450, 82, b.o, JobId='mechanic')
    # Lift with a car up on it
    for y in (-560, -690): m.box(-1008, y - 6, 8, -992, y + 6, 136, S('blue')); m.box(-888, y - 6, 8, -872, y + 6, 136, S('blue')) if False else None
    for x in (-1000, -880): m.box(x - 7, -640, 8, x + 7, -620, 140, S('blue')); m.box(x - 14, -650, 8, x + 14, -610, 10, DARK); [beam(m, (x, -630, 62), (-940 + (x + 940) * .45, -630 + q, 62), 6, 5, S('orange')) for q in (-52, 52)]
    m.box(-1000, -636, 140, -880, -624, 148, S('blue')); car(-940, -630, 90, 'orange', 66, b.o, wrecked=False)
    for x, y, n in ((-1140, -420, 5), (-1140, -455, 3), (-1110, -900, 4), (-1145, -900, 5)): [m.cylinder(x, y, 8 + i * 9, 15, 8.4, S('rubber'), 14) for i in range(n)]
    [sc.prop(P('warehouse/oil_drums/oil_drum_a'), x, -930, 8, R.randint(0, 90), b.o) for x in (-1060, -1030)]; shelf(m, 'e', -860, -700, -1168, goods=(2, 1), rows=4, frame=GREY); sc.prop(P('industrial/parts_drawers/parts_drawers'), -820, -930, 8, 90, b.o); sc.prop(P('industrial/petrol_can/petrol_can_01'), -1090, -830, 8, 40, b.o)
    [t.box(x, -960, 8, x + 4, -370, 8.5, S('paint_yellow')) for x in (-1080, -804)]; m.cbox(-840, -800, 8, 28, 20, 32, S('red')); [m.cbox(-840, -789.6, 12 + i * 7, 24, 1, 5, DARK) for i in range(4)]; b.lights(3, 2, 420, '1.35,1.4,1.5,1'); b.done()

def gun_shop():
    b = Building('Gun Shop', 460, 980, -1, 460, S('stucco_teal'), B('wall/block_b'), B('floor/wooden_flooring_b'), CPLASTER); m, t = b.f, b.t
    b.shopfront((0, 96, 98), z0=46, z1=118); b.upper(3, (0, 1), size=(46, 70)); b.sign('guns', 38); b.rooftop(2); b.back_door(120)
    for a, c in ((486, 654), (786, 954)): [t.box(x, -353, 46, x + 1.6, -351, 118, DARK) for x in range(a, c, 11)]; t.box(a, -353.5, 80, c, -351, 83, DARK)
    counter(m, 600, -680, 840, -720, WOOD, GREY); b.g.box(600, -680, 50, 840, -720, 50.6, GLASS); station('Shop', 'gun_shop', 'Gun counter', 'storefront', 'Buy things', 600, -680, 8, 840, -720, 54, b.o, ShopId='guns'); clerk(720, -752, 'n', 71, ['hat/snapback/snapback_camo', 'vest/fishing_vest/fishing_vest'], b.o)
    picture(m, 'n', 620, 50, -798, 184, 92, S('wall_guns'), WOOD); picture(m, 'n', 820, 50, -798, 184, 92, S('wall_guns'), WOOD); picture(m, 'e', -560, 50, 472, 184, 92, S('wall_guns'), WOOD); till(m, 815, -704, 'n'); shelf(m, 'w', -660, -420, 968, goods=(2, 0), rows=3, frame=WOOD)
    m.box(690, -470, 8, 750, -560, 40, WOOD); b.g.box(690, -470, 40, 750, -560, 50, GLASS); m.box(694, -474, 40, 746, -556, 41, S('rug_red')); [m.cbox(720, -490 - i * 17, 41, 34, 5, 3, DARK) for i in range(4)]; b.lights(2, 2, 330, '1.5,1.3,1.05,1'); b.done()

def diner():
    b = Building('Diner', 1320, 1980, -1, 540, S('stucco_cream'), B('wall/wallpaper_a'), B('floor/tile_a2'), CPLASTER, pit=PIT); m, t = b.f, b.t
    b.shopfront((0, 100, 98), z0=34, z1=120, frame=S('red')); b.upper(2, (0, 1)); b.sign('diner', 44, z=138) ; b.awning(1346, 1580, 'green', 136, 50); b.awning(1720, 1954, 'green', 136, 50); b.rooftop(4); b.back_door(-200)
    counter(m, 1450, -740, 1850, -780, S('red'), WHITE); station('Shop', 'diner', 'Diner counter', 'storefront', 'Buy things', 1450, -740, 8, 1700, -780, 54, b.o, ShopId='diner'); till(m, 1750, -764, 'n'); station('Register', 'register_3', 'the diner', 'point_of_sale', 'Rob the register', 1729, -744, 50, 1771, -784, 78, b.o); clerk(1590, -812, 'n', 72, ['jumper/turtleneck/turtleneck_white'], b.o)
    for x in range(1475, 1700, 45): m.cylinder(x, -716, 8, 8, 2, GREY, 12); m.cylinder(x, -716, 10, 2.4, 19, GREY, 8); m.cylinder(x, -716, 29, 8, 4, S('red'), 12)
    for x in (1530, 1770): picture(m, 'n', x, 84, -878, 128, 64, S('menu'), WOOD)
    sc.prop(P('kitchen/kitchen_work_counter_04/kitchen_work_counter_04'), 1500, -848, 8, 90, b.o); m.box(1590, -878, 8, 1720, -840, 44, GREY); m.box(1590, -878, 44, 1720, -840, 47, WHITE); [m.cbox(x, -858, 47, 20, 20, 2, DARK) for x in (1615, 1645)]; m.cbox(1690, -860, 47, 24, 18, 20, S('red')); sc.prop(P('kitchen/cooking_pots_pans/pot_a'), 1615, -858, 49, 0, b.o, solid=False)
    # Booths along both sides, tables in the middle
    for side, x in ((1, 1375), (-1, 1925)):
        for y in (-430, -560, -690):
            table(m, x, y, 66, 30, 29, WHITE, GREY)
            for q in (-1, 1): m.cbox(x, y + q * 34, 8, 70, 22, 10, DARK); m.cbox(x, y + q * 34, 18, 70, 24, 7, S('leather')); m.cbox(x, y + q * 45, 18, 70, 5, 30, S('leather'))
            m.cylinder(x + side * 20, y, 37, 1.6, 6, S('red'), 8); m.cylinder(x + side * 20, y + 5, 37, 1.6, 6, S('gold'), 8); b.t.cylinder(x, y, 96, 11, 8, S('red'), 12, 4); b.t.cylinder(x, y, 95, 7, 1.4, S('lamp'), 10); t.box(x - .6, y - .6, 104, x + .6, y + .6, CEIL, DARK)
    for x, y in ((1570, -480), (1730, -480), (1650, -590)): round_table(m, x, y); [sc.prop(P('home/bentwood_chair/bentwood_chair'), x + dx * 30, y + dy * 30, 8, a, b.o) for dx, dy, a in ((-1, 0, 0), (1, 0, 180))]
    b.lights(2, 2, 400, '1.55,1.3,1,1'); grow_room(b); b.done()

def parking_garage():
    b = Building('Public Garage', 2440, 3260, -1, 620, CONC, PAINTED, S('asphalt'), CONC, trim=GREY); m, t = b.f, b.t
    b.shell((0, 270, 124)); b.sign('parking', 44, z=170 + 6); z = b.top
    for n in range(3):   # open decks above
        for x in range(2470, 3260, 190):
            for y in (-376, -660, -944): m.cbox(x, y, z, 24, 24, 110, CONC)
        for q in ((2440, -350, 3260, -360), (2440, -960, 3260, -970), (2440, -360, 2450, -960), (3250, -360, 3260, -960)): m.box(q[0], q[1], z, q[2], q[3], z + 40, CONC)
        m.box(2560, -560, z, 3140, -760, z + 109, S('stucco_grey')); m.box(2440, -350, z + 110, 3260, -970, z + 122, CONC); [t.box(x - 40, -460, z + 107, x + 40, -466, z + 109.8, S('strip_light')) for x in range(2560, 3200, 190)]; z += 122
    b.roof_z = z; [m.box(q[0], q[1], z, q[2], q[3], z + 36, CONC) for q in ((2440, -350, 3260, -360), (2440, -960, 3260, -970), (2440, -360, 2450, -960), (3250, -360, 3260, -960))]
    for x in (2560, 2850, 3140):
        for y in (-560, -780): m.cbox(x, y, 8, 28, 28, 150, CONC) if x != 2850 else None; t.cbox(x, y, 8, 29, 29, 40, S('paint_yellow')) if x != 2850 else None
    for i in range(7): [t.box(2460 + i * 128, a, 8, 2464 + i * 128, c, 8.6, S('paint_white')) for a, c in ((-950, -800),)]
    for x, tr, c in ((2524, 90, 'metal_white'), (2780, 90, 'blue'), (3036, 270, 'metal_dark'), (3164, 90, 'red')): car(x, -880, tr, c, parent=b.o, van=c == 'metal_white')
    b.lights(3, 2, 440, '1.2,1.3,1.35,1')
    # Pay machine outside
    m.cbox(2560, -300, 6, 34, 26, 58, S('blue')); m.cbox(2560, -300, 64, 38, 30, 4, DARK); m.panel('n', 2548, 2572, 40, 58, -286.6, S('screen')); m.cbox(2560, -286.4, 26, 14, 1, 3, DARK)
    station('Garage', 'garage_public', 'Public garage', 'garage', 'Your vehicles', 2542, -314, 6, 2578, -286, 68, b.o, SpawnPosition='2850,-130,8', SpawnYaw=0); ramp('n', 2710, 2990, -200); lay(2710, -350, 2990, -200, 'asphalt', 6.6); b.done()

# Buildings that are only there to be looked at -----------------------------------------------------------------------

def filler(name, x0, x1, side, depth, floors, skin, color='red', win=(0, 1), at=None, plain=False, size=(46, 72), shops=True, high=118, trim=STONE, vents=2):
    b = Building(name, x0, x1, side, depth, S(skin), at=at, trim=trim); m, t = b.m, b.t; m.box(x0, b.front, 6, x1, b.back, b.top, {'all': S(skin), 'up': ROOF}); b.door = (0, 60, 100); f = b.fdir; y = b.front
    if shops:
        w = x1 - x0; n = max(1, int(w / 190)); u = w / n
        for i in range(n):
            c = x0 + u * (i + .5); slab(t, f, c - u / 2, c - u / 2 + 10, 6, 140, y, 5, trim); slab(t, f, c + u / 2 - 10, c + u / 2, 6, 140, y, 5, trim); door_panel(t, f, c + u * .29, 8, y, 44)
            a, d = c - u / 2 + 18, c + u * .29 - 34
            if R.random() < .5:
                slab(t, f, a, d, 24, 118, y, 2, GREY); [slab(t, f, a, d, 26 + k * 7.6, 31 + k * 7.6, y, 3.4, GREY) for k in range(12)]; slab(t, f, a - 3, d + 3, 116, 128, y, 9, DARK)
            else:
                slab(t, f, a, d, 26, 118, y, 1, S('window_glass')); [slab(t, f, q, q + 4, 26, 118, y, 4, DARK) for q in (a, d - 4, (a + d) / 2 - 2)]; slab(t, f, a, d, 20, 26, y, 5, trim); slab(t, f, a, d, 114, 118, y, 4, DARK); b.awning(a - 8, d + 8, R.choice(['red', 'green', 'blue']), 132, 40)
    elif not plain:
        lo, hi = x0, x1; b.windows(f, lo, hi, y, 44, win, 105, size, R, .9); door_panel(t, f, b.cx, 8, y, 50)
    b.upper(floors, win, high=high, size=size); b.rooftop(vents, hut=not plain); b.back_door(0); b.done(); return b

def fillers():
    filler('Harlow House', -1486, -1224, 1, 560, 4, 'brick_brown'); filler('Loft Building', 1384, 1636, 1, 200, 3, 'stucco_ochre', at=690) ; filler('Printworks', 2264, 2556, 1, 520, 4, 'brick_red', win=(2, 3), size=(62, 72)); filler('Corner Apartments', 3300, 3560, 1, 540, 3, 'stucco_cream'); filler('Union Rooms', -3560, -3480, 1, 400, 0, 'brick_brown', plain=True, vents=0, shops=False) if False else None
    filler('Tailor Row', -2566, -2304, -1, 520, 3, 'brick_brown'); filler('Station Hotel', 984, 1316, -1, 520, 5, 'brick_red'); filler('Arcade', 1984, 2300, -1, 480, 3, 'stucco_white'); filler('Fishmarket', 3300, 3560, -1, 560, 2, 'brick_cream'); filler('Old Mill Flats', -3560, -3334, -1, 540, 4, 'brick_red')
    filler('Kiosk House', 240, 416, 1, 600, 5, 'stucco_grey', win=(2, 3)); filler('Clock Building', -576, -260, 1, 520, 6, 'brick_cream'); filler('Crown Offices', 240, 456, -1, 460, 7, 'limestone', win=(3, 2), size=(60, 78)); filler('Theatre', -416, -240, -1, 560, 4, 'stucco_teal')
    # Down the side of the north road, and the corners by the homes
    filler('Laundry', 270, 640, -1, 420, 2, 'brick_red', at=2260); filler('Stores', -640, -270, -1, 420, 2, 'stucco_ochre', at=2260)
    # The skyline beyond the ring road
    for i, (x, y, w, d, n, s) in enumerate(((-3300, 3600, 620, 420, 8, 'brick_brown'), (-2300, 3750, 520, 460, 11, 'stucco_grey'), (-1300, 3560, 700, 380, 6, 'brick_red'), (-250, 3800, 460, 460, 13, 'limestone'), (800, 3620, 640, 420, 8, 'stucco_cream'), (1800, 3780, 520, 440, 10, 'brick_cream'), (2800, 3600, 700, 400, 7, 'brick_brown'),
                                             (-2700, -4080, 700, 420, 7, 'brick_red'), (-1500, -4200, 480, 480, 12, 'stucco_grey'), (-300, -4060, 640, 400, 8, 'brick_cream'), (900, -4180, 500, 460, 11, 'limestone'), (2100, -4060, 760, 380, 6, 'stucco_ochre'))):
        filler('Tower ' + str(i + 1), x - w / 2, x + w / 2, 1 if y > 0 else -1, d, n, s, win=(2, 3) if i % 2 else (0, 1), at=y if y > 0 else y + d, shops=False, size=(60, 74) if i % 2 else (48, 72), vents=5)
    for i, (x, y, w, d, n, s) in enumerate(((-5400, -1700, 420, 700, 7, 'brick_brown'), (-5500, -300, 480, 620, 10, 'stucco_cream'), (-5350, 1000, 420, 760, 6, 'brick_red'), (5350, 1500, 460, 700, 9, 'stucco_grey'), (5450, 200, 440, 640, 7, 'brick_cream'), (5400, -1000, 460, 660, 11, 'limestone'))):
        filler('Block ' + str(i + 1), x - w / 2, x + w / 2, 1, d, n, s, win=(2, 3) if i % 2 else (0, 1), at=y - d / 2, shops=False, vents=4)

# Homes ----------------------------------------------------------------------------------------------------------------

HOMES = [('home_1', '1 North Road', -3000, 18000), ('home_2', '2 North Road', -2100, 15000), ('home_3', '3 North Road', -1200, 15000), ('home_4', '4 North Road', 1200, 16000), ('home_5', '5 North Road', 2100, 16000), ('home_6', '6 North Road', 3000, 22000)]

def home(i, id, address, x, price):
    skin = ('brick_red', 'stucco_cream', 'brick_brown', 'stucco_ochre', 'brick_cream', 'stucco_teal')[i]; F = 2180; b = Building(address, x - 210, x + 210, -1, 380, S(skin), [PLASTER, B('wall/wallpaper_a')][i % 2], OAK, CPLASTER, at=F); m, t = b.f, b.t; o = b.o
    b.shell((0, 60, 98), [(x - 168, x - 62, 44, 108), (x + 62, x + 168, 44, 108)]); b.glazing(x - 168, x - 62, 44, 108, 1, WHITE); b.glazing(x + 62, x + 168, 44, 108, 1, WHITE)
    # First floor and a pitched roof
    z = b.top; h = z + 104; b.m.box(x - 210, F, z, x + 210, F - 380, h, S(skin)); r = random.Random(i); b.windows('n', x - 210, x + 210, F, z + 18, (0, 1), 130, (56, 64), r); b.windows('s', x - 210, x + 210, F - 380, z + 18, (0, 1), 130, (56, 64), r); y0, y1, ym, top = F + 26, F - 406, F - 190, h + 130
    roof = S(('slate', 'tiles')[i % 2]); q = [(x - 226, y0, h - 6), (x + 226, y0, h - 6), (x + 226, ym, top), (x - 226, ym, top)]; poly(b.m, [q[1], q[0], q[3], q[2]], roof); poly(b.m, [(x - 226, y1, h - 6), (x + 226, y1, h - 6), (x + 226, ym, top), (x - 226, ym, top)], roof); poly(b.m, [(x - 226, y0, h - 10), (x + 226, y0, h - 10), (x + 226, ym, top - 5), (x - 226, ym, top - 5)], WHITE); poly(b.m, [(x + 226, y1, h - 10), (x - 226, y1, h - 10), (x - 226, ym, top - 5), (x + 226, ym, top - 5)], WHITE)
    for e in (-1, 1):
        p = [(x + e * 210, F, h), (x + e * 210, F - 380, h), (x + e * 210, ym, top - 14)]; poly(b.m, p if e < 0 else p[::-1], S(skin)); [beam(t, (x + e * 226, yy, h - 9), (x + e * 226, ym, top - 3), 3, 11, WHITE) for yy in (y0, y1)]
    for yy in (y0, y1): t.box(x - 228, yy - 3, h - 14, x + 228, yy + 3, h - 6, WHITE)
    m.box(x + 110, ym - 60, h + 40, x + 150, ym - 20, top + 46, S('brick_red')); [t.cylinder(x + a, ym - 40, top + 46, 6, 16, S('stucco_ochre'), 10) for a in (120, 140)]
    m.box(x - 52, F, 116, x + 52, F + 46, 121, WHITE); poly(m, [(x + 56, F + 50, 121), (x - 56, F + 50, 121), (x - 56, F, 140), (x + 56, F, 140)], roof); [t.box(x + e - 2.5, F + 40, 6, x + e + 2.5, F + 45, 116, WHITE) for e in (-48, 48)]; t.box(x - 7, F + 1, 108, x + 7, F + 8, 115, S('lamp'))
    door_panel(t, 's', x - 100, 8, F - 380); [picture(m, f, F - 150, 60, at, 40, 30, S('poster_1'), WOOD) for f, at in (('e', x - 198),)]; aircon('w', F - 250, 60, x - 210, o)
    # Inside: living room at the front, kitchen on the left at the back, bedroom on the right
    sx = 1 if i % 2 else -1; wall(b.m, x + 34, F - 368, x + 40, F - 190, 8, CEIL, b.inner, [(F - 256, F - 200, 8, 106)]); wall(b.m, x + 40, F - 196, x + 198, F - 190, 8, CEIL, b.inner)
    bed(m, x + 150, F - 366, 'n', 54, 84, ('cloth_blue', 'rug_red', 'carpet')[i % 3], WOOD); m.cbox(x + 104, F - 354, 8, 22, 20, 24, WOOD); m.cbox(x + 104, F - 354, 32, 7, 7, 14, S('lamp')); m.cbox(x + 70, F - 348, 8, 36, 20, 34, WOOD) if False else None
    m.box(x + 48, F - 366, 8, x + 88, F - 346, 88, WOOD); [m.box(x + q, F - 345.6, 12, x + q + 18, F - 345, 84, S('wood_dark')) for q in (49, 69)]
    chest = (x + 96, F - 262, x + 166, F - 228) if False else (x + 60, F - 232, x + 130, F - 200); m.box(chest[0], chest[1], 8, chest[2], chest[3], 32, WOOD); m.box(chest[0] - 1.5, chest[1] - 1.5, 32, chest[2] + 1.5, chest[3] + 1.5, 38, B('floor/wooden_flooring_b')); m.cbox((chest[0] + chest[2]) / 2, chest[1] - 2, 26, 7, 1.5, 8, S('gold')); station('Stash', 'stash_' + id, 'Stash', 'inventory_2', 'Your storage at home', chest[0], chest[1], 8, chest[2], chest[3], 38, o, PropertyId=id)
    counter(m, x - 196, F - 366, x - 40, F - 342, WHITE, TOP, 36); counter(m, x - 196, F - 341, x - 172, F - 270, WHITE, TOP, 36); m.box(x - 150, F - 366, 80, x - 40, F - 352, 112, WHITE); m.cbox(x - 110, F - 354, 44, 24, 20, .8, DARK); m.box(x - 30, F - 366, 8, x + 2, F - 338, 84, GREY); t.box(x - 8, F - 337.6, 44, x - 6, F - 336, 74, DARK); sc.prop(P('kitchen/cooking_pots_pans/pot_a'), x - 112, F - 354, 45, 0, o, solid=False)
    table(m, x - 90, F - 262, 56, 34, 29); [sc.prop(P('home/wooden_chair/wooden_chair'), x - 90 + q, F - 262 + yy, 8, a, o) for q, yy, a in ((-14, -30, 90), (14, 30, 270))]
    m.box(x - 186, F - 190, 8, x - 20, F - 70, 8.7, S(('rug_red', 'carpet')[i % 2])); sc.prop(P(('home/sofa/sofa', 'home/upholstered_sofa/upholstered_sofa')[i % 2]), x - 172, F - 120, 8, 0, o); table(m, x - 118, F - 120, 26, 46, 16); m.box(x + 40, F - 150, 8, x + 58, F - 70, 26, WOOD) if False else None
    m.box(x + 180, F - 170, 8, x + 198, F - 80, 28, WOOD); m.box(x + 186, F - 160, 34, x + 189, F - 90, 74, DARK); m.panel('w', F - 158, F - 92, 36, 72, x + 185.6, S('screen')); m.cbox(x + 189, F - 125, 28, 10, 24, 6, DARK); sc.prop(P('home/upholstered_armchair/upholstered_armchair'), x + 90, F - 60, 8, 270, o); shelf(m, 's', x + 60, x + 60, F, goods=('books',)) if False else None; plant(m, x + 180, F - 30, o, s=1.1)
    light(x - 60, F - 110, 130, 330, '1.5,1.3,1.0,1', o); light(x + 120, F - 290, 130, 250, '1.4,1.15,.85,1', o); light(x - 100, F - 310, 130, 240, '1.4,1.3,1.15,1', o); [t.cylinder(a, c, 152, 9, 6, S('lamp'), 12) for a, c in ((x - 60, F - 110), (x + 120, F - 290), (x - 100, F - 310))]
    # Front garden with a path and mailbox, back yard with a fence and shed
    y = Mesh(address + ' garden'); lay(x - 380, 2186, x - 34, 2290, 'grass', 7.2); lay(x + 34, 2186, x + 380, 2290, 'grass', 7.2); hedge(y, x - 384, 2286, x - 40, 2304, 34); hedge(y, x + 128, 2286, x + 384, 2304, 34); [y.cbox(x + q, 2295, 6, 14, 14, 44, S(skin)) for q in (-40, 40, 120)]
    y.cbox(x + 90, 2240, 6, 5, 5, 38, WOOD); y.cbox(x + 90, 2240, 44, 13, 22, 14, S('blue')); y.panel('n', x + 84, x + 96, 47, 55, 2251.4, WHITE); y.cbox(x + 97.5, 2246, 50, 1.4, 8, 5, S('red')); station('Delivery', 'mail_' + id, address, 'markunread_mailbox', 'Deliver a parcel', x + 82, 2228, 6, x + 98, 2252, 60, o)
    lay(x - 380, 1548, x + 380, 1796, 'grass', 7.2); fence(y, x - 384, 1544, x - 60, 1544); fence(y, x + 60, 1544, x + 384, 1544); fence(y, x - 384, 1544, x - 384, 2180); fence(y, x + 384, 1544, x + 384, 2180); lay(x - 380, 1796, x - 214, 2186, 'paving', 6.5); lay(x + 214, 1796, x + 380, 2186, 'grass', 7.2)
    y.cbox(x + 300, 1610, 6, 110, 84, 84, B('floor/wooden_flooring_c')); poly(y, [(x + 238, 1560, 88), (x + 362, 1560, 88), (x + 362, 1610, 112), (x + 238, 1610, 112)], roof); poly(y, [(x + 362, 1660, 88), (x + 238, 1660, 88), (x + 238, 1610, 112), (x + 362, 1610, 112)], roof); [poly(y, p, WOOD) for p in ([(x + 245, 1652, 90), (x + 245, 1568, 90), (x + 245, 1610, 110)], [(x + 355, 1568, 90), (x + 355, 1652, 90), (x + 355, 1610, 110)])]; door_panel(y, 'n', x + 300, 6, 1652, 40, 76, WOOD)
    for k in range(3): sc.prop(P('street/wheelie_bin/wheelie_bin'), x - 350 + k * 32, 1830, 12, 270, o) if False else None
    [y.cbox(x - 350 + k * 34, 1830, 6, 26, 30, 42, S(('metal_green', 'metal_dark', 'blue')[k])) or y.cbox(x - 350 + k * 34, 1830, 48, 29, 33, 4, DARK) for k in range(3)]
    if i % 3 == 0: sc.prop(P('playground/swingset/swingset'), x - 200, 1690, 7, 90, o)
    elif i % 3 == 1: round_table(y, x - 200, 1690, 26, z=7); [sc.prop(P('home/plastic_chair/plastic_chair'), x - 200 + math.cos(a) * 42, 1690 + math.sin(a) * 42, 7, math.degrees(a) + 180, o) for a in (.4, 2.4, 4.4)]
    else: [y.cbox(x - 250 + k * 60, 1680, 7, 46, 120, 9, WOOD) or y.cbox(x - 250 + k * 60, 1680, 15, 40, 114, 2, S('dirt')) for k in range(3)]; [plant(y, x - 250 + k * 60, 1640 + q * 40, o, 4, .8) for k in range(3) for q in range(3)]
    tree(x + 60 + R.randint(-30, 60), 1600, R.randint(210, 270), z=7, parent=o); tree(x - 320, 2238, 200, z=7, parent=o) if i % 2 else tree(x + 330, 2238, 190, 'Lime', 7, o)
    sc.object('Home ' + address, (x - 29, F - 6, 8), comps=[('Serious.HomeMarker', {'PropertyId': id, 'Address': address, 'Price': price})], parent=o); sc.mesh(y, o); b.done()

def fence(m, x0, y0, x1, y1, h=64, mat=WOOD):
    """Upright boards between posts."""
    L = math.hypot(x1 - x0, y1 - y0); n = max(1, round(L / 90)); ux, uy = (x1 - x0) / L, (y1 - y0) / L; along = abs(ux) > .5
    for i in range(n + 1): m.cbox(x0 + ux * L * i / n, y0 + uy * L * i / n, 4, 6, 6, h + 6, mat)
    for z in (18, h - 10): m.box(x0 - (0 if along else 3), y0 - (3 if along else 0), z, x1 + (0 if along else -1), y1 + (-1 if along else 0), z + 4, mat)
    k = int(L / 11)
    for i in range(k):
        a, b = x0 + ux * L * (i + .06) / k, y0 + uy * L * (i + .06) / k; w = L / k * .88; m.box(a, b - (0 if along else 0), 9, a + (w if along else 2), b + (2 if along else w), h + (i % 3 - 1) * 1.2, B('floor/wooden_flooring_c'))

# Streets --------------------------------------------------------------------------------------------------------------

def lamp(m, x, y, side, z=6, h=186):
    m.at(x, y); lamp_parts(m, x, y, side, z, h); m.at()

def lamp_parts(m, x, y, side, z, h):
    dx, dy = OUTDIR[side]; m.cylinder(x, y, z, 7, 10, DARK, 10, 5); m.cylinder(x, y, z + 10, 3.2, h - 10, DARK, 8, 2.4); beam(m, (x, y, z + h - 4), (x + dx * 58, y + dy * 58, z + h + 10), 3.4, 3.4, DARK); X, Y = x + dx * 66, y + dy * 66; m.cbox(X, Y, z + h + 7, 34 if dx else 15, 34 if dy else 15, 6, DARK); m.cbox(X, Y, z + h + 5.4, 26 if dx else 10, 26 if dy else 10, 1.7, S('lamp'))

def bench(x, y, face, parent=None): sc.prop(P('park/timber_park_bench/timber_park_bench'), x, y, 6.5, TURN[face], parent)

def traffic_light(m, x, y, face, green):
    m.at(x, y); dx, dy = OUTDIR[face]; m.cylinder(x, y, 6, 4, 150, DARK, 10); X, Y = x + dx * 6, y + dy * 6; m.cbox(X, Y, 112, 14 if dy else 10, 10 if dy else 14, 42, DARK)
    for i, c in enumerate(('green_light', 'metal_dark', 'metal_dark') if green else ('metal_dark', 'metal_dark', 'red_light')): m.cbox(X + dx * 5.4, Y + dy * 5.4, 116 + i * 13, 8 if dy else 1, 1 if dy else 8, 8, S(c))
    m.cbox(x, y, 44, 9, 9, 14, S('orange')); m.at()

def atm(id, x, y, face):
    m = Mesh('Cash machine'); m.at(x, y); d = 1 if face == 'n' else -1; m.cbox(x, y, 6, 40, 26, 74, S('metal_green')); m.cbox(x, y, 80, 44, 30, 4, DARK); m.cbox(x, y + d * 14, 34, 34, 6, 3, GREY); m.panel(face, x - 12, x + 12, 46, 62, y + d * 13.5, S('screen')); m.panel(face, x - 18, x + 18, 67, 76, y + d * 13.5, S('sign_atm')); m.cbox(x + 9, y + d * 14, 37, 10, 5, 1, DARK); m.box(x - 26, y - 20 * d, 6, x + 26, y - 13 * d, 92, S('metal_green')); sc.mesh(m); station('Bank', id, 'Cash machine', 'atm', 'Deposit and withdraw', x - 20, y - 13, 6, x + 20, y + 17 * d if d > 0 else y + 13, 80)

def delivery(id, title, x, y, face):
    m = Mesh('Parcel box'); m.at(x, y); d = 1 if face == 'n' else -1; m.cbox(x, y, 6, 30, 26, 6, DARK); m.cbox(x, y, 12, 28, 24, 36, S('blue')); m.cbox(x, y, 48, 31, 27, 3, S('blue')); m.cbox(x, y + d * 12.4, 38, 20, 1.2, 5, DARK); m.panel(face, x - 9, x + 9, 20, 32, y + d * 12.6, WHITE); sc.mesh(m); station('Delivery', id, title, 'markunread_mailbox', 'Deliver a parcel', x - 15, y - 13, 6, x + 15, y + 13, 51)

def staff_garage(id, job, title, x, y, spawn, yw):
    m = Mesh(title); m.at(x, y); m.cbox(x, y, 6, 26, 26, 5, CONC); m.cbox(x, y, 11, 18, 14, 40, S('blue')); m.hexa([(x - 10, y - 9, 51), (x + 10, y - 9, 51), (x + 10, y + 7, 57), (x - 10, y + 7, 57), (x - 10, y - 9, 54), (x + 10, y - 9, 54), (x + 10, y + 7, 60), (x - 10, y + 7, 60)], S('screen')); sc.mesh(m); station('Garage', id, title, 'garage', 'Staff vehicles', x - 13, y - 13, 6, x + 13, y + 13, 60, None, JobId=job, SpawnPosition=vec(spawn[0], spawn[1], spawn[2] + terrain.height(spawn[0], spawn[1])), SpawnYaw=yw)

def street_sign(name, x, y, turn): sc.prop(P('street/street_signs/sign_' + name), x, y, 6, turn)

def streets():
    m = Mesh('Street lights'); f = Mesh('Street furniture')
    for x in range(-3200, 3201, 800):
        if x: lamp(m, x, 216, 's')
        if abs(x + 400) > 200 and x + 400 < 3500: lamp(m, x + 400, -216, 'n')
    for y in (700, 1500, 2150): lamp(m, 216, y, 'w'); lamp(m, -216, y - 350, 'e'); lamp(m, 216, -y + 350, 'w'); lamp(m, -216, -y, 'e')
    for x in (x for x in range(-3300, 3301, 1100) if x): lamp(m, x, 2384, 'n'); lamp(m, x, -2384, 's')
    for y in (y for y in range(-1800, 1801, 900) if y): lamp(m, 3584, y, 'e'); lamp(m, -3584, y, 'w')
    # Street trees in their grates
    for x in list(range(-3380, -400, 420)) + list(range(480, 3500, 420)):
        for s in (1, -1):
            X = x + (0 if s > 0 else 130)
            if s > 0 and (-2200 < X < -1600 or 800 < X < 1000 or -3100 < X < -2900): continue
            if s < 0 and (-1080 < X < -800 or 2680 < X < 3020 or -1960 < X < -1740): continue
            if any(abs(X - q) < 90 for q in ((-2480, 1460, -1380, 2360, -3440, -1370, 1510) if s > 0 else (2560, 1140, 1980, 1000, -1370, 1510))): continue
            f.cbox(X, s * 240, 5, 44, 44, 1.5, DARK); f.cbox(X, s * 240, 5.5, 26, 26, 1.4, S('dirt')); tree(X, s * 240, R.randint(190, 240), 'Lime')
    # Benches, bins, bollards, boxes
    for x, s in ((-2010, 1), (-1790, 1), (-700, 1), (1740, 1), (2120, 1), (3120, 1), (-2150, -1), (-1550, -1), (880, -1), (1480, -1), (1860, -1), (-3180, -1)):
        if x in (-2010, -1790): continue
        bench(x, s * 312, 's' if s > 0 else 'n'); f.cylinder(x + 58, s * 310, 6, 9, 30, S('metal_green'), 12); f.cylinder(x + 58, s * 310, 36, 10, 3, DARK, 12)
    for c in (-1370, 1510):
        for s in (-1, 1):
            ramp('s' if s > 0 else 'n', c - 40, c + 40, s * 200, f); street_sign('pedestrian_crossing', c + 62 * -s, s * 214, 0 if s > 0 else 180)
            for q in (-54, 54): f.cylinder(c + q, s * 214, 6, 4, 34, DARK, 10); f.cylinder(c + q, s * 214, 34, 4.4, 3, WHITE, 10)
    for a in (-1, 1):
        for b in (-1, 1):
            for q in (0, 1, 2): X, Y = (a * (212 + q * 38), b * 212) if q else (a * 212, b * 212); f.cylinder(X, Y, 6, 4, 34, DARK, 10); f.cylinder(X, Y, 34, 4.4, 3, WHITE, 10)
    traffic_light(f, 222, 236, 's', False) ; traffic_light(f, -222, -236, 'n', False); traffic_light(f, 236, -222, 'e', True); traffic_light(f, -236, 222, 'w', True)
    for s, n in ((-1, 'mainstreet'), (1, 'northroad')): f.cylinder(s * 330, 226, 6, 2.5, 130, DARK, 8); f.box(s * 330 - 40, 224, 112, s * 330 + 40, 228, 132, DARK); [f.panel(q, s * 330 - 39, s * 330 + 39, 112.6, 131.4, 226 + (2.4 if q == 'n' else -2.4), S('sign_' + ('mainstreet' if s < 0 else 'mainstreet'))) for q in 'ns']
    for x, y, r in ((-244, 2330, 1), (244, 2330, 1)): f.cylinder(x, y, 6, 2.5, 130, DARK, 8); f.box(x - 40, y - 2, 112, x + 40, y + 2, 132, DARK); [f.panel(q, x - 39, x + 39, 112.6, 131.4, y + (2.4 if q == 'n' else -2.4), S('sign_northroad')) for q in 'ns']
    # Postboxes, cabinets, parking signs, a bus shelter each way
    for x, y, a in ((-640, 238, 270), (2300, -238, 90), (-2520, -238, 90)): sc.prop(P('street/postbox/postbox'), x, y, 6, a)
    for x, y, a in ((-3500, 330, 270), (1430, 640, 270), (3270, -330, 90)): sc.prop(P('street/street_cabinets/street_cabinet_large'), x, y, 6, a)
    for x, y, a, n in ((-2450, 212, 270, 'no_parking_round'), (1330, 212, 270, 'no_parking_round'), (3500, 214, 0, 'speed_40'), (-3500, -214, 180, 'speed_40'), (214, 2300, 90, 'give_way'), (-214, -2300, 270, 'give_way'), (3570, 214, 0, 'give_way'), (-3570, -214, 180, 'give_way')): street_sign(n, x, y, a)
    g = Mesh('Shelter glass')
    for X, s in ((-420, 1), (1330 - 700, -1)):
        x = X if s > 0 else 556; y = s * 246; d = s
        f.box(x - 78, y + d * 22, 112, x + 78, y - d * 30, 117, DARK); [f.cbox(x + q, y + d * 20, 6, 4, 4, 106, DARK) for q in (-76, 0, 76)]; g.box(x - 74, y + d * 19, 18, x + 74, y + d * 20.5, 104, GLASS); g.box(x - 76.5, y + d * 18, 18, x - 75.5, y - d * 20, 104, GLASS); f.box(x - 60, y + d * 16, 22, x + 50, y + d * 3, 25, WOOD); [f.box(x + q, y + d * 12, 6, x + q + 4, y + d * 7, 22, DARK) for q in (-50, 38)]
        f.box(x + 75, y + d * 18, 14, x + 79, y - d * 22, 104, DARK); [f.panel(q, min(y + d * 16, y - d * 20), max(y + d * 16, y - d * 20), 22, 98, x + (79.5 if q == 'e' else 74.5), S('poster_1')) for q in 'ew']
    sc.mesh(g)
    for x, y, fc in (('atm_1', (-1480 + 70, 330), 's'), ('atm_2', (2410, 330), 's'), ('atm_3', (1150, -330), 'n')): atm(x, *y, fc)
    delivery('mail_diner', 'the diner', 2000, -330, 'n'); delivery('mail_hospital', 'the hospital', -3466, 330, 's'); delivery('mail_gun', 'the gun shop', 1000, -330, 'n')
    staff_garage('garage_ems', 'paramedic', 'Ambulance bay', -2480, 330, (-2560, 130, 8), 180); staff_garage('garage_police', 'police', 'Police garage', 1440, 330, (1180, 130, 8), 180)
    # The way into the mechanic's
    ramp('n', -1070, -810, -200, f); lay(-1060, -350, -820, -200, 'asphalt', 6.6); sc.mesh(m); sc.mesh(f)

def alleys():
    m = Mesh('Alleys'); w = Mesh('Wires', solid=False)
    for s in (-1, 1):
        x0, x1 = sorted((s * 200, s * 3600)); lay(x0 + .1, 1220, x1 - .1, 1500, 'asphalt', 6.6); ramp('w' if s > 0 else 'e', 1230, 1490, s * 200); ramp('e' if s > 0 else 'w', 1230, 1490, s * 3600); lay(x0 + .1, -1120, x1 - .1, -990, 'asphalt', 6.6); ramp('w' if s > 0 else 'e', -1115, -995, s * 200); ramp('e' if s > 0 else 'w', -1115, -995, s * 3600)
    # Bins and mess behind the shops
    for x, y, t in ((-3100, 1130, 0), (-1850, 1110, 0), (-760, 1060, 0), (1930, 1000, 0), (2900, 1000, 0), (-2750, -950 - 20, 0), (820, -900, 0), (1800, -950, 0)):
        d = m; L = 70; c = R.choice(['metal_green', 'blue', 'metal_dark']); d.hexa([(x - 34, y - 20, 14), (x + 34, y - 20, 14), (x + 34, y + 20, 14), (x - 34, y + 20, 14), (x - 40, y - 25, 52), (x + 40, y - 25, 52), (x + 40, y + 25, 52), (x - 40, y + 25, 52)], S(c)); d.hexa([(x - 41, y - 26, 52), (x + 41, y - 26, 52), (x + 41, y + 26, 52), (x - 41, y + 26, 52), (x - 41, y - 26, 55), (x + 41, y - 26, 55), (x + 41, y + 26, 63), (x - 41, y + 26, 63)], DARK); [d.cbox(x + a, y + b, 6, 6, 6, 8, S('rubber')) for a in (-28, 28) for b in (-15, 15)]
        sc.prop(P('street/binbags/binbag_pile_a' + str(R.randint(1, 2))), x + 76, y + 4, 6, R.randint(0, 360)); sc.prop(P('street/trash_pile_a/trash_pile_a_0' + str(R.randint(1, 3))), x - 80, y - 20, 6, R.randint(0, 360), solid=False)
    for x, y, t, k in ((-2420, 1140, 10, 'warehouse/wooden_pallet/pallet'), (2440, 1000, 80, 'warehouse/wooden_pallet/pallet'), (-1330, 1000, 30, 'street/trash_pile_b/trash_pile_b_1'), (1500, 1120, 0, 'street/trash_pile_b/trash_pile_b_2')): sc.prop(P(k), x, y, 6.5, t)
    for x, y in ((-2680, 1150), (700, 1195), (2100, 990), (-560, 930)): sc.prop(C('crate01'), x, y, 6, R.randint(0, 90))
    # Lock-ups at the near end of each alley, with roller doors
    for s in (-1, 1):
        for i in range(3):
            c = s * (330 + i * 128)
            if (s, i) == (1, 2): lock_up(m, c); continue
            m.box(c - 64, 1540, 6, c + 64, 1760, 112, {'all': S('brick_brown'), 'up': ROOF}); slab(m, 's', c - 48, c + 48, 6, 94, 1540, 1, DARK); [slab(m, 's', c - 47, c + 47, 8 + k * 7, 13.4 + k * 7, 1539, 2, S(('metal_green', 'blue', 'red')[i])) for k in range(12)]; slab(m, 's', c - 64, c + 64, 100, 106, 1540, 4, STONE)
    # Poles and wires down the north alley
    for s in (-1, 1):
        xs = [s * x for x in (300, 900, 1650, 2400, 3150, 3520)]
        for x in xs: m.at(x, 1520); m.cylinder(x, 1520, 6, 6, 250, WOOD, 8, 4); m.box(x - 3, 1486, 232, x + 3, 1554, 238, WOOD); [m.cylinder(x, 1520 + q, 238, 2, 6, WHITE, 8) for q in (-30, 0 + 12, 30)]; m.at()
        for a, b in zip(xs, xs[1:]):
            for q in (-30, 12, 30):
                ha, hb = terrain.height(a, 1520), terrain.height(b, 1520); w.level(0); p = [(a + (b - a) * k / 6, 1520 + q, 243 + ha + (hb - ha) * k / 6 - 30 * (1 - (2 * k / 6 - 1) ** 2)) for k in range(7)]; [beam(w, u, v, .8, .8, DARK) for u, v in zip(p, p[1:])]
    terraces(m); sc.mesh(m); sc.mesh(w)

def terraces(m):
    """Stairs from the alley up to each back gate, and something to stop people walking off the edge."""
    N = terrain.NORTH; m.level(0)
    def rail(x0, y0, x1, y1):
        n = max(1, round(math.hypot(x1 - x0, y1 - y0) / 80)); [m.cbox(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n, N, 3, 3, 46, DARK) for i in range(n + 1)]; [beam(m, (x0, y0, N + z), (x1, y1, N + z), 2.4, 2.4, DARK) for z in (24, 45)]
    for _, _, x, _ in HOMES:
        base = terrain.height(x - 260, 1512); n = math.ceil((N + 6 - base - 6) / 9.5); rise = (N - base) / n; run = 12.5; x0 = x - 58 - n * run
        for i in range(n): m.box(x0 + i * run, 1494, base - 12, x0 + (i + 1) * run + .02, 1531, base + 6 + (i + 1) * rise, STONE)
        m.box(x - 58, 1494, -10, x + 58, 1537, N + 6.4, STONE); beam(m, (x0, 1495, base + 46), (x - 58, 1495, N + 50), 2.6, 2.6, DARK); [beam(m, (x - 58, 1495, N + 6 + q), (x + 58, 1495, N + 6 + q), 2.4, 2.4, DARK) for q in (24, 44)]; [beam(m, (x + 57, 1495, N + 6 + q), (x + 57, 1537, N + 6 + q), 2.4, 2.4, DARK) for q in (24, 44)]
        for i in range(0, n + 1, 4): m.cbox(x0 + i * run + (3 if i < n else -3), 1495, base + i * rise, 3, 3, 50, DARK)
    for s in (-1, 1):
        ends = sorted([s * 712] + [s * x for x in (1584 - 768, 1584, 1716, 2484, 2616, 3384)] + [s * 3464])
        for a, b in ((ends[0], ends[1]), (ends[2], ends[3]), (ends[4], ends[5]), (ends[6], ends[7])): rail(a, 1542, b, 1542)
        rail(s * 712, 1542, s * 712, 1786); rail(s * 712, 1786, s * 268, 1786)
    m.at()

def pond(m, x, y, r):
    """A round pool with a low wall, and a fountain."""
    m.cylinder(x, y, 6, r + 12, 2, STONE, 28); n = 28
    for i in range(n):
        a, b = i / n * math.tau, (i + 1) / n * math.tau; P2 = lambda t, q: (x + math.cos(t) * q, y + math.sin(t) * q); p = [P2(a, r), P2(a, r + 14), P2(b, r + 14), P2(b, r)]; m.hexa([(*q, 6) for q in p] + [(*q, 26) for q in p], STONE)
    m.cylinder(x, y, 8, r + 1, 11, S('water'), 28); m.cylinder(x, y, 10, 16, 44, STONE, 12, 10); m.cylinder(x, y, 54, 14, 8, STONE, 16, 44); m.cylinder(x, y, 62, 43, 1, S('water'), 16); m.cylinder(x, y, 62, 7, 26, STONE, 10, 5); m.cylinder(x, y, 88, 6, 6, STONE, 12, 16)

def park():
    m = Mesh('Park'); x0, x1, y0, y1 = -3500, -290, -2320, -1160; o = sc.object('City Park')
    # Grass in pieces, with paths left between them
    X, Y = (x0, -2560, -2480, -1260, -1180, x1), (y0, -1780, -1700, y1); cx, cy = -1870, -1740
    lay(x0, y0, x1, y1, 'grass', 7.2)
    for q in ((x0, -1780, x1, -1700), (-2560, y0, -2480, y1), (-1260, y0, -1180, y1)): m.box(q[0], q[1], 1, q[2], q[3], 7.8 if q[0] == x0 else 7.7, B('wall/concrete_rough_a') if False else S('dirt') if False else S('paving'))
    m.cylinder(cx, cy, 1, 260, 7, S('paving'), 32); pond(m, cx, cy, 120)
    for a in range(8): t = (a + .5) / 8 * math.tau; bench(cx + math.cos(t) * 214, cy + math.sin(t) * 214, 'e', o) if False else sc.prop(P('park/timber_park_bench/timber_park_bench'), cx + math.cos(t) * 214, cy + math.sin(t) * 214, 8, math.degrees(t) + 180, o)
    for t in range(4): a = t / 4 * math.tau + .8; lamp(m, cx + math.cos(a) * 245, cy + math.sin(a) * 245, 'w' if math.cos(a) > 0 else 'e', 7, 130)
    # Hedge all round with gates where the paths meet the street
    for a, b in ((x0 - 14, -2580), (-2460, -1280), (-1160, x1 + 14)): hedge(m, a, y0 - 14, b, y0 + 8); hedge(m, a, y1 - 8, b, y1 + 14)
    for a, b in ((y0 + 8, -1800), (-1680, y1 - 8)): hedge(m, x0 - 14, a, x0 + 8, b); hedge(m, x1 - 8, a, x1 + 14, b)
    for x, y in [(x, y) for x in (-2574, -2466, -1274, -1166) for y in (y0 - 3, y1 + 3)] + [(x, y) for x in (x0 - 3, x1 + 3) for y in (-1794, -1686)]: m.cbox(x, y, 6, 24, 24, 58, S('brick_red')); m.cbox(x, y, 64, 30, 30, 5, STONE); m.cylinder(x, y, 69, 7, 9, STONE, 10, 3)
    # Playground
    lay(-3440, -1660, -2620, -1200, 'dirt', 7.5); P0 = lambda k, x, y, a=0, z=7.6: sc.prop(P('playground/' + k), x, y, z, a, o)
    P0('swingset/swingset', -3280, -1330); P0('roundabout/roundabout', -3000, -1330); P0('sandpit/sandpit', -2740, -1320); P0('seesaw_support/seesaw_support', -3000, -1540); P0('seesaw_plank/seesaw_plank', -3000, -1540, 0, 27); P0('spring_rider/spring_rider', -2860, -1540, 30); P0('spring_rider/spring_rider', -2800, -1580, 200); [bench(x, -1640, 'n', o) for x in (-3340, -3200)]
    # Slide tower
    x, y = -3290, -1540; [m.cbox(x + a, y + b, 7, 5, 5, 118, S('blue')) for a in (-30, 30) for b in (-30, 30)]; m.cbox(x, y, 66, 66, 66, 4, WOOD); m.hexa([(x + 30, y - 14, 66), (x + 150, y - 14, 10), (x + 150, y + 14, 10), (x + 30, y + 14, 66), (x + 30, y - 14, 70), (x + 150, y - 14, 14), (x + 150, y + 14, 14), (x + 30, y + 14, 70)], S('red')); [beam(m, (x + 30, y + q, 74), (x + 150, y + q, 18), 2, 10, S('red')) for q in (-15, 15)]; [m.cbox(x - 34 - (5 - k) * 7, y, 7 + k * 10, 9, 40, 3, WOOD) for k in range(6)]; [beam(m, (x - 74, y + q, 6), (x - 32, y + q, 68), 3, 6, S('blue')) for q in (-20, 20)]; poly(m, [(x - 38, y - 38, 124), (x + 38, y - 38, 124), (x, y, 160)], S('orange')); poly(m, [(x + 38, y - 38, 124), (x + 38, y + 38, 124), (x, y, 160)], S('orange')); poly(m, [(x + 38, y + 38, 124), (x - 38, y + 38, 124), (x, y, 160)], S('orange')); poly(m, [(x - 38, y + 38, 124), (x - 38, y - 38, 124), (x, y, 160)], S('orange'))
    # Bandstand
    x, y = -740, -1440; m.cylinder(x, y, 6, 150, 22, STONE, 8); m.cylinder(x, y, 28, 140, 2, B('floor/wooden_flooring_a'), 8); [m.cylinder(x + math.cos(a / 8 * math.tau) * 128, y + math.sin(a / 8 * math.tau) * 128, 30, 5, 112, WHITE, 10, 4) for a in range(8)]; m.cylinder(x, y, 142, 156, 8, WHITE, 8); m.cylinder(x, y, 150, 160, 62, S('metal_green'), 8, 12); m.cylinder(x, y, 212, 10, 22, S('gold'), 8, 1); m.box(x - 40, y - 190, 6, x + 40, y - 136, 14, STONE); m.box(x - 40, y - 168, 6, x + 40, y - 132, 22, STONE)
    for a in range(8):
        if a == 5: continue
        q, r = a / 8 * math.tau, (a + 1) / 8 * math.tau; [beam(m, (x + math.cos(q) * 128, y + math.sin(q) * 128, z), (x + math.cos(r) * 128, y + math.sin(r) * 128, z), 3, 3, WHITE) for z in (44, 66)]
    # Basketball court
    lay(-3420, -2260, -2700, -1880, 'asphalt', 7.6); W = S('paint_white'); d = lambda a, b, c, e: m.box(a, b, 1, c, e, 8, W); X0, X1, Y0, Y1 = -3380, -2740, -2220, -1920; [d(*q) for q in ((X0, Y0, X1, Y0 + 4), (X0, Y1 - 4, X1, Y1), (X0, Y0 + 4, X0 + 4, Y1 - 4), (X1 - 4, Y0 + 4, X1, Y1 - 4), (-3062, Y0 + 4, -3058, Y1 - 4), (X0 + 4, -2130, X0 + 130, -2126), (X0 + 4, -2014, X0 + 130, -2010), (X0 + 130, -2130, X0 + 134, -2010), (X1 - 130, -2130, X1 - 4, -2126), (X1 - 130, -2014, X1 - 4, -2010), (X1 - 134, -2130, X1 - 130, -2010))]
    for e, x in ((1, X0 - 14), (-1, X1 + 14)): m.cylinder(x, -2070, 6, 5, 120, DARK, 8); beam(m, (x, -2070, 118), (x + e * 34, -2070, 128), 5, 5, DARK); m.cbox(x + e * 37, -2070, 108, 3, 72, 44, WHITE); m.cbox(x + e * 48, -2070, 116, 18, 18, 1.5, S('orange'))
    # Picnic tables and trees
    for x, y in ((-2300, -1300), (-1480, -1320), (-1000, -2050), (-600, -1950), (-2200, -2150)): sc.prop(P('home/cafeteria_table/cafeteria_table'), x, y, 7.5, R.randint(0, 90), o)
    n = 0
    while n < 62:
        x, y = R.uniform(x0 + 60, x1 - 60), R.uniform(y0 + 50, y1 - 50)
        if abs(y + 1740) < 95 or abs(x + 2520) < 90 or abs(x + 1220) < 90 or math.hypot(x - cx, y - cy) < 330 or (x < -2600 and not (-1690 > y > -1860)) and (x < -2600) or math.hypot(x + 740, y + 1440) < 250: continue
        tree(x, y, R.randint(230, 380), z=7, parent=o); n += 1
    for x in range(-3440, -2640, 160): tree(x, -1190 + R.randint(-8, 8), 230, z=7, parent=o); tree(x + 40, -2286, 250, z=7, parent=o)
    sc.mesh(m, o)

def works():
    """The yard in the south east: containers, sheds and a building going up."""
    m = Mesh('Works yard'); o = sc.object('Works'); lay(290, -2320, 3500, -1160, 'asphalt', 6.6); con = lambda k, x, y, z=6.6, a=0: sc.prop(P(f'warehouse/shipping_container/shipping_container_0{k}'), x, y, z, a, o)
    for i, (x, y, n) in enumerate(((520, -1260, 2), (520, -1370, 3), (520, -1480, 1), (840, -1260, 1), (840, -1370, 2), (560, -2210, 2), (560, -2100, 1), (880, -2210, 3))): [con(1 + (i + k) % 6, x + k * R.randint(-8, 8), y, 6.6 + k * 113, R.choice((0, 180))) for k in range(n)]
    # Two sheds
    for x0, x1, y0, y1, c in ((1160, 1760, -1640, -1220, 'metal_green'), (1160, 1760, -2280, -1860, 'metal_grey')):
        if c == 'metal_grey': warehouse(m, x0, x1, y0, y1, S(c), o)
        else: m.box(x0, y0, 6, x1, y1, 40, BLOCK); m.box(x0 + 2, y0 + 2, 40, x1 - 2, y1 - 2, 190, S(c)); [m.box(x, y0, 40, x + 5, y1, 190, S(c)) for x in range(x0, x1, 14)]; [m.box(x0, y, 40, x1, y + 5, 190, S(c)) for y in range(y0, y1, 14)]; ym = (y0 + y1) / 2; poly(m, [(x0 - 10, y0 - 12, 188), (x1 + 10, y0 - 12, 188), (x1 + 10, ym, 250), (x0 - 10, ym, 250)], S('metal_grey')); poly(m, [(x1 + 10, y1 + 12, 188), (x0 - 10, y1 + 12, 188), (x0 - 10, ym, 250), (x1 + 10, ym, 250)], S('metal_grey')); poly(m, [(x0, y1, 190), (x0, y0, 190), (x0, ym, 246)], S(c)); poly(m, [(x1, y0, 190), (x1, y1, 190), (x1, ym, 246)], S(c))
        f, at = ('s', y0) if y0 > -1700 else ('n', y1); [slab(m, f, x - 70, x + 70, 6, 138, at, 6, DARK) or [slab(m, f, x - 66, x + 66, 8 + k * 9, 15 + k * 9, at, 8, GREY) for k in range(14)] for x in (x0 + 160, x1 - 160)]
        if c == 'metal_green': door_panel(m, f, (x0 + x1) / 2, 7, at + (-3 if f == 's' else 3))
    # Concrete frame with scaffolding
    X0, X1, Y0, Y1 = 2180, 2900, -2160, -1640; lay(2060, -2300, 3080, -1500, 'dirt', 7)
    for n in range(4):
        z = 7 + n * 132; m.box(X0, Y0, z, X1, Y1, z + 12, CONC)
        if n < 3: [m.cbox(x, y, z + 12, 26, 26, 120, CONC) for x in range(X0 + 30, X1, 220) for y in range(Y0 + 30, Y1, 230)]
        else: [m.cbox(x + a, y + b, z + 12, 1.4, 1.4, 40, S('orange')) for x in range(X0 + 30, X1, 220) for y in range(Y0 + 30, Y1, 230) for a in (-8, 8) for b in (-8, 8)]
    for i in range(12): m.box(X0 + 250 + i * 18, Y0 + 40, 19 + i * 11, X0 + 268 + i * 18, Y0 + 110, 30 + i * 11, CONC) if False else None
    for x in range(X0 - 10, X1 + 60, 104):
        for y in (Y1 + 14, Y1 + 62): m.cylinder(x, y, 7, 2.4, 470, GREY, 6)
        for z in (130, 262, 394): beam(m, (x, Y1 + 14, z), (x, Y1 + 62, z), 3, 3, GREY)
    L0, L1 = X0 - 10, X0 - 10 + 104 * int((X1 + 69 - X0) / 104)
    for z in (130, 262, 394): m.box(L0, Y1 + 18, z, L1, Y1 + 58, z + 3, B('floor/wooden_flooring_c')); [m.box(L0, y - 1.5, z + q, L1, y + 1.5, z + q + 3, GREY) for y in (Y1 + 62,) for q in (22, 42)]
    for i in range(int((L1 - L0) / 104)): z = (7, 132, 264)[i % 3]; beam(m, (L0 + i * 104, Y1 + 63, z), (L0 + (i + 1) * 104, Y1 + 63, z + 128), 2.4, 2.4, GREY)
    # Tower crane
    x, y, H = 3020, -1900, 980; Y = S('orange'); [beam(m, (x + a, y + b, 6), (x + a, y + b, H), 5, 5, Y) for a in (-22, 22) for b in (-22, 22)]; m.cbox(x, y, 6, 110, 110, 18, CONC)
    for k in range(20):
        z0, z1 = 24 + k * 47.5, 24 + (k + 1) * 47.5
        for a, b in (((-22, -22), (22, -22)), ((22, -22), (22, 22)), ((22, 22), (-22, 22)), ((-22, 22), (-22, -22))): p, q = (a, b) if k % 2 else (b, a); beam(m, (x + p[0], y + p[1], z0), (x + q[0], y + q[1], z1), 3, 3, Y)
    m.cbox(x, y, H, 60, 60, 26, DARK); m.cbox(x - 6, y - 48, H - 30, 50, 40, 52, WHITE); m.cbox(x - 6, y - 69, H - 18, 44, 1, 30, S('window_glass')); T = (x, y, H + 150); [beam(m, (x + a, y + b, H + 26), T, 5, 5, Y) for a in (-18, 18) for b in (-18, 18)]
    tip, tail = x - 900, x + 300; [beam(m, (tail, y + b, H + 30), (tip, y + b, H + 30), 5, 5, Y) for b in (-16, 16)]; beam(m, (x, y, H + 66), (tip, y, H + 60), 5, 5, Y); n = 18
    for k in range(n): a, b = x - (x - tip) * k / n, x - (x - tip) * (k + 1) / n; [beam(m, (a, y + s, H + 30), ((a + b) / 2, y, H + 63), 2.6, 2.6, Y) or beam(m, ((a + b) / 2, y, H + 63), (b, y + s, H + 30), 2.6, 2.6, Y) for s in (-16, 16)]
    beam(m, T, (x - 560, y, H + 62), 2, 2, DARK); beam(m, T, (tail - 20, y, H + 34), 2, 2, DARK); m.cbox(tail - 46, y, H - 26, 80, 44, 54, CONC); m.cbox(x - 520, y, H + 22, 40, 40, 10, DARK); [beam(m, (x - 520 + a, y, H + 22), (x - 520 + a, y, 560), 1, 1, DARK) for a in (-4, 4)]; m.cbox(x - 520, y, 540, 14, 14, 20, S('orange')); m.box(x - 620, y - 22, 470, x - 420, y + 22, 486, GREY); [beam(m, (x - 520, y, 540), (x - 520 + a, y, 486), 1, 1, DARK) for a in (-90, 90)]
    # Fence, with the gate onto the ring road left open, and mess
    def chain(x0, y0, x1, y1):
        L = math.hypot(x1 - x0, y1 - y0); n = round(L / 256); a = 90 if abs(x1 - x0) > abs(y1 - y0) else 0; [sc.prop(P('street/chain_link_fence_panel_03/chain_link_fence_panel_03'), x0 + (x1 - x0) * (i + .5) / n, y0 + (y1 - y0) * (i + .5) / n, 3, a, o) for i in range(n)]
    chain(290, -1150, 3490, -1150); chain(280, -2330, 280, -1160); chain(3505, -1160, 3505, -1930); chain(290, -2335, 1820, -2335); chain(2090, -2335, 3370, -2335); ramp('s', 1830, 2080, -2400); lay(1820, -2399.9, 2090, -2320, 'asphalt', 6.6)
    [m.panel('s', a, a + 88, 60, 82, -2337.5, S('sign_notrespassing')) for a in (1700, 2130)]; [sc.prop(P(k), x, y, 7, a, o) for k, x, y, a in (('street/skip/skip', 1960, -1300, 0), ('street/skip/skip', 3300, -1420, 90), ('construction/cement_mixer/cement_mixer', 2100, -1900, 40), ('street/dirt_pile/dirt_pile_01', 2980, -1620, 0), ('street/dirt_pile/dirt_pile_03', 2990, -2220, 90), ('street/dirt_pile/dirt_pile_02', 2100, -2220, 0), ('street/concrete_barrier/concrete_barrier', 2020, -1560, 90), ('street/concrete_barrier/concrete_barrier', 2020, -1720, 90), ('street/concrete_barrier/concrete_barrier', 2020, -2050, 90))]
    [sc.prop(P('warehouse/wooden_pallet/pallet'), x, y, 7 + k * 8.1, R.randint(-4, 4), o) for x, y, n in ((1860, -1480, 5), (3250, -1700, 7), (1080, -1500, 3), (3340, -1700, 2)) for k in range(n)]; [sc.prop(P('warehouse/oil_drums/oil_drum_a'), 1090 + R.randint(-4, 4) + (i % 3) * 28, -1700 - (i // 3) * 28, 7, R.randint(0, 99), o) for i in range(7)]; [sc.prop(P('street/traffic_cone/traffic_cone'), x, y, 7, 0, o) for x, y in ((1850, -2290), (2060, -2290), (2030, -1640), (2030, -1960))]
    m.box(3150, -1330, 14, 3390, -1240, 104, WHITE); m.box(3144, -1336, 104, 3396, -1234, 110, DARK); [m.cbox(x, -1285, 6, 12, 80, 8, DARK) for x in (3170, 3370)]; door_panel(m, 's', 3210, 14, -1330, 40, 80, GREY); window(m, 's', 3320, 50, -1330, 60, 40, 2, GREY); m.cbox(3210, -1346, 6, 50, 30, 5, GREY)    # site office
    sc.mesh(m, o)

# Where the underworld lives. These don't move: the server only restocks them --------------------------------------------

def glow(x, y, z, radius, color, parent): sc.object('Light', (x, y, z), comps=[('Sandbox.PointLight', {'LightColor': color, 'Radius': radius, 'Attenuation': 1, 'Shadows': True})], parent=parent, tags='light')
def strip(m, x, y, z, w=120, hang=20): m.box(x - w / 2, y - 4, z, x + w / 2, y + 4, z + 4, S('strip_light')); m.box(x - w / 2 - 1, y - 6, z + 4, x + w / 2 + 1, y + 6, z + 6, WHITE); [m.box(x + q * w * .4 - .5, y - .5, z + 6, x + q * w * .4 + .5, y + .5, z + 6 + hang, DARK) for q in (-1, 1)]
def tub(m, x, y, z, r, h, mat, fill): m.cylinder(x, y, z, r, h, mat, 12, r * 1.12); m.cylinder(x, y, z + h - 1, r, 1.3, fill, 12)

def grow_room(b):
    """The weed farm. It's under the diner, down the stairs behind the counter."""
    m, t = b.f, b.t; Z = -150; x0, x1, y0, y1 = 1332, 1968, -878, -400; PAINT = B('wall/concrete_painted_a')
    m.box(x0 - 12, y0 - 12, Z - 12, x1 + 12, y1 + 12, Z, CONC); around(m, PIT, x0 - 12, y0 - 12, -20, x1 + 12, y1 + 12, -8.1, CONC)
    for q in ((x0 - 12, y0 - 12, x0, y1 + 12), (x1, y0 - 12, x1 + 12, y1 + 12), (x0, y0 - 12, x1, y0), (x0, y1, x1, y1 + 12)): m.box(q[0], q[1], Z, q[2], q[3], -20, PAINT)
    for i in range(19): m.box(PIT[2] - 9 * i - 9, y0, Z, PIT[2] - 9 * i, PIT[3], 8 - 7.9 * (i + 1), CONC)
    beam(t, (PIT[2], PIT[3] - 3, 42), (PIT[0], PIT[3] - 3, -116), 2.5, 2.5, DARK); [t.box(x - 1, PIT[3] - 4, 8 - 7.9 * (PIT[2] - x) / 9 - 6, x + 1, PIT[3] - 2, 42 - 7.9 * (PIT[2] - x) / 9, DARK) for x in range(PIT[0] + 6, PIT[2], 43)]
    # A wall round the top of the stairs, with a doorway
    m.box(1719, -826, FLOOR, 1905, -820, CEIL, WHITE); m.box(1719, y0, FLOOR, 1725, -826, CEIL, WHITE); m.box(1905, -827, FLOOR, 1911, -819, 106, WOOD); m.box(1962, -827, FLOOR, 1968, -819, 106, WOOD); m.box(1905, -826, 106, 1968, -820, CEIL, WHITE); m.box(1905, -827, 104, 1968, -819, 110, WOOD); t.box(1906, -820, 116, 1966, -818.6, 131, DARK); t.panel('n', 1907, 1965, 117, 130, -818.2, S('sign_staffonly')); m.box(1959, -872, FLOOR + 1, 1962, -827, 103, WOOD)
    o = hidden('weed_field', 1640, -790, Z + 1, 'Weed farm', 'under the Copper Kettle, down the stairs behind the counter', b.o); DIRT, LED = S('dirt'), S('grow_light')
    for r, y in enumerate((-470, -590, -710)):
        m.box(1400, y - 24, Z + 16, 1880, y + 24, Z + 20, GREY); m.box(1400, y - 25, Z + 20, 1880, y - 23, Z + 25, GREY); m.box(1400, y + 23, Z + 20, 1880, y + 25, Z + 25, GREY); m.box(1398, y - 25, Z + 20, 1400, y + 25, Z + 25, GREY); m.box(1880, y - 25, Z + 20, 1882, y + 25, Z + 25, GREY); m.box(1400, y - 23, Z + 20, 1880, y + 23, Z + 21, S('water'))
        for x in range(1410, 1881, 155): [m.box(x - 2, y + q - 2, Z, x + 2, y + q + 2, Z + 16, GREY) for q in (-20, 20)]
        for i in range(8): x = 1430 + i * 60; tub(m, x, y, Z + 21, 9, 12, DARK, DIRT); sc.object('Weed', (x, y, Z + 32), yaw(rnd.randint(0, 359)), [('Serious.Greenery', {'Kind': 'Plant', 'Height': rnd.randint(40, 50), 'Seed': rnd.randint(1, 6), 'Solid': False})], parent=b.o)
        for q in (-11, 11): t.box(1412, y + q - 3, Z + 98, 1868, y + q + 3, Z + 100, LED); t.box(1410, y + q - 5, Z + 100, 1870, y + q + 5, Z + 104, DARK)
        for x in (1430, 1640, 1850): t.box(x - .5, y - .5, Z + 104, x + .5, y + .5, -20, DARK); t.box(x - 1, y - 14, Z + 104, x + 1, y + 14, Z + 106, DARK)
        for i in range(4): inside(o, 'Harvest', f'farm_weed_{r * 4 + i + 1}', 'Weed plants', 'back_hand', 'Pick some', 1404 + i * 120, y - 22, Z + 30, 1516 + i * 120, y + 22, Z + 80, ItemId='weed_leaf', Doing='Picking')
        for x in (1520, 1760): glow(x, y, Z + 90, 300, '1.9,.42,1.55,1', b.o)
    # Pipes, ducts, water and feed
    t.box(x0, y1 - 26, -44, x1, y1 - 4, -22, GREY); [t.box(x, y1 - 27, -45, x + 3, y1 - 3, -21, WHITE) for x in range(1350, 1960, 76)]; [t.box(x - 16, y1 - 27.5, -41, x + 16, y1 - 26, -27, DARK) for x in range(1400, 1960, 130)]; [m.cylinder(x, y0 + 5, Z, 2.4, 130, S('blue'), 8) for x in (1345, 1354)]; beam(t, (1345, y0 + 5, -70), (1345, y1, -70), 3, 3, S('blue')); [beam(t, (1345, y, -70), (1345, y, Z + 22), 2, 2, S('blue')) or beam(t, (1345, y, Z + 23), (1400, y, Z + 23), 2, 2, S('blue')) for y in (-470, -590, -710)]
    [sc.prop(P('warehouse/oil_drums/oil_drum_a'), x, y, Z, a, b.o, tint='0.25,0.45,0.8,1') for x, y, a in ((1940, -430, 10), (1940, -462, 80), (1940, -494, 200))]; [m.box(1930 + (k % 2) * 2, -640 + (k % 3) * 34, Z + (k // 3) * 9, 1964 + (k % 2) * 2, -612 + (k % 3) * 34, Z + 8.5 + (k // 3) * 9, S('sacking')) for k in range(8)]
    # The drying line and the packing table
    table(m, 1470, -806, 176, 44, 32, WHITE, GREY, Z); [beam(t, (1345, y, Z + 100), (1690, y, Z + 100), .8, .8, DARK) for y in (-862, -846)]
    for i in range(24): x, y = 1360 + (i % 12) * 27, (-862, -846)[i // 12]; t.hexa([(x - 1, y - 1, Z + 76), (x + 1, y - 1, Z + 76), (x + 1, y + 1, Z + 76), (x - 1, y + 1, Z + 76), (x - 6, y - 4, Z + 95), (x + 6, y - 4, Z + 95), (x + 6, y + 4, Z + 95), (x - 6, y + 4, Z + 95)], S('hedge_core')); t.box(x - .4, y - .4, Z + 95, x + .4, y + .4, Z + 100, DARK)
    [m.cbox(1400 + (i % 6) * 13, -816 + (i // 6) * 11, Z + 32, 10, 8, 4, S('hedge_core')) for i in range(12)]; m.cbox(1500, -806, Z + 32, 18, 14, 5, DARK); m.cbox(1500, -806, Z + 37, 14, 12, 1, GREY); m.cbox(1500, -798.6, Z + 33, 8, 1, 3, S('green_light')); [m.cbox(1532 + i * 9, -810, Z + 32, 6, 14, 3, WHITE) for i in range(3)]; strip(t, 1470, -800, -52, 130, 28); glow(1470, -780, -64, 300, '1.2,1.15,1,1', b.o); sc.prop(P('home/bentwood_chair/bentwood_chair'), 1440, -768, Z, 250, b.o); glow(1800, -850, -50, 230, '1.2,.95,.6,1', b.o)
    inside(o, 'Lab', 'farm_weed_table', 'Packing table', 'grass', 'Dry and pack weed', 1382, -828, Z, 1558, -784, Z + 42, Bench='lab_weed')

def warehouse(m, x0, x1, y0, y1, skin, parent):
    """The far shed in the works yard. It looks like the other one, but the side door is open."""
    d0, d1 = 1432, 1488; h = 104
    wall(m, x0, y1 - 10, x1, y1, 6, 40, BLOCK, [(d0, d1, 6, 40)]); wall(m, x0 + 2, y1 - 10, x1 - 2, y1 - 2, 40, 190, skin, [(d0, d1, 40, h)])
    m.box(x0, y0, 6, x1, y0 + 10, 40, BLOCK); m.box(x0, y0 + 10, 6, x0 + 10, y1 - 10, 40, BLOCK); m.box(x1 - 10, y0 + 10, 6, x1, y1 - 10, 40, BLOCK); m.box(x0 + 2, y0 + 2, 40, x1 - 2, y0 + 10, 190, skin); m.box(x0 + 2, y0 + 10, 40, x0 + 10, y1 - 10, 190, skin); m.box(x1 - 10, y0 + 10, 40, x1 - 2, y1 - 10, 190, skin); m.box(x0 + 10, y0 + 10, 184, x1 - 10, y1 - 10, 190, S('metal_white')); m.box(x0 + 10, y0 + 10, 6.61, x1 - 10, y1 - 10, 7.2, CONC)
    for x in range(x0, x1, 14): m.box(x, y0, 40, x + 5, y0 + 2, 190, skin); m.box(x, y1 - 2, 40 if not d0 - 6 < x < d1 + 2 else h + 5, x + 5, y1, 190, skin)
    for y in range(y0, y1, 14): m.box(x0, y, 40, x0 + 2, y + 5, 190, skin); m.box(x1 - 2, y, 40, x1, y + 5, 190, skin)
    for a, b, c, e in ((d0 - 5, d0, 6, h + 5), (d1, d1 + 5, 6, h + 5), (d0, d1, h, h + 5)): m.box(a, y1 - 12, c, b, y1 + 3, e, DARK)
    m.box(d0 + 1, y1 - 62, 8, d0 + 4, y1 - 12, h - 2, S('metal_green'))
    o = hidden('coca_field', 1460, -1940, 8, 'Cocaine warehouse', 'in the far shed at the works yard', parent=None); F = 7.2; SACK, BRICK = S('sacking'), S('cloth_white')
    # Coca leaves in open sacks, on pallets down the back
    for i, x in enumerate((1222, 1330, 1438, 1546, 1654)):
        sc.prop(P('warehouse/wooden_pallet/pallet'), x, -2215, F, 90 + rnd.randint(-4, 4)); [tub(m, x + a, -2215 + b, F + 8, 13, 24, SACK, S('hedge_core')) for a in (-17, 17) for b in (-15, 15)]; [m.cbox(x + a, -2215 + b, F + 31, 12, 12, 4, S('hedge_core')) for a in (-17, 17) for b in (-15, 15)]
        inside(o, 'Harvest', f'farm_coca_{i + 1}', 'Sacks of coca', 'back_hand', 'Take some', x - 34, -2247, F, x + 34, -2183, F + 46, ItemId='coca_leaf', Doing='Filling a bag')
    # Two long tables where it gets cooked down, cut and pressed
    for x in (1330, 1590): table(m, x, -2050, 200, 46, 33, S('metal_white'), GREY, F)
    for k in range(3): x = 1256 + k * 44; tub(m, x, -2050, F + 33, 13, 9, S('metal_grey'), BRICK)
    for i in range(18): m.cbox(1520 + (i % 6) * 12, -2060 + (i // 6 % 2) * 20, F + 33 + (i // 12) * 5, 10, 16, 4.6, BRICK)
    m.cbox(1392, -2050, F + 33, 20, 16, 4, DARK); m.cbox(1392, -2050, F + 37, 15, 13, 1, GREY); m.cbox(1392, -2041.6, F + 34, 8, 1, 2.4, S('red_light')); m.cbox(1640, -2050, F + 33, 34, 30, 30, S('metal_green')); m.cylinder(1640, -2050, F + 63, 3, 24, GREY, 10); m.cbox(1640, -2050, F + 85, 30, 4, 4, S('red')); m.cbox(1640, -2034.6, F + 40, 20, 1, 12, DARK)
    [m.cbox(1420, -2064 + k * 13, F + 33, 7, 10, .8, BRICK) for k in range(3)]; inside(o, 'Lab', 'farm_coca_table', 'Cutting table', 'science', 'Make cocaine', 1230, -2073, F, 1430, -2027, F + 46, Bench='lab_cocaine'); inside(o, 'Lab', 'farm_coca_press', 'Cutting table', 'science', 'Make cocaine', 1490, -2073, F, 1690, -2027, F + 46, Bench='lab_cocaine')
    [sc.prop(P('warehouse/oil_drums/oil_drum_a'), x, y, F, a, None, tint='0.2,0.4,0.75,1') for x, y, a in ((1190, -1900, 10), (1220, -1894, 80), (1195, -1930, 200), (1188, -2050, 30))]; [sc.prop(C('crate01'), x, y, F, a) for x, y, a in ((1718, -1900, 8), (1716, -1944, 80), (1714, -2110, 4))]; shelf(m, 'w', -2100, -1960, 1750, goods=(2, 0), z=F, rows=4, frame=GREY); sc.prop(P('industrial/gas_cylinder_tall/gas_cylinder_tall'), 1184, -2095, F)
    for x in (1330, 1590):
        for y in (-1950, -2060, -2190): strip(m, x, y, 150, 120, 34)
        for y in (-1960, -2150): sc.object('Light', (x, y, 138), comps=[('Sandbox.PointLight', {'LightColor': '1.15,1.25,1.3,1', 'Radius': 420, 'Attenuation': 1, 'Shadows': True})], tags='light')

def meth_lab():
    """A workshop that's been boarded up for years, behind the scrapyard."""
    b = Building('Boarded up workshop', 5480, 5790, -1, 380, B('wall/block_c'), B('wall/concrete_painted_c'), B('floor/tile_a2'), CPLASTER, at=-3300, trim=CONC); m, t = b.f, b.t; b.shell((-85, 66, 98)); b.upper(0, parapet=10, cornice=0, band=False); b.rooftop(2, hut=False); F = FLOOR
    boards(t, 'n', 5700, -3300, 52); [slab(t, 'n', 5514, 5588, z, z + 9, -3300, 3, B('floor/wooden_flooring_c')) for z in (112, 126)]; t.panel('n', 5650, 5750, 134, 152, -3299, S('sign_notrespassing')); m.box(5518, -3360, F + 1, 5521, -3312, 104, WOOD); [t.cylinder(5470 + k * 5, -3310 - k * 40, 0, 10, 7 + k, S('rubber'), 12) for k in range(3)]
    o = hidden('chemical_drop', 5620, -3440, F, 'Meth lab', 'in the boarded up workshop behind the scrapyard', b.o); GL = B('glass/glass_a')
    for i, y in enumerate((-3370, -3420, -3470, -3520, -3570)):
        sc.prop(P('warehouse/oil_drums/oil_drum_a'), 5756, y, F, i * 47, b.o); inside(o, 'Harvest', f'farm_chem_{i + 1}', 'Chemical drum', 'back_hand', 'Fill a can', 5740, y - 15, F, 5772, y + 15, F + 40, ItemId='chemicals', Doing='Filling a can')
    # The bench: flasks, tubes, a burner, and trays of it cooling
    table(m, 5600, -3560, 190, 46, 34, S('metal_white'), GREY); z = F + 34
    for x, r, mat in ((5525, 7, 'water'), (5548, 9, 'orange'), (5573, 7, 'water')): t.cylinder(x, -3560, z + 6, r, 11, S(mat), 14, r * .75); b.g.cylinder(x, -3560, z + 5.6, r + .8, 16, GL, 14, 3.4); t.cylinder(x, -3560, z, 5, 5, DARK, 10)
    [beam(t, (a, -3560, z + 21), (c, -3560, z + 21), 1.4, 1.4, S('orange')) for a, c in ((5525, 5548), (5548, 5573))]; m.cbox(5605, -3560, z, 14, 14, 20, S('metal_green')); m.cylinder(5605, -3560, z + 20, 4, 22, GREY, 10); beam(t, (5605, -3560, z + 40), (5640, -3560, z + 26), 2, 2, S('red')); [m.cbox(5650 + (i % 2) * 24, -3570 + (i // 2) * 20, z, 21, 17, 2, GREY) or m.cbox(5650 + (i % 2) * 24, -3570 + (i // 2) * 20, z + 2, 18, 14, 1.4, S('cloth_blue')) for i in range(4)]
    inside(o, 'Lab', 'farm_meth_table', 'Cooking bench', 'science', 'Cook meth', 5505, -3583, F, 5695, -3537, F + 48, Bench='lab_meth')
    [sc.prop(P('industrial/gas_cylinder_tall/' + n), x, -3654, F, a, b.o) for n, x, a in (('gas_cylinder_tall', 5520, 0), ('gas_cylinder_tall_02', 5542, 60), ('gas_cylinder_tall', 5564, 90))]; shelf(m, 'e', -3500, -3400, 5492, goods=(1, 3), rows=4, frame=DARK); [tub(m, x, y, F, 9, 14, S('metal_white'), S(c)) for x, y, c in ((5650, -3640, 'water'), (5676, -3636, 'orange'), (5700, -3644, 'water'))]; sc.prop(P('street/binbags/binbag_pile_a1'), 5735, -3632, F, 20, b.o)
    # A home made extractor, and sheets hung over the window
    t.cbox(5600, -3560, 118, 120, 44, 10, GREY); t.box(5590, -3570, 128, 5610, -3550, 158, GREY); t.box(5650, -3316, 40, 5750, -3313, 130, S('cloth_white')); strip(t, 5620, -3430, 132, 110, 22); glow(5620, -3430, 122, 380, '1.5,1.25,.55,1', b.o); glow(5600, -3560, 108, 240, '.8,1.5,.9,1', b.o); b.done()

def lock_up(m, c):
    """The black market: the last lock-up on the north alley, with its door rolled up."""
    BR = S('brick_brown'); IN = B('wall/block_a2'); y0, y1 = 1540, 1760
    for a, b in ((c - 64, c - 52), (c + 52, c + 64)): m.box(a, y0, 6, b, y1, 104, {'all': BR, 'east' if a < c else 'west': IN})
    m.box(c - 52, y1 - 12, 6, c + 52, y1, 104, {'all': BR, 'south': IN}); m.box(c - 64, y0, 104, c + 64, y1, 112, {'all': BR, 'up': ROOF, 'down': CONC}); m.box(c - 52, y0, 88, c + 52, y0 + 10, 104, BR); m.box(c - 52, y0 + 10, 6, c + 52, y1 - 12, 7, CONC); m.box(c - 52, y0, 5.9, c + 52, y0 + 10, 6.4, CONC); slab(m, 's', c - 64, c + 64, 100, 106, y0, 4, STONE)
    [m.box(c - 50, y0 - 1 + k * .4, 82 + k * 3, c + 50, y0 + 3, 84.4 + k * 3, S('red')) for k in range(3)]; m.box(c - 50, y0 + 10, 86, c + 50, y0 + 24, 102, S('red'))
    o = hidden('black_market', c, 1592, 8, 'Black market', 'in a lock-up off the north alley'); table(m, c, 1662, 92, 30, 34, WOOD, DARK, 7); m.cbox(c - 26, 1662, 41, 34, 14, 7, S('metal_green')); m.cbox(c + 8, 1660, 41, 12, 9, 3, DARK); m.cbox(c + 30, 1664, 41, 16, 12, 5, S('gold'))
    picture(m, 's', c, 46, y1 - 12, 92, 46, S('wall_guns')); [sc.prop(C('crate01'), c + x, y, 7, a) for x, y, a in ((-34, 1730, 4), (36, 1728, 80))]; sc.object('Clerk', (0, 1700 - 1592, -1), yaw(270), [('Serious.Clerk', {'Seed': 88, 'Outfit': [f'models/clothing/{q}.clothing' for q in ('vest/tactical_armour/tactical_armour', 'trousers/tactical_trousers/tactical_trousers', 'glasses/sunglasses/sunglasses_black')]})], parent=o)
    inside(o, 'BlackMarket', 'market_table', 'Black market', 'storefront', 'Marked bills only', c - 47, 1646, 7, c + 47, 1678, 50); m.box(c - 16, 1625, 99, c + 16, 1629, 103, S('red_light')); sc.object('Light', (c, 1630, 92), comps=[('Sandbox.PointLight', {'LightColor': '1.7,.75,.5,1', 'Radius': 230, 'Attenuation': 1, 'Shadows': True})], tags='light')

def dealers():
    """Three people who buy. Each stands somewhere you'd have no reason to go."""
    for i, (x, y, a, area) in enumerate(((-2430, 1130, 270, 'behind City Hall'), (-900, -1950, 90, 'in the park'), (700, -1700, 0, 'between the containers in the works yard'))):
        o = hidden('buyer', x, y, 7, 'Drug dealer', area); sc.object('Clerk', (0, 0, 0), yaw(a), [('Serious.Clerk', {'Seed': 90 + i, 'Outfit': [f'models/clothing/{q}.clothing' for q in ('jacket/hoodie_and_jacket/hoodie_and_jacket', 'hat/snapback/snapback_black')]})], parent=o); inside(o, 'Buyer', f'dealer_{i + 1}', 'Somebody waiting', 'visibility', 'Talk to him', x - 13, y - 13, 7, x + 13, y + 13, 79)

def boards(m, face, c, at, z):
    """A window that's been boarded up."""
    window(m, face, c, z, at, 66, 60, 2, CONC); [slab(m, face, c - 42, c + 42, z + 3 + i * 14, z + 14 + i * 14, at, 4 + i % 2, B('floor/wooden_flooring_c')) for i in range(4)]

def outskirts():
    """The places that aren't on any sign, and everything past the ring road."""
    b = Building('Scrapyard', 4620, 5380, -1, 620, B('wall/block_c'), BLOCK, CONC, CONC, at=-2990, trim=CONC); m, t = b.f, b.t; b.shell((0, 260, 124)); b.upper(0, parapet=14, cornice=0, band=False); b.rooftop(3, hut=False); t.box(4860, -2990, 132, 5140, -2976, 150, GREY)
    [t.box(x, -2990, 40, x + 6, -2985, 166, S('metal_grey')) for x in list(range(4624, 4856, 14)) + list(range(5146, 5376, 14))]; [boards(t, 'n', x, -2985, 70) for x in (4740, 5260)]; t.panel('n', 4690, 4790, 140, 165, -2984, S('sign_notrespassing'))
    counter(m, 5200, -3440, 5320, -3480, GREY, DARK); station('ChopShop', 'chop_shop', 'Scrapper', 'car_crash', "He doesn't ask questions", 5200, -3440, 8, 5320, -3480, 54, b.o); clerk(5260, -3512, 'n', 81, ['hat/snapback/snapback_black', 'jacket/sleeveless_leather_jacket/sleeveless_leather_jacket'], b.o)
    car(4750, -3440, 80, 'metal_grey', 8, b.o, True); car(4760, -3260, 95, 'red', 8, b.o, True); [m.cylinder(4680 + (i % 3) * 34, -3080, 8 + (i // 3) * 9, 15, 8.4, S('rubber'), 14) for i in range(12)]; shelf(m, 'n', 4900, 5100, -3598, goods=(2,), rows=4, frame=DARK); [sc.prop(P('warehouse/oil_drums/oil_drum_a'), 5340, y, 8, 0, b.o) for y in (-3060, -3090, -3120)]; sc.prop(P('industrial/gas_cylinder_tall/gas_cylinder_tall'), 5120, -3575, 8, 0, b.o); picture(m, 'w', -3300, 50, 5368, 180, 90, S('wall_tools')); sc.prop(P('street/trash_pile_b/trash_pile_b_3'), 5050, -3550, 8, 40, b.o)
    b.lights(2, 2, 380, '1.3,1.05,.7,1'); b.done(); y = Mesh('Scrap'); ramp('n', 4870, 5130, -2986, y, 30); [car(x, yy, a, c, z, None, True) for x, yy, a, c, z in ((4420, -3100, 12, 'blue', 0), (4425, -3105, 20, 'orange', 48), (4400, -3240, 5, 'metal_white', 0), (4410, -3390, -8, 'metal_dark', 0), (4405, -3385, 2, 'red', 48), (4412, -3390, 10, 'metal_grey', 96), (5580, -3150, 90, 'metal_green', 0), (5700, -2980, 84, 'blue', 0))]
    [sc.prop(P('warehouse/shipping_container/shipping_container_0' + str(k)), x, yy, 0, a) for k, x, yy, a in ((2, 5700, -2700, 90), (5, 4500, -3560, 0), (3, 5560, -2560, 10))]; [sc.prop(P('street/chain_link_fence_panel_03/chain_link_fence_panel_03'), 4300 + i * 256, -3700, -3, 90) for i in range(6)]
    c = Building('Back Room', -5210, -4790, 1, 380, B('wall/block_a2'), B('wall/concrete_painted_c'), B('floor/wooden_flooring_c_dirty'), CPLASTER, at=3110, trim=CONC); m, t = c.f, c.t; c.shell((0, 80, 98)); c.upper(0, parapet=12, cornice=0, band=False); c.rooftop(1, hut=False)
    [boards(t, 's', x, 3110, 50) for x in (-5130, -4870)]; t.box(-5046, 3080, 112, -4954, 3110, 116, DARK); t.box(-5007, 3104, 122, -4993, 3110, 130, S('red_light')); aircon('s', -4870, 118, 3110, c.o); [t.cylinder(-4796, 3106, z, 3.5, 40, GREY, 8) for z in range(-1, 159, 40)]
    counter(m, -5070, 3360, -4930, 3400, WOOD, DARK); station('Fence', 'fence', 'Man in a coat', 'payments', 'Buys marked bills at 75%', -5070, 3360, 8, -4930, 3400, 54, c.o); clerk(-5000, 3430, 's', 82, ['jacket/suit_jacket/suit_jacket_black', 'glasses/sunglasses/sunglasses_black'], c.o); counter(m, -5190, 3360, -5110, 3400, GREY, DARK); station('Shop', 'back_room', 'Back room', 'storefront', 'Buy things', -5190, 3360, 8, -5110, 3400, 54, c.o, ShopId='black_market'); clerk(-5150, 3430, 's', 83, ['jacket/hoodie_and_jacket/hoodie_and_jacket'], c.o)
    shelf(m, 's', -5190, -4980, 3478, goods=(2, 0), rows=4, frame=WOOD); sc.prop(P('home/sofa/sofa'), -4830, 3240, 8, 180, c.o); table(m, -4890, 3240, 26, 44, 16); sc.prop(C('crate01'), -5170, 3150, 8, 12, c.o); sc.prop(C('crate01'), -5168, 3150, 46, 40, c.o); sc.prop(P('home/tv/tv'), -4830, 3440, 34, 225, c.o, solid=False); m.cbox(-4830, 3440, 8, 40, 34, 26, WOOD); light(-5000, 3260, 120, 420, '1.3,.95,.6,1', c.o); t.cylinder(-5000, 3260, 130, 9, 8, S('lamp'), 10, 3); t.box(-5000.6, 3259.4, 138, -4999.4, 3260.6, CEIL, DARK); c.done()
    sc.prop(P('street/binbags/binbag_pile_a1'), -4760, 3150, -1, 20); sc.prop(P('street/skip/skip'), -5330, 3200, -1, 80)
    # Billboards
    for i, (x, yy, f) in enumerate(((-4240, 900, 'e'), (4240, -700, 'w'), (4240, 1900, 'w'), (-4240, -1500, 'e'), (2350, 2980, 's'), (-900, -2980, 'n'), (-1800, 2980, 's'))):
        y.at(x, yy); dx, dy = OUTDIR[f]; q = x if dy else yy; at = yy if dy else x; [y.cbox(x + (e if dy else 0), yy + (e if dx else 0), -2, 9, 9, 190, DARK) for e in (-90, 90)]; slab(y, f, q - 174, q + 174, 96, 240, at + (dx or dy) * 5, 7, DARK); y.panel(f, q - 168, q + 168, 100, 236, at + (dx or dy) * 12.4, S(f'billboard_{i % 3}')); slab(y, f, q - 170, q + 170, 88, 92, at + (dx or dy) * 6, 26, GREY); y.at()
    # The wall at the edge, with trees in front of it
    for q in ((-6500, 4480, 6500, 4500), (-6500, -4500, 6500, -4480), (6480, -4480, 6500, 4480), (-6500, -4480, -6480, 4480)): y.box(q[0], q[1], -30, q[2], q[3], 130, B('wall/block_a')); y.box(q[0] - 5, q[1] - 5, 130, q[2] + 5, q[3] + 5, 138, STONE)
    [blocker('Edge', *q, lift=False) for q in ((-6500, 4470, -300, 6500, 4480, 1800), (-6500, -4480, -300, 6500, -4470, 1800), (6470, -4480, -300, 6480, 4480, 1800), (-6480, -4480, -300, -6470, 4480, 1800))]
    boxes = [(-9999, -9999, -9999, -9999)]; taken = [(x0 - 120, y0 - 120, x1 + 120, y1 + 120) for x0, y0, x1, y1 in SOLID]; n = 0; o = sc.object('Trees')
    while n < 190:
        x, yy = R.uniform(-6420, 6420), R.uniform(-4420, 4420)
        if abs(x) < 4060 and abs(yy) < 2860 or any(a < x < c and p < yy < q for a, p, c, q in taken): continue
        tree(x, yy, R.randint(240, 420), z=-1, parent=o); n += 1
    for x in range(-6300, 6301, 260):
        for s in (-1, 1): tree(x + R.randint(-60, 60), s * (4390 + R.randint(-40, 40)), R.randint(300, 420), z=-1, parent=o)
    for yy in range(-4200, 4201, 280):
        for s in (-1, 1): tree(s * (6380 + R.randint(-50, 50)), yy + R.randint(-60, 60), R.randint(300, 420), z=-1, parent=o)
    sc.mesh(y)
SOLID = [(4000, -2800, 5800, -2400), (4300, -3700, 5800, -2700), (-5400, 2400, -4000, 3550), (-3700, 3580, 3250, 4300), (-3150, -4500, 2560, -3600), (-5750, -2100, -5100, 1450), (5080, -1400, 5720, 1900), (-4300, 700, -4150, 1100), (4150, -900, 4300, -500), (4150, 1700, 4300, 2100), (-4300, -1700, -4150, -1300), (2100, 2900, 2600, 3050), (-1100, -3050, -700, -2900), (-2000, 2900, -1600, 3050)]

def markers():
    for x in (-1900, -1780, -2020, -1660): marker('Spawn', x, 236, 8, 90)
    m = Mesh('Lobby'); m.box(-400, -400, -2040, 400, 400, -2000, CONC); m.level(0); sc.mesh(m); sc.object('Lobby', (0, 0, -1990), comps=[('Serious.Marker', {'Kind': 'Lobby'})], lift=False)
    for x, y, a in ((-2355, 150, 180), (-1545, 150, 180), (1745, 150, 180), (2585, 150, 180), (-2335, -150, 0), (1125, -150, 0), (2230, -150, 0), (150, 1305, 90), (-150, -1515, 270), (-3295, 150, 180), (1915, -150, 0)): marker('ParkingSpot', x, y, 8, a)

def world():
    """The camera, the light and the game itself."""
    d = json.load(open(SCENES + '/city.scene')); keep = {o['Name']: o for o in d['GameObjects'] if o['Name'] in ('Game', 'Camera', 'Sun', 'Sky')}; sc.root[:0] = keep.values()
    cam = keep['Camera']['Components'][0]; cam['ZFar'] = 30000
    sun = keep['Sun']; sun['Components'][0].update(LightColor='1.5,1.33,1.08,1'); sun['Components'][1].update(Color='0.3,0.34,0.4,1')
    sc.object('Fog', comps=[('Sandbox.GradientFog', {'Color': '0.62,0.7,0.77,1', 'StartDistance': 3000, 'EndDistance': 14000, 'FalloffExponent': 1.4, 'Height': 2600, 'VerticalFalloffExponent': 1.5})])

# What the jobs and the underworld need. In city.scene these are added by World/Harlow.cs when the game starts ---------

OUT = [(-5747, 1764, 'in the hills past the west road'), (-5947, 837, 'in the hills past the west road'), (-4202, -946, 'just off the west road'), (1029, 3203, 'in the woods up north'), (-2074, 3448, 'in the woods up north'), (-587, 3495, 'in the woods up north'), (-5483, 3792, 'out in the north west corner'), (-4487, 3685, 'out in the north west corner'),
       (4588, 4150, 'in the north east hills'), (5962, 2928, 'in the north east hills'), (5604, 4157, 'in the north east hills'), (4615, -1539, 'past the east road'), (5266, 886, 'past the east road'), (4760, -337, 'past the east road'), (-5446, -2623, 'in the south west hills'), (-4417, -3908, 'in the south west hills'), (-5600, -4224, 'in the south west hills'),
       (1644, -3341, 'down by the south road'), (-1871, -3298, 'down by the south road'), (-68, -3107, 'down by the south road'), (5464, -4019, 'out behind the scrapyard'), (6030, -2883, 'out behind the scrapyard')]
IN = [(-2430, 1130, 'behind City Hall'), (-1350, 1120, 'in the alley behind the bank'), (2470, 1120, 'in the alley behind the 24/7'), (-2430, -1050, 'behind the dealership'), (1150, -1050, 'in the alley behind the gun shop'), (2350, -1050, 'in the alley by the city garage'), (-2050, -2240, 'at the south end of the park'), (-900, -1950, 'in the park'), (700, -1700, 'between the containers in the works yard'), (1450, -1750, 'between the sheds in the works yard')]

def work():
    """Trash collection, cabs, the building site, the vault, and where hidden things can be."""
    for x, y, a in OUT: sc.object('Hidden spot', (x, y, 0), comps=[('Serious.HiddenSpot', {'Urban': False, 'Area': a})])
    for x, y, a in IN: sc.object('Hidden spot', (x, y, 8), comps=[('Serious.HiddenSpot', {'Urban': True, 'Area': a})])
    def post(name, x, y, z, color): m = Mesh(name); m.at(x, y); m.cbox(x, y, z, 26, 26, 4, CONC); m.cbox(x, y, z + 4, 18, 14, 38, S(color)); m.hexa([(x - 11, y - 9, z + 42), (x + 11, y - 9, z + 42), (x + 11, y + 8, z + 48), (x - 11, y + 8, z + 48), (x - 11, y - 9, z + 45), (x + 11, y - 9, z + 45), (x + 11, y + 8, z + 51), (x - 11, y + 8, z + 51)], S('screen')); sc.mesh(m); return x - 13, y - 13, z, x + 13, y + 13, z + 51
    def duty(job, title, icon, q): station('Duty', 'duty_' + job, title, icon, 'Work here', *q, JobId=job)
    def garage(job, title, q, spawn, turn): station('Garage', 'garage_' + job, title, 'garage', 'Staff vehicles', *q, JobId=job, SpawnPosition=vec(spawn[0], spawn[1], spawn[2] + terrain.height(spawn[0], spawn[1])), SpawnYaw=turn)
    duty('sanitation', 'Sanitation depot', 'delete', (3186, -1344, 12, 3234, -1334, 96)); garage('sanitation', 'Sanitation trucks', post('Truck post', 3110, -1330, 6.6, 'metal_green'), (2860, -1300, 14), 180); station('TrashDump', 'trash_dump', 'Skip', 'delete_sweep', 'Dump your load', 3261, -1505, 7, 3339, -1335, 46)
    for i, (x, y) in enumerate(((-3100, 1130), (-1850, 1110), (-760, 1060), (1930, 1000), (2900, 1000), (-2750, -970), (820, -900), (1800, -950))): station('TrashBin', f'trash_{i + 1}', 'Dumpster', 'delete', 'Empty it', x - 43, y - 28, 6, x + 43, y + 28, 65)
    duty('taxi', 'Harlow Cabs', 'local_taxi', post('Cab post', 3050, -322, 6, 'orange')); garage('taxi', 'Cab rank', post('Cab rank', 3100, -322, 6, 'metal_dark'), (2850, -130, 8), 0)
    duty('builder', "Site foreman's board", 'construction', post('Foreman post', 2620, -1530, 7, 'orange'))
    for i, (x, y, t, d, f) in enumerate(((2320, -2015, 'Brick stack', 'Laying bricks', 0), (2540, -2015, 'Rebar', 'Tying rebar', 0), (2760, -2015, 'Loose beam', 'Welding a beam', 1), (2320, -1785, 'Cement', 'Pouring cement', 0), (2540, -1785, 'Junction box', 'Wiring it up', 1), (2760, -1785, 'Timber', 'Cutting timber', 0))):
        m = Mesh(t); sc.prop(P('warehouse/wooden_pallet/pallet'), x, y, 19)
        if i == 0: [m.cbox(x - 20 + a * 13, y - 24 + b * 8, 27 + c * 5, 12, 6.5, 4.6, S('brick_red')) for a in range(4) for b in range(7) for c in range(3)]
        elif i == 1: [beam(m, (x - 30, y - 24 + k * 6, 29), (x + 30, y - 24 + k * 6, 29), 2, 2, S('orange')) for k in range(9)]
        elif i == 2: m.box(x - 32, y - 10, 27, x + 32, y + 10, 30, GREY); m.box(x - 32, y - 2, 30, x + 32, y + 2, 42, GREY); m.box(x - 32, y - 10, 42, x + 32, y + 10, 45, GREY)
        elif i == 3: [m.cbox(x - 14 + a * 28, y - 20 + b * 20, 27 + c * 6, 25, 17, 5.6, S('stucco_grey')) for a in range(2) for b in range(3) for c in range(3)]
        elif i == 4: m.cbox(x, y, 27, 26, 18, 40, S('metal_grey')); m.cbox(x, y, 67, 30, 22, 3, DARK); m.panel('s', x - 8, x + 8, 48, 60, y - 9.4, S('sign_atm')) if False else m.cbox(x + 6, y - 9.5, 46, 3, 1, 8, S('red'))
        else: [m.box(x - 34, y - 26 + k * 9, 27 + (k % 3) * 5, x + 34, y - 19 + k * 9, 31.6 + (k % 3) * 5, B('floor/wooden_flooring_c')) for k in range(6)]
        sc.mesh(m); station('SiteTask', f'site_{i + 1}', t, 'construction', d, x - 35, y - 39, 19, x + 35, y + 39, 47, Doing=d, Fiddly=bool(f))
    station('Vault', 'vault_1', 'Bank vault', 'lock', 'Locked, and very thick', -946, 900, 11, -854, 912, 121)

if __name__ == '__main__':
    terrain.SPOTS += [(x, y) for x, y, _ in OUT]
    ground(); markings(); hospital(); city_hall(); bank(); police(); store(); hardware(); courier(); dealer(); mechanic(); gun_shop(); diner(); parking_garage(); fillers()
    for i, h in enumerate(HOMES): home(i, *h)
    streets(); alleys(); park(); works(); outskirts(); meth_lab(); dealers(); work(); markers(); world(); sc.mesh(OVER); sc.save(SCENE, 'Harlow')
    n = lambda o: 1 + sum(map(n, o['Children'])); print(sum(map(n, sc.root)), 'objects,', len(sc.meshes), 'meshes,', sum(len(m.f) for m, *_ in sc.meshes), 'faces,', len(sc.props), 'props,', os.path.getsize(SCENE) // 1024, 'KB +', os.path.getsize(SCENE + '_d') // 1024, 'KB')
