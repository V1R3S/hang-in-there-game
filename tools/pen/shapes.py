"""Everything the pen can draw for the game. Each function returns a Sheet. Units: screen pixels (720 x 1280), y down."""
import math
from PIL import Image, ImageDraw, ImageChops, ImageFilter
import numpy as np
from ink import Sheet, K, SS, OUT
DX, DY = 26, 20          # depth: the top face goes 26 px right and 20 px up

def lerp(a, b, t): return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)

def shade(s, pts, ang=30, gap=3.4, w=1.0, a=.75, jag=9, to='soft', seg=(24, 90)):
    """Shadow on the page: parallel strokes from edge to edge of a convex shape, with torn ends"""
    A = math.radians(ang); ux, uy = math.cos(A), -math.sin(A); nx, ny = -uy, ux; r = s.r
    m = s.layer(); d = ImageDraw.Draw(m); os = [p[0] * nx + p[1] * ny for p in pts]; o = min(os) + r.uniform(0, gap)
    while o < max(os):
        ts = []
        for i in range(len(pts)):
            p, q = pts[i], pts[(i + 1) % len(pts)]; a0, a1 = p[0] * nx + p[1] * ny - o, q[0] * nx + q[1] * ny - o
            if a0 * a1 < 0: k = a0 / (a0 - a1); X, Y = lerp(p, q, k); ts.append(X * ux + Y * uy)
        if len(ts) >= 2:
            t, e = min(ts) + r.uniform(-jag, jag * .5), max(ts) + r.uniform(-jag * .5, jag)
            while t < e:
                l = min(r.uniform(*seg), e - t)
                s.line(d, nx * o + ux * t, ny * o + uy * t, nx * o + ux * (t + l), ny * o + uy * (t + l), w * r.uniform(.7, 1.25), .4, int(r.uniform(110, 245)), jit=.2)
                t += l * r.uniform(.8, 1.04)
        o += gap * r.uniform(.5, 1.5)
    s.put(m, to, a)

def crack(s, x, y, ang, L, w=1.7, a=1.0):
    m = s.layer(); d = ImageDraw.Draw(m)
    def go(x, y, a, L, w, dep):
        for i in range(4):
            b = a + s.r.uniform(-.8, .8); l = L / 4 * s.r.uniform(.6, 1.4); X, Y = x + math.cos(b) * l, y + math.sin(b) * l
            s.line(d, x, y, X, Y, w * (1 - i / 4 * .6), .2, jit=.15)
            if dep and i in (0, 1, 2) and s.r.random() < .6: go(X, Y, a + s.r.choice((-1, 1)) * s.r.uniform(.6, 1.2), L * .42, w * .7, 0)
            x, y = X, Y
    go(x, y, ang, L, w, 1); s.put(m, 'ink', a)

def facets(s, pts, inner, gap=3.6, a=.6, w=1.4, dark=0):
    """A broken face: white, a few hatched triangles around an inner point, thin lines"""
    s.paper(pts); n = len(pts)
    for i in range(n):
        t = [inner, pts[i], pts[(i + 1) % n]]
        if (i + dark) % 2: s.hatch(t, s.r.uniform(15, 80), gap * s.r.uniform(.7, 1.2), .9, a, length=(6, 24), passes=1)
    s.outline(pts, w * 1.35, twice=False, over=(0, 1.5), jit=.2)
    for p in pts: s.outline([inner, p], w * .8, close=False, twice=False, over=(0, 1), jit=.2)

def torn(r, a, b, out, lo, hi, step=(7, 17)):
    """points from a to b with teeth that stick out in the direction "out", like the end of a quickly drawn shadow"""
    L = math.hypot(b[0] - a[0], b[1] - a[1]); P = []; t = 0
    while t < L: k = t / L; q = r.uniform(lo, hi) if len(P) % 2 else 0; P.append((a[0] + (b[0] - a[0]) * k + out[0] * q, a[1] + (b[1] - a[1]) * k + out[1] * q)); t += r.uniform(*step)
    return P + [b]

