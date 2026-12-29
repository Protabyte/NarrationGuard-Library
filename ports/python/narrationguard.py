"""Synchronous ruleset 1 preview. Evaluators are trusted local callbacks."""
from collections import Counter
from dataclasses import dataclass
from hashlib import sha256
import json
from pathlib import Path
import re
from unicodedata import normalize

RULE = json.loads((Path(__file__).resolve().parents[2] / 'contract/ruleset-1.json').read_bytes())
LIST = {w: group['id'] for group in RULE['lists'] for w in group['words']}
CODE = {group['id']: group['code'] for group in RULE['lists']}
GROUP = RULE['wordGroups']
BLOCK = {w.lower() for w in LIST} | set(
    'a an the am is are be being has have having do does by in at of as what who which that other same such else own'.split())
WHITE = ' \t\r\n\xa0\u2009\u202f'
W = '[' + WHITE + ']'
L = 'A-Za-zÀ-ÖØ-öø-ſ'
A = L + '0-9'
ADDRESS = re.compile(f'@[{A}]|[{A}]://|(?<![{A}])(?:www\\.|mailto:)[{A}]|(?<!\\.)\\.[{L}]'+'{2}', re.I | re.ASCII)
FIX = set(RULE['marksThatFixAText']) | set('\t\n\v\f\r\x85\u2028\u2029')
CLOSE = ''.join(RULE['closingMarks'])
FIG = re.compile(r'(?:[0-9]+|[1-9][0-9]{0,2}(?:,[0-9]{3})+)(?:\.[0-9]+)?|\.[0-9]+')
WORD = re.compile(f'[{A}](?:[{A}]|(?<=[{A}])[\'-](?=[{A}])|(?<=[0-9])[,.](?=[0-9]))*')
OTHER = re.compile('[^'+WHITE+'!-~¡-¬®-ſ‘’“”–—…−≤≥≠≈€]+')
MARKUP = re.compile(r'\x60|<(?=['+L+r'/!?])|\]\(|\*\*|__|&(?:#['+A+']+|['+L+']+);')
SCREENS = [
    re.compile('['+'0-9](?:['+WHITE+'-]?[0-9])*'),
    re.compile(r'(?<!['+A+r'-])[0-9]{3}-[0-9]{2}-[0-9]{4}(?!['+A+'-])'),
    re.compile('(?<!['+A+'])(?:sk|pk|api|key|token)[_-]['+A+'_-]{8,}', re.I | re.ASCII)
]


def lower(s):
    return ''.join(c.lower() if c != 'İ' else c for c in s)


def first(s):
    return lower(s[:1]) + s[1:]


def parts(s):
    return [s] + (s.split('-') if '-' in s else [])


def valid(pairs):
    words = set()
    if len(pairs) > 200:
        return False
    for pair in pairs:
        if len(pair) != 2:
            return False
        for phrase in pair:
            tokens = phrase.split(' ')
            if len(tokens) > 5:
                return False
            for word in tokens:
                if (not re.fullmatch(f'[{L}]+(?:-[{L}]+)*', word) or lower(word) != word
                        or BLOCK.intersection(parts(word)) or word in words):
                    return False
                words.add(word)
    return not any(p + w in words for w in words for p in RULE['negatingPrefixes'])


def letters(s):
    return lower(re.sub(f'[^{L}]', '', normalize('NFKC', s)))


def holds(phrase, s):
    return any(re.sub('(ies|es|s|y)$', '', letters(p)) in letters(s)
               for w in phrase.split() for p in parts(w))


def usable(pairs, sides):
    if not pairs:
        return []
    if any(holds(pair[1-i], t.raw) for i, side in enumerate(sides) for t in side for pair in pairs):
        return []
    used = [p for p in pairs if any(holds(p[0], t.raw) for t in sides[0])]
    def overlap(x, y):
        return holds(x, y) or holds(y, x)
    if any(overlap(a, c) != overlap(b, d) for a, b in used for c, d in used):
        return []
    return pairs


