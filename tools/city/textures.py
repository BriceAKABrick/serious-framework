"""Paints the city's own textures and writes their materials. Run: python3 textures.py"""
import numpy as np, os, subprocess
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter as gf, map_coordinates

OUT = os.path.join(os.path.dirname(__file__), '../../Assets/materials/serious')
os.makedirs(OUT, exist_ok=True)
N = 1024
rng = np.random.default_rng(11)

def noise(sigma, n=N):
    """Smooth noise that tiles, from 0 to 1."""
    x = gf(rng.random((n, n)), sigma, mode='wrap')
    return (x - x.min()) / (x.max() - x.min())

def fractal(sigmas, n=N):
    x = sum(noise(s, n) * w for s, w in sigmas)
    return (x - x.min()) / (x.max() - x.min())

def rgb(base, light):
    return np.clip(np.array(base)[None, None, :] * light[..., None], 0, 1)

def mix(a, b, m):
    return a * (1 - m[..., None]) + b * m[..., None]

def save(name, a):
    Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8')).save(f'{OUT}/{name}.png', compress_level=9)

def normal(name, h, strength, size=512):
    gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); gy = np.roll(h, -1, 0) - np.roll(h, 1, 0)
    v = np.dstack([-gx * strength, gy * strength, np.ones_like(h)])
    v /= np.linalg.norm(v, axis=2, keepdims=True)
    im = Image.fromarray(((v * .5 + .5) * 255).astype('uint8')).resize((size, size), Image.BOX)
    im.save(f'{OUT}/{name}_normal.png', compress_level=9)

def vmat(name, size=128, rough=None, roughness=.85, normals=True, alpha=False, glow=0, metal=0, surface='concrete', color=None):
    P = 'materials/serious/'
    feats = ''
    if glow: feats += '\tF_SELF_ILLUM 1\n'
    if alpha: feats += '\tF_RENDER_BACKFACES 1\n\tF_ALPHA_TEST 1\n'
    r = f'"{P}{name}_rough.png"' if rough else f'"[{roughness:.6f} {roughness:.6f} {roughness:.6f} 0.000000]"'
    t = f'''// Made by tools/city/textures.py

Layer0
{{
	shader "shaders/standard.shader"

{feats}
	g_flAmbientOcclusionDirectDiffuse "0.000"
	g_flAmbientOcclusionDirectSpecular "0.000"
	TextureAmbientOcclusion "materials/default/default_ao.tga"

	g_flModelTintAmount "1.000"
	g_vColorTint "[1.000000 1.000000 1.000000 0.000000]"
	TextureColor "{color or P + name + '.png'}"

	g_flFadeExponent "1.000"
	g_bFogEnabled "1"
	g_flMetalness "{metal:.3f}"

	TextureNormal {f'"{P}{name}_normal.png"' if normals else '"[0.501961 0.501961 1.000000 0.000000]"'}

	g_flRoughnessScaleFactor "1.000"
	TextureRoughness {r}
'''
    if glow:
        t += f'''
	g_flSelfIllumAlbedoFactor "1.000"
	g_flSelfIllumBrightness "{glow:.3f}"
	g_flSelfIllumScale "1.000"
	g_vSelfIllumOffset "[0.000 0.000]"
	g_vSelfIllumScrollSpeed "[0.000 0.000]"
	g_vSelfIllumTint "[1.000000 1.000000 1.000000 0.000000]"
	TextureSelfIllumMask "[1.000000 1.000000 1.000000 0.000000]"
'''
    if alpha:
        t += f'''
	g_flAlphaTestReference "0.400"
	g_flAntiAliasedEdgeStrength "1.000"
	TextureTranslucency "{P}{name}_trans.png"
'''
    t += f'''
	g_vTexCoordOffset "[0.000 0.000]"
	g_vTexCoordScale "[1.000 1.000]"
	g_vTexCoordScrollSpeed "[0.000 0.000]"

	SystemAttributes
	{{
		PhysicsSurfaceProperties "{surface}"
		WorldMappingWidth "{size}"
		WorldMappingHeight "{size}"
	}}
}}
'''
    open(f'{OUT}/{name}.vmat', 'w').write(t)

