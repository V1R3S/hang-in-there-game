"""Everything that has to run after a change, in the right order.

  tools\\make            check the level, make sounds, draw the art, put it into the Unity project, run the rule tests
  tools\\make final      the same, and then the final web build and the zip in builds/final/  (about 12 minutes)
  tools\\make page       only the pictures for the itch.io page (about 1 minute)
  tools\\make level      only the level check (a few seconds)
"""
import os, subprocess, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build
R = build.ROOT; PY = sys.executable; SDK = os.path.join(os.path.dirname(build.UNITY), 'Data', 'DotNetSdk', 'dotnet.exe')
os.environ.update(PYTHONUTF8='1', DOTNET_CLI_TELEMETRY_OPTOUT='1', DOTNET_NOLOGO='1')

def go(title, cmd, cwd=R):
    print(f'\n== {title}', flush=True)
    if subprocess.run(cmd, cwd=cwd).returncode: sys.exit(f'STOPPED: {title} did not work. Nothing after this step was done.')

def level():
    go('building the level checker', [SDK, 'build', 'tools/sim/sim.csproj', '-c', 'Release', '-v', 'q', '-clp:ErrorsOnly'])
    go('the bot climbs every section', [SDK, 'tools/sim/bin/Release/net8.0/sim.dll', 'check'])

def tests():
    print('\n== rule tests in Unity', flush=True); out = f'{R}/tools/out/tests.xml'
    if os.path.exists(out): os.remove(out)
    subprocess.run([build.UNITY, '-batchmode', '-projectPath', f'{R}/game', '-buildTarget', 'WebGL', '-runTests', '-testPlatform', 'EditMode', '-testResults', out, '-logFile', f'{R}/game/Logs/tests.log'])
    if not os.path.exists(out): sys.exit('STOPPED: Unity did not run the tests. Is the project open in Unity? Close it and try again.')
    import xml.etree.ElementTree as E; r = E.parse(out).getroot(); print(f"{r.get('passed')} of {r.get('total')} tests passed")
    for c in r.iter('test-case'):
        if c.get('result') not in ('Passed', 'Skipped'): print('  FAILED', c.get('name'), '|', (c.findtext('failure/message') or '').strip()[:200])
    if r.get('failed') != '0': sys.exit(1)

if __name__ == '__main__':
    what = sys.argv[1] if len(sys.argv) > 1 else 'all'
    if what == 'page': go('pictures for the itch.io page', [PY, 'tools/itch.py']); sys.exit()
    level()
    if what == 'level': sys.exit()
    go('sounds and music', [PY, 'tools/make_sounds.py']); go('drawing the art (about 80 seconds)', [PY, 'tools/pen/bake.py'])
    code, _ = build.unity('Slap.EditorTools.CollectAssets.FromCommandLine')
    if code: sys.exit('STOPPED: Unity could not import the files. Is the project open in Unity? Close it and try again.')
    tests()
    go('pictures for the itch.io page', [PY, 'tools/itch.py'])
    if what == 'final': build.make('final', 'final')
    print('\nDone.')