@dataclass
class Token:
    s: str
    gap: str
    kind: str = 'word'
    pair: int = -1
    opening: bool = False
    starts: bool = False


def sentence(s):
    return s.rstrip(CLOSE).endswith(('.', '?', '!', '…'))


class Passage:
    def __init__(self, raw, many):
        self.raw = raw
        self.addr = {}
        self.text = ''
        pos = 0
        for m in re.finditer('[^'+WHITE+']+', raw):
            if ADDRESS.search(m[0]):
                a = m.start() + re.search('['+A+'@]', m[0]).start()
                b = m.end() - re.search('['+A+'/]', m[0][::-1]).start()
                self.text += normalize('NFC', raw[pos:a].replace('\r\n', '\n'))
                self.addr[len(self.text)] = b-a
                self.text += raw[a:b]
                pos = b
        self.text += normalize('NFC', raw[pos:].replace('\r\n', '\n'))
        if not many:
            base = self.text.rstrip(WHITE)
            n = len(self.text)-len(base)
            if n == 1 or (n == 2 and sentence(base)):
                self.text = base
        self.fixed = bool(self.addr or FIX.intersection(self.text)
                          or re.search("(?<!["+A+"])['’]|&(?:["+A+"#]+;|#|quot|apos|amp|lt|gt)", self.text, re.I | re.ASCII)
                          or many and re.search('^'+W+'|'+W+'$|'+W+W, self.text))

    def cut(self, free, apos):
        def space(m):
            pre = m.string[:m.start()]
            if re.search('[0-9]$', pre) and re.match('[0-9]', m.string[m.end():]):
                return m[0]
            if len(m[0]) == 1:
                return ' ' if pre else ''
            return ' ' if len(m[0]) == 2 and sentence(pre) else m[0]
        if free:
            self.text = re.sub(W+'+', space, self.text)
            if apos:
                self.text = re.sub(f'(?<=[{L}])’(?=[{L}])', "'", self.text)
        self.items = []
        i, gap, opening = 0, '^', True
        pending = True
        s = self.text
        while i < len(s):
            if s[i] in WHITE:
                gap += s[i]
                i += 1
                continue
            n = self.addr.get(i)
            if n:
                t = Token(s[i:i+n], gap, 'addr')
            elif m := OTHER.match(s, i):
                t = Token(m[0], gap, 'other')
            else:
                dot = s[i] == '.' and (gap or self.items[-1].s in RULE['openingMarks']+RULE['currencySymbols']+list('-–—−'))
                m = WORD.match(s, i+int(bool(dot))) if not dot or re.match('[0-9]', s[i+1:]) else None
                t = Token(s[i:m.end()], gap) if m else Token(s[i], gap, 'mark')
            if pending and gap:
                t.starts, pending = True, False
            i += len(t.s)
            if t.kind == 'word':
                t.opening, opening = opening, False
            elif t.s in '.?!…' and (not (tail := s[i:].lstrip(CLOSE)) or tail[0] in WHITE):
                opening = pending = True
            self.items.append(t)
            gap = ''
        self.end = gap

    def screens(self):
        masked = self.text
        for start, n in self.addr.items():
            masked = masked[:start] + 'X'*n + masked[start+n:]
        yield Counter(MARKUP.findall(masked))
        for i, regex in enumerate(SCREENS):
            yield Counter(x for x in regex.findall(self.text)
                          if i or 13 <= sum(c.isdigit() for c in x) <= 19)


def forms(items):
    for i, t in enumerate(items):
        s = lower(t.s)
        if i and items[i-1].s in '$£' and not t.gap and FIG.fullmatch(s):
            if len(s.split('.')[0].replace(',', '')) >= 4:
                yield 'money', ',' in s
        if s.endswith("n't") or s in ('not', 'cannot'):
            yield 'not', s.endswith("n't")
        if s == 'percent' or s == '%' and i and FIG.fullmatch(items[i-1].s):
            yield 'share', 'word' if s != '%' else bool(t.gap)
        if s in ('-', '−') and follows(items, i):
            yield 'minus', s
        if s in GROUP['words of change']:
            yield 'rise' if s in ('rose', 'increased') else 'fall', s


