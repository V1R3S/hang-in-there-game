"""The clean look (30 Dec): thin ledges, quiet hatching, one strong edge. Each function returns a Sheet. Units: screen pixels (720 x 1280), y down.
Line weights, nothing outside them: edge you can use 2.6, wall line 2, other edges 1.4, hatching 0.8."""
import math
from PIL import Image, ImageDraw, ImageChops
import numpy as np
from ink import Sheet, K
import letters as L
DX, DY = 10, 6           # depth: the top face goes 10 px right and 6 px up
USE, EDGE, HATCH = 2.6, 1.4, .8

def _seg(s, pts, w, a=1.0, to='ink', over=(1, 3), close=False): s.outline(pts, w, close=close, twice=False, to=to, over=over, a=a, jit=.2)

def block(w, h, seed=1, frame=0, bomb=False, under=True):
    """Front face (0,0)-(w,h), top face goes back up and right. Ledges are thin (h = 13), walls are tall."""
    s = Sheet(-6, -DY - 6, w + DX + 8, h + 24, seed, frame); r = s.r; e = r.uniform
    FL, FR, BR, BL = (0, 0), (w, 0), (w, h), (0, h); TL, TR, SR = (DX, -DY), (w + DX, -DY), (w + DX, h - DY)
    front, top, side = [FL, FR, BR, BL], [FL, TL, TR, FR], [FR, TR, SR, BR]
    if under:                                                   # a little shade on the page right under it, fading away
        U = [(3, h + 1), (w + DX - 2, h - DY + 3), (w + DX - 2, h + 15), (3, h + 17)]
        s.hatch(U, 63, 5.5, HATCH, .5, 'soft', (10, 26), 1, dark=lambda x, y: max(0, 1 - (y - h + (DY if x > w else 0)) / 15) * .8)
    for f in (front, side, top): s.paper(f)
    if bomb:
        m = ImageChops.lighter(s.poly([(-3, -1), (w + 2, -1), (w + 2, h + 3), (-3, h + 3)]), s.poly(side))
        s.wash([(w * .3, h * .5, w * .45 + 8, h * .9 + 10), (w * .75, h * .5, w * .45 + 8, h * .9 + 10)], .78, .4, .45, m)
    tall = h > 40; ang = 63 + e(-6, 6); gap = (5.2 if tall else 4.6) * e(.82, 1.22); skip = e(0, w) if w > 70 and r.random() < .5 else -99      # no two are hatched the same way
    dark = (lambda x, y: .35 + .6 * max(0, y / h - .45) + .5 * max(0, 1 - (w - x) / 9)) if tall else (lambda x, y: .95 - .7 * max(0, 1 - abs(x - skip) / 14))
    s.hatch(front, ang, gap, HATCH, .62, 'soft', (26, 110), 1, dark=dark)
    s.hatch(side, ang, 2.9, HATCH, .8, 'soft', (10, 60), 1)
    if tall and r.random() < .35: x = e(w * .25, w * .75); _seg(s, [(x, 0), (x + e(-3, 3), e(9, 16)), (x + e(-5, 5), e(18, 26))], 1.0, .8, over=(0, 0))
    if not tall and w > 60 and r.random() < .3: x = e(w * .2, w * .8); _seg(s, [(x, 0), (x + e(-2, 2), h * e(.45, .8))], .9, .8, over=(0, 0))      # a tiny crack
    BL = (e(-.6, .6), h + e(-.7, .7)); BR = (w + e(-.6, .6), h + e(-.7, .7)); front = [FL, FR, BR, BL]
    _seg(s, [FL, TL, TR, FR], EDGE, .85); _seg(s, [TR, SR, BR], EDGE, .85)
    if tall: _seg(s, [FL, BL], USE - .4); _seg(s, [FR, BR], USE - .4); _seg(s, [BL, BR], EDGE)
    else: _seg(s, [FL, BL, BR, FR], EDGE)
    _seg(s, [FL, FR], USE, over=(2, 4))
    return s

