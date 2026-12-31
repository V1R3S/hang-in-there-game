"""Makes every sound of the game with maths (no samples, no licence problems) -> audio/sfx, audio/music, and trimmed copies in game/Assets/Audio.
A file in assets/generated/audio/ with the same name replaces the made one (that is how sounds from ChatGPT come in)."""
import os, shutil, wave
import numpy as np
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); SR = 44100; R = np.random.default_rng(4)
def t(d): return np.arange(int(d * SR)) / SR
def env(x, a=.002, d=.1, p=1.0): n = len(x); k = np.arange(n) / SR; return x * np.minimum(1, k / a) * np.exp(-k / d * p)
def sweep(f0, f1, d, shape=1.0): k = t(d); q = (k / d) ** shape; return np.sin(2 * np.pi * np.cumsum(f0 * (f1 / f0) ** q) / SR)
def noise(d): return R.uniform(-1, 1, int(d * SR))
def band(x, lo, hi):
    f = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1 / SR); m = 1 / (1 + (np.maximum(lo, 1) / np.maximum(q, 1)) ** 6) / (1 + (q / hi) ** 6); return np.fft.irfft(f * m, len(x))
def scratch(d, lo, hi, grains, a=.002, dec=.05):                      # paper and pen: many tiny grains
    x = np.zeros(int(d * SR))
    for i in range(grains):
        g = env(noise(.012), .0005, .003); p = int(R.uniform(0, max(1, len(x) - len(g)))); x[p:p + len(g)] += g * R.uniform(.3, 1)
    return env(band(x, lo, hi), a, dec)
def mix(*parts):                                                       # (start seconds, sound, volume)
    n = max(int(s * SR) + len(x) for s, x, v in parts); o = np.zeros(n)
    for s, x, v in parts: i = int(s * SR); o[i:i + len(x)] += x * v
    return o
def pluck(f, d=.42, bright=1.0):                                       # soft music box
    k = t(d); x = np.sin(2 * np.pi * f * k) + .42 * bright * np.sin(2 * np.pi * f * 3.01 * k) * np.exp(-k / .035) + .16 * bright * np.sin(2 * np.pi * f * 5.4 * k) * np.exp(-k / .016) + .2 * np.sin(2 * np.pi * 2 * f * k) * np.exp(-k / .09)
    x *= np.exp(-k / .11) * np.minimum(1, k / .0015); x[-600:] *= np.linspace(1, 0, 600); return x + mix((0, env(band(noise(.01), 2000, 9000), .0003, .002), .08 * bright), (0, np.zeros(len(x)), 1))[:len(x)]
def tone(f, d, dec, a=.002): return env(np.sin(2 * np.pi * f * t(d)), a, dec)
def knock(f, d=.09, dec=.02): return env(sweep(f * 1.5, f, d, .3), .0005, dec) + .35 * env(band(noise(d), 800, 5000), .0003, .006)
NOTES = [261.63, 311.13, 349.23, 392.00, 466.16, 523.25, 622.25, 830.61 / 1.0594631]            # C4 Eb4 F4 G4 Bb4 C5 Eb5 G5

