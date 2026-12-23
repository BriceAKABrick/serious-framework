"""Shelves of goods, posters and wall displays for inside the shops. Run after textures.py: python3 pictures.py"""
import random, math, json, base64, subprocess, tempfile, os
from textures import vmat, flat, OUT

PAGES = []

class Canvas:
    """Collects drawing commands. They're all drawn in one go by a headless Chrome at the end."""
    def __init__(self, w, h): self.w, self.h, self.js = w, h, []
    def put(self, code, *v): self.js.append(code % tuple(round(x, 3) if isinstance(x, float) else x for x in v))
    def set_source_rgb(self, r, g, b): self.put('c.fillStyle="rgb(%d,%d,%d)"', r * 255, g * 255, b * 255)
    def gradient(self, x0, y0, x1, y1, stops): self.js.append(f'g=c.createLinearGradient({x0},{y0},{x1},{y1});' + ''.join(f'g.addColorStop({q},"rgba({int(k * 255)},{int(k * 255)},{int(k * 255)},{a})");' for q, k, a in stops) + 'c.fillStyle=g')
    def fill(self): self.put('c.fill();c.beginPath()')
    def move_to(self, x, y): self.put('c.moveTo(%s,%s)', x, y)
    def line_to(self, x, y): self.put('c.lineTo(%s,%s)', x, y)
    def arc(self, x, y, r, a, b): self.put('c.moveTo(%s,%s);c.arc(%s,%s,%s,%s,%s)' if b == 7 else 'void(%s,%s);c.arc(%s,%s,%s,%s,%s)', x + r, y, x, y, r, a, b)

def canvas(w, h, bg):
    c = Canvas(w, h); rect(c, 0, 0, w, h, bg); return c, c

def keep(name, c, glow=0, rough=.6):
    PAGES.append((name, c.w, c.h, ';'.join(c.js))); vmat(name, 128, roughness=rough, normals=False, glow=glow, surface='wood')

def draw_all():
    d = tempfile.mkdtemp(); jobs = [dict(n=n, w=w, h=h, js=js) for n, w, h, js in PAGES]
    open(f'{d}/p.html', 'w').write('<canvas id=k></canvas><script>window.draw=(w,h,js)=>{k.width=w;k.height=h;const c=k.getContext("2d");let g;c.beginPath();new Function("c","g",js)(c,g);return k.toDataURL("image/png")}</script>')
    json.dump(jobs, open(f'{d}/jobs.json', 'w'))
    open(f'{d}/r.js', 'w').write('const {chromium}=require("playwright"),fs=require("fs");(async()=>{const b=await chromium.launch({executablePath:"/usr/bin/google-chrome"});const p=await b.newPage();await p.goto("file://"+process.argv[2]+"/p.html");for(const j of JSON.parse(fs.readFileSync(process.argv[2]+"/jobs.json")))fs.writeFileSync(process.argv[3]+"/"+j.n+".png",Buffer.from((await p.evaluate(([w,h,s])=>draw(w,h,s),[j.w,j.h,j.js])).split(",")[1],"base64"));await b.close()})()')
    subprocess.run(['node', f'{d}/r.js', d, os.path.abspath(OUT)], check=True, env=dict(os.environ, NODE_PATH=subprocess.check_output(['npm', 'root', '-g'], text=True).strip()))

def rect(c, x, y, w, h, col, r=0):
    c.set_source_rgb(*col); c.put('c.beginPath();c.roundRect(%s,%s,%s,%s,%s)', x, y, w, h, r); c.fill()

def text(c, t, x, y, size, col, bold=True, mid=True):
    c.set_source_rgb(*col); c.put('c.font="%d %dpx Montserrat";c.textAlign="%s";c.fillText(%s,%s,%s)', 700 if bold else 500, size, 'center' if mid else 'left', json.dumps(t), x, y)

def dim(c, k): return tuple(min(1, v * k) for v in c)
PACKS = [(.72, .2, .16), (.16, .36, .58), (.86, .66, .2), (.2, .46, .3), (.84, .82, .76), (.5, .24, .42), (.88, .44, .18), (.22, .23, .27), (.42, .62, .7)]

