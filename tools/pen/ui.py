"""Buttons, icons, cards and effects drawn with the pen."""
import math
from PIL import Image, ImageDraw
import numpy as np
from ink import Sheet, K, OUT
import shapes as S, letters as L

def label_block(text, w, h, size, thick, seed=1, frame=0):
    """a block from the level with a word scratched on its front. (0,0) = top left of the front"""
    s = S.block(w, h, f'btn{text}{seed}', frame, chips=['front'] if len(text) != 6 else ['bottom', 'far'], stones=False, heavy=1.12, cracks=1)
    F, wd = L.fat(text, size, thick, seed, 3.5, 1.6); L.draw_fat(s, F, (w - wd) / 2, (h - size) / 2 + 1, 3.0, halo=7); return s

def icon_note(s, cx, cy, k, step):
    e = s.outline; e([(cx - 6 * k, cy + 15 * k), (cx - 6 * k, cy - 17 * k), (cx + 13 * k, cy - 21 * k), (cx + 13 * k, cy + 10 * k)], 5 * k, close=False); e([(cx - 6 * k, cy - 10 * k), (cx + 13 * k, cy - 14 * k)], 4 * k, close=False)
    for x, y in ((cx - 12 * k, cy + 16 * k), (cx + 7 * k, cy + 11 * k)):
        P = [(x + math.cos(a) * 8 * k, y + math.sin(a) * 6 * k) for a in [i / 9 * 6.283 for i in range(9)]]; s.hatch(P, 60, 1.4, 1.8, 1, 'ink', (6, 14), 2); e(P, 2.4)
def icon_speaker(s, cx, cy, k, step):
    P = [(cx - 19 * k, cy - 7 * k), (cx - 9 * k, cy - 7 * k), (cx + 3 * k, cy - 18 * k), (cx + 3 * k, cy + 18 * k), (cx - 9 * k, cy + 7 * k), (cx - 19 * k, cy + 7 * k)]; s.hatch(P, 63, 1.5, 1.8, 1, 'ink', (10, 26), 2); s.outline(P, 3.2)
def waves(s, cx, cy, k, step):
    if step == 2:
        s.outline([(cx - 31 * k, cy + 26 * k), (cx + 31 * k, cy - 26 * k)], 6 * k, close=False); s.outline([(cx - 29 * k, cy - 25 * k), (cx + 30 * k, cy + 27 * k)], 5 * k, close=False); return
    for i in range(2 - step):
        R = (12 + i * 10) * k; P = [(cx + 14 * k + math.cos(a) * R * .75 - 4 * k, cy + math.sin(a) * R) for a in [(-52 + j * 26) * math.pi / 180 for j in range(5)]]; s.outline(P, 3.8 * k, close=False, twice=False, over=(0, 1))
def square(kind, step, frame=0, w=112):
    s = S.block(w, w, f'sq{kind}', frame, chips=['front'] if kind == 'music' else ['bottom'], stones=False, heavy=1.1, cracks=1)
    P = [(w * .13, w * .15), (w * .87, w * .15), (w * .87, w * .87), (w * .13, w * .87)]; c = (w * .47 if step < 2 else w * .5, w * .52)
    m = s.layer(); d = ImageDraw.Draw(m); X, Y = s.P(c[0] + 5, c[1]); d.ellipse([X - 44 * K, Y - 38 * K, X + 44 * K, Y + 38 * K], fill=255); s.put(m, 'pap', .93)
    (icon_note if kind == 'music' else icon_speaker)(s, c[0] - 6, c[1], 1.15, step); waves(s, c[0] - 2 if step < 2 else c[0], c[1], 1.15, step); return s
def pause(frame=0):
    s = Sheet(-34, -34, 34, 34, 'pause', frame)
    s.paper([(-26, -29), (27, -29), (27, 29), (-26, 29)])
    for x in (-15, 5): P = [(x, -20), (x + 12, -20), (x + 12, 20), (x, 20)]; s.paper(P); s.hatch(P, 63, 1.9, 1.7, 1, 'ink', (10, 30), 2); s.outline(P, 3)
    return s

