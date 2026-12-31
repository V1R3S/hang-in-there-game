#!/bin/sh
# Run all rule tests in Unity (about 20 seconds).
cd "$(dirname "$0")/.." && mkdir -p tools/out && rm -f tools/out/tests.xml      # an old result must never look like a new one
"/c/Program Files/Unity/Hub/Editor/6000.6.9f1/Editor/Unity.exe" -batchmode -projectPath "$(cygpath -m "$PWD/game")" -buildTarget WebGL -runTests -testPlatform EditMode -testResults "$(cygpath -m "$PWD/tools/out/tests.xml")" -logFile game/Logs/tests.log >/dev/null 2>&1
grep -E "error CS" game/Logs/tests.log | sort -u | head
python - <<'P'
import xml.etree.ElementTree as E
r=E.parse('tools/out/tests.xml').getroot(); print({k:r.get(k) for k in('total','passed','failed')})
for c in r.iter('test-case'):
    if c.get('result')!='Passed': print(c.get('name'),'|',(c.findtext('failure/message') or '').strip()[:300])
    elif 'Bot' in c.get('name'): print(c.get('name'),(c.findtext('output') or '').strip())
P