def goods(i, kind):
    """One shelf, front on. 1024 x 256 stands for a board 128 wide and 32 high."""
    r = random.Random(40 + i); W, H = 1024, 256; s, c = canvas(W, H, (.07, .065, .06)); 
    x = 6
    while x < W - 40:
        col = r.choice(PACKS); n = r.randint(2, 5)
        k = r.choice(kind); w = dict(box=r.randint(56, 92), can=40, bottle=36, bag=78, tin=72, jar=50)[k]; h = dict(box=r.randint(130, 200), can=92, bottle=186, bag=136, tin=96, jar=112)[k]
        for _ in range(n):
            if x + w > W - 6: x = W; break
            y = H - h - 4; back = dim(col, .55); rect(c, x + 5, y - 10, w - 8, h, back, 4)
            if k in ('box', 'bag'):
                rect(c, x, y, w - 3, h, col, 9 if k == 'bag' else 2); rect(c, x + 6, y + h * .16, w - 15, h * .26, dim(col, 1.5) if sum(col) < 1.6 else dim(col, .45), 3)
                c.set_source_rgb(*dim(col, 1.7)); c.arc(x + w / 2, y + h * .68, w * .24, 0, 7); c.fill(); rect(c, x, y + h * .9, w - 3, h * .1, dim(col, .7))
            elif k == 'bottle':
                rect(c, x + w * .33, y, w * .3, h * .3, dim(col, .8), 3); rect(c, x + w * .3, y - 6, w * .36, 14, (.8, .8, .78), 2); rect(c, x, y + h * .24, w - 3, h * .76, col, 11); rect(c, x + 1, y + h * .46, w - 5, h * .28, (.88, .86, .8)); rect(c, x + 5, y + h * .54, w - 13, h * .08, dim(col, .7))
            else:
                rect(c, x, y, w - 3, h, (.62, .63, .64), 5); rect(c, x, y + h * .1, w - 3, h * .8, col, 2); rect(c, x + 5, y + h * .3, w - 13, h * .24, (.9, .88, .82), 2)
                if k == 'jar': rect(c, x + 2, y - 8, w - 7, 18, dim(col, .5), 3)
            c.gradient(x, 0, x + w, 0, [(0, 0, .3), (.3, 0, 0), (.75, 0, 0), (1, 0, .42)]); c.put('c.rect(%s,%s,%s,%s)', x, y - 8, w - 3, h + 8); c.fill(); x += w + 1
        x += r.randint(4, 14)
    c.gradient(0, 0, 0, 70, [(0, 0, .65), (1, 0, 0)]); c.put('c.rect(0,0,%s,70)', W); c.fill(); rect(c, 0, H - 5, W, 5, (.1, .1, .1)); keep(f'goods_{i}', s, .12)

def books():
    r = random.Random(5); W, H = 1024, 256; s, c = canvas(W, H, (.06, .05, .045)); x = 4
    while x < W - 14:
        w = r.randint(16, 40); h = r.randint(150, 226)
        if r.random() < .06: x += 50; continue
        col = dim(r.choice(PACKS), r.uniform(.5, .85)); rect(c, x, H - h, w - 2, h, col, 2); rect(c, x + 2, H - h * .86, w - 6, 5, (.76, .64, .36)); rect(c, x + 2, H - h * .24, w - 6, 5, (.76, .64, .36)); rect(c, x + w - 6, H - h, 4, h, dim(col, .6)); x += w
    keep('goods_books', s, .05)

