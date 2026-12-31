"""Ballpoint-pen renderer. Draws our game's look with code only.
Needs: pip install pillow numpy     Run: python pen.py  -> section-1.png, section-2.png, section-3.png
Coordinates are in 720 x 1280 screen units. SS = supersampling."""
import math, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops
W, H, SS = 720, 1280, 3

THEMES = {
 1: dict(ink=(27,26,62),  soft=(74,74,120),  wash=(196,214,232), danger=(27,26,62),  dwash=None),
 2: dict(ink=(18,44,140), soft=(62,104,190), wash=(120,214,240), danger=(196,20,52), dwash=(255,70,96)),
 3: dict(ink=(66,24,128), soft=(122,82,184), wash=(206,176,246), danger=(66,24,128), dwash=(255,196,20)),
}
PAPER = (250,249,246)

class Pen:
    def __init__(s, theme, seed=1):
        s.t = THEMES[theme]; s.r = random.Random(seed); s.n = np.random.default_rng(seed)
        s.im = Image.new('RGB', (W*SS, H*SS), PAPER)
    # ---- basic layers -------------------------------------------------
    def layer(s): return Image.new('L', (W*SS, H*SS), 0)
    def ink(s, mask, col, a=1.0, clip=None):
        if clip is not None: mask = ImageChops.multiply(mask, clip)
        if a < 1: mask = mask.point(lambda v: int(v*a))
        s.im.paste(Image.new('RGB', s.im.size, col), (0,0), mask)      # normal ink
    def poly_mask(s, pts):
        m = s.layer(); ImageDraw.Draw(m).polygon([(x*SS,y*SS) for x,y in pts], fill=255); return m
    # ---- one human pen line: wobble + pressure + thin start/end -------
    def line(s, d, x0, y0, x1, y1, w=2.0, wob=0.7, a=255, over=0, even=False):
        L = math.hypot(x1-x0, y1-y0)
        if L < .5: return
        ux, uy = (x1-x0)/L, (y1-y0)/L
        x0 -= ux*over; y0 -= uy*over; x1 += ux*over; y1 += uy*over; L += 2*over
        n = max(2, int(L/5)); p1, p2 = s.r.uniform(0,6), s.r.uniform(0,6); f = s.r.uniform(.012,.03); bend = s.r.uniform(-1,1)*min(1.6, L*.006)
        prev = None
        for i in range(n+1):
            t = i/n; o = wob*(math.sin(p1+L*t*f*6)*.6+math.sin(p2+L*t*f*15)*.35) + bend*math.sin(math.pi*t)
            x, y = x0+(x1-x0)*t - uy*o, y0+(y1-y0)*t + ux*o
            if prev:
                press = min(1, .45+4*min(t,1-t)*2)*(.86+.2*math.sin(p2+t*9))
                q = max(1, int(w*(1 if even else press)*SS)); d.line([prev, (x*SS,y*SS)], fill=a, width=q)
                if q > 3: d.ellipse([x*SS-q/2, y*SS-q/2, x*SS+q/2, y*SS+q/2], fill=a)
            prev = (x*SS, y*SS)
    def outline(s, pts, w=2.4, col=None, close=True, twice=True):
        m = s.layer(); d = ImageDraw.Draw(m); n = len(pts)
        for k in range(2 if twice else 1):
            for i in range(n if close else n-1):
                a, b = pts[i], pts[(i+1)%n]; j = .0 if k == 0 else 1.1
                s.line(d, a[0]+s.r.uniform(-j,j), a[1]+s.r.uniform(-j,j), b[0]+s.r.uniform(-j,j), b[1]+s.r.uniform(-j,j),
                       w if k == 0 else w*.5, .7, 255 if k == 0 else 170, over=s.r.uniform(1,4.5))
        s.ink(m, col or s.t['ink'])
    # ---- hatching: many quick strokes in one direction, clipped to a shape
    def hatch(s, pts, ang=62, gap=4.2, w=1.0, a=.8, col=None, length=(40,120), passes=2, fade=None):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]; cx, cy = (min(xs)+max(xs))/2, (min(ys)+max(ys))/2
        R = math.hypot(max(xs)-min(xs), max(ys)-min(ys))/2+6; clip = s.poly_mask(pts)
        if fade: clip = ImageChops.multiply(clip, fade)
        for k in range(passes):
            A = math.radians(ang+(0 if k == 0 else s.r.uniform(5,11))); ux, uy = math.cos(A), -math.sin(A); nx, ny = -uy, ux
            m = s.layer(); d = ImageDraw.Draw(m); o = -R
            while o < R:
                t = -R+s.r.uniform(-30,0)
                while t < R:
                    l = s.r.uniform(*length); g = s.r.uniform(-1.1,1.1); tilt = s.r.uniform(-.012,.012)*l
                    s.line(d, cx+nx*(o+g)+ux*t, cy+ny*(o+g)+uy*t, cx+nx*(o+g+tilt)+ux*(t+l), cy+ny*(o+g+tilt)+uy*(t+l), w*s.r.uniform(.7,1.2), .35, int(s.r.uniform(120,255)))
                    t += l*s.r.uniform(.72,1.05)
                o += gap*s.r.uniform(.6,1.4)*(1 if k == 0 else 1.7)
            s.ink(m, col or s.t['soft'], a*(1 if k == 0 else .75), clip)
    # ---- watercolor: noisy edge, darker rim, multiplied on the paper ---
    def noise(s, cell):
        g = s.n.random((H//cell+3, W//cell+3)).astype('f')
        return np.asarray(Image.fromarray((g*255).astype('u1')).resize((W, H), Image.BICUBIC), 'f')/255
    def wash(s, blobs, col, a=.6, rough=.55, rim=.35):
        y, x = np.mgrid[0:H, 0:W].astype('f'); f = np.full((H,W),-9,'f')
        for bx, by, rx, ry in blobs: f = np.maximum(f, 1-np.sqrt(((x-bx)/rx)**2+((y-by)/ry)**2))
        f += rough*(s.noise(46)*.55+s.noise(17)*.3+s.noise(6)*.15-.5)
        body = np.clip(f*14, 0, 1); edge = np.clip(1-np.abs(f-.045)*22, 0, 1)*body
        dens = np.clip(body*(.55+.5*s.noise(60)+.12*(s.noise(3)-.5))+edge*rim, 0, 1)*a
        dens = np.asarray(Image.fromarray((dens*255).astype('u1')).resize((W*SS, H*SS), Image.BICUBIC), 'f')[...,None]/255
        im = np.asarray(s.im, 'f'); c = np.array(col, 'f')/255
        s.im = Image.fromarray(np.clip(im*(1-dens+dens*c), 0, 255).astype('u1'))
    # ---- our building blocks -----------------------------------------
    def paper(s):
        # pale diagonal brush strokes: noise stretched in one direction, shown only in some areas
        D = 1700; g = Image.fromarray((s.n.random((D//7, 9))*255).astype('u1')).resize((D, D), Image.BICUBIC)
        g2 = Image.fromarray((s.n.random((D//26, 5))*255).astype('u1')).resize((D, D), Image.BICUBIC)
        g = Image.blend(g, g2, .5).rotate(24, Image.BICUBIC).crop(((D-W)//2, (D-H)//2, (D-W)//2+W, (D-H)//2+H))
        f = np.asarray(g, 'f')/255; area = np.clip((s.noise(330)-.42)*3.2, 0, 1)
        dens = np.clip((f-.44)*3.4, 0, 1)*area*.62
        dens = np.asarray(Image.fromarray((dens*255).astype('u1')).resize((W*SS, H*SS), Image.BICUBIC), 'f')[...,None]/255
        im = np.asarray(s.im, 'f'); s.im = Image.fromarray((im*(1-dens+dens*np.array(s.t['wash'], 'f')/255)).astype('u1'))
        m = s.layer(); d = ImageDraw.Draw(m)
        for i in range(34):
            x, y, L = s.r.uniform(60,640), s.r.uniform(0,H), s.r.uniform(14,60); s.line(d, x, y, x+L*.86, y-L*.45, .8, .4, 90)
        s.ink(m, s.t['soft'], .55)
    def crack(s, x, y, ang, L, w=1.6):
        m = s.layer(); d = ImageDraw.Draw(m)
        def go(x, y, a, L, w, dep):
            n = 4
            for i in range(n):
                a2 = a+s.r.uniform(-.75,.75); l = L/n*s.r.uniform(.7,1.3); x2, y2 = x+math.cos(a2)*l, y+math.sin(a2)*l
                s.line(d, x, y, x2, y2, w*(1-i/n*.6), .2)
                if dep and i in (1,2) and s.r.random() < .8: go(x2, y2, a+s.r.choice((-1,1))*s.r.uniform(.6,1.1), L*.45, w*.7, 0)
                x, y = x2, y2
        go(x, y, ang, L, w, 1); s.ink(m, s.t['ink'])
    def block(s, x0, y0, x1, y1, dep=(26,20), chip=None, shadow=True, stain=None, cracks=1):
        """Front face (x0,y0)-(x1,y1). The top face goes back up/right by dep. He stands in the middle of the top face."""
        dx, dy = dep; e = s.r.uniform
        if shadow:                                                    # shadow thrown on the page behind it
            k = min(46, (y1-y0)*.8); q = [(x0+8,y1),(x1,y1),(x1+dx,y1-dy),(x1+dx,y0-dy+10),(x1+dx+k*1.25,y0-dy+10+k),(x1+dx+k*1.25,y1-dy+k),(x1+k*1.25,y1+k),(x0+8+k*1.25,y1+k)]
            s.hatch(q, 28, 3.7, 1.0, .72, length=(30,110), passes=1)
        c = chip or 0
        front = [(x0,y0),(x1,y0),(x1,y1),(x0,y1)]; side = [(x1,y0),(x1+dx,y0-dy),(x1+dx,y1-dy),(x1,y1)]; top = [(x0,y0),(x0+dx,y0-dy),(x1+dx,y0-dy),(x1,y0)]
        for f in (front, side, top): s.ink(s.poly_mask(f), PAPER)
        if stain: s.stain_clip([front, side, top], stain)
        s.hatch(front, 64, 4.4, 1.0, .72); s.hatch(side, 64, 2.7, 1.15, .95, col=s.t['ink'], length=(20,70))
        s.hatch([(x0,y1-(y1-y0)*.45),(x1,y1-(y1-y0)*.62),(x1,y1),(x0,y1)], 58, 3.3, 1.05, .8, passes=1, length=(16,60))
        m = s.layer(); d = ImageDraw.Draw(m)                          # few loose marks on the bright top and front
        for i in range(int((x1-x0)/30)+1):
            x = e(x0+10, x1); L = e(10,34); s.line(d, x, y0-e(4,dy-3), x+L, y0-e(4,dy-3), .9, .3, 170)
        for i in range(int((x1-x0)/26)): x = e(x0+6,x1-6); s.line(d, x, y1, x, y1-e(6,20), 1.1, .3, 200)
        s.ink(m, s.t['ink'], .8)
        if c:                                                         # broken corner with small facets
            sx = 1 if chip > 0 else -1; k = abs(chip); X = x0 if sx > 0 else x1
            tri = [(X,y0),(X+sx*k,y0),(X+sx*k*.55,y0+k*.5),(X+sx*k*.2,y0+k*.95),(X,y0+k*.8)]
            s.ink(s.poly_mask(tri), PAPER); s.hatch(tri, 20, 4.5, .8, .5, passes=1, length=(8,20)); s.outline(tri[1:], 1.7, close=False, twice=False)
            s.outline([tri[0], tri[2]], 1.2, close=False, twice=False); s.outline([tri[2], tri[4]], 1.1, close=False, twice=False)
        for f, w in ((top,2.6),(side,3.0),(front,3.8)): s.outline(f, w)
        for i in range(cracks): s.crack(e(x0+(x1-x0)*.3, x1-14), y0 if i % 2 == 0 else y1, 1.3 if i % 2 == 0 else -1.5, e(24,44))
    def stain_clip(s, faces, col):
        before = s.im.copy(); xs = [p[0] for f in faces for p in f]; ys = [p[1] for f in faces for p in f]
        s.wash([((min(xs)+max(xs))/2, (min(ys)+max(ys))/2+6, (max(xs)-min(xs))*.62, (max(ys)-min(ys))*.75)], col, .9, .5)
        m = s.layer()
        for f in faces: m = ImageChops.lighter(m, s.poly_mask(f))
        before.paste(s.im, (0,0), m); s.im = before
    def wall(s, left=True):
        x0, x1 = (-20, 48) if left else (672, 740); y = -30; r = s.r
        s.ink(s.poly_mask([(x0,0),(x1,0),(x1,H),(x0,H)]), PAPER)
        s.hatch([(x0,-10),(x1,-10),(x1,H+10),(x0,H+10)], 64, 4.6, 1.05, .8, length=(50,150))
        if left: s.hatch([(x1,-10),(x1+16,-10),(x1+16,H),(x1,H)], 28, 4.4, .9, .55, passes=1, length=(14,24))
        else: s.hatch([(x1-68,-10),(x1-48,-10),(x1-48,H+10),(x1-68,H+10)], 64, 2.6, 1.1, .8, col=s.t['ink'], passes=1)
        ex = x1 if left else x0
        while y < H:
            h = r.uniform(90,190); s.outline([(ex,y),(ex,y+h)], 3.2, close=False)
            s.outline([(ex,y+h),(ex+(-1 if left else 1)*r.uniform(24,60),y+h+r.uniform(-3,3))], 1.6, close=False, twice=False)
            if r.random() < .6: s.crack(ex, y+h*r.uniform(.2,.8), math.pi if left else 0, r.uniform(22,38), 1.4)
            y += h
    def goal(s, y):
        m = s.layer(); d = ImageDraw.Draw(m); x = 62
        while x < 655:
            for k in range(5): s.line(d, x+s.r.uniform(-1,2), y+k*2.1-4, x+30+s.r.uniform(-2,3), y+k*2.1-4+s.r.uniform(-1,1), 2.2, .5)
            x += 48
        s.ink(m, s.t['ink'])
    def number(s, x, y, k, polys):
        for P in polys:
            P = [(x+a*k, y+b*k) for a, b in P]
            s.hatch(P, 64, 2.1, 1.7, 1, col=s.t['ink'], length=(30,90)); s.outline(P, 3.4)
    def spikes(s, x0, x1, y, n=4):
        w = (x1-x0)/n
        for i in range(n):
            a, h = x0+i*w, s.r.uniform(44,64); t = (a+w*.5+s.r.uniform(-3,3), y-h); P = [(a+1,y),t,(a+w-1,y)]
            s.ink(s.poly_mask(P), PAPER); s.hatch([(a+w*.42,y),t,(a+w-1,y)], 74, 2.0, 1.2, 1, col=s.t['danger'], length=(14,50)); s.outline(P, 2.8, s.t['danger'])
    def dust(s, x, y, n=6, r=16):
        m = s.layer(); d = ImageDraw.Draw(m)
        for i in range(n):
            a = s.r.uniform(0,6.28); q = s.r.uniform(5,r); cx, cy, rr = x+math.cos(a)*q, y+math.sin(a)*q*.6, s.r.uniform(2.5,6)
            for k in range(7): b = k*.95+a; s.line(d, cx+math.cos(b)*rr, cy+math.sin(b)*rr, cx+math.cos(b+1)*rr, cy+math.sin(b+1)*rr, 1.3, .3)
        s.ink(m, s.t['ink'])
    def flame(s, x, y, k=1.0):
        """Falling fire: watercolor body, dark pen licks on top. y = lowest point."""
        e = s.r.uniform
        s.wash([(x,y-30*k,30*k,34*k)]+[(x+e(-7,7),y-(52+24*i)*k,(27-3.4*i)*k,30*k) for i in range(6)], s.t['dwash'], .95, .45, .5)
        s.wash([(x,y-24*k,17*k,20*k)], (240,90,30), .7, .4)
        P = [(-4,0),(-22,-14),(-29,-38),(-22,-66),(-26,-92),(-12,-76),(-9,-112),(-1,-138),(3,-104),(12,-84),(23,-112),(21,-72),(30,-44),(24,-16),(8,-1)]
        P = [(x+a*k+e(-2,2), y+b*k+e(-2,2)) for a, b in P]; Q = []
        for i in range(len(P)):                                       # round it a little
            a, b, c = P[i-1], P[i], P[(i+1)%len(P)]; Q += [((a[0]+3*b[0])/4,(a[1]+3*b[1])/4), b, ((c[0]+3*b[0])/4,(c[1]+3*b[1])/4)]
        s.hatch([(x+6*k,y-2),(x+28*k,y-20*k),(x+24*k,y-60*k),(x+12*k,y-50*k)], 70, 3.4, 1, .8, passes=1, length=(10,30)); s.outline(Q, 2.8, twice=False)
        m = s.layer(); d = ImageDraw.Draw(m)
        for i in range(5): X = x+e(-22,22); Y = y-e(130,150)*k; s.line(d, X, Y, X+e(-2,2), Y-e(20,60), 1.5, .5, 190)
        s.ink(m, s.t['ink'], .8)
    def rock(s, x, y, R=42):
        """Rough falling rock with facets. (x,y) = centre."""
        n = 8; P = []
        for i in range(n): a = i/n*6.283-.35; q = R*s.r.uniform(.82,1.12); P.append((x+math.cos(a)*q*1.15, y+math.sin(a)*q*.9))
        s.ink(s.poly_mask(P), PAPER); c = (x-R*.12, y-R*.18); lit = max(range(n), key=lambda i: -P[i][1]-P[i][0]*.4)
        for i in range(n):
            a, b = P[i], P[(i+1)%n]; my = (a[1]+b[1])/2-y+((a[0]+b[0])/2-x)*.5
            if my > -R*.25: s.hatch([c,a,b], 64 if my < R*.5 else 50, 4.2 if my < R*.4 else 2.6, 1.1, .9, col=s.t['ink'] if my > R*.4 else None, passes=1, length=(12,40))
        for i in range(0, n, 1): s.outline([c, P[i]], 1.5, close=False, twice=False)
        s.outline(P, 3.6)
        m = s.layer(); d = ImageDraw.Draw(m)
        for i in range(6): X = x+s.r.uniform(-R,R); s.line(d, X, y-R*1.2, X, y-R*1.2-s.r.uniform(24,70), 1.6, .5, 190)
        s.ink(m, s.t['ink'], .8)
    def path(s, P, n=13):
        m = s.layer(); d = ImageDraw.Draw(m)
        for k in range(1, n):
            t = k/n; x = (1-t)**2*P[0][0]+2*t*(1-t)*P[1][0]+t*t*P[2][0]; y = (1-t)**2*P[0][1]+2*t*(1-t)*P[1][1]+t*t*P[2][1]
            q = 4.2-k/n*1.2; d.ellipse([(x-q)*SS,(y-q)*SS,(x+q)*SS,(y+q)*SS], fill=255)
        s.ink(m, s.t['ink'], .8)
    def hero(s, J, look=(0,-1), k=1.0, mouth='o'):
        """J: dict of joints. Heavy solid pen, white halo so he is always the clearest thing."""
        bones = [('neck','hip'),('neck','e1'),('e1','h1'),('neck','e2'),('e2','h2'),('hip','k1'),('k1','f1'),('hip','k2'),('k2','f2')]
        halo = s.layer(); d = ImageDraw.Draw(halo); hx, hy = J['head']; R = 17*k
        for a, b in bones: s.line(d, *J[a], *J[b], 15*k, 0, over=2)
        d.ellipse([(hx-R-5)*SS,(hy-R-5)*SS,(hx+R+5)*SS,(hy+R+5)*SS], fill=255); s.ink(halo, PAPER, .95)
        m = s.layer(); d = ImageDraw.Draw(m)
        for a, b in bones:
            s.line(d, *J[a], *J[b], 6.5*k, .4, over=1, even=True); s.line(d, *J[a], *J[b], 3*k, 1.8, over=2)
        for n in ('h1','h2','f1','f2'): x, y = J[n]; q = 5*k; d.ellipse([(x-q)*SS,(y-q)*SS,(x+q)*SS,(y+q)*SS], fill=255)
        s.ink(m, s.t['ink'])
        c = s.layer(); d = ImageDraw.Draw(c); d.ellipse([(hx-R)*SS,(hy-R)*SS,(hx+R)*SS,(hy+R)*SS], fill=255); s.ink(c, (255,255,255))
        m = s.layer(); d = ImageDraw.Draw(m)
        for z in range(2):
            for i in range(20):
                a, b = i/20*6.283, (i+1.15)/20*6.283; g = R+s.r.uniform(-.7,.7); s.line(d, hx+math.cos(a)*g, hy+math.sin(a)*g, hx+math.cos(b)*g, hy+math.sin(b)*g, 4*k, .1, even=True)
        for i in (-1,1):
            ex, ey = hx+i*6*k+look[0]*3, hy-2*k+look[1]*3; d.ellipse([(ex-2.6*k)*SS,(ey-3.6*k)*SS,(ex+2.6*k)*SS,(ey+3.6*k)*SS], fill=255)
            s.line(d, ex-4*k, ey-(6+i*2)*k-2, ex+4*k, ey-(6-i*2)*k-2, 1.8*k, .1)
        if mouth == 'o': d.ellipse([(hx-3*k)*SS,(hy+6*k)*SS,(hx+3*k)*SS,(hy+12*k)*SS], outline=255, width=int(2*SS*k))
        s.ink(m, s.t['ink'])
    def save(s, name):
        im = s.im.resize((W,H), Image.LANCZOS); g = s.n.normal(0, 1.6, (H,W,1)); Image.fromarray(np.clip(np.asarray(im,'f')+g,0,255).astype('u1')).save(name)

FOUR = [[(.5,0),(.76,0),(.76,.66),(.95,.66),(.95,.86),(.76,.86),(.76,1.12),(.52,1.12),(.52,.86),(0,.86),(0,.68)]]
HANG = dict(head=(425,690), neck=(420,710), hip=(424,752), e1=(402,690), h1=(393,662), e2=(446,726), h2=(462,706), k1=(410,776), f1=(420,800), k2=(442,770), f2=(446,798))

BLAST = dict(head=(452,560), neck=(462,580), hip=(486,616), e1=(436,590), h1=(416,570), e2=(486,566), h2=(500,540), k1=(470,642), f1=(474,668), k2=(512,632), f2=(536,642))
ROCK = dict(head=(505,683), neck=(500,703), hip=(504,745), e1=(482,683), h1=(478,655), e2=(526,719), h2=(542,699), k1=(490,769), f1=(500,793), k2=(522,763), f2=(526,791))

def scene(n, seed=4):
    p = Pen(n, seed); p.paper()
    if n == 2:
        p.wash([(585,850,92,80),(560,780,60,56),(630,900,44,40)], p.t['dwash'], .85, .8); p.wash([(505,742,16,14),(640,742,12,12),(470,900,10,9),(548,960,12,10)], p.t['dwash'], .8, .5)
    p.wall(True); p.wall(False); p.goal(182); p.number(318, 42, 92, FOUR)
    p.block(350,330,520,384, chip=-26); p.block(49,490,200,546, cracks=1); p.block(49,1130,240,1186)
    p.block(330,985,480,1041, chip=24, stain=p.t['dwash'] if n == 2 else None)
    p.block(288,660,376,812, chip=22, cracks=2)
    if n == 1:
        p.block(540,850,646,906, cracks=3); p.spikes(546,662,842); p.dust(560,930,5,20)
        p.path([(585,800),(520,600),(474,690)]); p.hero(HANG); p.dust(388,652,4,16); p.dust(575,806,4,18)
    if n == 2:                                                        # a bomb block has just exploded
        for i in range(10):
            a = p.r.uniform(0,6.28); q = p.r.uniform(40,112); X, Y, z = 585+math.cos(a)*q*.8, 845+math.sin(a)*q, p.r.uniform(8,19); T = [(X+math.cos(b+a)*z,Y+math.sin(b+a)*z) for b in (0,1.7,3.2,4.9)]
            p.ink(p.poly_mask(T), PAPER); p.hatch(T,64,2.8,1.1,.9,passes=1,length=(8,20)); p.outline(T,2.6,twice=False)
        m = p.layer(); d = ImageDraw.Draw(m)
        for i in range(24): a = i/24*6.28; q = p.r.uniform(40,58); L = p.r.uniform(22,46); p.line(d, 585+math.cos(a)*q, 845+math.sin(a)*q, 585+math.cos(a)*(q+L), 845+math.sin(a)*(q+L), 3.2, .4)
        p.ink(m, p.t['danger']); p.outline([(420,972),(424,956),(438,952),(442,936)], 3.4, close=False)     # fuse of the next bomb
        m = p.layer(); d = ImageDraw.Draw(m)
        for i in range(8): a = i/8*6.28; p.line(d, 443+math.cos(a)*6, 930+math.sin(a)*6, 443+math.cos(a)*16, 930+math.sin(a)*16, 2.6, .2)
        for i in range(7): o = -24+i*8; p.line(d, 512+o*.9, 668-o*.4, 536+o*.9+p.r.uniform(10,24), 726-o*.4, 2.2, .6, 200)
        p.ink(m, p.t['danger']); p.hero(BLAST)
    if n == 3:
        p.block(540,850,646,906, cracks=2); p.flame(135,320); p.flame(596,560,.9); p.flame(228,1010,.95); p.rock(505,618,46); p.rock(150,760,34); p.hero(ROCK); p.dust(470,650,4,14)
    p.save(f'section-{n}.png')

if __name__ == '__main__':
    for n in ([int(a) for a in sys.argv[1:]] or [1,2,3]): scene(n)
