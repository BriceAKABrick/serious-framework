# The vehicles themselves. Side outlines go counter-clockwise, seen with the front to the right.

def sedan(**k):
    S = dict(length=186, width=74, belt=40.5, roof=60, top=[(-93, 35), (-88, 39.6), (-70, 42), (-40, 41.5), (30, 40.2), (44, 39), (70, 37), (86, 35), (93, 33.6)], rake=3.2, plan=[(-1, .95), (-.6, .99), (0, 1), (.55, .99), (1, .94)],
        screen=47, roof_front=17, roof_rear=-32, back=-63, doors=(38, 4, -34), hood=84, boot=30, handles=(9, -29), seats=[(6, 1), (-26, 0)], pipes=(24,),
        windows=[[(6, 42.2), (39, 42.2), (15.5, 56.6), (6, 56.9)], [(-29, 42.2), (2, 42.2), (2, 56.9), (-24, 56.6)], [(-44, 42.6), (-33, 42.4), (-28.5, 55.6), (-33, 54.6)]],
        front=[('headlight', [(20, 26), (35, 27.6), (34.4, 32.2), (20, 30.8)]), ('grille', [(-.1, 25.4), (17.6, 25.4), (18.4, 30.4), (-.1, 30.4)]), ('grille', [(-.1, 15.6), (22, 15.6), (24, 20.4), (-.1, 20.4)]), ('headlight', [(28, 17), (32.5, 17.4), (32.5, 20), (28, 20)])],
        rear=[('taillight', [(19, 31), (36, 31), (36, 36.4), (18, 35.6)]), ('taillight_white', [(14, 31.4), (18.4, 31.4), (17.6, 35.2), (14, 35)]), ('plastic', [(-.1, 15.6), (22, 15.6), (24, 19), (-.1, 19)])], plate_front=20.4, plate_rear=26.6, plates=(92.3, 92.4)); S.update(k); return S

def compact():
    return sedan(length=156, width=70, belt=41, roof=62, top=[(-78, 38), (-74, 41), (-50, 42.4), (30, 41), (42, 39.6), (62, 37.4), (73, 35.6), (78, 34.4)], screen=44, roof_front=13, roof_rear=-50, back=-70, cabin_plan=[(-1, .8), (-.82, .93), (-.3, 1), (.4, .99), (1, .9)], soft=5.5, back_curve=1.9, doors=(30.5, -2, -31), hood=71, handles=(3, -31), seats=[(3, 1), (-28, 0)], round=15, rake=3.2, pipes=(20,), boot=29,
        windows=[[(0, 42.8), (35, 42.8), (12, 58.4), (0, 58.8)], [(-33, 42.8), (-4, 42.8), (-4, 58.8), (-33, 58.2)], [(-56, 43.6), (-37, 43), (-37, 58), (-48, 57)]],
        front=[('headlight', [(17, 26.5), (32.5, 28.6), (32, 33.6), (19, 31.6)]), ('grille', [(-.1, 27), (14.5, 27), (15, 29.6), (-.1, 29.6)]), ('grille', [(-.1, 15.6), (20, 15.6), (22, 21.6), (-.1, 21.6)])], rear=[('taillight', [(25, 29), (34, 29), (34, 39), (27, 39)]), ('plastic', [(-.1, 15.6), (22, 15.6), (24, 20.5), (-.1, 20.5)])], plate_front=24.2, plate_rear=27, plates=(77.6, 77.4))

def sport():
    return sedan(length=180, width=78, belt=38, roof=52, top=[(-90, 34.5), (-86, 37.8), (-66, 39.6), (-40, 38.8), (24, 37.6), (44, 37.2), (62, 36.2), (76, 33.8), (85, 31.6), (90, 30)], arch_radius=16.6, seat_z=-6.5, floor_front=30, plan=[(-1, .96), (-.62, 1), (-.1, .965), (.6, .995), (1, .92)], crease=25.4, shoulder=6.8, screen=42, roof_front=4, roof_rear=-22, back=-72, soft=6, lean=.42, screen_curve=1.2, back_curve=1.5, inset=6.4, doors=(34, -20), hood=77, boot=28.5, handles=(-13,), seats=[(-1, 1)], round=20, rake=4.5, light_round=.9, sill=11, dark_handles=True, pipes=(17, 22, -17, -22), crown=2.2, lip='paint', pillar=2.2, bow=8,
        windows=[[(-20, 39.5), (32, 39.5), (4, 49.2), (-16, 49.7)], [(-44, 40.2), (-24, 39.8), (-20.4, 49.1), (-28, 48)]], mirror=(26, 43, 41),
        front=[('headlight', [(21, 26), (36, 27), (34.6, 29.6), (20, 28)]), ('grille', [(-.1, 14.6), (19, 14.6), (22, 21.8), (-.1, 23)]), ('grille', [(24, 14.8), (34, 15.4), (33.4, 21.4), (26, 20.6)])], rear=[('taillight', [(-.1, 30.6), (37, 30.6), (36, 32.8), (-.1, 32.8)]), ('grille', [(-.1, 14.6), (28, 14.6), (30, 20.6), (-.1, 20.6)])], plate_front=16.4, plate_rear=25.6, plates=(89, 89))