def block_shadow(w, h, seed=1):
    """shadow of a block whose front face is (0,0)-(w,h): a clear slanted shape, dark at the block, torn at the end"""
    k = min(44, 15 + h * .42); sx = k * 1.3; s = Sheet(-4, -DY, w + DX + sx + 30, h + k + 14, f'{seed}s'); r = s.r; o = (.93, -.37)
    a, b, c = (w + DX + sx, -DY + 14 + k), (w + DX + sx, h - DY + k - 2), (w + sx, h + k)
    P = [(3, h - 5), (w, h - 5), (w + DX - 3, h - DY - 6), (w + DX - 3, -DY + 14)] + torn(r, a, b, o, 5, 17) + torn(r, b, c, o, 4, 13)[1:] + [(sx + 6, h + k)]
    s.hatch(P, 27, 2.9, .85, .8, length=(20, 80), passes=2, cross=16); s.hatch(P, 63, 4.4, .8, .7, length=(12, 40), passes=1)
    k2 = .45; near = [(3, h - 5), (w, h - 5), (w + DX - 3, h - DY - 6), (w + DX - 3, -DY + 14), (w + DX + sx * k2, -DY + 14 + k * k2), (w + DX + sx * k2, h - DY + k * k2), (w + sx * k2, h + k * k2), (sx * k2 + 5, h + k * k2)]
    s.hatch(near, 38, 3.2, .9, .75, length=(8, 40), passes=1, dark=lambda x, y: .8)
    return s

