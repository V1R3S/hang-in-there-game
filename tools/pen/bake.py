"""Draws all art of the game and packs it for Unity:  game/Assets/Art/atlas-N.png, index.txt, page.png, noise.png
  bake.py            everything (uses all processor cores, about a minute)
  bake.py --title    only the pieces with the name of the game (after a rename)
Every block of level.txt gets its own drawing. The seed is its place in the level, so the same level always gives the same drawing."""
import json, math, os, re, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from multiprocessing import Pool
import numpy as np
from PIL import Image
import ink, shapes as S, letters as L, ui, pages, forms as F
from ink import OUT
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..'))
ART, CACHE = f'{ROOT}/game/Assets/Art', f'{ROOT}/tools/out/bake'
PAGE = 2048; FR = 1; MOVE = 3            # FR: one drawing per thing, the page stands still. Only a few things (MOVE versions) flicker
TEXT_SIZE = 40; NUM = 230

def title():
    g = open(f'{ROOT}/game/Assets/Core/GameName.cs', encoding='utf8').read(); return re.search(r'Title = "([^"]+)"', g).group(1).upper()

def read_level():
    """same reading as Level.cs: rectangles of equal signs, in u. A block of one row is a thin ledge. Returns boxes with their zone, the line heights and the bottom"""
    rows, marks, room = [], [], None
    for raw in open(f'{ROOT}/game/Assets/Level/level.txt', encoding='utf8'):
        s = raw.strip()
        if not s or s[0] == ';': continue
        if s[0] == '@':
            w = s[1:].split()
            if w[0] == 'practice': room = []; continue
            if w[0] == 'goal': marks.append((len(rows), -1))
            if w[0] == 'line': marks.append((len(rows), int(w[1]) if len(w) > 1 else 0))
            continue
        if room is not None: room.append(s); continue
        rows.append(s)
    marks.reverse(); zero = marks[0][0]; lines = [(zero - m[0]) * 8 for m in marks]; zones = []; z = 1
    for m in marks[:-1]: z = m[1] if m[1] > 0 else z; zones.append(z)
    def zone(y): return zones[max(0, max(i for i, l in enumerate(lines[:-1]) if y >= l or i == 0))]
    done = set(); out = []
    for r, row in enumerate(rows):
        for c, ch in enumerate(row):
            if (r, c) in done or ch in '.|': continue
            c1 = c
            while c1 + 1 < 22 and row[c1 + 1] == ch and (r, c1 + 1) not in done: c1 += 1
            r1 = r
            while r1 + 1 < len(rows) and all(rows[r1 + 1][k] == ch for k in range(c, c1 + 1)): r1 += 1
            done |= {(a, b) for a in range(r, r1 + 1) for b in range(c, c1 + 1)}
            y1 = (zero - r) * 8; y0 = (zero - r1 - 1) * 8 if r1 > r else y1 - 4
            out.append(dict(x0=c * 8, x1=(c1 + 1) * 8, y1=y1, y0=y0, ch=ch, sec=zone(y1 - 1)))
    # the practice room: its lowest row stands on the floor. Its pictures are called p..., so they never mix with the level
    room = [list(r) for r in (room or [])]
    for r, row in enumerate(room):
        for c, ch in enumerate(row):
            if ch in '.| ': continue
            c1 = c
            while c1 + 1 < 22 and row[c1 + 1] == ch: c1 += 1
            r1 = r
            while r1 + 1 < len(room) and all(room[r1 + 1][k] == ch for k in range(c, c1 + 1)): r1 += 1
            for a in range(r, r1 + 1):
                for k in range(c, c1 + 1): room[a][k] = '.'
            y1 = (len(room) - r) * 8; y0 = (len(room) - r1 - 1) * 8 if r1 > r else y1 - 4
            out.append(dict(x0=c * 8, x1=(c1 + 1) * 8, y1=y1, y0=y0, ch=ch, sec=1, room=True))
    return out, lines, (zero - len(rows)) * 8