def follows(items, i):
    return i+1 < len(items) and not items[i+1].gap and FIG.fullmatch(items[i+1].s)


def transform(passage, pairs, side, blocked, alone):
    items = passage.items
    n = len(items)
    def get(i):
        return items[i] if 0 <= i < n else Token('', '^', 'end')
    def word(i):
        return get(i).s if get(i).pair < 0 else ''
    def boundary(i):
        return bool(get(i).gap)
    for i, t in enumerate(items):
        for j, pair in enumerate(pairs):
            words = pair[side].split()
            end = i + len(words)
            if t.pair >= 0 or end > n:
                continue
            free = ((end < n and boundary(end) or end == n and passage.end) if not i else
                    first(word(i-1)) in GROUP['determiners'] and t.gap == ' ' and
                    (boundary(end) or word(end) in '.,;:?!' and boundary(end+1)))
            if free and all((word(k) if k else first(word(k))) == w and (k == i or get(k).gap == ' ')
                            for k, w in enumerate(words, i)):
                for k in range(i, end):
                    items[k].pair = j
                break
    out = []
    start = 0
    for i, t in enumerate(items):
        s, prev, before = word(i), word(i-1), word(i-2)
        if t.starts:
            start = i
        def ended(j):
            return j+1 == n or (not boundary(j+1) and word(j+1) in '.,;' and boundary(j+2))
        def closed(j):
            return ended(j) or get(j+1).gap == ' ' and word(j+1) in ('of','in','from','to')
        if (s and 'money' not in blocked and prev in ('$', '£') and not t.gap and ',' in s
                and FIG.fullmatch(s) and before in 'is are was were be to from by at of cost costs paid'.split() and ended(i)):
            t.s = s.replace(',', '')
        if 'not' not in blocked and s.endswith("n't"):
            be, have, do = (first(s) in g['words'] for g in RULE['contractions'])
            thing = i-start == 2 and before == 'The' and (prev in GROUP['things'] or prev.removesuffix('s') in GROUP['things'])
            k = i+1+int(word(i+1) == 'yet')
            been = have and word(k) == 'been'
            k += int(been)
            state = word(k) in (['opened','closed','changed'] if have and not been else GROUP['states'])
            end = k+1 == n or word(k+1) == '.' and boundary(k+2)
            simple = (do and alone and word(i+1) in GROUP['verbs']
                      and not any(u.kind == 'mark' or lower(u.s) in 'do does did has have had is are was were be need needs as what who which that'.split()
                                  or lower(u.s).endswith("n't") or LIST.get(lower(u.s)) in ('N','U','P','K') for u in items[:i])
                      and not any(lower(u.s) in ('but','only') for u in items[i+1:]))
            if simple or ((be or have) and thing and state and end):
                if first(s) == "can't":
                    t.s = s[0]+'annot'
                else:
                    out.append(Token(s[0]+'ill' if first(s) == "won't" else s[:-3], t.gap, opening=t.opening))
                    t = Token('not', ' ')
        if (s == '%' and 'share' not in blocked and t.gap in ('',' ') and FIG.fullmatch(prev)
                and ',' not in prev and len(prev.split('.')[0]) <= 3 and closed(i)
                and (before in ['is','are','was','were']+GROUP['words of change']
                     or before in ('to','by') and word(i-3) in GROUP['words of change'])):
            t = Token('percent', ' ')
        if (s == '−' and 'minus' not in blocked and t.gap == ' ' and follows(items,i)
                and (i == 1 and prev == 'At' or i-start == 3 and word(i-3) == 'The'
                     and before in ('temperature','reading','balance') and prev in ('is','was')
                     and (closed(i+1) or word(i+2) in ('%','°','percent','degree','degrees') and get(i+2).gap in ('',' ')))):
            t.s = '-'
        if t.pair >= 0 and out and out[-1].pair == t.pair:
            out[-1].s += ' '+t.s
        else:
            out.append(t)
    passage.items = out