def stones(count, rmin, rmax):
    """Little pale and dark chips, for asphalt and concrete."""
    im = Image.new('L', (N, N), 128); d = ImageDraw.Draw(im)
    for _ in range(count):
        x, y = rng.integers(0, N, 2); r = rng.uniform(rmin, rmax); c = int(np.clip(rng.normal(128, 46), 20, 240))
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                if -9 < x + ox < N + 9 and -9 < y + oy < N + 9: d.ellipse([x + ox - r, y + oy - r * .8, x + ox + r, y + oy + r * .8], fill=c)
    return np.asarray(im) / 255.

def cracks(count, width):
    im = Image.new('L', (N, N), 0); d = ImageDraw.Draw(im)
    for _ in range(count):
        p = rng.uniform(0, N, 2); a = rng.uniform(0, 6.28); pts = [p.copy()]
        for _ in range(rng.integers(20, 60)):
            a += rng.normal(0, .5); p = p + 14 * np.array([np.cos(a), np.sin(a)]); pts.append(p.copy())
        for ox in (-N, 0, N):
            for oy in (-N, 0, N): d.line([(q[0] + ox, q[1] + oy) for q in pts], fill=255, width=width)
    return gf(np.asarray(im) / 255., .7, mode='wrap')

# Ground -------------------------------------------------------------------------------------------------------------
def asphalt():
    s = stones(26000, 1.2, 3.4); big = fractal([(90, 1), (30, .5)]); c = cracks(5, 2)
    light = .8 + .36 * big + (s - .5) * .75
    a = rgb((.25, .252, .258), light)
    a = mix(a, np.full_like(a, .09), c * .7)
    stain = np.clip((noise(45) - .66) * 5, 0, 1); a = mix(a, a * .86, stain)
    save('asphalt', a); normal('asphalt', gf(s, .8, mode='wrap') - c * .8, 2.4); vmat('asphalt', 256, roughness=.88)

def paving():
    yy, xx = np.mgrid[0:N, 0:N]; h = np.zeros((N, N)); light = np.zeros((N, N)); n = 4; w = N // n
    rows = yy // w; sx = (xx + (rows % 2) * w // 2) % N; cols = sx // w
    tone = rng.uniform(.86, 1.1, (n, n))[rows, cols]
    ex = np.minimum(sx % w, w - 1 - sx % w); ey = np.minimum(yy % w, w - 1 - yy % w); edge = np.minimum(ex, ey)
    joint = np.clip(1 - edge / 5, 0, 1); bevel = np.clip(edge / 12, 0, 1)
    grit = stones(16000, .8, 2); big = fractal([(70, 1), (18, .5)])
    a = rgb((.5, .485, .455), tone * (.82 + .3 * big) + (grit - .5) * .3)
    a = mix(a, rgb((.17, .16, .14), .8 + .5 * noise(6)), joint)
    gum = np.zeros((N, N)); im = Image.new('L', (N, N), 0); d = ImageDraw.Draw(im)
    for _ in range(46):
        x, y = rng.integers(12, N - 12, 2); r = rng.uniform(3, 7); d.ellipse([x - r, y - r, x + r, y + r], fill=int(rng.uniform(90, 200)))
    a = mix(a, a * .5, gf(np.asarray(im) / 255., 1.2)); c = cracks(3, 2); a = mix(a, a * .35, c)
    save('paving', a); normal('paving', bevel * 1.4 + gf(grit, 1, mode='wrap') * .25 - c * .5, 2.6); vmat('paving', 192, roughness=.82)

def grass():
    im = Image.new('RGB', (N, N), (46, 62, 24)); d = ImageDraw.Draw(im); big = fractal([(110, 1), (36, .6)])
    dry = np.clip((noise(60) - .55) * 3, 0, 1)
    for i in range(62000):
        x, y = rng.uniform(0, N, 2); a = rng.normal(-1.57, .75); L = rng.uniform(9, 24); k = big[int(y) % N, int(x) % N]; q = dry[int(y) % N, int(x) % N] * rng.random()
        depth = .5 + .65 * i / 62000; g = np.array([66, 92, 34]) * (.72 + .5 * k) * depth * rng.uniform(.8, 1.2); g = g * (1 - q) + np.array([128, 116, 62]) * depth * q
        x2, y2 = x + L * np.cos(a), y + L * np.sin(a)
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                if -30 < x + ox < N + 30 and -30 < y + oy < N + 30: d.line([x + ox, y + oy, x2 + ox, y2 + oy], fill=tuple(int(v) for v in np.clip(g, 0, 255)), width=int(rng.integers(1, 4)))
    a = np.asarray(im) / 255.; save('grass', a); normal('grass', a.mean(2), 3.2); vmat('grass', 256, roughness=.95, surface='grass')