def torn(w, h, seed=1, tape=True):
    """a torn piece of paper, (0,0) = middle"""
    s = Sheet(-w / 2 - 16, -h / 2 - 24, w / 2 + 50, h / 2 + 44, f'card{seed}'); r = s.r; e = r.uniform
    def edge(x0, y0, x1, y1, rough):
        n = max(3, int(math.hypot(x1 - x0, y1 - y0) / 11)); nx, ny = (y1 - y0) / math.hypot(x1 - x0, y1 - y0), -(x1 - x0) / math.hypot(x1 - x0, y1 - y0); o = 0; out = []
        for i in range(n): o = o * .6 + e(-rough, rough); out.append((x0 + (x1 - x0) * i / n + nx * o, y0 + (y1 - y0) * i / n + ny * o))
        return out
    a, b = w / 2, h / 2; P = edge(-a, -b, a, -b, 1.2) + edge(a, -b, a, b, 3.5) + edge(a, b, -a, b, 4.5) + edge(-a, b, -a, -b, 1.5)
    S.shade(s, [(-a + 14, b - 6), (a + 4, b - 6), (a + 28, b + 24), (-a + 38, b + 24)], 30, 2.8, 1.1, .85); S.shade(s, [(a - 6, -b + 18), (a + 28, -b + 44), (a + 28, b + 24), (a - 4, b - 4)], 30, 2.8, 1.1, .85)
    s.paper(P)
    for i in range(7): x, y = e(-a + 20, a - 80), e(-b + 14, b - 14); s.strokes([(x, y, x + e(20, 60), y - e(8, 24))], .8, 'soft', .35)
    s.outline(P, 2.3, over=(0, .8)); s.outline([(p[0] * .986, p[1] * .975) for p in P[int(len(P) * .3):int(len(P) * .72)]], 1.0, close=False, twice=False, to='soft', a=.8, over=(0, 1))
    if tape:
        T = [(-52, -b - 13), (50, -b - 17), (54, -b + 11), (-49, -b + 15)]; s.paper(T); s.hatch(T, 80, 4, .9, .6, passes=1, length=(10, 30)); s.outline(T, 1.8, twice=False, over=(0, 1))
    return s

def finger(down, frame=0):
    """a pointing hand, (0,0) = finger tip"""
    s = Sheet(-46, -14, 66, 110, f'finger', frame); P = [(-11, 6), (-5, -3), (5, -3), (11, 6), (12, 40), (22, 37), (31, 42), (40, 44), (48, 52), (47, 78), (38, 100), (-4, 100), (-16, 82), (-36, 60), (-34, 50), (-24, 50), (-11, 60)]
    if down: P = [(x, y if y > 45 else y * .9 + 5) for x, y in P]
    s.paper(P); s.hatch([(14, 60), (47, 56), (46, 78), (38, 100), (6, 100)], 63, 3.4, 1.1, .9, passes=2, length=(10, 40)); s.outline(P, 3.4, over=(0, 1.5)); s.outline([(12, 40), (13, 58)], 2.2, close=False, twice=False); s.outline([(23, 38), (24, 56)], 2.0, close=False, twice=False); s.outline([(34, 43), (34, 58)], 2.0, close=False, twice=False)
    return s

def ring(i):
    s = Sheet(-66, -66, 66, 66, f'ring{i}'); n = 22; m = s.layer(); d = ImageDraw.Draw(m)
    for q, w in ((38, 4.5), (52, 2.2)):
        for k in range(n):
            if s.r.random() < .16 and q > 40: continue
            a, b = k / n * 6.283, (k + 1.1) / n * 6.283; g = q + s.r.uniform(-1.5, 1.5); s.line(d, math.cos(a) * g, math.sin(a) * g, math.cos(b) * g, math.sin(b) * g, w, .2, even=True)
    s.put(m); return s