def ground(w, seed=1, frame=0):
    """the floor at the very bottom: one long edge, hatching under it that fades into the paper, and a few quiet marks deeper down at the sides. (0,0) = left end of the edge"""
    s = Sheet(-6, -DY - 6, w + 6, 300, seed, frame); r = s.r; e = r.uniform
    s.paper([(0, 0), (0, -DY), (w, -DY), (w, 0)])
    s.hatch([(0, 0), (w, 0), (w, 92), (0, 92)], 63, 5.2, HATCH, .62, 'soft', (20, 80), 1, dark=lambda x, y: max(0, 1 - y / 78) ** 1.4)
    side = lambda x: min(1, abs(x - w / 2) / (w * .26)) ** 2                       # 0 in the middle, 1 at the sides
    for y0, n in ((118, 7), (176, 5), (238, 4)):                                   # broken layers of ground, like in a cut through the earth
        seg = []
        for i in range(n):
            x = e(20, w - 20)
            if r.random() > side(x): continue
            l = e(26, 90); seg.append((x - l / 2, y0 + e(-5, 5), x + l / 2, y0 + e(-5, 5)))
        if seg: s.strokes(seg, .9, 'soft', .5 - (y0 - 118) / 400, wob=.5, jit=.2)
    for i in range(9):                                                             # small stones
        x, y = e(24, w - 24), e(104, 262)
        if r.random() > side(x): continue
        a, b = e(3, 7), e(2.2, 4.4); s.outline([(x + math.cos(q) * a, y + math.sin(q) * b) for q in [k / 8 * 6.2832 + e(-.2, .2) for k in range(8)]], .9, twice=False, to='soft', over=(0, .5), a=.6, jit=.15)
    seg = []
    for i in range(16):                                                            # a few loose strokes
        x, y = e(16, w - 16), e(96, 250)
        if r.random() > side(x): continue
        l = e(6, 15); seg.append((x, y, x + l * .45, y - l * .9))
    if seg: s.strokes(seg, HATCH, 'soft', .42, wob=.2, jit=.1)
    _seg(s, [(0, -DY), (w, -DY)], 1.0, .6, over=(0, 0)); _seg(s, [(0, 0), (w, 0)], USE, over=(0, 0)); return s

def wall(h, left=True, seed=1, frame=0, W=32):
    """a piece of the outer wall, y 0..h. One line, and short strokes outside it like the cut ground on a building plan"""
    s = Sheet(-10 if left else -3, -2, W + (3 if left else 10), h + 2, seed, frame); e = s.r.uniform; E = W if left else 0; sg = -1 if left else 1; seg = []
    y = e(0, 6); light = []
    while y < h - 2:
        l = e(5, 21) if s.r.random() < .8 else e(20, 29); a = math.radians(45 + e(-13, 13)); q = (E + sg * e(0, 1.5), y, E + sg * l * math.cos(a), y + l * math.sin(a))
        (seg if s.r.random() < .7 else light).append(q)
        if s.r.random() < .16: light.append((q[0], y + e(2.5, 4), q[2] * .7 + q[0] * .3, q[3] * .7 + y * .3 + e(2.5, 4)))      # sometimes a second, shorter one right under it
        y += e(4.2, 9.5) if s.r.random() < .9 else e(13, 22)                                                                    # and sometimes he left a gap
    s.strokes(seg, 1.0, 'soft', .74, wob=.35, jit=.15)
    if light: s.strokes(light, .85, 'soft', .46, wob=.35, jit=.15)
    m = s.layer(); d = ImageDraw.Draw(m); s.line(d, E, -2, E, h + 2, 2.0, .25, even=True, jit=.12); s.put(m, 'ink'); return s

def line10(seed=1, frame=0, x0=44, x1=676):
    """the line that gives ten more seconds: plain dashes, and a small +10 at its right end. (0,0) = left edge of the screen, on the line"""
    s = Sheet(x0 - 4, -30, x1 + 4, 6, seed, frame); seg = []; x = x0; e = s.r.uniform
    while x < x1 - 8: seg.append((x, e(-.4, .4), min(x + 22, x1), e(-.4, .4))); x += 36
    s.strokes(seg, 2.0, wob=.15, jit=.1, even=True)
    m = s.layer(); d = ImageDraw.Draw(m); t = '+10'; wd = L.width(t) * 16 / 6; L.write(s, d, t, x1 - wd - 2, -9, 16, 1.5); s.put(m, 'ink'); return s