def block(w, h, seed=1, frame=0, bomb=False, chips=None, dep=(DX, DY), heavy=1.0, stones=True, ground=False, cracks=None):
    """Front face (0,0)-(w,h). The top face goes back up and right. He stands in the middle of the top face."""
    dx, dy = dep; s = Sheet(-8, -dy - 8, w + dx + 8, h + (40 if stones else 8), seed, frame); r = s.r; e = r.uniform
    # which corners are broken
    pick = chips if chips is not None else r.sample(['front', 'left', 'notch', 'bottom', 'far'], k=r.choice((1, 2, 2, 3)) if w > 70 else r.choice((1, 1, 2)))
    k = lambda lo, hi: min(e(lo, hi), h * .55, w * .3)
    FL, FR, BR, BL = (0, 0), (w, 0), (w, h), (0, h); TL, TR, SR = (dx, -dy), (w + dx, -dy), (w + dx, h - dy)
    front, top, side = [FL, FR, BR, BL], [FL, TL, TR, FR], [FR, TR, SR, BR]; later = []
    if 'left' in pick:
        c = k(18, 32); A, C, B = (0, c), (dx * .62, -dy * .62), (c * 1.1, 0); front = [A, (c * .45, c * .55), B, FR, BR, BL]; top = [C, TL, TR, FR, B]
        later.append(([A, C, B, (c * .5, c * .8)], (c * .42, c * .12)))
    if 'front' in pick:
        c = k(22, 40); later.append(([(w - c, 0), (w + dx * .5, -dy * .5), (w, c * 1.05), (w - c * .35, c * .5)], (w - c * .18, c * .12)))
    if 'notch' in pick and w > 90:
        u, c = e(w * .2, w * .65), k(13, 25); later.append(([(u, 0), (u + c * 1.1, 0), (u + c * .5, c)], (u + c * .55, c * .35)))
    if 'bottom' in pick and h > 34:
        c = k(14, 26); front = [p for p in front if p != BL] + [(c * 1.2, h), (c * .55, h - c * .3), (0, h - c)]
        later.append(([(0, h - c), (c * .7, h - c * 1.25), (c * 1.5, h - c * .35), (c * 1.2, h), (c * .55, h - c * .3)], (c * .75, h - c * .7)))
    if 'far' in pick:
        c = k(10, 18); f1, f2 = (w + dx - c, -dy), (w + dx, -dy + c); top = top[:top.index(TR)] + [f1, f2] + top[top.index(TR) + 1:]; side = [FR, f2, SR, BR]
    hang = []
    if stones and not ground and w >= 120 and h < 90 and r.random() < .72:
        x = e(w * .06, w * .3); n = r.choice((2, 3, 3, 4)); q = max(26, (w * e(.5, .8)) / n)
        for i in range(n):
            ww, hh = q * e(.8, 1.15), e(9, 24) * (1.25 if 0 < i < n - 1 else .8); x1 = min(w - 6, x + ww)
            if x1 - x > 14: hang.append((x, x1, hh))
            x = x1
    for x0, x1, hh in hang:
        F = [(x0, h - 3), (x1, h - 3), (x1 - e(0, 5), h + hh), (x0 + e(0, 6), h + hh * e(.75, 1))]; R = [(x1, h - 3), (x1 + dx * .5, h - dy * .5 - 2), (x1 + dx * .45 - 3, h + hh - dy * .45), (x1 - 2, h + hh)]
        s.paper(R); s.paper(F); s.hatch(R, 64, 1.9, .9, .9, 'ink', (6, 20), 1); s.hatch(F, 63, 2.3, .85, .9, length=(6, 24), passes=2, cross=-15); s.hatch(F, 35, 3.2, .8, .7, 'ink', (6, 18), 1)
        s.outline(R, 1.9, twice=False, over=(0, 1)); s.outline(F, 2.3, over=(0, 1.5))
    for f in (front, side, top): s.paper(f)
    if bomb:
        m = Image.new('L', (s.W, s.H), 0)
        for f in (front, side, top): m = ImageChops.lighter(m, s.poly(f))
        s.wash([(w * .3, h * .45, w * .5, h * 1.0), (w * .75, h * .4, w * .5, h * 1.0), (w * .5, -dy * .3, w * .75, h * .8)], .8, .5, .5, m)
    # hatching: a light layer everywhere, a dark one where faces meet and near the floor
    low = lambda x, y: .18 + .95 * max(0, y / h - .35) + .7 * max(0, 1 - (w - x) / 26) + .35 * max(0, 1 - x / 16)
    if ground: low = lambda x, y: .75 * max(0, 1 - y / 46) + .35 * (math.sin(x * .021 + r_off) * .5 + .5) * max(0, 1 - y / 150)
    r_off = r.uniform(0, 6)
    s.hatch(front, 63, 3.0, .78, .82, length=(12, 64), cross=-13, passes=2 if not ground else 1, dark=(lambda x, y: .93) if not ground else (lambda x, y: max(.05, .9 - 1.5 * y / h + .28 * math.sin(x * .013 + y * .02 + r_off))))
    s.hatch(front, 48, 2.5, .85, .85, length=(8, 40), passes=1, dark=low); s.hatch(front, 72, 3.4, .85, .8, length=(8, 30), passes=1, dark=lambda x, y: low(x, y) - .45)
    s.hatch(side, 64, 2.1, .9, .85, 'ink', (10, 44), 1, dark=lambda x, y: .85)
    s.hatch(side, 42, 2.5, .85, .9, 'soft', (8, 34), 2, cross=30)
    # loose marks: ticks that hang from the edges, short strokes on the bright top
    seg = []
    for i in range(int(w / 20)): x = e(5, w - 5); seg.append((x, h, x + e(-1, 1), h - e(6, min(22, h * .5))))
    for i in range(int(w / 34)): x = e(8, w - 8); seg.append((x, 0, x + e(-1, 1), e(5, min(16, h * .4))))
    s.strokes(seg, 1.25, a=.85, wob=.3)
    seg = []
    for i in range(int(w / 26) + 1):
        x, q = e(6, w - 4), e(.15, .8); seg.append((x + dx * q, -dy * q, x + dx * q + e(8, 30), -dy * q))
    for i in range(int(w / 22) + 1): x, q = e(4, w - 6), e(.2, .5); seg.append((x, -1, x + dx * q, -dy * q)) if i % 2 else seg.append((x + dx, -dy, x + dx * (1 - q), -dy * (1 - q)))
    s.strokes(seg, .95, a=.7, wob=.3)
    # outlines: the shape around everything is the boldest line on the page
    s.outline(top, 2.7 * heavy, over=(0, 2)); s.outline(side, 3.0 * heavy, over=(0, 2)); s.outline(front, 3.9 * heavy, over=(.5, 3))
    for f, c in later: facets(s, f, c)
    n = cracks if cracks is not None else (1 if w < 90 else r.choice((1, 2, 2)))
    for i in range(n): crack(s, e(w * .2, w * .85), 0 if i % 2 == 0 else h, 1.35 if i % 2 == 0 else -1.5, e(18, min(44, h * .8)))
    if stones and 'bottom' in pick or (stones and r.random() < .4):
        for i in range(r.choice((1, 2, 3))):
            X, Y, z = e(4, w * .5), h + e(9, 20) + (12 if hang else 0), e(3, 6.5); P = [(X + math.cos(b) * z, Y + math.sin(b) * z * .8) for b in (e(0, .8), e(1.4, 2.2), e(2.9, 3.7), e(4.4, 5.2))]
            s.paper(P); s.hatch(P, 60, 2.6, .9, .9, length=(4, 9), passes=1); s.outline(P, 1.5, twice=False, over=(0, 1), jit=.2)
    return s

