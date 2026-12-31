"""Makes the web build and the itch.io zip in one command.

  tools/.venv/Scripts/python tools/build.py test  step-2-grey-box     test build, with tuning panel and bot -> builds/step-2-grey-box/
  tools/.venv/Scripts/python tools/build.py final final               final build -> builds/final/ and builds/final/<name>.zip
"""
import os, re, shutil, subprocess, sys, time, zipfile
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VERSION = re.search(r'm_EditorVersion: (\S+)', open(f'{ROOT}/game/ProjectSettings/ProjectVersion.txt').read()).group(1)
UNITY = os.environ.get('UNITY_EXE') or rf'C:\Program Files\Unity\Hub\Editor\{VERSION}\Editor\Unity.exe'

def unity(method, *args, log='unity.log', limit=1500):
    path = f'{ROOT}/game/Logs/{log}'; os.makedirs(os.path.dirname(path), exist_ok=True); t = time.time()
    cmd = [UNITY, '-batchmode', '-projectPath', f'{ROOT}/game', '-buildTarget', 'WebGL', '-executeMethod', method, '-logFile', path, *args]
    p = subprocess.Popen(cmd)
    try: p.wait(limit)
    except subprocess.TimeoutExpired: subprocess.run(['taskkill', '/F', '/T', '/PID', str(p.pid)], capture_output=True); print('stopped after', limit, 's')
    r = p
    text = open(path, encoding='utf8', errors='ignore').read()
    errors = sorted(set(re.findall(r'.*error CS\d+.*', text)))
    print(f'{method}: exit {r.returncode}, {time.time()-t:.0f} s'); [print('  ', e) for e in errors[:20]]
    return r.returncode, text

def check_folder(out):
    files = [os.path.join(d, f) for d, _, fs in os.walk(out) for f in fs]
    size = sum(map(os.path.getsize, files))
    assert os.path.exists(f'{out}/index.html'), 'index.html is missing'
    assert len(files) <= 1000 and size < 500e6 and max(map(os.path.getsize, files)) < 200e6, 'too big for itch.io'
    return files, size

def make(kind, name):
    out = f'{ROOT}/builds/{name}' + ('/web' if kind == 'final' else '')
    code, text = unity('Slap.EditorTools.WebBuild.FromCommandLine', '-out', out, '-kind', kind, log='build.log')
    m = re.search(r'\[WebBuild\] (.*)', text); print(m.group(1) if m else 'no result line, see game/Logs/build.log')
    if code: sys.exit(1)
    if kind != 'final':                                       # the tuning panel lives outside the game, so it can never be in the final build
        shutil.copy(f'{ROOT}/tools/web/tune.js', out)
        h = open(f'{out}/index.html', encoding='utf8').read()
        open(f'{out}/index.html', 'w', encoding='utf8').write(h.replace('</body>', '<script src="tune.js"></script>\n</body>'))
    files, size = check_folder(out)
    game = re.search(r'Working = "([^"]+)"', open(f'{ROOT}/game/Assets/Core/GameName.cs', encoding='utf8').read()).group(1)
    z = f'{ROOT}/builds/{name}/{re.sub(r"[^a-z0-9]+", "-", game.lower()).strip("-")}.zip' if kind == 'final' else f'{ROOT}/builds/{name}.zip'
    with zipfile.ZipFile(z, 'w', zipfile.ZIP_DEFLATED) as f:
        for p in files: f.write(p, os.path.relpath(p, out).replace('\\', '/'))
    assert 'index.html' in zipfile.ZipFile(z).namelist(), 'index.html is not at the top of the zip'
    print(f'{len(files)} files, {size/1e6:.1f} MB, zip {os.path.getsize(z)/1e6:.1f} MB -> {z}')

if __name__ == '__main__': make(sys.argv[1] if len(sys.argv) > 1 else 'test', sys.argv[2] if len(sys.argv) > 2 else 'test')
