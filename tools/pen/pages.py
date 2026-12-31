"""The paper behind everything: white, with a few pale diagonal brush strokes and very thin far-away blocks."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image
from ink import Sheet, OUT, PAPER, THEMES

def strokes(seed, W, H):
    """0..1 density of the pale brush. Repeats from top to bottom."""
    n = np.random.default_rng(seed); w, h = W, H
    D = int(math.hypot(w, h) * 1.3); ang = 24
    a = Image.fromarray((n.random((D // 9, 7)) * 255).astype('u1')).resize((D, D), Image.BICUBIC)
    b = Image.fromarray((n.random((D // 34, 4)) * 255).astype('u1')).resize((D, D), Image.BICUBIC)
    c = Image.fromarray((n.random((D // 3, 22)) * 255).astype('u1')).resize((D, D), Image.BICUBIC)
    f = np.asarray(Image.blend(Image.blend(a, b, .5), c, .18).rotate(ang, Image.BICUBIC).crop(((D - w) // 2, (D - h) // 2, (D - w) // 2 + w, (D - h) // 2 + h)), 'f4') / 255
    g = Image.fromarray((n.random((6, 4)) * 255).astype('u1')).resize((w, h), Image.BICUBIC); area = np.clip((np.asarray(g, 'f4') / 255 - .5) * 3.0, 0, 1)
    d = np.clip((f - .43) * 3.6, 0, 1) * area
    k = int(h * .16); t = np.linspace(0, 1, k)[:, None]; out = d.copy(); out[:k] = d[:k] * t + d[-k:] * (1 - t)      # hide the seam
    return out[:h - k]

def page(t):
    """A whole page as a picture, only for previews"""
    W, H = int(720 * OUT), int(1280 * OUT); d = strokes(t * 11 + 3, W // 2, int(H // 2 / .84) + 2)
    d = np.asarray(Image.fromarray((d * 255).astype('u1')).resize((W, H), Image.BICUBIC), 'f4')[..., None] / 255 * .62
    p, c = np.array(PAPER, 'f4') / 255, np.array(THEMES[t]['pale'], 'f4') / 255
    return p * (1 - d + d * c)