def fuse_top(seed=1, frame=0):
    """the little fuse on a bomb, (0,0) = where it leaves the block"""
    s = Sheet(-14, -44, 34, 8, seed, frame); s.outline([(0, 2), (3, -12), (15, -16), (17, -30)], 3.6, close=False, twice=False, over=(0, 1)); return s

def spark(seed=1, frame=0, R=15, n=9):
    s = Sheet(-R - 6, -R - 6, R + 6, R + 6, f'{seed}{frame}', frame); seg = []
    for i in range(n): a = i / n * 6.283 + s.r.uniform(-.2, .2); q = s.r.uniform(.8, 1.15) * R; seg.append((math.cos(a) * R * .38, math.sin(a) * R * .38, math.cos(a) * q, math.sin(a) * q))
    s.strokes(seg, 2.6, wob=.2); return s

def wall(h, left=True, seed=1, frame=0, W=40):
    """a piece of the outer wall, y 0..h. left: x 0..W with the edge at W; right: x 0..W with the edge at 0"""
    s = Sheet(-2 if left else -12, -3, W + (22 if left else 2), h + 3, seed, frame); r = s.r; e = r.uniform; E = W if left else 0; sg = -1 if left else 1
    s.paper([(-9, -9), (W + 9, -9), (W + 9, h + 9), (-9, h + 9)] if False else [(0 if left else 0, -4), (W, -4), (W, h + 4), (0, h + 4)])
    F = [(-10, -12), (W, -12), (W, h + 12), (-10, h + 12)] if left else [(0, -12), (W + 10, -12), (W + 10, h + 12), (0, h + 12)]
    ys = [0]; y = e(70, 130)
    while y < h - 50: ys.append(y); y += e(80, 150)
    ys.append(h)
    s.hatch(F, 63, 3.4, .8, .8, length=(18, 90), passes=2, cross=-14, dark=lambda x, y: .88)
    s.hatch(F, 50, 2.8, .85, .85, length=(10, 40), passes=1, dark=lambda x, y: .75 * max(0, 1 - abs(x - E) / 20) + .5 * max(0, 1 - min(abs(y - q) for q in ys) / 24))
    if left: shade(s, [(W, -12), (W + 13, -12), (W + 13, h + 12), (W, h + 12)], 30, 4.0, .95, .62, 4)
    else: s.hatch([(0, -12), (15, -12), (15, h + 12), (0, h + 12)], 63, 2.7, 1.1, .85, 'ink', (14, 50), 1)
    for a, b in zip(ys, ys[1:]):                                   # stones that stick out of the wall, and dark holes
        for i in range(r.choice((0, 1, 1, 2))):
            ww, hh = e(12, 22), e(16, 46); x0 = e(3, W - ww - 9); y0 = e(a + 12, max(a + 13, b - hh - 10)); d = 6
            if r.random() < .6:
                P = [(x0, y0), (x0 + ww, y0), (x0 + ww, y0 + hh), (x0, y0 + hh)]; T = [(x0, y0), (x0 + d, y0 - d * .8), (x0 + ww + d, y0 - d * .8), (x0 + ww, y0)]; Q = [(x0 + ww, y0), (x0 + ww + d, y0 - d * .8), (x0 + ww + d, y0 + hh - d * .8), (x0 + ww, y0 + hh)]
                shade(s, [(x0 + 4, y0 + hh), (x0 + ww + d, y0 + hh - 4), (x0 + ww + d + 7, y0 + hh + 9), (x0 + 11, y0 + hh + 11)], 30, 1.9, .9, .9, 2)
                for g in (P, T, Q): s.paper(g)
                s.hatch(P, 63, 3.4, .8, .8, length=(8, 26), passes=2); s.hatch(Q, 64, 1.7, .95, .95, 'ink', (6, 20), 1); s.outline(T, 1.5, twice=False, over=(0, 1)); s.outline(Q, 1.5, twice=False, over=(0, 1)); s.outline(P, 2.0, over=(0, 1.5))
            else:
                P = [(x0, y0), (x0 + ww * .8, y0 + 2), (x0 + ww * .75, y0 + hh * .7), (x0 + 1, y0 + hh * .65)]; s.hatch(P, 60, 1.8, 1.0, .95, 'ink', (8, 24), 2); s.outline(P, 1.8, twice=False, over=(0, 1.5))
    for a, b in zip(ys, ys[1:]):
        o = e(-1.2, 1.2); s.outline([(E + o * .5, a - 3), (E + e(-.7, .7), b + 3)], 3.9, close=False)
    for y in ys[1:-1]:
        q = e(W * .55, W * 1.2); s.outline([(E, y), (E + sg * q, y + e(-3, 3))], 2.1, close=False, twice=False)
        if r.random() < .6:
            c = e(10, 20); P = [(E, y - c * .7), (E, y + c * .4), (E + sg * c * .9, y)]; facets(s, P, (E + sg * c * .3, y - c * .1))
    for i in range(int(h / 110)): crack(s, E, e(16, h - 16), math.pi if left else 0, e(16, 32), 1.4)
    s.strokes([(E, y0, E + sg * e(5, 16), y0 + e(-2, 2)) for y0 in [e(4, h - 4) for i in range(int(h / 26))]], 1.2, a=.8, wob=.3)
    return s

