"""Send only inputs to a port and compare its output with pinned shared cases."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
pins = json.loads(next(ROOT.glob('tests/*/pins.json')).read_bytes())['sha256']
for name in ('conformance/cases.json','contract/ruleset-1.json'):
    if hashlib.sha256((ROOT/name).read_bytes()).hexdigest() != pins[name]:
        sys.exit('pin mismatch '+name)
cases = json.loads((ROOT/'conformance/cases.json').read_bytes())['cases']
if len(cases) != 173 or len({c['id'] for c in cases}) != len(cases):
    sys.exit('wrong case set')
inputs = ''.join(json.dumps(c['input'], ensure_ascii=False)+'\n' for c in cases)
proc = subprocess.run(sys.argv[1:],input=inputs.encode(),capture_output=True,timeout=120)
if proc.returncode:
    sys.exit(proc.stderr.decode()[:1500] or 'runner failed')
lines = proc.stdout.splitlines()
if len(lines) != len(cases):
    sys.exit('wrong number of observations')
failed = 0
for case,line in zip(cases,lines):
    actual = json.loads(line)
    expected = case['expected'].copy()
    denied = expected.pop('mustNotContain', [])
    if json.dumps(actual,sort_keys=True) != json.dumps(expected,sort_keys=True) or any(s in json.dumps(actual,ensure_ascii=False) for s in denied):
        failed += 1
        print(case['id'],{k:(str(expected.get(k))[:100],str(actual.get(k))[:100]) for k in actual.keys()|expected.keys() if actual.get(k)!=expected.get(k)})
print(f'{len(cases)-failed}/{len(cases)} matched')
sys.exit(bool(failed))
