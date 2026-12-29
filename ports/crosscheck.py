"""Additional synthetic comparisons. Agreement is not an independent oracle."""
from pathlib import Path
import json
import random
import subprocess
import sys


def context_edits():
    # Punctuation before the first word is part of the sentence. Single-word
    # classification and context-sensitive rewrite permissions differ here.
    r = random.Random(444)
    for _ in range(4000):
        s = r.choice(['The gate is not locked.', "The gate isn't locked.", 'The hall is open.', 'The reading was −5.', 'The fee was $1,200.', 'It rose 5%.', 'Mr. Price is in.', 'She paid $12.50.', 'The guest has not been paid.', 'The visitor is locked.', 'The gate was locked.', 'The guest pays.', 'The guest', 'Price', 'The gate isn’t locked.', 'Attendance rose 12%.', 'You may go.', 'The gate is closed.'])
        a = r.choice(['', '', '£ ', '... ', 'X. ', 'A... ', 'foo.  ', 'X ) ', '( ', '  ', '“', 'a.b ', 'Hi? ) ', 'He said, ', 'We paid 10. ', 'The gate is locked. ', '\u2009', '🤔 ']) + s + r.choice(['', ' ', '  ', '   ', '\r\n', '\u2009', '  foo', ' The gate is locked.', '\t', ' "', '!'])
        b = a.replace('is not', "isn't").replace('−', '-').replace(',2', '2').replace('%', ' percent').replace('rose', 'increased').replace('guest', 'visitor').replace('isn’t', 'is not')
        if r.choice([False, True]):
            b = b.strip()
        if r.choice([False, True]):
            a, b = (b, a)
        yield dict(original=a, rewording=b, replacements=r.choice([[], [['guest', 'visitor']], [['gate', 'door']]]))
    for s in ['a😀@x', '**', '<a>', '&amp;', 'a\n', 'I', 'İ', '×', 'a-b-', '....abc', '123-45-6789', '3.14', '−.5', '#', 'ẞ', '.1', '.1.2', '<http://foo>', '1234567890123']:
        for t in ['', '\n', '\t', 'A', '..', '𐐀', '<b>', 'a', '\n', ';', 'z', '*', ' **', '/', '.', ')', '19', 'a.', '@', '123-45-6789', '-']:
            yield dict(original=s + t, rewording=t + s)


def inputs():
    # These two regressions also have explicit expectations below.
    yield dict(original='£ The gate is not locked.', rewording="£ The gate isn\'t locked.")
    yield dict(original='🤔 The reading was −5.', rewording='🤔 The reading was -5.')
    yield from context_edits()
    rng = random.Random(20261229)
    for n in (0, 1, 9999, 10000, 10001):
        for c in ('a', '😀'):
            yield dict(original=c*n, rewording=c*n)
    for count in (0, 1, 2, 99, 100, 101):
        yield dict(originals=['The gate is locked.']*count,
                   rewordings=[dict(index=i, text="The gate isn't locked." if i%3 else "The gate is locked.")
                               for i in reversed(range(count))])
    for mode in ('says-faithful', 'says-unfaithful', 'throws', 'says-insufficient'):
        yield dict(originals=['A.', 'B.'], rewordings=[dict(index=1,text='B.'),dict(index=0,text='A.')],
                   evaluator=dict(behaviour=mode))
    for r in ([['guest','visitor'],['fee','charge']], [['guest','visitor']], [['guest','sight-seer']],
              [['woman','client'],['women','clients']], [['guest','visitor'],['guest','tourist']]):
        for a,b in [('The guest arrived.','The visitor arrived.'), ('Guest arrived.', 'Visitor arrived.'),
                    ('The guest left a visitor.', 'The visitor left a guest.'), ('The guest.', 'The sight-seer.')]:
            yield dict(original=a,rewording=b,replacements=r)
    words = """John María Today Mary London would may received not already again $ 10% 20
        1,200 1.3 .5 1 2,000 % percent is was rose fell increased decreased by to The gate
        isn't closed € − - 08:00 £ + possible negative unhappy happy legal illegal don't
        # <B> </B> ** _ → ① γ Zoë Zoë &amp; ... @example abc.example.org
        123-45-6789 sk-abcdefgh \x60guest\x60 "guest" 12:00 1234567890123456 ! ? . )""".split()
    separators = [' ', ' ', ' ', '', '\t', '\r\n', '\u2009', '  ']
    for _ in range(2000):
        source = [rng.choice(words) for _ in range(rng.randint(1,10))]
        edit = source.copy()
        i = rng.randrange(len(edit))
        j = rng.randrange(len(edit))
        mode = rng.randrange(4)
        if mode == 0:
            edit[i],edit[j] = edit[j],edit[i]
        if mode == 1:
            edit[i] = rng.choice(words)
        if mode == 2:
            edit.insert(i,rng.choice(words))
        if mode == 3:
            del edit[i]
        sep = rng.choice(separators)
        yield dict(original=sep.join(source), rewording=rng.choice([sep,' ']).join(edit))


def run(command, data):
    p = subprocess.run(command, input=data, stdout=subprocess.PIPE, stderr=subprocess.PIPE,timeout=120)
    if p.returncode:
        sys.exit(p.stderr.decode()[:500] or 'runner failed')
    return [json.loads(line) for line in p.stdout.splitlines()]


if __name__ == '__main__':
    cases = list(inputs())
    data = ''.join(json.dumps(x,ensure_ascii=False)+'\n' for x in cases).encode()
    reference = run(['dotnet','reference/bin/Debug/net10.0/Reference.dll'], data)
    if len(reference) != len(cases):
        sys.exit('missing reference observations')
    for i, reasons in enumerate((['negation-changed','content-changed'], ['quantity-changed'])):
        if (reference[i]['verdict'] != 'refused' or reference[i]['reasons'] != reasons
                or reference[i]['text'] != cases[i]['original']):
            sys.exit('sentence boundary regression in the reference')
    failed = False
    for cmd in ([sys.executable,'python/run.py'],['node','js/run.mjs'],[sys.argv[1]],['rust/target/debug/examples/cases']):
        results = run(cmd, data)
        mismatches = [i for i,(a,b) in enumerate(zip(reference,results,strict=True)) if a != b]
        print(Path(cmd[-1]).name, len(cases)-len(mismatches), '/', len(cases))
        if mismatches:
            failed = True
            for i in mismatches[:4]:
                print(i, str(cases[i])[:190],reference[i]['reasons'],results[i]['reasons'])
    sys.exit(failed)
