import json
import sys
from narrationguard import check

for line in sys.stdin:
    request = json.loads(line)
    evaluator = request.pop('evaluator', None)
    calls = 0
    def judge(a,b):
        global calls
        calls += 1
        mode = evaluator['behaviour']
        if mode == 'throws':
            raise RuntimeError()
        return mode.removeprefix('says-')
    result = check(request, judge if evaluator else None)
    if evaluator:
        result['evaluatorCalls'] = calls
    print(json.dumps(result))