def burst(seed, R=60, n=18, w=3.4):
    s = Sheet(-R - 8, -R - 8, R + 8, R + 8, f'burst{seed}'); seg = []
    for i in range(n): a = i / n * 6.283 + s.r.uniform(-.1, .1); q0, q1 = s.r.uniform(.45, .6) * R, s.r.uniform(.75, 1) * R; seg.append((math.cos(a) * q0, math.sin(a) * q0, math.cos(a) * q1, math.sin(a) * q1))
    s.strokes(seg, w, wob=.4); return s
def puff(seed, R=26):
    """scribbled smoke"""
    s = Sheet(-R - 10, -R - 10, R + 10, R + 10, f'puff{seed}'); r = s.r; P = []
    for i in range(16): a = i / 16 * 6.283; q = R * (.82 + .2 * math.sin(i * 2.4 + seed) + r.uniform(-.06, .06)); P.append((math.cos(a) * q, math.sin(a) * q * .85))
    s.paper(P); s.hatch([p for p in P if p[1] > -R * .3], 40, 4, 1, .8, passes=1, length=(8, 26)); s.outline(P, 2.4, over=(0, 2)); q = [(math.cos(t * .5) * (R * .6 - t * 1.0), math.sin(t * .5) * (R * .5 - t * .9)) for t in range(14)]; s.outline(q, 1.6, close=False, twice=False, over=(0, 1)); return s
def bit(seed, z=13):
    """a small flying piece of block"""
    s = Sheet(-z - 6, -z - 6, z + 6, z + 6, f'bit{seed}'); e = s.r.uniform; P = [(math.cos(b) * z * e(.7, 1), math.sin(b) * z * e(.7, 1)) for b in (e(0, .5), e(1.4, 1.9), e(2.9, 3.4), e(4.4, 5))]
    s.paper(P); s.hatch(P, 63, 2.8, 1.1, .9, length=(6, 18), passes=2); s.outline(P, 2.6, over=(0, 1.5)); return s
def speed(seed, L=70, n=6):
    """speed lines pointing right -> they trail to the left of (0,0)"""
    s = Sheet(-L - 14, -26, 6, 26, f'speed{seed}'); s.strokes([(-s.r.uniform(0, 14), y, -s.r.uniform(L * .5, L), y + s.r.uniform(-1, 1)) for y in [(-20 + i * 40 / (n - 1)) for i in range(n)]], 2.2, wob=.4); return s
def scribble(seed, w=640, h=260):
    """big quick scribble that crosses things out"""
    s = Sheet(-w / 2 - 20, -h / 2 - 20, w / 2 + 20, h / 2 + 20, f'scr{seed}'); e = s.r.uniform; n = 15; P = []
    for i in range(n): t = i / (n - 1); P.append((-w / 2 + w * t + e(-14, 14), (h / 2 if i % 2 == 0 else -h / 2) * e(.7, 1)))
    m = s.layer(); d = ImageDraw.Draw(m)
    for a, b in zip(P, P[1:]): s.line(d, *a, *b, 4.2, 1.6, over=3)
    s.put(m, 'ink', .92); return s
def mark(seed, z=60):
    s = Sheet(-z, -z, z, z, f'mark{seed}'); e = s.r.uniform; P = [(-z * .8 + z * 1.6 * i / 9 + e(-3, 3), (z * .5 if i % 2 else -z * .5) * e(.6, 1)) for i in range(10)]; m = s.layer(); d = ImageDraw.Draw(m)
    for a, b in zip(P, P[1:]): s.line(d, *a, *b, 3.6, .8, over=2)
    s.put(m); return s
def splash(seed, R=120):
    """watercolor explosion"""
    s = Sheet(-R * 1.6, -R * 1.6, R * 1.6, R * 1.6, f'splash{seed}'); e = s.r.uniform; B = [(0, 0, R, R * .9)]
    for i in range(5): a = e(0, 6.28); B.append((math.cos(a) * R * .55, math.sin(a) * R * .5, R * e(.5, .7), R * e(.45, .65)))
    s.wash(B, .85, .85, .45)
    for i in range(7): a = e(0, 6.28); q = e(1.15, 1.45) * R; s.wash([(math.cos(a) * q, math.sin(a) * q, e(6, 15), e(6, 13))], .85, .4, .4)
    return s