def van():
    return sedan(length=206, width=80, belt=47, roof=93, top=[(-103, 45), (-99, 47), (40, 47.4), (70, 47.2), (82, 46.4), (95, 41.5), (103, 34)], plan=[(-1, .985), (0, 1), (.6, .99), (1, .93)], crease=30, shoulder=4, screen=80, roof_front=50, roof_rear=-97, back=-101, soft=6.5, lean=.12, back_curve=6, inset=2.6, arch=1.5, screen_curve=1.05, back_split=True, back_windows=[[(4, 57), (30, 57), (29, 76), (4, 76)]], cabin_lines=[(32, 79), (-34, 79)], cabin_rails=[(-92, -34, 50)], doors=(72, 32, -34), hood=95, handles=(38,), seats=[(38, 1)], seat_z=12, round=11, square=3.4, rake=5, cabin_plan=[(-1, .985), (0, 1), (.55, .99), (1, .9)], rear_glass=False, pillar=2.6, dark_handles=True,
        windows=[[(36, 50), (70, 50), (56, 74), (36, 76)]], black_pillars=False, mirror=(66, 44, 54),
        front=[('headlight', [(23, 28), (37, 30), (36.4, 39.6), (25.6, 37)]), ('grille', [(-.1, 27), (20.5, 27), (22, 33.6), (-.1, 33.6)]), ('grille', [(-.1, 15.6), (26, 15.6), (28, 21), (-.1, 21)])], rear=[('taillight', [(35.2, 26), (39.8, 26), (39.8, 44), (35.2, 44)]), ('plastic', [(-.1, 15.6), (36, 15.6), (36, 21.4), (-.1, 21.4)])], plate_front=23.6, plate_rear=27, plates=(102.4, 102.6))

def police(): return sedan(sides=[('white', [(-33.8, 18.2), (42.8, 18.2), (42.8, 38), (-33.8, 38)])])
def cab(): return sedan(sides=[('gloss', [(-66, 29.6), (66, 29.6), (66, 32.8), (-66, 32.8)])])

def van_details(c):
    for s in (-1, 1): c.box('plastic', (26, s * 40, 41), (5.5, 1.2, 1.6), .5); c.box('plastic', (-103.4, s * 3.4, 44), (1, 1.6, 8), .4)

def light_bar(c, x, z, w=46):
    c.box('gloss', (x, 0, z), (12, w, 1.6), .7); [c.box('gloss', (x, s * w * .3, z - 1.8), (4, 3, 2.6), .6) for s in (-1, 1)]; c.box('chrome', (x, 0, z + 2.4), (9.6, 6, 3.4), 1)

def ambulance(c):
    """A cab from the van, with a treatment box on the back."""
    S = van(); [S.pop(k) for k in ('back_split', 'back_windows', 'cabin_lines', 'cabin_rails')]; S.update(length=214, width=84, roof=88, belt=48, back=22, roof_rear=26, top=[(-107, 44), (-103, 46), (30, 46.4), (72, 48), (85, 47.2), (99, 42), (107, 34)], screen=82, roof_front=54, doors=(74, 34), hood=98, windows=[[(37, 51), (72, 51), (58, 74), (37, 76)]], mirror=(68, 46, 55), handles=(40,), seats=[(40, 1)], plates=(106.6, 106.8), inside=True, sides=[('blue_paint', [(-90, 27.6), (72, 27.6), (72, 31), (-90, 31)])]); q = build(S); c.merge(q)
    c.box('paint', (-39, 0, 74), (134, 89, 68), 4); [c.box('blue_paint', (-39, s * 44.6, 62), (129, .5, 5), .2) or c.box('white', (-39, s * 44.6, 66.6), (129, .5, 2.4), .2) or c.box('gap', (6, s * 44.7, 72), (.5, .3, 56)) or c.box('glass', (-14, s * 44.4, 86), (30, .9, 13), .4) for s in (-1, 1)]
    c.box('gap', (-106.1, 0, 72), (.3, .6, 60)); [c.box('glass', (-105.8, s * 19, 88), (.9, 26, 15), .4) or c.box('red_glass', (-106, s * 38, 101), (1, 7, 4), .4) or c.box('red_glass', (-39 + 58, s * 44.5, 101), (9, .9, 4), .4) or c.box('red_glass', (-39 - 58, s * 44.5, 101), (9, .9, 4), .4) for s in (-1, 1)]; c.box('plastic', (-109, 0, 19), (8, 82, 3), 1)
    for s in (-1, 1): x = -52; c.box('blue_paint', (x, s * 44.7, 84), (4.6, .6, 18), .2); c.box('blue_paint', (x, s * 44.72, 84), (4.6, .6, 18), .2, pitch=60); c.box('blue_paint', (x, s * 44.74, 84), (4.6, .6, 18), .2, pitch=-60)