def verb(items):
    w = [t.s for t in items]
    amounts = GROUP['amounts that may stand alone']
    if len(w) < 4:
        return -1
    if w[0] == 'The' and w[1] in amounts+GROUP['measures only after `the`']:
        i = 2
    elif first(w[0]) != w[0] and first(w[0]) in amounts:
        i = 1
    else:
        return -1
    k = i+1+int(w[i+1] == 'by')
    if w[i] not in GROUP['words of change'] or k+1 >= len(w) or not FIG.fullmatch(w[k]) or w[k+1] != 'percent':
        return -1
    tail = w[k+2:]
    if tail[:1] == ['in'] and len(tail) >= 2:
        tail = tail[2:]
    return i if tail in ([], ['.']) else -1


def classify(items, i, elsewhere, verbs):
    t = items[i]
    s = t.s
    lo = lower(s)
    if t.kind == 'other':
        return 'unsupported-characters', s
    if t.kind == 'addr':
        return 'address', s
    if t.kind == 'mark':
        money = i+1 < len(items) and not items[i+1].gap and items[i+1].s in RULE['currencySymbols']
        if s in RULE['quantityMarks'] or (s in RULE['quantityBeforeAFigure'] and
                (follows(items,i) or money and follows(items,i+1))):
            return 'quantity-changed', s
        return 'sentence-structure-changed', s
    if t.pair >= 0:
        return 'content-changed', t.pair
    if s in verbs:
        return 'direction-changed', ''
    cap = s != lo and s != 'I' and not s.startswith("I'") and (not t.opening or s[1:] != lo[1:] or s in elsewhere)
    match = s if cap else lo
    group = LIST.get(lo) if not cap or all(c != lower(c) for c in re.findall('['+L+']', s)) else None
    if re.search('[0-9]', s) or LIST.get(s) == 'Q2' or group in ('Q1','Q3'):
        return 'quantity-changed', match
    if cap and LIST.get(s) == 'C':
        return 'calendar', match
    if lo.endswith("n't"):
        return 'negation-changed', match
    if group in ('N','U','T','D','S','P','K','I'):
        return CODE[group], match
    return ('entity-changed' if cap else 'content-changed'), match


def reordered(a, b, count):
    # Is the whole multiset intersection alignable in order?
    if count < 2:
        return False
    masks = {}
    for i, key in enumerate(b):
        masks[key] = masks.get(key, 0) | (1 << i)
    bits = 0
    for key in a:
        x = bits | masks.get(key, 0)
        bits = x & ~(x-((bits << 1) | 1))
    return bits.bit_count() < count


def reasons(a, b, blocked):
    codes = set()
    if len(b.raw) > len(a.raw)*3//2+40:
        codes.add('too-long')
    for i, (old,new) in enumerate(zip(a.screens(), b.screens())):
        if new-old:
            codes.add('sensitive-text' if i else 'link-or-markup')
    x, y = a.items, b.items
    p, q = verb(x), verb(y)
    verbs = {x[p].s, y[q].s} if min(p,q) >= 0 else set()
    if not (verbs == {'rose','increased'} and 'rise' not in blocked or
            verbs == {'fell','decreased'} and 'fall' not in blocked):
        verbs = set()
    def same(i, t, u):
        if (t.gap,t.kind,t.pair) != (u.gap,u.kind,u.pair):
            return False
        if t.pair >= 0:
            return (first(t.s) == t.s) == (first(u.s) == u.s)
        return t.s == u.s or verbs and p == q == i
    if a.end == b.end and len(x) == len(y) and all(same(i,t,u) for i,(t,u) in enumerate(zip(x,y))):
        return codes
    elsewhere = {t.s for t in x+y if t.kind == 'word' and not t.opening}
    keys = [[classify(items,i,elsewhere,verbs) for i in range(len(items))] for items in (x,y)]
    diff = set()
    words = [set(),set()]
    for side, items in enumerate((x,y)):
        left = Counter(keys[1-side])
        for t, k in zip(items,keys[side]):
            if left[k]:
                left[k] -= 1
                continue
            if t.kind == 'word':
                words[side].update(lower(t.s).split())
            kind = k[0]
            if kind == 'address' and side:
                if '@' in t.s:
                    diff.add('sensitive-text')
                if '@' not in t.s or re.search('://|www\\.|mailto:',lower(t.s)):
                    diff.add('link-or-markup')
            elif kind == 'address' or kind == 'instruction-added' and not side:
                diff.add('content-changed')
            else:
                diff.add('time-changed' if kind == 'calendar' else kind)
    if any(p+w in words[1-i] for i in range(2) for w in words[i] for p in RULE['negatingPrefixes']):
        diff.add('negation-changed')
    if reordered(*keys, sum((Counter(keys[0]) & Counter(keys[1])).values())):
        diff.add('binding-changed')
    return codes | (diff or {'content-changed'})