def tools():
    W, H = 1024, 512; s, c = canvas(W, H, (.52, .4, .27)); c.set_source_rgb(.36, .27, .18)
    for y in range(12, H, 24):
        for x in range(12, W, 24): c.arc(x, y, 3, 0, 7); c.fill()
    st, wo, rd, yl = (.66, .68, .7), (.42, .25, .13), (.66, .15, .1), (.86, .62, .14)
    def at(x, y, a, f): c.put('c.save();c.shadowColor="rgba(0,0,0,.4)";c.shadowBlur=5;c.shadowOffsetX=6;c.shadowOffsetY=8;c.translate(%s,%s);c.rotate(%s)', x, y, a); f(); c.put('c.restore()')
    def hammer(): rect(c, -8, -20, 16, 170, wo, 6); rect(c, -44, -44, 84, 30, st, 5)
    def spanner():
        rect(c, -9, -60, 18, 170, st, 5); c.set_source_rgb(*st); c.arc(0, -70, 27, -1.05, 4.2); c.line_to(0, -72); c.fill(); c.arc(0, 118, 22, 0, 7); c.fill(); rect(c, -8, 110, 16, 16, (.3, .23, .15))
    def saw(): rect(c, -120, 0, 90, 62, wo, 20); rect(c, -96, 18, 44, 24, (.3, .22, .15), 10); c.set_source_rgb(*st); c.move_to(-34, 2); c.line_to(150, 26); c.line_to(150, 48); c.line_to(-34, 60); c.fill()
    def driver(k): return lambda: (rect(c, -12, -60, 24, 74, k, 9), rect(c, -4, 14, 8, 84, st, 2))
    def drill(): rect(c, -80, -40, 130, 58, yl, 14); rect(c, 50, -28, 34, 34, (.15, .15, .16), 4); rect(c, 84, -15, 52, 7, st); rect(c, -62, 10, 42, 84, yl, 8); rect(c, -76, 84, 70, 34, (.13, .13, .14), 5)
    def axe(): rect(c, -8, -90, 16, 250, rd, 5); c.set_source_rgb(*st); c.move_to(-8, -92); c.line_to(54, -108); c.line_to(62, -34); c.line_to(-8, -52); c.fill()
    at(80, 90, 0, hammer); at(180, 90, 0, hammer); at(290, 100, 0, spanner); at(362, 96, 0, spanner); at(560, 60, 0, saw); at(560, 170, 0, saw)
    for k, q in enumerate([rd, yl, (.16, .34, .6), rd, yl]): at(470 + k * 48, 340, 0, driver(q))
    at(850, 90, 0, drill); at(850, 300, 0, drill); at(80, 390, 0, axe); at(200, 390, 0, axe); at(330, 360, 0, spanner); keep('wall_tools', s, .1)

def guns():
    W, H = 1024, 512; s, c = canvas(W, H, (.17, .14, .11)); c.set_source_rgb(.12, .1, .08)
    for y in range(0, H, 32): c.put('c.rect(0,%s,%s,4)', y, W); c.fill()
    dk, mt, wo = (.06, .062, .068), (.3, .31, .33), (.4, .22, .11)
    for y, k in ((80, 0), (190, 1), (300, 0)):
        for x in (70, 560):
            stock = wo if k == 0 else dk; c.set_source_rgb(*stock); c.move_to(x, y - 6); c.line_to(x + 96, y - 14); c.line_to(x + 150, y + 6); c.line_to(x + 134, y + 26); c.line_to(x + 90, y + 14); c.line_to(x, y + 46); c.fill()
            rect(c, x + 118, y - 18, 120, 28, mt, 4); rect(c, x + 236, y - 10, 170, 9, dk); rect(c, x + 236, y - 1, 110, 13, stock, 5); rect(c, x + 150, y - 34, 74, 11, dk, 4) if k else None; rect(c, x + 176, y + 10, 26, 48 if k else 12, dk, 3)
            for q in (30, 330): rect(c, x + q, y + 14, 8, 26, (.55, .45, .25))
    for i in range(7):
        x = 60 + i * 134; y = 420; rect(c, x, y, 84, 20, mt if i % 2 else dk, 3); c.set_source_rgb(*dk); c.move_to(x + 4, y + 18); c.line_to(x + 32, y + 18); c.line_to(x + 24, y + 62); c.line_to(x - 6, y + 62); c.fill()
    keep('wall_guns', s, .1)