def spike_row(w, seed=1, frame=0):
    """thin needles on a surface that is w wide, base at y = 0. Solid ink: the darkest thing on the page"""
    s = Sheet(-3, -26, w + 3, 3, seed, frame); n = max(1, round(w / 8)); q = w / n; m = s.layer(); d = ImageDraw.Draw(m)
    for i in range(n):
        c = (i + .5) * q; H = s.r.uniform(15, 21); t = (c + s.r.uniform(-1, 1), -H)
        d.polygon([s.P(c - 2.6, 1), s.P(*t), s.P(c + 2.6, 1)], fill=255); s.line(d, c, 0, *t, 1.2, .1)
    s.put(m, 'ink'); return s

def fuse(seed=1, frame=0):
    """the little fuse on a bomb, (0,0) = where it leaves the block"""
    s = Sheet(-6, -20, 16, 4, seed, frame); _seg(s, [(0, 1), (1, -6), (7, -8), (8, -14)], 1.8, over=(0, .5)); return s

def spark(seed=1, frame=0, R=8, n=7):
    s = Sheet(-R - 4, -R - 4, R + 4, R + 4, f'{seed}{frame}', frame); seg = []
    for i in range(n): a = i / n * 6.283 + s.r.uniform(-.2, .2); q = s.r.uniform(.8, 1.15) * R; seg.append((math.cos(a) * R * .35, math.sin(a) * R * .35, math.cos(a) * q, math.sin(a) * q))
    s.strokes(seg, 1.5, wob=.1); return s

def rock(seed=1, frame=0, w=64, h=40):
    """a falling stone he can grab: bright top, hatched front. (0,0) = middle"""
    s = Sheet(-w / 2 - 8, -h / 2 - 10, w / 2 + 14, h / 2 + 8, seed, frame); e = lambda v: v + s.r.uniform(-2.5, 2.5); a, b = w / 2, h / 2
    A, B, C, D = (e(-a), e(-b + 5)), (e(-a + 9), e(-b - 3)), (e(a + 5), e(-b - 3)), (e(a - 3), e(-b + 5))
    G, H, I = (e(a + 5), e(b - 9)), (e(a - 5), e(b)), (e(-a + 4), e(b))
    top, side, front = [A, B, C, D], [D, C, G, H], [A, D, H, I]
    for f in (front, side, top): s.paper(f)
    s.hatch(front, 63, 4.6, HATCH, .65, 'soft', (14, 60), 1, dark=lambda x, y: .9); s.hatch(side, 63, 2.8, HATCH, .85, 'soft', (8, 40), 1)
    _seg(s, [A, B, C, D], EDGE, .85); _seg(s, [C, G, H], EDGE, .85); _seg(s, [A, I, H, D], 2.0); _seg(s, [A, D], USE, over=(1, 3)); return s

def flame(seed=1, frame=0, w=22, h=54):
    """falling fire: one wash and three quick strokes. (0,0) = lowest point. Each frame has its own shape, so it flickers"""
    s = Sheet(-w - 6, -h - 26, w + 6, 8, f'{seed}f{frame}', frame); e = s.r.uniform
    s.wash([(0, -h * .28, w * .62, h * .3)] + [(e(-2, 2), -h * (.45 + .17 * i), w * (.55 - .1 * i), h * .22) for i in range(4)], .92, .45, .45)
    L_ = [(-w * .42 + e(-1, 1), -h * .3), (-w * .5 + e(-2, 2), -h * .6), (-w * .16 + e(-2, 2), -h * 1.02 + e(-5, 3))]; R_ = [(w * .42 + e(-1, 1), -h * .3), (w * .5 + e(-2, 2), -h * .62), (w * .2 + e(-2, 2), -h * .9 + e(-5, 3))]
    _seg(s, [L_[2], L_[1], L_[0], (0, 0), R_[0], R_[1], R_[2]], 1.5, .9, over=(0, 1))
    s.strokes([(X, Y, X + e(-1, 1), Y - e(8, 18)) for X, Y in [(e(-w * .4, w * .4), -h * e(1.05, 1.25)) for i in range(3)]], 1.0, a=.7); return s

