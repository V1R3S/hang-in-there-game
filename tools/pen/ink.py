"""The pen, second version: draws ONE object on a transparent sheet, and keeps the layers apart.

A sheet has 4 layers, each 0..1:   ink (dark lines)  soft (hatching)  paint (watercolor on paper)  all (everything, also blank paper)
They are saved as R, G, B, A of a picture. The game gives them their colors, so one drawing works with every pen.
Drawing units are pixels of the 720 x 1280 screen. y goes DOWN, like in pen.py. OUT = how much bigger the saved picture is."""
import math, random
import numpy as np
from PIL import Image, ImageDraw
OUT = 1.5            # saved at 1080 pixels screen width
SS = 3               # drawn 3 times bigger than saved
K = OUT * SS

THEMES = {1: dict(ink=(0x1B,0x1A,0x3E), soft=(0x4A,0x4A,0x78), pale=(0xC4,0xD6,0xE8), paint=(0x1B,0x1A,0x3E), paint2=(0x1B,0x1A,0x3E)),
          2: dict(ink=(0x16,0x30,0x7A), soft=(0x45,0x63,0xA8), pale=(0xB8,0xCC,0xEE), paint=(0xE5,0x38,0x3B), paint2=(0xB8,0x1E,0x28)),
          3: dict(ink=(0x3B,0x1F,0x6B), soft=(0x6E,0x55,0xA0), pale=(0xD2,0xC2,0xEC), paint=(0xF2,0xA9,0x00), paint2=(0xE8,0x59,0x0C))}
PAPER = (0xFA,0xF9,0xF6)

