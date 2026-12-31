"""Our own handwriting. Every letter is a few pen strokes on a grid: x 0..4, y 0 (top) .. 6 (bottom).
Used thin for small text, and fat with depth for the title, buttons and big numbers. Made for this game, so there is no licence to worry about."""
import math
import cv2, numpy as np
from PIL import Image, ImageDraw
from ink import Sheet, K
import shapes as S

def arc(cx, cy, rx, ry, a0, a1, n=28): return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
# Drafting letters: one thin centre line, round letters from true circles, like an architect writes on a plan.
G = {
 'A': (5, [[(0, 6), (2.5, 0), (5, 6)], [(.85, 4), (4.15, 4)]]),
 'B': (3.4, [[(0, 0), (0, 6)], [(0, 0), (1.7, 0)] + arc(1.7, 1.45, 1.35, 1.45, -90, 90) + [(0, 2.9)], [(1.7, 2.9)] + arc(1.75, 4.45, 1.6, 1.55, -90, 90) + [(0, 6)]]),
 'C': (5.3, [arc(3, 3, 3, 3, -40, -320)]),
 'D': (5, [[(0, 0), (0, 6)], [(0, 0), (2, 0)] + arc(2, 3, 3, 3, -90, 90) + [(0, 6)]]),
 'E': (3, [[(3, 0), (0, 0), (0, 6), (3, 6)], [(0, 3), (2.6, 3)]]),
 'F': (2.9, [[(2.9, 0), (0, 0), (0, 6)], [(0, 3), (2.5, 3)]]),
 'G': (5.9, [arc(3, 3, 3, 3, -40, -360) + [(3.3, 3)]]),
 'H': (4.2, [[(0, 0), (0, 6)], [(4.2, 0), (4.2, 6)], [(0, 3), (4.2, 3)]]),
 'I': (.3, [[(.15, 0), (.15, 6)]]),
 'J': (2.2, [[(2.2, 0), (2.2, 4.7)] + arc(1.1, 4.7, 1.1, 1.3, 0, 150)]),
 'K': (3.8, [[(0, 0), (0, 6)], [(3.6, 0), (0, 3.7)], [(1.3, 2.4), (3.8, 6)]]),
 'L': (2.9, [[(0, 0), (0, 6), (2.9, 6)]]),
 'M': (5.6, [[(0, 6), (.5, 0), (2.8, 6), (5.1, 0), (5.6, 6)]]),
 'N': (4.4, [[(0, 6), (0, 0), (4.4, 6), (4.4, 0)]]),
 'O': (6, [arc(3, 3, 3, 3, -90, 270, 40)]),
 'P': (3.3, [[(0, 6), (0, 0)], [(0, 0), (1.7, 0)] + arc(1.7, 1.65, 1.6, 1.65, -90, 90) + [(0, 3.3)]]),
 'Q': (6, [arc(3, 3, 3, 3, -90, 270, 40), [(3.7, 4.2), (6, 6.3)]]),
 'R': (3.5, [[(0, 6), (0, 0)], [(0, 0), (1.7, 0)] + arc(1.7, 1.65, 1.6, 1.65, -90, 90) + [(0, 3.3)], [(1.6, 3.3), (3.5, 6)]]),
 'S': (3.3, [arc(1.65, 1.5, 1.45, 1.5, -25, -270) + arc(1.65, 4.5, 1.6, 1.5, -90, 155)]),
 'T': (4, [[(0, 0), (4, 0)], [(2, 0), (2, 6)]]),
 'U': (4.1, [[(0, 0), (0, 3.9)] + arc(2.05, 3.9, 2.05, 2.1, 180, 0) + [(4.1, 0)]]),
 'V': (4.8, [[(0, 0), (2.4, 6), (4.8, 0)]]),
 'W': (6.6, [[(0, 0), (1.6, 6), (3.3, .6), (5, 6), (6.6, 0)]]),
 'X': (4, [[(0, 0), (4, 6)], [(4, 0), (0, 6)]]),
 'Y': (4.2, [[(0, 0), (2.1, 3.2)], [(4.2, 0), (2.1, 3.2), (2.1, 6)]]),
 'Z': (4, [[(.1, 0), (3.9, 0), (0, 6), (4, 6)]]),
 '0': (3.8, [arc(1.9, 3, 1.9, 3, -90, 270, 40)]),
 '1': (1.5, [[(0, 1.2), (1.4, 0), (1.4, 6)]]),
 '2': (3.5, [arc(1.75, 1.7, 1.7, 1.7, -170, 35) + [(0, 6), (3.5, 6)]]),
 '3': (3.3, [arc(1.6, 1.5, 1.5, 1.5, -160, 90), arc(1.6, 4.45, 1.7, 1.55, -90, 160)]),
 '4': (3.8, [[(2.8, 6), (2.8, 0), (0, 4.2), (3.8, 4.2)]]),
 '5': (3.4, [[(3.1, 0), (.5, 0), (.25, 2.75)] + arc(1.55, 4.15, 1.85, 1.85, -128, 150)]),
 '6': (3.6, [[(2.7, 0), (.5, 3)] + arc(1.8, 4.2, 1.8, 1.8, -150, 210, 40)]),
 '7': (3.5, [[(0, 0), (3.5, 0), (1.2, 6)]]),
 '8': (3.4, [arc(1.7, 1.45, 1.4, 1.45, 90, 450, 36), arc(1.7, 4.45, 1.7, 1.55, -90, 270, 36)]),
 '9': (3.6, [arc(1.8, 1.8, 1.8, 1.8, 30, 390, 40) + [(1, 6)]]),
 '.': (.5, [[(.2, 5.75), (.3, 6)]]), ',': (.6, [[(.5, 5.6), (.1, 6.8)]]), '!': (.5, [[(.25, 0), (.25, 4.2)], [(.2, 5.75), (.3, 6)]]),
 '?': (3.1, [arc(1.5, 1.5, 1.45, 1.5, -170, 75) + [(1.5, 4.2)], [(1.45, 5.75), (1.55, 6)]]),
 "'": (.4, [[(.25, 0), (.15, 1.4)]]), '-': (2.2, [[(0, 3.3), (2.2, 3.3)]]), '+': (3, [[(1.5, 1.8), (1.5, 4.8)], [(0, 3.3), (3, 3.3)]]), '=': (3, [[(0, 2.5), (3, 2.5)], [(0, 4.1), (3, 4.1)]]),
 '%': (4.6, [arc(1, 1.2, 1, 1.2, -90, 270, 20), arc(3.6, 4.8, 1, 1.2, -90, 270, 20), [(3.9, 0), (.7, 6)]]), ':': (.5, [[(.2, 1.9), (.3, 2.15)], [(.2, 5.05), (.3, 5.3)]]),
 '/': (2.6, [[(2.6, 0), (0, 6)]]), '(': (1.3, [arc(2.6, 3, 2.4, 3.6, -125, -235, 12)]), ')': (1.3, [arc(-1.3, 3, 2.4, 3.6, -55, 55, 12)]), '"': (1.2, [[(.25, 0), (.15, 1.4)], [(1.05, 0), (.95, 1.4)]]),
}
def width(text, gap=1.15, space=2.2): return sum((G[c][0] if c != ' ' else space) + gap for c in text) - gap