def flame_core(seed=1, frame=0, w=22, h=54):
    s = Sheet(-w, -h * .7, w, 6, f'{seed}c{frame}', frame); e = s.r.uniform; s.wash([(e(-1, 1), -h * .26, w * .34, h * .2), (e(-2, 2), -h * .42, w * .2, h * .16)], .95, .4, .3); return s

HEART = [(0, 7), (-4.5, 3.4), (-7, -.4), (-6.6, -4.4), (-3.4, -6), (0, -3.4), (3.4, -6), (6.6, -4.4), (7, -.4), (4.5, 3.4)]
def heart(seed=1, frame=0, part=None, k=1):
    """a small heart drawn as one line. part 'l' or 'r' = one half of a broken one. k = how much bigger"""
    s = Sheet(-12 * k, -11 * k, 12 * k, 12 * k, seed, frame); P = [(x * k, y * k) for x, y in HEART]
    if k != 1 and part is None: _seg(s, P, 2.5, over=(0, 1.5), close=True); return s
    if part == 'l': _seg(s, [(0, -3.4)] + P[4:0:-1] + [P[0]] if False else [P[5], P[4], P[3], P[2], P[1], P[0]], 1.7, over=(0, .5)); _seg(s, [P[5], (1.5, -.5), (-1.5, 2.5), P[0]], 1.2, over=(0, 0)); return s
    if part == 'r': _seg(s, [P[5], P[6], P[7], P[8], P[9], P[0]], 1.7, over=(0, .5)); _seg(s, [P[5], (1.5, -.5), (-1.5, 2.5), P[0]], 1.2, over=(0, 0)); return s
    _seg(s, P, 1.7, over=(0, .5), close=True); return s

def pause(frame=0):
    s = Sheet(-14, -19, 14, 19, 'pause', frame); s.strokes([(-6, -14, -6, 14), (6, -14, 6, 14)], 3.6, wob=.1, jit=.1, even=True); return s

def heart_full(seed=1, frame=0, k=1.55):
    """one inked heart for the counter of lives. (0,0) = middle"""
    s = Sheet(-14 * k, -12 * k, 14 * k, 13 * k, f'hf{seed}', frame); P = [(x * k, y * k) for x, y in HEART]; Q = []
    for i in range(len(P)): a, b, c = P[i - 1], P[i], P[(i + 1) % len(P)]; Q += [((a[0] + 3 * b[0]) / 4, (a[1] + 3 * b[1]) / 4), ((c[0] + 3 * b[0]) / 4, (c[1] + 3 * b[1]) / 4)] if i not in (0, 5) else [b]
    s.put(s.poly(Q), 'ink', .95); _seg(s, Q, 1.6, over=(0, 0), close=True); return s

def card(w, h, seed=1, frame=0):
    """the frame of a button: thin, with a heavier lower edge and a little hatching under it, like a ledge. (0,0) = top left"""
    s = Sheet(-6, -6, w + 8, h + 16, f'card{seed}', frame); s.paper([(0, 0), (w, 0), (w, h), (0, h)])
    s.hatch([(3, h + 1), (w - 1, h + 1), (w - 1, h + 11), (3, h + 11)], 63, 5.0, HATCH, .5, 'soft', (8, 20), 1, dark=lambda x, y: max(0, 1 - (y - h) / 10) * .8)
    _seg(s, [(0, h), (0, 0), (w, 0), (w, h)], EDGE, .9); _seg(s, [(0, h), (w, h)], USE - .2, over=(2, 4)); return s