def garbage(c):
    """A cab, a hopper with ribs, and the loader at the back."""
    S = van(); [S.pop(k) for k in ('back_split', 'back_windows', 'cabin_lines', 'cabin_rails')]; S.update(length=230, width=88, roof=84, belt=48, back=42, roof_rear=45, top=[(-115, 30), (-110, 32), (38, 33), (48, 47), (92, 47.6), (108, 47.4), (115, 44)], screen=108, roof_front=94, doors=(100, 56), hood=None, windows=[[(58, 51), (98, 51), (92, 74), (58, 76)]], mirror=(100, 49, 58), handles=(61,), seats=[(66, 1)], plates=(114.4, 116), sill=13, rake=2, front=[('headlight', [(28, 22), (40, 22), (40, 28), (28, 28)]), ('grille', [(-.1, 30), (27, 30), (27, 40), (-.1, 40)]), ('plastic', [(-.1, 15.6), (42, 15.6), (42, 20), (-.1, 20)])], rear=[], plate_rear=24, exhaust=False, inside=True); del S['hood']; c.merge(build(S))
    c.box('paint', (-24, 0, 69), (124, 86, 70), 5); [c.box('paint', (x, 0, 69), (3.4, 89, 72.5), 1) for x in range(-76, 33, 18)]; c.box('paint', (-98, 0, 66), (34, 88, 76), 4); c.box('gap', (-115.2, 0, 50), (1, 74, 34)); c.box('plastic', (-114, 0, 32), (8, 86, 4), 1.2); [c.box('steel', (-108, s * 46, 72), (6, 5, 60), 1.4) or c.tube('chrome', [(-94, s * 46.5, 98), (-108, s * 46.5, 60)], 1.5) or c.box('hazard', (-115.6, s * 39, 58), (.8, 6, 50), .3) or c.box('taillight', (-116, s * 39, 28), (1, 7, 4), .4) or c.box('plastic', (-120, s * 38, 20), (12, 16, 1.6), .5) for s in (-1, 1)]; c.tube('chrome', [(37, 38, 40), (37, 38, 104)], 2.6, 14); c.box('orange_glass', (74, 0, 90), (7, 7, 5), 2)

def all_models():
    for name, S, extra in (('sedan', sedan(), None), ('compact', compact(), None), ('sport', sport(), None), ('van', van(), van_details), ('police_car', police(), lambda c: (light_bar(c, -8, 63.6), [c.tube('plastic', [(93.6, s * 9, 15), (94.2, s * 9, 30)], 1.2, 8) for s in (-1, 1)], c.tube('plastic', [(90.4, -24, 18), (93.7, -18, 18), (94, -18, 27), (94, 18, 27), (93.7, 18, 18), (90.4, 24, 18)], 1.1, 8), c.tube('gloss', [(38, 41, 40), (38, 41, 44)], 1.3, 8), c.box('headlight', (40, 41, 46), (4, 5, 5), 2))), ('cab', cab(), lambda c: (c.box('gloss', (-6, 0, 62.4), (9, 26, 1.4), .6), c.box('taxi_light', (-6, 0, 65.6), (6.4, 23, 5.4), 1.6)))):
        c = build(S)
        if extra: extra(c)
        yield name, c
    c = Car(); ambulance(c); light_bar(c, 40, 92.4, 56); yield 'ambulance', c
    c = Car(); garbage(c); yield 'garbage_truck', c

if __name__ == '__main__':
    materials()
    for n, c in all_models(): save(n, c)
    for n in S_RIM: save('wheel_' + n, wheel(n, 10.5 if n == 'work' else 9.4 if n == 'sport' else 8.6))