def spike_row(w, seed=1, frame=0, hgt=(44, 62)):
    """spikes on a surface that is w wide, base at y = 0. The darkest thing on the page."""
    s = Sheet(-6, -72, w + 6, 10, seed, frame); n = max(1, round(w / 25)); q = w / n
    for i in range(n):
        a, H = i * q, s.r.uniform(*hgt); t = (a + q * .5 + s.r.uniform(-3, 3), -H); P = [(a + 1, 2), t, (a + q - 1, 2)]
        s.paper(P); s.hatch([(a + q * .3, 2), t, (a + q - 1, 2)], 76, 1.6, 1.5, 1, 'ink', (14, 50), 2); s.hatch(P, 70, 3.2, 1.1, .9, 'ink', (12, 40), 1)
        s.outline(P, 3.4, over=(0, 2)); s.outline([lerp(P[0], t, .1), t], 1.4, close=False, twice=False)
    return s

def goal(seed=1, frame=0, x0=40, x1=680):
    """the line between two sections: a dashed bar of small blocks"""
    s = Sheet(x0 - 4, -14, x1 + 8, 14, seed, frame); x = x0 + 10
    while x < x1 - 26:
        P = [(x, -4), (x + 32, -4), (x + 32, 6), (x, 6)]; T = [(x, -4), (x + 5, -9), (x + 37, -9), (x + 32, -4)]; R = [(x + 32, -4), (x + 37, -9), (x + 37, 1), (x + 32, 6)]
        s.paper(T); s.paper(P); s.paper(R); s.hatch(P, 63, 1.5, 1.5, 1, 'ink', (8, 20), 2); s.hatch(R, 63, 1.4, 1.4, 1, 'ink', (6, 14), 1)
        s.outline(T, 1.7, twice=False, over=(0, 1)); s.outline(P, 2.2, twice=False, over=(0, 2)); x += 48 + s.r.uniform(-1.5, 1.5)
    return s

def dust(seed=1, frame=0, n=6, R=16, big=1.0):
    s = Sheet(-R - 9, -R - 9, R + 9, R + 9, seed, frame); r = s.r; m = s.layer(); d = ImageDraw.Draw(m)
    for i in range(n):
        a = r.uniform(0, 6.28); q = r.uniform(.2, 1) * R; cx, cy, z = math.cos(a) * q, math.sin(a) * q * .7, r.uniform(2.4, 6.4) * big
        s.put(s.poly([(cx + math.cos(b) * z, cy + math.sin(b) * z) for b in [k * .7 for k in range(9)]]), 'pap')
        for k in range(8): b = k * .85 + a; s.line(d, cx + math.cos(b) * z, cy + math.sin(b) * z, cx + math.cos(b + .95) * z, cy + math.sin(b + .95) * z, 1.5, .3)
    s.put(m, 'ink'); return s