def write(s, d, text, x, y, size, w, gap=1.15, shake=.35):
    """writes text on a layer: (x, y) = left end of the ground line, size = height of the capitals. Returns the width"""
    q = size / 6; e = s.r.uniform
    for c in text:
        if c == ' ': x += (2.2 + gap) * q; continue
        W, P = G[c]
        for line in P:
            L = [(x + px * q, y + (py - 6) * q) for px, py in line]; L = [p for i, p in enumerate(L) if i == 0 or i == len(L) - 1 or math.hypot(p[0] - keep[0], p[1] - keep[1]) > 1.1 and not keep.__setitem__(slice(0, 2), p)] if (keep := list(L[0])) else L; L[0] = (L[0][0] + e(-shake, shake), L[0][1] + e(-shake, shake)); L[-1] = (L[-1][0] + e(-shake, shake), L[-1][1] + e(-shake, shake))
            long = len(L) > 6
            for i in range(len(L) - 1): s.line(d, *L[i], *L[i + 1], w, 0 if long else .12, over=0 if long else .2, even=True, jit=0 if long else .12)
        x += (W + gap) * q
    return x - gap * q

def glyph(c, size=40, w=3.2, seed=1):
    """one small letter, (0,0) = left end of the ground line, size = height"""
    q = size / 6; W, P = G[c]; s = Sheet(-6, -size - 8, W * q + 7, 12, f'{c}{seed}'); m = s.layer(); d = ImageDraw.Draw(m)
    write(s, d, c, 0, 0, size, w); s.put(m, 'ink'); return s, W * q

def big(ch, size=230, w=3.2, seed=1, frame=0):
    """one big thin sign for the clock. (0,0) = left end of the ground line"""
    q = size / 6; W = G[ch][0]; s = Sheet(-8, -size - 10, W * q + 9, 14, f'{ch}{seed}', frame); m = s.layer(); d = ImageDraw.Draw(m)
    write(s, d, ch, 0, 0, size, w, shake=.6 + frame * .2); s.put(m, 'ink'); return s, W * q