def all_sounds():
    S = {}
    S['throw'] = mix((0, env(band(noise(.16), 700, 3600) * np.linspace(.3, 1, int(.16 * SR)), .012, .06), 1.0), (0, env(sweep(260, 620, .11), .004, .05), .35))
    S['land_soft'] = mix((0, knock(150, .1, .025), .8), (0, scratch(.09, 900, 5000, 16, .001, .03), .5))
    S['land_hard'] = mix((0, knock(95, .16, .045), 1.0), (0, scratch(.18, 500, 4500, 50, .001, .06), .8))
    S['catch'] = mix((0, knock(420, .06, .012), .9), (0, env(band(noise(.05), 1500, 7000), .0005, .012), .7), (.012, tone(784, .1, .03), .25))
    S['catch_perfect'] = mix((0, knock(420, .06, .012), .7), (0, pluck(1046.5, .35), .55), (.045, pluck(1567.98, .4), .5))
    S['slip'] = mix((0, env(sweep(900, 320, .2, .7), .004, .11), .35), (0, scratch(.2, 1500, 8000, 60, .002, .1), .7))
    S['whiff'] = mix((0, env(band(noise(.09), 1200, 5200), .006, .025), .8), (.075, env(band(noise(.09), 1000, 4200), .006, .022), .6))
    n = int(.8 * SR); x = band(noise(.8 + .1), 1400, 6500); g = np.repeat(R.uniform(.35, 1, 200), n // 200 + 60)[:len(x)]; x = x * band(g, 0, 60)[:len(x)] if False else x * np.interp(np.arange(len(x)), np.arange(0, len(x), 250), R.uniform(.3, 1, len(np.arange(0, len(x), 250)))); f = int(.1 * SR); y = x[:n].copy(); y[:f] = y[:f] * np.linspace(0, 1, f) + x[n:n + f] * np.linspace(1, 0, f); S['slide'] = y * .5
    S['spike_warn'] = mix(*[(i * .055, knock(260 + i * 14, .05, .01), .35 + i * .07) for i in range(7)])
    S['spike_out'] = mix((0, env(sweep(500, 2600, .06), .001, .03), .5), (0, env(band(noise(.12), 2500, 11000), .0005, .03), .9), (.01, knock(180, .1, .03), .8))
    S['bomb_beep'] = mix((0, tone(1180, .09, .04), .6), (0, tone(2360, .06, .015), .2))
    S['bomb_boom'] = mix((0, env(sweep(150, 38, .5, .5), .001, .16), 1.2), (0, env(band(noise(.5), 60, 1800), .001, .1), 1.1), (.02, scratch(.45, 900, 6000, 120, .001, .16), .8))
    S['blast_throw'] = mix((0, env(sweep(180, 1250, .34, .6), .004, .17), .5), (0, env(band(noise(.36), 600, 5000), .02, .14), .9), (.03, pluck(783.99, .3), .35), (.09, pluck(1174.66, .3), .35))
    S['fire_warn'] = mix((0, env(band(noise(.3), 500, 3800) * np.linspace(1, .4, int(.3 * SR)), .03, .15), .6), (0, env(sweep(720, 300, .28), .02, .14), .22))
    S['fire_hit'] = mix((0, env(band(noise(.28), 900, 7500), .002, .08), .9), (0, knock(130, .1, .03), .5))
    S['rock_break'] = mix((0, knock(210, .09, .02), .9), (.03, knock(290, .08, .015), .7), (.06, knock(240, .08, .015), .5), (0, scratch(.25, 900, 6000, 60, .001, .1), .8))
    S['line_cross'] = mix(*[(i * .055, pluck(f, .42), .6) for i, f in enumerate((523.25, 622.25, 783.99, 1046.5, 1244.5))], (0, env(band(noise(.55), 700, 5200) * np.sin(np.linspace(0, np.pi, int(.55 * SR))), .05, .6), .32))
    for i, f in ((4, 700), (3, 790), (2, 890), (1, 1050)): S[f'clock_tick_{i}'] = mix((0, knock(f, .06, .012), .55 + (4 - i) * .13), (0, tone(f * 1.5, .07, .02), .16 + (4 - i) * .06))
    S['death_spike'] = mix((0, env(sweep(420, 900, .06), .001, .04), .6), (.05, np.concatenate([env(np.sin(2 * np.pi * 220 * t(.5) + 9 * np.sin(2 * np.pi * 17 * t(.5)) * np.exp(-t(.5) / .15)), .001, .13)]), .8))
    S['death_bomb'] = mix((.16, env(sweep(1500, 420, .5, .8) * (1 + .3 * np.sin(2 * np.pi * 14 * t(.5))), .01, .3), .32), (.05, scratch(.3, 500, 3000, 50, .001, .12), .5))
    S['death_fire'] = mix((0, env(band(noise(.5), 1500, 9000) * (1 + np.sin(2 * np.pi * 22 * t(.5))) * .5, .01, .22), .9), (0, env(sweep(620, 980, .3) * (1 + .5 * np.sin(2 * np.pi * 19 * t(.3))), .01, .16), .25), (.48, env(band(noise(.3), 300, 2200), .01, .09), .8))
    S['death_fall'] = env(sweep(980, 210, .75, .8) * (1 + .12 * np.sin(2 * np.pi * 7 * t(.75))), .012, .42) * .55
    S['death_clock'] = mix((0, tone(392, .24, .1), .5), (.16, tone(311, .24, .1), .5), (.34, tone(233, .4, .16), .55), (.62, knock(110, .14, .04), .8))
    S['heart_break'] = mix((0, knock(620, .05, .01), .6), (.035, env(band(noise(.16), 2600, 10000), .0005, .035), .7), (.05, tone(180, .16, .05), .4))
    S['card_in'] = mix((0, env(band(noise(.2), 900, 6500) * np.linspace(.2, 1, int(.2 * SR)), .03, .1), .7), (.17, knock(170, .08, .02), .6))
    S['button_down'] = mix((0, knock(240, .06, .012), .8), (0, scratch(.04, 1500, 6000, 8, .001, .01), .5)); S['button_up'] = mix((0, knock(360, .05, .01), .6), (.004, tone(720, .06, .014), .18))
    S['play_slam'] = mix((0, env(sweep(170, 48, .3, .4), .001, .08), 1.1), (0, scratch(.3, 500, 5000, 90, .001, .09), .9), (0, knock(140, .12, .035), .8))
    S['new_best'] = mix(*[(i * .085, pluck(f, .42), .55) for i, f in enumerate((783.99, 932.33, 1046.5, 1567.98))]); S['win'] = mix(*[(i * .1, pluck(f, .42), .6) for i, f in enumerate((523.25, 622.25, 783.99, 1046.5, 783.99, 1046.5, 1244.5, 1567.98))], (.8, pluck(2093, .42), .4))
    M = {f'note{i}': pluck(f, .42) for i, f in enumerate(NOTES)}; M['click'] = env(band(noise(.03), 5000, 12000), .0003, .005); M['tap'] = mix((0, env(sweep(210, 120, .07, .4), .0008, .02), 1), (0, env(band(noise(.02), 1500, 5000), .0003, .003), .3))
    return S, M

def trim(x):                                                           # no silence at the start, no click at the end
    a = np.abs(x) > .008 * np.abs(x).max(); i = max(0, int(np.argmax(a)) - 20); x = x[i:].copy(); n = min(200, len(x)); x[-n:] *= np.linspace(1, 0, n); return x
def save(path, x): os.makedirs(os.path.dirname(path), exist_ok=True); w = wave.open(path, 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()); w.close()
def load(path):
    w = wave.open(path); n = w.getsampwidth(); d = np.frombuffer(w.readframes(w.getnframes()), 'u1'); c, sr = w.getnchannels(), w.getframerate()
    if n == 2: x = d.view('<i2') / 32768
    elif n == 3: q = d.reshape(-1, 3).astype('i4'); x = ((q[:, 0] | q[:, 1] << 8 | q[:, 2] << 16) << 8 >> 8) / 8388608
    elif n == 4: x = d.view('<i4') / 2147483648
    else: x = d / 128 - 1
    x = x.reshape(-1, c).mean(1); return x if sr == SR else np.interp(np.arange(int(len(x) * SR / sr)) * sr / SR, np.arange(len(x)), x)
def main():
    S, M = all_sounds(); own = f'{ROOT}/assets/generated/audio'; got = 0
    for folder, group in (('sfx', S), ('music', M)):
        for n, x in group.items():
            x = x if n == 'slide' else trim(x); x = x / max(1e-6, np.abs(x).max()) * (.9 if n in ('bomb_boom', 'play_slam', 'spike_out') else .72); raw = f'{ROOT}/audio/{folder}/{n}.wav'; save(raw, x)
            mine = f'{own}/{n}.wav'
            if os.path.exists(mine): y = load(mine); y = y if n == 'slide' else trim(y); x = y / max(1e-6, np.abs(y).max()) * .75; got += 1
            save(f'{ROOT}/game/Assets/Audio/{n}.wav', x)
    print(f'{len(S)} sounds and {len(M)} notes, {got} replaced by files from {own}')
if __name__ == '__main__': main()