def flame(seed=1, frame=0, k=1.0, glow=True):
    """Falling fire. (0,0) = lowest point. Every frame has its own licks, so it flickers."""
    s = Sheet(-46 * k, -190 * k, 46 * k, 16, f'{seed}f{frame}', frame); e = s.r.uniform
    if glow: s.wash([(0, -30 * k, 31 * k, 35 * k)] + [(e(-7, 7), -(52 + 22 * i) * k, (27 - 3.3 * i) * k, 30 * k) for i in range(6)], .92, .5, .5)
    P = [(-4, 0), (-22, -14), (-29, -38), (-22, -66), (-27, -92), (-12, -76), (-9, -112), (-1, -140), (3, -104), (12, -84), (23, -112), (21, -72), (30, -44), (24, -16), (8, -1)]
    P = [(a * k + e(-3, 3), b * k + (e(-14, 10) if b < -80 else e(-2, 2))) for a, b in P]; Q = []
    for i in range(len(P)):
        a, b, c = P[i - 1], P[i], P[(i + 1) % len(P)]; Q += [((a[0] + 3 * b[0]) / 4, (a[1] + 3 * b[1]) / 4), b, ((c[0] + 3 * b[0]) / 4, (c[1] + 3 * b[1]) / 4)]
    s.hatch([(4 * k, -2), (28 * k, -20 * k), (24 * k, -60 * k), (10 * k, -50 * k)], 70, 3.2, 1, .8, passes=1, length=(10, 30)); s.outline(Q, 2.9, over=(0, 1.5))
    s.strokes([(X, Y, X + e(-2, 2), Y - e(18, 44) * k) for X, Y in [(e(-22, 22) * k, -e(118, 142) * k) for i in range(5)]], 1.5, a=.8); return s

def flame_core(seed=1, frame=0, k=1.0):
    s = Sheet(-30 * k, -60 * k, 30 * k, 10, f'{seed}c{frame}', frame); e = s.r.uniform; s.wash([(e(-2, 2), -24 * k, 17 * k, 20 * k), (e(-4, 4), -40 * k, 9 * k, 14 * k)], .95, .4, .3); return s

def rock(seed=1, frame=0, R=36):
    """rough grabbable boulder: bright flat top, hatched front, dark side. (0,0) = middle"""
    s = Sheet(-R * 1.45, -R * 1.2, R * 1.45, R * 1.2, seed, frame); r = s.r; e = lambda v: v * R + r.uniform(-.07, .07) * R
    A, B, C, D = (e(-1.12), e(-.3)), (e(-.55), e(-.8)), (e(.62), e(-.82)), (e(1.14), e(-.34)); E, F = (e(.45), e(-.2)), (e(-.35), e(-.14))      # top plate: A B C D E F
    G, H, I, J = (e(1.05), e(.3)), (e(.55), e(.8)), (e(-.5), e(.82)), (e(-1.08), e(.36))
    top, right, front, left = [A, B, C, D, E, F], [E, D, G, H], [F, E, H, I], [A, F, I, J]
    for f in (top, right, front, left): s.paper(f)
    s.hatch(front, 63, 3.2, 1.05, .85, length=(10, 40), passes=2); s.hatch(left, 70, 4.2, 1, .75, length=(10, 34), passes=1); s.hatch(right, 60, 2.0, 1.25, .95, 'ink', (10, 34), 2)
    s.hatch([lerp(F, I, .6), lerp(E, H, .6), H, I], 45, 2.6, 1.1, .9, length=(8, 24), passes=1)
    s.strokes([(B[0] + R * .3, B[1] + R * .2, B[0] + R * .75, B[1] + R * .18), (F[0] + R * .2, F[1] - R * .1, F[0] + R * .55, F[1] - R * .12)], 1, a=.7)
    for g in ([F, I], [E, H], [A, F, E, D]): s.outline(g, 2.4, close=False, over=(0, 1))
    crack(s, F[0] + R * .4, F[1], 1.4, R * .6, 1.5); s.outline([A, B, C, D, G, H, I, J], 4.0, over=(0, 2)); return s

def heart(seed=1, frame=0, part=None, k=1.0):
    s = Sheet(-24 * k, -22 * k, 24 * k, 24 * k, seed, frame); P = [(0, 19), (-11, 10), (-19, 0), (-18, -11), (-9, -16), (-1, -10), (1, -7), (3, -10), (11, -16), (19, -10), (19, 1), (11, 11)]
    P = [(x * k, y * k) for x, y in P]; zig = [(1 * k, -8 * k), (5 * k, -2 * k), (-4 * k, 4 * k), (3 * k, 10 * k), (0, 19 * k)]
    if part == 'l': P = [p for p in P[:7]] + zig[:0:-1]
    if part == 'r': P = zig + [P[11], P[10], P[9], P[8], P[7]]
    s.paper(P); s.hatch(P, 63, 1.9, 1.7, 1, 'ink', (10, 30), 2); s.outline(P, 2.8, over=(0, 1.5)); return s