def fat(text, size, thick, seed=1, gap=2.5, shake=2.0):
    """outlines of fat letters: list of (outer, [holes]) and the total width. size = height of the letters incl. thickness"""
    import random
    r = random.Random(f'fat{text}{seed}'); q = (size - thick) / 6; x = 0; out = []
    for ch in text:
        if ch == ' ': x += 2.4 * q; continue
        W, P = G[ch]; Z = 4; pad = thick * 2; im = np.zeros((int((size + pad * 2) * Z), int((W * q + thick + pad * 2) * Z)), 'u1'); a = math.radians(r.uniform(-shake, shake))
        for line in P:
            pts = [(px * q + thick / 2 + pad, py * q + thick / 2 + pad) for px, py in line]
            if len(pts) > 5: pts = [pts[0]] + pts[1:-1:1] + [pts[-1]]
            for i in range(len(pts) - 1):
                (x0, y0), (x1, y1) = pts[i], pts[i + 1]; L = math.hypot(x1 - x0, y1 - y0) or 1; ux, uy = (x1 - x0) / L, (y1 - y0) / L; t = thick / 2
                e0, e1 = (t * .8 if i == 0 else t * .42), (t * .8 if i == len(pts) - 2 else t * .42)
                box = [(x0 - ux * e0 - uy * t, y0 - uy * e0 + ux * t), (x1 + ux * e1 - uy * t, y1 + uy * e1 + ux * t), (x1 + ux * e1 + uy * t, y1 + uy * e1 - ux * t), (x0 - ux * e0 + uy * t, y0 - uy * e0 - ux * t)]
                cv2.fillPoly(im, [np.array([(px * Z, py * Z) for px, py in box], 'i4')], 255)
        cs, hi = cv2.findContours(im, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
        cx, cy = W * q / 2, size / 2
        def fix(c): return [(x + cx + (px - cx) * math.cos(a) - (py - cy) * math.sin(a), cy + (px - cx) * math.sin(a) + (py - cy) * math.cos(a)) for px, py in [(p[0][0] / Z - pad, p[0][1] / Z - pad) for p in cv2.approxPolyDP(c, max(4, thick * .3), True)]]
        for i, c in enumerate(cs):
            if hi[0][i][3] < 0 and cv2.contourArea(c) > 40:
                out.append((fix(c), [fix(cs[j]) for j in range(len(cs)) if hi[0][j][3] == i and cv2.contourArea(cs[j]) > (thick * 1.2) ** 2]))
        x += W * q + thick + gap
    return out, x - gap

def draw_fat(s, letters, x, y, w=3.4, dep=None, dense=2.1, to='ink', halo=0, light=False):
    """light = white fronts with hatching (like the blocks), else scratched solid like the clock"""
    from PIL import ImageChops
    mv = lambda P, a=0, b=0: [(px + x + a, py + y + b) for px, py in P]
    for O, H in letters:
        O2 = mv(O); H2 = [mv(h) for h in H]
        m = s.poly(O2)
        for h in H2: m = ImageChops.subtract(m, s.poly(h))
        if halo:
            h0 = s.layer(); d = ImageDraw.Draw(h0); d.line([s.P(*p) for p in O2 + O2[:2]], fill=255, width=int(halo * 2 * K), joint='curve'); s.put(h0, 'pap')
        if dep:
            dx, dy = dep
            for ring in [O2] + H2:
                area = sum(ring[i][0] * ring[(i + 1) % len(ring)][1] - ring[(i + 1) % len(ring)][0] * ring[i][1] for i in range(len(ring)))
                for i in range(len(ring)):
                    p, q = ring[i], ring[(i + 1) % len(ring)]; nx, ny = q[1] - p[1], -(q[0] - p[0])
                    if (area < 0) != (ring is not O2): nx, ny = -nx, -ny
                    if nx * dx - ny * dy <= 0: continue
                    Q = [p, q, (q[0] + dx, q[1] - dy), (p[0] + dx, p[1] - dy)]; s.paper(Q)
                    if nx > abs(ny) * .55: s.hatch(Q, 64, 2.2, 1.2, 1, 'ink', (8, 30), 1)
                    s.outline(Q, 2.0, twice=False, over=(0, 1), jit=.2)
        s.put(m, 'pap')
        if light: s.hatch(O2, 63, 4.0, 1.05, .8, 'soft', (10, 50), 2, clip=m); s.hatch(O2, 50, 3.4, 1.1, .9, 'soft', (8, 30), 1, clip=m, dark=lambda px, py: .15 + .8 * max(0, (py - y) / 90 - .3))
        else: s.hatch(O2, 63, dense, 1.75, 1, to, (24, 80), 2, clip=m); s.hatch(O2, 70, dense * 1.6, 1.4, .9, to, (14, 50), 1, clip=m)
        s.outline(O2, w, to=to, over=(0, 1.6))
        for h in H2: s.outline(h, w * .85, to=to, over=(0, 1))

def number(ch, size=100, thick=27, seed=1, frame=0, w=3.4):
    """one digit of the clock. (0,0) = left end of the ground line"""
    L, wd = fat(ch, size, thick, seed, shake=1.5); s = Sheet(-13, -size - 13, wd + 14, 14, f'{ch}{seed}', frame); draw_fat(s, L, 0, -size, w, halo=7); return s, wd

def sign(text, size, thick, seed=1, frame=0, dep=(9, 7), light=True, w=3.4, gap=3):
    """block letters with depth, (0,0) = top left"""
    L, wd = fat(text, size, thick, seed, gap + dep[0] * .5); s = Sheet(-14, -dep[1] - 14, wd + dep[0] + 14, size + 14, f'{text}{seed}', frame); draw_fat(s, L, 0, 0, w, dep, light=light, halo=8); return s, wd

def sign_width(text, size, thick, gap=3, dep=14): return fat(text, size, thick, 5, gap + dep * .5)[1] + dep