def cardfill(w, h, seed=1, frame=0):
    """the same frame, filled in with the pen: the one dark thing on the menu, so nobody misses it (PLAY, and the button of a card). (0,0) = top left"""
    s = Sheet(-6, -6, w + 8, h + 16, f'cardf{seed}', frame); P = [(0, 0), (w, 0), (w, h), (0, h)]; s.paper(P)
    s.hatch(P, 62, 1.5, 2.3, 1, 'ink', (50, 140), 2)
    s.hatch([(3, h + 1), (w - 1, h + 1), (w - 1, h + 11), (3, h + 11)], 63, 5.0, HATCH, .5, 'soft', (8, 20), 1, dark=lambda x, y: max(0, 1 - (y - h) / 10) * .8)
    _seg(s, P, USE - .4, over=(1, 3), close=True); return s

SMALL_MEN = [dict(head=(0, -119), neck=(0, -98), hip=(0, -57), e1=(-22, -80), h1=(-20, -53), e2=(22, -80), h2=(20, -53), k1=(-9, -29), f1=(-11, -4), k2=(9, -29), f2=(11, -4)),
             dict(head=(0, -119), neck=(0, -98), hip=(0, -57), e1=(-20, -112), h1=(-26, -140), e2=(20, -112), h2=(27, -139), k1=(-11, -30), f1=(-13, -4), k2=(10, -30), f2=(14, -4))]
def cardman(i):
    """the stickman for the cards that explain the game: 0 stands, 1 flies with his arms up. (0,0) = between his feet"""
    k = .8; return hero({n: (x * k, y * k) for n, (x, y) in SMALL_MEN[i].items()}, k, f'cm{i}')

def doodle(i, frame=0):
    """small quiet drawings that drift down behind the pause menu. (0,0) = about the middle"""
    if i == 0: s = block(52, 11, 'dd0', 0, under=False); s.x0 += 26; return s
    if i == 1: return spike_row(36, 'dd1')
    if i in (2, 3): k = .36; return hero({n: (x * k, y * k + 22) for n, (x, y) in SMALL_MEN[i - 2].items()}, k, f'dd{i}')
    if i == 4: return heart(7)
    return line10(9, 0, 0, 120)

def rule(w=240, frame=0, thick=1.3):
    """a thin straight line for underlines and for the lines above and under a word. (0,0) = left end"""
    s = Sheet(-3, -3, w + 3, 3, f'rule{w}', frame); s.strokes([(0, 0, w, 0)], thick, wob=.25, jit=.1, even=True); return s

def icon(kind, step, frame=0):
    """music note or speaker, 26 px, thin line. step 0 = loud (two waves), 1 = quiet (one wave), 2 = off (struck out). (0,0) = middle"""
    s = Sheet(-20, -18, 22, 18, f'{kind}{step}', frame); m = s.layer(); d = ImageDraw.Draw(m)
    if kind == 'music':
        s.strokes([(-5, 8, -5, -10), (-5, -10, 6, -12), (6, -12, 6, 5)], 1.8, wob=.1, jit=.1, even=True)
        for x, y in ((-8, 8.5), (3, 5.5)): X, Y = s.P(x, y); d.ellipse([X - 3.6 * K, Y - 2.8 * K, X + 3.6 * K, Y + 2.8 * K], fill=255)
        s.put(m, 'ink'); wx = 9
    else:
        _seg(s, [(-11, -4), (-6, -4), (0, -10), (0, 10), (-6, 4), (-11, 4)], 1.8, over=(0, 0), close=True); wx = 3
    if step == 2: s.strokes([(-13, 12, 13, -12)], 1.8, wob=.1, even=True)
    for i in range(2 - step):
        R = 6 + i * 5; _seg(s, [(wx + math.cos(a) * R * .8, math.sin(a) * R) for a in [math.radians(-50 + j * 12.5) for j in range(9)]], 1.6, over=(0, 0))
    return s