# ---- one job = one picture. pivot = the point (0,0) of the sheet. A 4th number makes the picture smaller (lines get thinner with it)
def job(j):
    name, kind, a = j[:3]; k = j[3] if len(j) > 3 else 1
    f = JOBS[kind](*a); s = f[0] if isinstance(f, tuple) else f
    w = s.weights(); px, py = -s.x0 * OUT, -s.y0 * OUT
    if k != 1:
        W, H = max(1, round(w.shape[1] * k)), max(1, round(w.shape[0] * k))
        w = np.dstack([np.asarray(Image.fromarray(w[..., c]).resize((W, H), Image.LANCZOS), 'f4') for c in range(4)]).clip(0, 1); px *= k; py *= k
    al = w.max(2); ys, xs = np.where(al > .02)
    if len(ys) == 0: return None
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    adv = (f[1] if isinstance(f, tuple) else 0) * k
    return name, (w[y0:y1, x0:x1] * 15 + .5).astype('u1'), float(px - x0), float(py - y0), adv

JOBS = dict(block=F.block, ground=F.ground, wall=F.wall, goal=F.line10, spikes=F.spike_row, flame=F.flame, core=F.flame_core, rock=F.rock, heart=F.heart, fuse=F.fuse, spark=F.spark,
    pause=F.pause, rule=F.rule, icon=F.icon, touch=F.touch, heartfull=F.heart_full, card=F.card, cardfill=F.cardfill, cardman=F.cardman, doodle=F.doodle, glyph=L.glyph, big=L.big, dust=S.dust,
    ring=ui.ring, burst=ui.burst, puff=ui.puff, bit=ui.bit, speed=ui.speed, splash=ui.splash, drop=ui.drop, confetti=ui.confetti, marker=ui.marker, ash=ui.ash, watch=ui.watch)
SMALL = .6                                    # the effects were drawn for the big stickman of the first version

def title_jobs(): return []