def posters():
    def base(i, bg): return canvas(384, 512, bg)
    s, c = base(0, (.9, .87, .78)); text(c, 'KNOW', 192, 110, 84, (.13, .22, .4)); text(c, 'YOUR RIGHTS', 192, 160, 42, (.13, .22, .4)); rect(c, 60, 200, 264, 6, (.7, .2, .16))
    for k in range(6): rect(c, 60, 236 + k * 34, 264 - (k * 37) % 90, 12, (.42, .44, .48))
    keep('poster_0', s)
    s, c = base(1, (.1, .3, .36)); c.set_source_rgb(.93, .78, .42); c.arc(192, 200, 104, 0, 7); c.fill(); c.set_source_rgb(.08, .2, .24); c.move_to(0, 330)
    for x, y in ((60, 240), (110, 290), (180, 180), (250, 300), (300, 250), (384, 330), (384, 512), (0, 512)): c.line_to(x, y)
    c.fill(); text(c, 'HARLOW', 192, 420, 66, (.95, .9, .8)); text(c, 'A CITY WORTH LIVING IN', 192, 462, 22, (.95, .9, .8)); keep('poster_1', s)
    s, c = base(2, (.93, .93, .91)); rect(c, 0, 0, 384, 130, (.72, .16, .15)); text(c, 'WASH YOUR', 192, 60, 46, (1, 1, 1)); text(c, 'HANDS', 192, 108, 46, (1, 1, 1))
    for k in range(4): c.set_source_rgb(.3, .55, .7); c.arc(86, 188 + k * 82, 28, 0, 7); c.fill(); text(c, str(k + 1), 86, 200 + k * 82, 32, (1, 1, 1)); rect(c, 140, 170 + k * 82, 190, 13, (.4, .42, .45)); rect(c, 140, 194 + k * 82, 130, 11, (.65, .67, .7))
    keep('poster_2', s)
    s, c = canvas(1024, 512, (.1, .11, .11)); text(c, 'TODAY', 250, 80, 52, (.95, .82, .55)); text(c, 'DRINKS', 770, 80, 52, (.95, .82, .55)); rect(c, 508, 40, 5, 430, (.6, .5, .3))
    for k, (a, b) in enumerate((('Full breakfast', '12'), ('Pancake stack', '9'), ('Burger and fries', '11'), ('Soup of the day', '7'), ('Apple pie', '5'))): text(c, a, 50, 150 + k * 68, 36, (.9, .9, .86), bold=False, mid=False); text(c, b, 460, 150 + k * 68, 36, (.95, .82, .55))
    for k, (a, b) in enumerate((('House coffee', '3'), ('Tea', '2'), ('Milkshake', '6'), ('Cola', '3'), ('Orange juice', '4'))): text(c, a, 560, 150 + k * 68, 36, (.9, .9, .86), bold=False, mid=False); text(c, b, 970, 150 + k * 68, 36, (.95, .82, .55))
    keep('menu', s, .8)
    # The city, drawn from its real layout: 1024 x 700 for 8400 x 5740 units
    s, c = canvas(1024, 700, (.72, .78, .62)); X = lambda v: 512 + v * .122; Y = lambda v: 350 - v * .122
    def R(x0, y0, x1, y1, col): rect(c, X(x0), Y(y1), (x1 - x0) * .122, (y1 - y0) * .122, col)
    road = (.97, .96, .92); R(-4000, -2800, 4000, 2800, road)
    for a in (-1, 1):
        for b in (-1, 1): R(*sorted((a * 200, a * 3600))[:1], *sorted((b * 200, b * 2400))[:1], *sorted((a * 200, a * 3600))[1:], *sorted((b * 200, b * 2400))[1:], (.86, .85, .8))
    R(-3500, -2300, -300, -1160, (.55, .7, .45)); b = (.62, .6, .58)
    for n, x0, y0, x1, y1, col in (('HOSPITAL', -3450, 350, -2550, 1050, (.8, .4, .38)), ('CITY HALL', -2310, 350, -1490, 1010, (.74, .62, .4)), ('BANK', -1220, 350, -580, 930, (.4, .62, .52)), ('POLICE', 420, 350, 1380, 1170, (.38, .5, .72)), ('STORE', 1640, 350, 2260, 890, b), ('HARDWARE', 2560, 350, 3240, 890, b), ('COURIER', -3330, -930, -2570, -350, (.86, .6, .34)), ('CARS', -2300, -970, -1400, -350, b), ('MECHANIC', -1180, -970, -420, -350, b), ('GUNS', 460, -810, 980, -350, b), ('DINER', 1320, -890, 1980, -350, b), ('PARKING', 2440, -970, 3260, -350, (.38, .5, .72))): R(x0, y0, x1, y1, col); text(c, n, X((x0 + x1) / 2), Y((y0 + y1) / 2) + 4, 11, (.1, .1, .12))
    for k, x in enumerate((-3000, -2100, -1200, 1200, 2100, 3000)): R(x - 210, 1800, x + 210, 2180, (.8, .72, .56)); text(c, str(k + 1), X(x), Y(1990) + 6, 18, (.1, .1, .12))
    text(c, 'MAIN STREET', X(2600), Y(0) + 6, 16, (.3, .3, .3)); text(c, 'NORTH ROAD', X(1700), Y(2600) + 6, 16, (.3, .3, .3)); text(c, 'CITY PARK', X(-1900), Y(-1700), 22, (.16, .3, .14)); rect(c, 0, 0, 1024, 44, (.14, .2, .3)); text(c, 'HARLOW', 512, 33, 30, (1, 1, 1)); keep('citymap', s, .3)
    s, c = canvas(512, 320, (.12, .34, .3)); rect(c, 0, 160, 512, 160, (.13, .2, .36)); rect(c, 0, 146, 512, 28, (.9, .86, .74)); c.set_source_rgb(.88, .7, .32); c.arc(256, 160, 78, 0, 7); c.fill(); text(c, 'H', 256, 199, 110, (.13, .2, .36)); keep('flag', s, 0, .9)