HERO = [('neck', 'hip'), ('neck', 'e1'), ('e1', 'h1'), ('neck', 'e2'), ('e2', 'h2'), ('hip', 'k1'), ('k1', 'f1'), ('hip', 'k2'), ('k2', 'f2')]
def hero(J, k=1.0, look=(0, -1), mouth='o', brow=1, seed=1, frame=0, eyes='dot', fill=None):
    """J: joints in pixels. Same proportions as pen.py hero(): head 34 px, limbs 6.5 px."""
    xs, ys = [p[0] for p in J.values()], [p[1] for p in J.values()]; s = Sheet(min(xs) - 26 * k, min(ys) - 26 * k, max(xs) + 26 * k, max(ys) + 16 * k, seed, frame); d0 = s.layer(); d = ImageDraw.Draw(d0)
    hx, hy = J['head']; R = 17 * k
    def disc(d, x, y, a, b=None, **o): b = b or a; X, Y = s.P(x, y); d.ellipse([X - a * K, Y - b * K, X + a * K, Y + b * K], **o)
    for a, b in HERO: s.line(d, *J[a], *J[b], 15 * k, 0, over=2, even=True, jit=0)
    disc(d, hx, hy, R + 5 * k, fill=255); s.put(d0, 'pap')
    m = s.layer(); d = ImageDraw.Draw(m)
    for a, b in HERO: s.line(d, *J[a], *J[b], 6.5 * k, .4, over=1, even=True); s.line(d, *J[a], *J[b], 3 * k, 1.8, over=2)
    for n in ('h1', 'h2', 'f1', 'f2'): disc(d, *J[n], 5 * k, fill=255)
    s.put(m, 'ink'); c = s.layer(); disc(ImageDraw.Draw(c), hx, hy, R, fill=255); s.put(c, 'pap' if not fill else fill)
    m = s.layer(); d = ImageDraw.Draw(m)
    for z in range(2):
        for i in range(20): a, b = i / 20 * 6.283, (i + 1.15) / 20 * 6.283; g = R + s.r.uniform(-.7, .7) * k; s.line(d, hx + math.cos(a) * g, hy + math.sin(a) * g, hx + math.cos(b) * g, hy + math.sin(b) * g, 4 * k, .1, even=True)
    for i in (-1, 1):
        ex, ey = hx + i * 6 * k + look[0] * 3 * k, hy - 2 * k + look[1] * 3 * k
        if eyes == 'dot': disc(d, ex, ey, 2.6 * k, 3.6 * k, fill=255)
        elif eyes == 'x': s.line(d, ex - 3 * k, ey - 3 * k, ex + 3 * k, ey + 3 * k, 2 * k, .1); s.line(d, ex + 3 * k, ey - 3 * k, ex - 3 * k, ey + 3 * k, 2 * k, .1)
        elif eyes == 'shut': s.line(d, ex - 3.5 * k, ey, ex + 3.5 * k, ey + k, 2 * k, .1)
        s.line(d, ex - 4 * k, ey - (6 + i * 2 * brow) * k - 2 * k, ex + 4 * k, ey - (6 - i * 2 * brow) * k - 2 * k, 1.8 * k, .1)
    mx, my = hx + look[0] * 3 * k, hy + 8 * k + look[1] * k
    if mouth == 'o': disc(d, mx, my, 3 * k, 3.4 * k, outline=255, width=int(2 * K * k))
    if mouth == 'grin': X, Y = s.P(mx, my - 3 * k); d.pieslice([X - 7 * k * K, Y - 6 * k * K, X + 7 * k * K, Y + 7 * k * K], 0, 180, fill=255)
    if mouth == 'flat': s.line(d, mx - 5 * k, my, mx + 5 * k, my, 2 * k, .3)
    if mouth == 'teeth':
        X, Y = s.P(mx, my); d.rectangle([X - 7 * k * K, Y - 3 * k * K, X + 7 * k * K, Y + 3 * k * K], outline=255, width=int(1.8 * K * k))
        for q in (-3.5, 0, 3.5): s.line(d, mx + q * k, my - 3 * k, mx + q * k, my + 3 * k, 1.4 * k, .1)
    s.put(m, 'ink'); return s