def all_jobs():
    J = []; boxes, lines, bottom = read_level()
    for b in boxes:
        w, h = (b['x1'] - b['x0']) * 4, int((b['y1'] - b['y0']) * 4 - 3); n = f"{b['x0']}_{b['y1']}"; pre = 'p' if b.get('room') else 'b'
        for f in range(FR): J.append((f'b{n}_{f}', 'ground', (w, n, f)) if w > 600 and h > 100 else (f'{pre}{n}_{f}', 'block', (w, h, n if pre == 'b' else 'p' + n, f, b['ch'] == 'B')))
    for i in range(9):
        for f in range(FR): J += [(f'wl{i}_{f}', 'wall', (320, True, f'l{i}', f)), (f'wr{i}_{f}', 'wall', (320, False, f'r{i}', f))]
    need = {10} | {(b['x1'] - b['x0']) // 8 for b in boxes if b['ch'] == '=' and b['sec'] == 1} | {(b['y1'] - b['y0']) // 8 for b in boxes if b['ch'] == '=' and b['sec'] == 1 and b['y1'] - b['y0'] >= 8}
    for f in range(FR):
        J += [(f'spikes{n}_{f}', 'spikes', (n * 32, f'sp{n}', f)) for n in need]
        J += [(f'goal_{f}', 'goal', (3, f)), (f'heart_{f}', 'heart', (1, f)), (f'fuse_{f}', 'fuse', (1, f)), (f'pause_{f}', 'pause', (f,)), (f'ash_{f}', 'ash', (f,), SMALL), (f'watch_{f}', 'watch', (f,), SMALL)]
        J += [(f'heartfull_{f}', 'heartfull', (1, f)), (f'heartline_{f}', 'heart', (7, f, None, 1.75)), (f'cardplay_{f}', 'card', (320, 92, 'p', f)), (f'cardhalf_{f}', 'card', (152, 64, 'h', f))] + [(f'doodle{i}_{f}', 'doodle', (i, f)) for i in range(6)]
        J += [(f'rule_{f}', 'rule', (240, f)), (f'touch0_{f}', 'touch', (0, f)), (f'touch1_{f}', 'touch', (1, f))]
        J += [(f'rock{v}_{f}', 'rock', (v + 1, f)) for v in range(3)]
        J += [(f'd{c}_{f}', 'big', (c, NUM, 3.2, 1, f)) for c in '0123456789']
        J += [(f'h{c}_{f}', 'big', (c, NUM, 6.0, 2, f)) for c in '0123456789.%+:']
        J += [(f'{k}{st}_{f}', 'icon', (k, st, f)) for k in ('music', 'sfx') for st in range(3)]
    J += [(f'cardfill_{f}', 'cardfill', (320, 92, 'pf', f)) for f in range(FR)] + [('cardbig', 'card', (580, 800, 'big', 0)), ('cardman0', 'cardman', (0,)), ('cardman1', 'cardman', (1,)), ('cardledge', 'block', (220, 13, 'cl', 0)), ('cardwall', 'block', (30, 190, 'cw', 0)), ('cardline', 'goal', ('cl', 0, 0, 300))]
    J += [('heart_l', 'heart', (1, 0, 'l')), ('heart_r', 'heart', (1, 0, 'r'))]
    for f in range(MOVE): J += [(f'spark_{f}', 'spark', (1, f)), (f'marker_{f}', 'marker', (f,), SMALL)]
    for i in range(4): J += [(f'flame{i}', 'flame', (1, i)), (f'core{i}', 'core', (1, i)), (f'dust{i}', 'dust', (i, 0, 6, 16, 1.0), SMALL), (f'puff{i}', 'puff', (i,), SMALL), (f'drop{i}', 'drop', (i,), SMALL), (f'rockbit{i}', 'bit', (f'r{i}', 17), SMALL), (f'crumb{i}', 'bit', (f'c{i}', 5), .7)]
    for i in range(6): J += [(f'bit{i}', 'bit', (i, 14), SMALL), (f'confetti{i}', 'confetti', (i,), SMALL)]
    for i in range(3): J += [(f'splash{i}', 'splash', (i + 1, 110), SMALL), (f'burst{i}', 'burst', (i, 60), SMALL), (f'speed{i}', 'speed', (i,), SMALL)]
    for i in range(2): J += [(f'ring{i}', 'ring', (i,), SMALL), (f'burstbig{i}', 'burst', (f'b{i}', 120, 26, 5), SMALL), (f'dustbig{i}', 'dust', (f'b{i}', 0, 9, 26, 1.5), SMALL)]
    for c in L.G:
        for v in range(2): J.append((f'g{ord(c)}_{v}', 'glyph', (c, TEXT_SIZE, 3.3, v)))
    return J

# ---- packing
def pack(items):
    items.sort(key=lambda i: (not re.match(r'g\d+_', i[0]), -i[1].shape[0], -i[1].shape[1], i[0])); pages_, P = [], 3
    for it in items:
        h, w = it[1].shape[0] + P, it[1].shape[1] + P
        for n, pg in enumerate(pages_ + [None]):
            if pg is None: pg = dict(sky=[(0, 0, PAGE)], put=[]); pages_.append(pg)
            best = None
            for i, (x, y, l) in enumerate(pg['sky']):                       # skyline: lowest place that fits
                if x + w > PAGE: continue
                k, top, left = i, 0, w
                while left > 0: top = max(top, pg['sky'][k][1]); left -= pg['sky'][k][2] - (0 if k > i else 0); k += 1
                if top + h <= PAGE and (best is None or top < best[1]): best = (x, top)
            if best is None: continue
            x, y = best; new = [(x, y + h, w)]
            for a, b, l in pg['sky']:
                if a < x: new.append((a, b, min(l, x - a)))
                if a + l > x + w: q = max(a, x + w); new.append((q, b, a + l - q))
            pg['sky'] = sorted(new); pg['put'].append((it, x, y)); break
    return pages_

def put_in_place(new):
    """First everything is drawn in a side folder, then it moves over. Windows sometimes locks a file for a moment, so try for a while."""
    for f in sorted(os.listdir(new)):
        for i in range(60):
            try: os.replace(f'{new}/{f}', f'{ART}/{f}'); break
            except OSError:
                if i == 59: sys.exit(f'{f} is locked by another program. The art is now half old, half new: run this again before you build.')
                time.sleep(.5)
def main():
    t = time.time(); os.makedirs(ART, exist_ok=True); os.makedirs(CACHE, exist_ok=True); J = all_jobs(); only = '--title' in sys.argv
    np_file = f'{CACHE}/all.npz'; old = {}
    if only and os.path.exists(np_file): old = {k: v for k, v in np.load(np_file, allow_pickle=True)['items']}; J = title_jobs(); old = {k: v for k, v in old.items() if not k.startswith('title')}
    names = [j[0] for j in J]; assert len(set(names)) == len(names), [n for n in names if names.count(n) > 1]
    big = sorted(J, key=lambda j: -(j[1] in ('ground', 'goal', 'wall', 'splash', 'big')))
    with Pool(min(16, os.cpu_count())) as p: res = [r for r in p.imap_unordered(job, big, 1) if r]
    old.update({r[0]: r for r in res}); np.savez(np_file, items=np.array([(k, v) for k, v in old.items()], dtype=object)); items = list(old.values())
    pg = pack(items); lines = [f'; made by tools/pen/bake.py: name, atlas, x, y (from the top), width, height, pivot x, pivot y (from the top), step to the next letter. All in pixels at {OUT} x']
    for f in os.listdir(ART):
        if re.match(r'atlas-\d+\.png$', f) and int(re.findall(r'\d+', f)[0]) >= len(pg): os.remove(f'{ART}/{f}'); os.path.exists(f'{ART}/{f}.meta') and os.remove(f'{ART}/{f}.meta')
    new = f'{CACHE}/new'; os.makedirs(new, exist_ok=True); [os.remove(f'{new}/{f}') for f in os.listdir(new)]
    for n, q in enumerate(pg):
        used = max(b for a, b, l in q['sky']); H = 256
        while H < used: H *= 2
        im = np.zeros((H, PAGE, 4), 'u1')
        for it, x, y in q['put']: h, w = it[1].shape[:2]; im[y:y + h, x:x + w] = it[1] * 17; lines.append(f'{it[0]} {n} {x} {y} {w} {h} {it[2]:.1f} {it[3]:.1f} {it[4]:.1f}')
        Image.fromarray(im, 'RGBA').save(f'{new}/atlas-{n}.png')
    open(f'{new}/index.txt', 'w', newline='\n').write('\n'.join(lines) + '\n')
    if not only:
        W, H = 512, 1024; st = [np.asarray(Image.fromarray((pages.strokes(k, W, int(H / .84) + 2) * 255).astype('u1')).resize((W, H))) for k in (14, 25, 36)]
        Image.fromarray(np.dstack(st)).save(f'{new}/page.png')
        r = np.random.default_rng(5); N = 256; v = np.zeros((N, N), 'f4')
        for c, a in ((4, .4), (8, .28), (16, .16), (32, .1), (64, .06)):
            g = r.random((c, c)).astype('f4'); g = np.pad(g, ((2, 2), (2, 2)), 'wrap'); k = N // c; z = np.asarray(Image.fromarray(g).resize(((c + 4) * k,) * 2, Image.BICUBIC)); v += a * z[2 * k:2 * k + N, 2 * k:2 * k + N]
        v = (v - v.min()) / (v.max() - v.min()); Image.fromarray((v * 255).astype('u1')).save(f'{new}/noise.png')
    put_in_place(new)
    print(f'{len(items)} pictures in {len(pg)} atlases, {time.time() - t:.0f} s')

if __name__ == '__main__': main()