def drop(seed, R=14): s = Sheet(-R * 1.6, -R * 1.6, R * 1.6, R * 1.6, f'drop{seed}'); s.wash([(0, 0, R, R * s.r.uniform(.8, 1.1))], .85, .5, .45); return s
def confetti(seed):
    s = Sheet(-20, -20, 20, 20, f'conf{seed}'); e = s.r.uniform
    if seed % 3 == 0: P = [(-14 + i * 4, (7 if i % 2 else -7) * e(.6, 1)) for i in range(8)]; s.outline(P, 2.8, close=False, twice=False)
    elif seed % 3 == 1: s.outline([(math.cos(t * .8) * (3 + t), math.sin(t * .8) * (3 + t)) for t in range(12)], 2.8, close=False, twice=False)
    else: s.wash([(0, 0, 12, 9)], .9, .5, .4)
    return s
def marker(frame=0):
    """blinks at the top edge before fire falls. (0,0) = top middle"""
    s = Sheet(-34, -2, 34, 66, 'marker', frame); s.wash([(0, 22, 27, 26), (0, 40, 13, 20)], .95, .35, .4); P = [(-20, 5), (20, 5), (0, 50)]; s.outline(P, 4.0); s.outline([(0, 13), (0, 27)], 5, close=False); s.outline([(0, 34), (0, 36)], 5, close=False, twice=False); return s
def ash(frame=0):
    s = Sheet(-46, -34, 46, 8, 'ash', frame); P = [(-38, 2), (-26, -9), (-15, -14), (-7, -24), (4, -21), (14, -13), (25, -10), (37, 2)]; s.paper(P); s.hatch(P, 40, 2.1, 1.5, 1, 'ink', (5, 20), 2); s.outline(P, 3); return s
def far(seed, w, h):
    """a very pale thing far away: only thin soft lines"""
    s = Sheet(-10, -50, w + 60, h + 10, f'far{seed}'); r = s.r; x, y = 0, 0
    def bl(x, y, w, h, d=30): F = [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]; T = [(x, y), (x + d, y - d * .75), (x + w + d, y - d * .75), (x + w, y)]; R = [(x + w, y), (x + w + d, y - d * .75), (x + w + d, y + h - d * .75), (x + w, y + h)]; [s.outline(q, 1.3, twice=False, to='soft') for q in (T, R, F)]; s.hatch(R, 64, 6, .8, .7, passes=1); s.hatch(F, 63, 11, .8, .5, passes=1)
    col, x = [], 0
    while x < w - 30: q = r.uniform(34, 66); col.append((x, r.uniform(0, h * .45), min(q, w - x), h * r.uniform(.62, 1))); x += q
    for x, y, q, b in sorted(col, key=lambda c: c[1]): bl(x, y, q, b - y, 18)
    return s
def watch(frame=0, face='10', k=1.0):
    s = Sheet(-62, -78, 62, 62, 'watch', frame); P = [(math.cos(a) * 46, math.sin(a) * 46) for a in [i / 18 * 6.283 for i in range(18)]]; s.paper(P); s.outline(P, 4); s.outline([(q[0] * .82, q[1] * .82) for q in P], 1.2, twice=False, to='soft'); s.outline([(-7, -47), (-7, -60), (7, -60), (7, -47)], 3.4, close=False); s.outline([(30, -40), (38, -49)], 4, close=False)
    for i in range(12): a = i / 12 * 6.283; s.strokes([(math.cos(a) * 32, math.sin(a) * 32, math.cos(a) * 38, math.sin(a) * 38)], 2)
    s.outline([(0, 0), (0, -29)], 4, close=False); s.outline([(0, 0), (17, 9)], 4, close=False); return s