def roofs():
    for name, col, seed in (('slate', (.27, .29, .33), 3), ('tiles', (.5, .24, .16), 4)):
        r = random.Random(seed); s, c = canvas(512, 512, dim(col, .35)); w, h = 64, 64
        for y in range(8):
            for x in range(-1, 9):
                q = r.uniform(.78, 1.18); X = x * w + (y % 2) * 32
                for ox in (0, 512) if X < 0 else (0,): rect(c, X + ox + 1.5, y * h - 2, w - 3, h - 1, dim(col, q * .75), 5 if name == 'slate' else 22); rect(c, X + ox + 3, y * h - 8, w - 6, h - 5, dim(col, q), 5 if name == 'slate' else 20)
        keep(name, s, 0, .7)

def hedge():
    r = random.Random(9); s, c = canvas(512, 512, (.07, .12, .045))
    for k in range(2600):
        x, y, a, L = r.uniform(0, 512), r.uniform(0, 512), r.uniform(0, 6.28), r.uniform(12, 21); q = .45 + .75 * k / 2600 * r.uniform(.7, 1.2); c.set_source_rgb(.19 * q, .32 * q, .12 * q)
        for ox in (-512, 0, 512):
            for oy in (-512, 0, 512):
                if -30 < x + ox < 542 and -30 < y + oy < 542: c.put('c.ellipse(%s,%s,%s,%s,%s,0,7);c.fill();c.beginPath()', x + ox, y + oy, L * .6, L * .27, a)
    keep('hedge_core', s, 0, .9)

if __name__ == '__main__':
    goods(0, ['box', 'bag', 'box']); goods(1, ['can', 'bottle', 'jar']); goods(2, ['tin', 'can', 'box']); goods(3, ['bottle', 'bottle', 'can']); books(); tools(); guns(); posters(); hedge(); roofs()
    flat('window_glass', (.035, .045, .055), .08, .3); flat('red_light', (1, .12, .08), .4, 0, 3); flat('green_light', (.15, 1, .35), .4, 0, 3); flat('gold', (.72, .56, .26), .35, .8); flat('red', (.6, .1, .08), .5); flat('blue', (.08, .2, .42), .5); flat('orange', (.8, .34, .06), .5); flat('leather', (.32, .12, .09), .5, surface='cloth'); flat('carpet', (.2, .22, .27), .98, surface='cloth'); flat('rug_red', (.4, .13, .11), .98, surface='cloth'); flat('water', (.12, .22, .24), .08, .1)
    draw_all()