def touch(down, frame=0):
    """where the finger is, for the how-to-play pictures: a ring, filled when it presses. (0,0) = middle"""
    s = Sheet(-22, -22, 22, 22, f'touch{down}', frame); m = s.layer(); d = ImageDraw.Draw(m); X, Y = s.P(0, 0)
    if down: d.ellipse([X - 9 * K, Y - 9 * K, X + 9 * K, Y + 9 * K], fill=255); s.put(m, 'ink', .9)
    _seg(s, [(math.cos(a) * 15, math.sin(a) * 15) for a in [i / 24 * 6.2832 for i in range(24)]], 1.5, over=(0, 0), close=True); return s

def word(text, size=34, w=2.4, gap=1.15, frame=0):
    """a word as one drawing (the title). (0,0) = left end of the ground line"""
    wd = L.width(text, gap) * size / 6; s = Sheet(-6, -size - 8, wd + 6, 10, f'word{text}', frame); m = s.layer(); d = ImageDraw.Draw(m); L.write(s, d, text, 0, 0, size, w, gap); s.put(m, 'ink'); return s, wd

BONES = [('neck', 'hip'), ('neck', 'e1'), ('e1', 'h1'), ('neck', 'e2'), ('e2', 'h2'), ('hip', 'k1'), ('k1', 'f1'), ('hip', 'k2'), ('k2', 'f2')]
def hero(J, k=.6, seed=1, look=(.4, -.3)):
    """the stickman as in the game, for the page pictures. J: joints in pixels (poses written for a man of 130 px). k = how big"""
    J = dict(J); nx, ny = J['neck']; hx, hy = J['head']; J['head'] = (nx + (hx - nx) * 17 / 21, ny + (hy - ny) * 17 / 21); hx, hy = J['head']
    xs, ys = [p[0] for p in J.values()], [p[1] for p in J.values()]; s = Sheet(min(xs) - 22 * k, min(ys) - 22 * k, max(xs) + 22 * k, max(ys) + 12 * k, seed); R = 12.5 * k
    def disc(d, x, y, a, **o): X, Y = s.P(x, y); d.ellipse([X - a * K, Y - a * K, X + a * K, Y + a * K], **o)
    m = s.layer(); d = ImageDraw.Draw(m)
    for a, b in BONES: s.line(d, *J[a], *J[b], 11.5 * k, 0, even=True, jit=0)
    disc(d, hx, hy, R + 3.4 * k, fill=255); s.put(m, 'pap')
    m = s.layer(); d = ImageDraw.Draw(m)
    for a, b in BONES: s.line(d, *J[a], *J[b], (6.2 if a == 'neck' and b == 'hip' else 5.4) * k, .25, even=True, jit=.1)
    disc(d, hx, hy, R, fill=255); s.put(m, 'ink')
    m = s.layer(); d = ImageDraw.Draw(m)
    for i in (-1, 1): disc(d, hx + (i * 4.6 + look[0] * 3.4) * k, hy - (1.5 - look[1] * 2.6) * k, 2.2 * k, fill=255)
    s.put(m, 'pap'); return s

def arc_line(pts, w=1.5, seed=1, to='soft', a=.8):
    """a thin line through points: the way he flew"""
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]; s = Sheet(min(xs) - 6, min(ys) - 6, max(xs) + 6, max(ys) + 6, seed); m = s.layer(); d = ImageDraw.Draw(m)
    for p, q in zip(pts, pts[1:]): s.line(d, *p, *q, w, 0, even=True, jit=0)
    s.put(m, to, a); return s

def frame(w, h, seed=1, thick=1.4):
    """a thin rectangle, (0,0) = top left"""
    s = Sheet(-6, -6, w + 6, h + 6, seed); _seg(s, [(0, 0), (w, 0), (w, h), (0, h)], thick, close=True, over=(1, 3)); return s

def dots(pts, seed=1):
    """the dotted aiming line: points with their size"""
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]; s = Sheet(min(xs) - 8, min(ys) - 8, max(xs) + 8, max(ys) + 8, seed); m = s.layer(); d = ImageDraw.Draw(m)
    for x, y, r in pts: X, Y = s.P(x, y); d.ellipse([X - r * K, Y - r * K, X + r * K, Y + r * K], fill=255)
    s.put(m, 'ink'); return s