class Sheet:
    """x0,y0..x1,y1 is the part of the page this sheet covers. seed decides the drawing, frame only the wobble (0, 1, 2)."""
    def __init__(s, x0, y0, x1, y1, seed=1, frame=0):
        s.x0, s.y0 = math.floor(x0), math.floor(y0)
        s.w, s.h = math.ceil((x1 - s.x0) * OUT), math.ceil((y1 - s.y0) * OUT)
        s.W, s.H = s.w * SS, s.h * SS
        s.r = random.Random(seed); s.j = random.Random(f'{seed}/{frame}'); s.n = np.random.default_rng(abs(hash_(seed)))
        z = lambda: np.zeros((s.H, s.W), 'f4')
        s.ink, s.soft, s.pap, s.pnt = z(), z(), z(), z()          # pnt = painted paper, pap = blank paper
    # ---- layers
    def layer(s): return Image.new('L', (s.W, s.H), 0)
    def P(s, x, y): return ((x - s.x0) * K, (y - s.y0) * K)
    def put(s, mask, to='ink', a=1.0, clip=None):
        m = np.asarray(mask, 'f4') / 255 * a
        if clip is not None: m = m * (np.asarray(clip, 'f4') / 255 if isinstance(clip, Image.Image) else clip)
        k = 1 - m
        for n in ('ink', 'soft', 'pap', 'pnt'): setattr(s, n, getattr(s, n) * k + (m if n == to else 0))
    def paint(s, d):
        """watercolor d (0..1): colors the paper, and the empty page where there is no paper"""
        free = np.clip(1 - s.ink - s.soft - s.pap - s.pnt, 0, 1)
        move = s.pap * d; s.pap -= move; s.pnt += move + free * d
    def poly(s, pts):
        m = s.layer(); ImageDraw.Draw(m).polygon([s.P(*p) for p in pts], fill=255); return m
    def paper(s, pts): s.put(s.poly(pts), 'pap')
    # ---- one human line. The path comes from r (always the same), the shake from j (different in every frame)
    def line(s, d, x0, y0, x1, y1, w=2.0, wob=.7, a=255, over=0, even=False, jit=.35):
        L = math.hypot(x1 - x0, y1 - y0)
        if L < .4: return
        ux, uy = (x1 - x0) / L, (y1 - y0) / L
        x0 -= ux * over; y0 -= uy * over; x1 += ux * over; y1 += uy * over; L += 2 * over
        r, j = s.r, s.j
        p1, p2, f, bend = r.uniform(0, 6), r.uniform(0, 6), r.uniform(.012, .03), r.uniform(-1, 1) * min(1.6, L * .006)
        q1, q2 = j.uniform(0, 6), j.uniform(-jit, jit)
        n = max(2, int(L / 4)); prev = None
        for i in range(n + 1):
            t = i / n
            o = wob * (math.sin(p1 + L * t * f * 6) * .6 + math.sin(p2 + L * t * f * 15) * .35) + bend * math.sin(math.pi * t) + jit * math.sin(q1 + L * t * .05) + q2 * .5
            x, y = s.P(x0 + (x1 - x0) * t - uy * o, y0 + (y1 - y0) * t + ux * o)
            if prev:
                press = 1 if even else min(1, .42 + 5 * min(t, 1 - t) * 1.6) * (.86 + .2 * math.sin(p2 + t * 9))
                q = max(1, w * press * K); d.line([prev, (x, y)], fill=a, width=int(q + .5))
                if q > 4: d.ellipse([x - q / 2, y - q / 2, x + q / 2, y + q / 2], fill=a)
            prev = (x, y)
    def strokes(s, segs, w=2.0, to='ink', a=1.0, **k):
        m = s.layer(); d = ImageDraw.Draw(m)
        for g in segs: s.line(d, *g, w, **k)
        s.put(m, to, a)
    def outline(s, pts, w=2.6, close=True, twice=True, to='ink', over=(1, 4), a=1.0, jit=.35):
        m = s.layer(); d = ImageDraw.Draw(m); n = len(pts); e = s.r.uniform
        for k in range(2 if twice else 1):
            for i in range(n if close else n - 1):
                p, q = pts[i], pts[(i + 1) % n]; o = 0 if k == 0 else 1.2
                s.line(d, p[0] + e(-o, o), p[1] + e(-o, o), q[0] + e(-o, o), q[1] + e(-o, o), w if k == 0 else w * .42, .5, 255 if k == 0 else 200, over=e(*over), jit=jit)
        s.put(m, to, a)
    # ---- hatching. dark = function(x, y) 0..1 that says how likely a stroke is there (None = everywhere)
    def hatch(s, pts, ang=62, gap=4.2, w=1.0, a=.8, to='soft', length=(18, 90), passes=2, dark=None, clip=None, cross=None):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]; cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
        R = math.hypot(max(xs) - min(xs), max(ys) - min(ys)) / 2 + 5; c = s.poly(pts) if clip is None else clip; r = s.r
        for k in range(passes):
            A = math.radians(ang + (0 if k == 0 else (cross if cross is not None else r.uniform(6, 14)))); ux, uy = math.cos(A), -math.sin(A); nx, ny = -uy, ux
            m = s.layer(); d = ImageDraw.Draw(m); o = -R
            while o < R:
                t = -R + r.uniform(-30, 0)
                while t < R:
                    l = r.uniform(*length) if r.random() < .8 else r.uniform(length[0] * .5, length[0] * 1.5)   # a few very short ones
                    g = r.uniform(-1.1, 1.1); mx, my = cx + nx * o + ux * (t + l / 2), cy + ny * o + uy * (t + l / 2); p = r.random(); alpha = int(r.uniform(120, 255))
                    if dark is None or p < dark(mx, my):
                        tilt = r.uniform(-.014, .014) * l
                        s.line(d, cx + nx * (o + g) + ux * t, cy + ny * (o + g) + uy * t, cx + nx * (o + g + tilt) + ux * (t + l), cy + ny * (o + g + tilt) + uy * (t + l), w * r.uniform(.7, 1.25), .35, alpha, jit=.22)
                    t += l * r.uniform(.72, 1.05)
                o += gap * r.uniform(.55, 1.45) * (1 if k == 0 else 1.6)
            s.put(m, to, a * (1 if k == 0 else .8), c)
    # ---- noise and watercolor
    def noise(s, cell, seed=None):
        n = s.n if seed is None else np.random.default_rng(seed); c = cell * OUT; q = 2
        g = n.random((int(s.h / q / (c / q)) + 3, int(s.w / q / (c / q)) + 3)).astype('f4')
        im = Image.fromarray((g * 255).astype('u1')).resize((int(g.shape[1] * c / q) + 1, int(g.shape[0] * c / q) + 1), Image.BICUBIC).crop((0, 0, math.ceil(s.w / q), math.ceil(s.h / q)))
        return np.asarray(im.resize((s.W, s.H), Image.BILINEAR), 'f4') / 255
    def wash_mask(s, blobs, a=.75, rough=.55, rim=.4, grain=.12):
        """blobs: (x, y, rx, ry). Uneven inside, darker rim, rough edge."""
        y, x = np.mgrid[0:s.H, 0:s.W].astype('f4'); x = x / K + s.x0; y = y / K + s.y0
        f = np.full((s.H, s.W), -9, 'f4')
        for bx, by, rx, ry in blobs: f = np.maximum(f, 1 - np.sqrt(((x - bx) / rx) ** 2 + ((y - by) / ry) ** 2))
        size = max(8, min(min(b[2], b[3]) for b in blobs))
        f += rough * (s.noise(size * .9) * .5 + s.noise(size * .35) * .32 + s.noise(max(2.5, size * .12)) * .18 - .5)
        body = np.clip(f * 16, 0, 1); edge = np.clip(1 - np.abs(f - .05) * 20, 0, 1) * body
        return np.clip(body * (.5 + .5 * s.noise(size * 1.2) + grain * (s.noise(2.2) - .5)) * a + edge * rim, 0, 1)
    def wash(s, blobs, a=.75, rough=.55, rim=.4, clip=None):
        d = s.wash_mask(blobs, a, rough, rim)
        if clip is not None: d = d * (np.asarray(clip, 'f4') / 255 if isinstance(clip, Image.Image) else clip)
        s.paint(d)
    # ---- result
    def weights(s):
        def small(a): return np.asarray(Image.fromarray(a).resize((s.w, s.h), Image.BOX), 'f4')
        i, g, p, b = small(s.ink), small(s.soft), small(s.pnt), small(s.pap)
        return np.clip(np.dstack([i, g, p, i + g + p + b]), 0, 1)
    def image(s): return Image.fromarray((s.weights() * 255 + .5).astype('u1'), 'RGBA')