def check(request, evaluate=None):
    if 'evaluator' in request:
        raise ValueError('pass the evaluator callback separately')
    many = 'originals' in request
    originals = list(request['originals']) if many else [request['original']]
    pairs = request.get('replacements', [])
    ruleset = RULE['ruleset']
    status = 'not-run'
    def result(codes, indexes=()):
        kept = originals if codes else proposals
        fields = {'texts': kept, 'refusedIndexes': list(indexes)} if many else {'text': kept[0]}
        return dict(fields, verdict='refused' if codes else 'accepted-by-checks',
                    reasons=[c for c in RULE['reasonOrder'] if c in codes], ruleset=ruleset, semanticStatus=status)
    if not valid(pairs):
        ruleset += '+invalid'
        return result({'configuration-invalid'})
    if pairs:
        ruleset += '+'+sha256(''.join(sorted(a+'\t'+b+'\n' for a,b in pairs)).encode()).hexdigest()
    if not 1 <= len(originals) <= 100:
        return result({'input-invalid'})
    if many:
        ordered = sorted(request['rewordings'], key=lambda t:t['index'])
        if [t['index'] for t in ordered] != list(range(len(originals))):
            return result({'set-mismatch'})
        proposals = [t['text'] for t in ordered]
    else:
        proposals = [request['rewording']]
    errors = {}
    read = {}
    for i, texts in enumerate(zip(originals, proposals)):
        if any(len(s)>10000 or not s.strip(WHITE) or re.search('[\ud800-\udfff]',s) for s in texts):
            errors[i] = {'input-invalid'}
        else:
            read[i] = [Passage(s,many) for s in texts]
    sides = list(zip(*read.values()))
    free = not any(t.fixed for side in sides for t in side)
    apos = not any(all(any(re.search(f'[{L}]'+c+f'[{L}]', t.text) for t in side) for c in "'’") for side in sides)
    blocked = set()
    for side in sides:
        seen = {}
        for t in side:
            t.cut(free, apos)
            for k,v in forms(t.items):
                if seen.setdefault(k,v) != v:
                    blocked.add(k)
    if free and sides:
        pairs = usable(pairs,sides)
    else:
        blocked.update(['rise','fall'])
    for i,(a,b) in read.items():
        if free:
            for side,t in enumerate((a,b)):
                alone = (not i or originals[i-1].endswith(('.','?','!'))) and (i == len(originals)-1 or t.raw.endswith(('.','?','!')))
                transform(t,pairs,side,blocked,alone)
        if codes := reasons(a,b,blocked):
            errors[i] = codes
    if errors:
        return result(set.union(*errors.values()), sorted(errors))
    if evaluate is not None:
        for i,(a,b) in enumerate(zip(originals, proposals)):
            try:
                decision = evaluate(a,b)
            except Exception:
                decision = None
            if decision != 'faithful':
                status = 'refused' if decision == 'unfaithful' else 'unavailable'
                return result({'evaluator-'+status}, [i])
            status = 'passed'
    return result(set())