def dirt():
    s = stones(9000, 1.5, 6); big = fractal([(80, 1), (20, .7), (5, .3)])
    a = rgb((.34, .265, .185), .68 + .5 * big + (s - .5) * .35); save('dirt', a); normal('dirt', big * .7 + s * .4, 4); vmat('dirt', 256, roughness=.95, surface='dirt')

def paint(name, base):
    wear = fractal([(14, 1), (4, .8), (1.5, .5)]); under = rgb((.17, .172, .178), .8 + .4 * noise(2))
    m = np.clip((wear - .24) * 7, 0, 1); a = mix(under, rgb(base, .86 + .2 * noise(20)), m); save(name, a); vmat(name, 128, roughness=.7, normals=False)

# Buildings ----------------------------------------------------------------------------------------------------------
def brick(name, colors, mortar, size=128, rows=16, cols=6):
    yy, xx = np.mgrid[0:N, 0:N]; rh = N / rows; cw = N / cols; r = (yy // rh).astype(int); sx = (xx + (r % 2) * cw / 2) % N; c = (sx // cw).astype(int)
    pick = rng.integers(0, len(colors), (rows, cols)); tone = rng.uniform(.78, 1.16, (rows, cols)); base = np.array(colors)[pick][r, c] * tone[r, c][..., None]
    wob = (noise(5) - .5) * 5; ex = np.minimum(sx % cw, cw - sx % cw) + wob; ey = np.minimum(yy % rh, rh - yy % rh) + wob
    e = np.minimum(ex, ey); m = np.clip(1 - (e - 3) / 3, 0, 1); face = fractal([(3, 1), (12, .7), (1, .4)])
    a = np.clip(base * (.78 + .42 * face)[..., None], 0, 1); a = mix(a, rgb(mortar, .8 + .35 * noise(2)), m)
    grime = np.clip((fractal([(80, 1), (25, .5)]) - .5) * 1.4, 0, .45); a = mix(a, a * .55, grime)
    save(name, a); normal(name, np.clip((e - 2) / 6, 0, 1) * 1.5 + face * .4, 3); vmat(name, size, roughness=.9, surface='brick')

def stucco(name, base, size=192):
    f = fractal([(1.6, 1), (5, .8), (60, .9)]); streak = gf(rng.random((N, N)), (120, 3), mode='wrap'); streak = (streak - streak.min()) / np.ptp(streak)
    a = rgb(base, .84 + .22 * f) ; a = mix(a, a * .72, np.clip((streak - .6) * 2.2, 0, .6)); save(name, a); normal(name, f, 1.8); vmat(name, size, roughness=.9)

def window(name, frame, seed):
    """An upper floor window: sky reflected in dark glass, blinds or curtains behind, in a painted frame."""
    r = np.random.default_rng(seed); W, H = 512, 768; im = Image.new('RGB', (W, H)); p = np.zeros((H, W, 3)); y = np.linspace(0, 1, H)[:, None]; x = np.linspace(0, 1, W)[None, :]
    sky = np.clip(1.15 - y * 1.1 + .16 * np.sin(x * 5 + y * 3 + seed), 0, 1)
    p[:] = np.array([.055, .07, .09]); p += sky[..., None] * np.array([.17, .23, .3]) * .85
    kind = seed % 4
    if kind == 0:
        lim = int(H * r.uniform(.3, .7)); s = (np.arange(H) % 18 < 14)[:lim, None] * 1.; p[:lim] = p[:lim] * .5 + (np.array([.46, .44, .4]) * (.7 + .3 * s[..., None])) * .5
    elif kind == 1:
        for a, b in ((0, .27), (.73, 1)):
            m = ((x >= a) & (x <= b))[0]; f = .72 + .28 * np.sin(np.arange(W)[m] * .16); p[:, m] = p[:, m] * .4 + (np.array([.42, .32, .26]) * f[None, :, None]) * .6
    elif kind == 2: p += np.exp(-((x - .5) ** 2 * 9 + (y - .4) ** 2 * 5))[..., None] * np.array([.5, .34, .14]) * .75
    im = Image.fromarray((np.clip(p, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im); f = tuple(int(v * 255) for v in frame); sh = tuple(int(v * 140) for v in frame); t = 26
    d.rectangle([0, 0, W - 1, t], fill=f); d.rectangle([0, H - t, W - 1, H - 1], fill=f); d.rectangle([0, 0, t, H - 1], fill=f); d.rectangle([W - t, 0, W - 1, H - 1], fill=f)
    d.rectangle([0, H * .5 - 13, W, H * .5 + 13], fill=f); d.rectangle([W / 2 - 7, 0, W / 2 + 7, H * .5], fill=f)
    d.line([t, t, W - t, t], fill=sh, width=7); d.line([t, H * .5 + 14, W - t, H * .5 + 14], fill=sh, width=7); d.line([t, t, t, H - t], fill=sh, width=4)
    im.save(f'{OUT}/{name}.png'); vmat(name, 128, roughness=.16, normals=False, surface='glass')

def awning(name, a, b):
    im = Image.new('RGB', (512, 512)); d = ImageDraw.Draw(im)
    for i in range(8): d.rectangle([i * 64, 0, i * 64 + 63, 511], fill=a if i % 2 else b)
    v = np.asarray(im) / 255. * (.84 + .2 * noise(9, 512))[..., None]; save(name, v); vmat(name, 96, roughness=.9, normals=False, surface='cloth')

def door():
    W, H = 512, 1024; g = gf(rng.random((H, W)), (60, 1.2)); g = (g - g.min()) / np.ptp(g); a = np.array([.27, .115, .085])[None, None] * (.8 + .35 * g)[..., None]
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8')); d = ImageDraw.Draw(im, 'RGBA')
    for x0, y0, x1, y1 in ((70, 70, 236, 400), (276, 70, 442, 400), (70, 470, 236, 940), (276, 470, 442, 940)):
        for k in range(9): d.rectangle([x0 + k, y0 + k, x1 - k, y1 - k], outline=(0, 0, 0, 120 - k * 10))
        d.rectangle([x0 + 24, y0 + 24, x1 - 24, y1 - 24], outline=(255, 220, 190, 70), width=4); d.line([x0, y1, x1, y1], fill=(255, 220, 190, 60), width=3)
    d.ellipse([452, 500, 484, 532], fill=(214, 178, 96, 255)); d.ellipse([460, 506, 470, 516], fill=(255, 240, 200, 255)); d.rectangle([200, 425, 312, 448], fill=(190, 156, 84, 255))
    im.save(f'{OUT}/door.png'); vmat('door', 64, roughness=.45, normals=False, surface='wood')

def bark():
    x = gf(rng.random((512, 512)), (26, 3), mode='wrap') + .5 * gf(rng.random((512, 512)), (9, 2), mode='wrap'); x = (x - x.min()) / np.ptp(x)
    a = rgb((.235, .18, .135), .45 + 1. * x); save('bark', a); normal('bark', x, 7, 512); vmat('bark', 64, roughness=.95, surface='wood')

def leaves(name, tones, count, long):
    """A clump of leaves on a cut-out card."""
    S = 1024; im = Image.new('RGBA', (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for i in range(count):
        r = S * .42 * np.sqrt(rng.random()); t = rng.uniform(0, 6.28); x, y = S / 2 + r * np.cos(t), S / 2 + r * np.sin(t); a = t + rng.normal(0, 1.); L = rng.uniform(26, 50) * (long + .4); w = L / (long + 1)
        c = np.array(tones[rng.integers(len(tones))]) * (.5 + .7 * i / count) * rng.uniform(.82, 1.18); c = tuple(int(v) for v in np.clip(c, 0, 255)); u = np.array([np.cos(a), np.sin(a)]); v = np.array([-u[1], u[0]]); p = np.array([x, y])
        pts = [p, p + u * L * .35 + v * w * .5, p + u * L * .7 + v * w * .38, p + u * L, p + u * L * .7 - v * w * .38, p + u * L * .35 - v * w * .5]
        d.polygon([tuple(q) for q in pts], fill=c + (255,)); d.line([tuple(p), tuple(p + u * L)], fill=tuple(min(255, int(k * 1.25)) for k in c) + (255,), width=2)
    a = np.asarray(im).astype(float) / 255; al = a[..., 3]
    blur = np.dstack([gf(a[..., k] * al, 9) for k in range(3)]) / np.maximum(gf(al, 9), .02)[..., None]; base = np.array(tones[0]) / 255. * .7; far = gf(al, 9) < .02
    blur[far] = base; col = a[..., :3] * al[..., None] + blur * (1 - al[..., None]); save(name, col); save(name + '_trans', np.dstack([al] * 3)); vmat(name, 128, roughness=.8, normals=False, alpha=True, surface='grass')

def flat(name, color, roughness=.6, metal=0, glow=0, surface='metal'):
    vmat(name, 64, roughness=roughness, normals=False, metal=metal, glow=glow, surface=surface, color='[' + ' '.join(f'{c:.6f}' for c in color) + ' 0.000000]')

# Signs --------------------------------------------------------------------------------------------------------------
import glob
FONTS = {os.path.basename(f): f for f in glob.glob('/usr/share/fonts/**/*.[to]tf', recursive=True)}
def font(key, size, weight=None):
    f = ImageFont.truetype(next(v for k, v in FONTS.items() if k.lower().startswith(key.lower())), size)
    if weight:
        try: f.set_variation_by_axes([weight])
        except Exception:
            try: f.set_variation_by_axes([14, weight])
            except Exception: pass
    return f

def sign(name, text, key, bg, fg, sub=None, weight=None, track=0, line=None, glow=.35, w=2048, h=256, draw=None, fill=.74):
    im = Image.new('RGB', (w, h), bg); d = ImageDraw.Draw(im)
    top = h * (.62 if sub else fill); size = int(top)
    while True:
        f = font(key, size, weight); L = sum(f.getlength(c) + track for c in text) - track if track else f.getlength(text)
        if L < w * .86: break
        size = int(size * .94)
    b = f.getbbox(text); y = (h * (.42 if sub else .5)) - (b[1] + b[3]) / 2; x = (w - L) / 2
    if track:
        for c in text: d.text((x, y), c, font=f, fill=fg); x += f.getlength(c) + track
    else: d.text((x, y), text, font=f, fill=fg)
    if sub:
        g = font('DMSans[o', int(h * .16), 600); d.text((w / 2, h * .84), sub, font=g, fill=fg, anchor='mm')
    if line: d.rectangle([14, 14, w - 15, h - 15], outline=line, width=7)
    if draw: draw(d, w, h)
    a = np.asarray(im) / 255. * (.9 + .12 * gf(rng.random((h, w)), 14) / .5)[..., None]; save('sign_' + name, a); vmat('sign_' + name, 128, roughness=.5, normals=False, glow=glow, surface='metal')

def signs():
    sign('hospital', 'HARLOW GENERAL HOSPITAL', 'Montserrat[w', (238, 240, 240), (178, 34, 40), weight=600, track=8, line=(178, 34, 40))
    sign('cityhall', 'CITY HALL', 'Cardo-Bold', (70, 62, 50), (226, 206, 160), weight=700, track=40)
    sign('bank', 'MERIDIAN BANK', 'Cardo-Bold', (20, 48, 44), (222, 200, 150), weight=700, track=10)
    sign('police', 'HARLOW POLICE', 'Montserrat[w', (22, 38, 74), (240, 243, 248), weight=700, track=26)
    sign('store', '24/7 CORNER STORE', 'ArchivoBlack', (196, 58, 32), (255, 240, 212), glow=.8)
    sign('hardware', "HALE'S HARDWARE", 'Bitter[w', (206, 154, 46), (40, 30, 18), weight=800, sub='TOOLS   PAINT   KEYS CUT')
    sign('courier', 'SWIFT COURIER', 'Montserrat[w', (34, 36, 40), (240, 142, 44), weight=700, track=14, sub='PARCELS ACROSS THE CITY')
    sign('dealer', 'MARLOW MOTORS', 'Montserrat[w', (232, 234, 236), (28, 60, 108), weight=800, track=16)
    sign('mechanic', 'GEARHEAD GARAGE', 'Anton', (120, 36, 26), (244, 226, 190), track=12)
    sign('guns', 'IRONSIDE ARMS', 'Bitter[w', (36, 40, 34), (206, 190, 146), weight=800, track=12)
    sign('diner', 'The Copper Kettle', 'Lora-Italic-Variable.ttf', (44, 92, 88), (250, 226, 184), glow=1.1, sub='BREAKFAST ALL DAY', fill=.8)
    sign('parking', 'CITY PARKING', 'Montserrat[w', (30, 82, 150), (255, 255, 255), weight=700, track=20)
    for i, (a, b, c) in enumerate([('FOR RENT', (240, 236, 220), (160, 40, 30)), ('NORTH ROAD', (26, 74, 52), (245, 245, 240)), ('MAIN STREET', (26, 74, 52), (245, 245, 240)), ('ATM', (24, 92, 66), (255, 255, 255)), ('NO TRESPASSING', (240, 236, 220), (170, 36, 28)), ('EMERGENCY', (178, 34, 40), (255, 255, 255)), ('STAFF ONLY', (34, 36, 40), (240, 236, 220))]):
        sign(a.lower().replace(' ', ''), a, 'Montserrat[w', b, c, weight=600, w=1024, h=256, track=10, glow=1.0 if a in ('ATM', 'EMERGENCY') else .2)

def posters():
    for i, (big, small, bg, fg) in enumerate([('MARLOW MOTORS', 'DRIVE HOME TODAY', (28, 60, 108), (245, 245, 245)), ('KETTLE COFFEE', 'TWO STREETS AWAY', (196, 120, 62), (40, 22, 12)), ('SEEN SOMETHING?', 'CALL 911', (238, 204, 60), (26, 26, 26))]):
        w, h = 1536, 640; im = Image.new('RGB', (w, h), bg); d = ImageDraw.Draw(im); acc = tuple(int(c * .8) for c in bg)
        d.polygon([(0, h), (w * .55, 0), (w, 0), (w, h)], fill=acc); s = 230
        while font('Anton', s).getlength(big) > w * .86: s -= 4
        d.text((w * .07, h * .38), big, font=font('Anton', s), fill=fg, anchor='lm'); d.text((w * .07, h * .74), small, font=font('Montserrat[w', 80, 600), fill=fg, anchor='lm')
        save(f'billboard_{i}', np.asarray(im) / 255.); vmat(f'billboard_{i}', 128, roughness=.7, normals=False, glow=.25)

if __name__ == '__main__':
    asphalt(); paving(); grass(); dirt(); paint('paint_white', (.8, .8, .77)); paint('paint_yellow', (.78, .56, .12))
    brick('brick_red', [(.45, .19, .13), (.5, .23, .15), (.38, .155, .115), (.42, .21, .16)], (.52, .49, .44))
    brick('brick_brown', [(.33, .235, .17), (.38, .27, .19), (.28, .2, .15)], (.45, .42, .37))
    brick('brick_cream', [(.66, .58, .46), (.7, .62, .5), (.6, .52, .41)], (.5, .47, .42))
    stucco('stucco_cream', (.74, .68, .56)); stucco('stucco_grey', (.52, .54, .55)); stucco('stucco_teal', (.3, .42, .42)); stucco('stucco_ochre', (.68, .5, .28)); stucco('stucco_white', (.82, .82, .79)); stucco('limestone', (.66, .61, .52), 256)
    for i, f in enumerate([(.86, .85, .81), (.86, .85, .81), (.16, .17, .18), (.16, .17, .18)]): window(f'window_{i}', f, i)
    awning('awning_red', (150, 38, 34), (232, 222, 204)); awning('awning_green', (36, 84, 62), (232, 222, 204)); awning('awning_blue', (36, 62, 112), (232, 222, 204))
    door(); bark(); leaves('leaves_oak', [(74, 98, 34), (88, 112, 40), (60, 84, 30)], 620, 1.5); leaves('leaves_lime', [(104, 122, 42), (120, 134, 52), (88, 108, 36)], 560, 1.2); leaves('hedge', [(44, 72, 32), (54, 84, 36), (36, 62, 28)], 1500, 1.)
    flat('metal_dark', (.1, .105, .115), .45, .6); flat('metal_grey', (.46, .47, .48), .4, .7); flat('metal_green', (.07, .16, .125), .45, .2); flat('metal_white', (.78, .78, .76), .5); flat('wood_dark', (.2, .12, .075), .55, surface='wood'); flat('counter_top', (.13, .13, .135), .22); flat('lamp', (1, .86, .62), .4, 0, 5); flat('strip_light', (.94, .97, 1), .4, 0, 4); flat('cloth_blue', (.2, .3, .46), .95, surface='cloth'); flat('cloth_white', (.82, .82, .8), .95, surface='cloth'); flat('rubber', (.045, .045, .048), .9); flat('screen', (.12, .3, .5), .3, 0, 2); flat('grow_light', (1, .22, .82), .4, 0, 4); flat('sacking', (.42, .33, .2), .95, surface='cloth')
    signs(); posters()
    print(sum(os.path.getsize(os.path.join(OUT, f)) for f in os.listdir(OUT)) // 1024, 'KB')