def hash_(x):
    h = 2166136261
    for ch in str(x): h = ((h ^ ord(ch)) * 16777619) & 0x7fffffff
    return h

def colour(weights, theme=1, paint=None, ink=None):
    """What the shader in the game does: 4 layers -> premultiplied RGB + alpha"""
    t = THEMES[theme] if isinstance(theme, int) else theme; c = lambda v: np.array(v, 'f4') / 255
    R, G, B, A = [weights[..., i:i + 1] for i in range(4)]
    rest = np.clip(A - R - G - B, 0, 1)
    return R * c(ink or t['ink']) + G * c(ink and tuple((v + 110) // 2 for v in ink) or t['soft']) + B * c(paint or t['paint']) * c(PAPER) + rest * c(PAPER), A

def compose(size, items, theme=1, page=None):
    """Preview: put sheets on a page. items = [(sheet, dx, dy, options)] in screen pixels; result at OUT scale"""
    W, H = int(size[0] * OUT), int(size[1] * OUT)
    im = np.ones((H, W, 3), 'f4') * np.array(PAPER, 'f4') / 255 if page is None else page.copy()
    for it in items:
        s, dx, dy = it[0], it[1], it[2]; o = it[3] if len(it) > 3 else {}
        rgb, a = colour(s.weights() if isinstance(s, Sheet) else s[0], o.get('theme', theme), o.get('paint'), o.get('ink'))
        ox, oy = (s.x0, s.y0) if isinstance(s, Sheet) else s[1]
        x, y = round((ox + dx) * OUT), round((oy + dy) * OUT); h, w = a.shape[:2]
        x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
        if x1 <= x0 or y1 <= y0: continue
        q = (slice(y0 - y, y1 - y), slice(x0 - x, x1 - x)); im[y0:y1, x0:x1] = im[y0:y1, x0:x1] * (1 - a[q]) + rgb[q]
    return im
def save(im, name): Image.fromarray((np.clip(im, 0, 1) * 255).astype('u1')).save(name)
