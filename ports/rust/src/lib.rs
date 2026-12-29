//! Local, synchronous English rewrite checks. An acceptance is not proof of fidelity.
mod tables;
mod platform;
mod compare;
use tables::*;
use platform::{normalize, digest};
use std::collections::{HashMap, HashSet};

pub type Pair = (String, String);
pub type Evaluator<'a> = dyn FnMut(&str, &str) -> Judgment + 'a;
#[derive(PartialEq,Debug,Clone,Copy)]
pub enum Judgment { Faithful, Unfaithful, Unavailable, }
#[derive(Debug)]
pub struct Result {
    pub verdict: &'static str,
    pub texts: Vec<String>,
    pub reasons: Vec<&'static str>,
    pub refused_indexes: Vec<usize>,
    pub ruleset: String,
    pub semantic_status: &'static str,
}
type Codes = HashSet<&'static str>;
fn has(list: &str, s: &str) -> bool {
    !s.is_empty() && list.split_ascii_whitespace().any(|x| x == s)
}
fn white(c: char) -> bool { " \t\r\n\u{a0}\u{2009}\u{202f}".contains(c) }
fn letter(c: char) -> bool {
    c.is_ascii_alphabetic() ||
        ('À'..='ſ').contains(&c) && c != '×' && c != '÷'
}
fn alnum(c: char) -> bool { letter(c) || c.is_ascii_digit() }
fn supported(c: char) -> bool {
    white(c) || c.is_ascii_graphic() ||
            ('¡'..='ſ').contains(&c) && c != '\u{ad}' ||
        "‘’“”–—…−≤≥≠≈€".contains(c)
}
fn fold(c: char) -> char {
    if c != 'İ' && letter(c) { c.to_lowercase().next().unwrap() } else { c }
}
fn lower(s: &str) -> String { s.chars().map(fold).collect() }
fn first(s: &str) -> String {
    let mut chars = s.chars();
    if let Some(c) = chars.next() {
        format!("{}{}",fold(c),chars.as_str())
    } else { String::new() }
}
fn parts(s: &str) -> Vec<&str> {
    let mut v = vec![s];
    if s.contains('-') { v.extend(s.split('-')) };
    v
}
fn valid(pairs: &[Pair]) -> bool {
    if pairs.len() > 200 { return false }
    if pairs.is_empty() { return true }
    let blocked: HashSet<String> =
        [LISTQ1, LISTQ2, LISTQ3, LISTC, LISTN, LISTU, LISTT, LISTD, LISTS,
                            LISTP, LISTK, LISTI,
                            "a an the am is are be being has have having do does by in at of as what who which that other same such else own"].iter().flat_map(|s|
                    s.split_whitespace().map(lower)).collect();
    let mut seen = HashSet::new();
    for (a, b) in pairs {
        for phrase in [a, b] {
            if phrase.split(' ').count() > 5 { return false }
            for w in phrase.split(' ') {
                if !w.split('-').all(|p|
                                        !p.is_empty() &&
                                            p.chars().all(|c| letter(c) && fold(c) == c)) ||
                            parts(w).iter().any(|p| blocked.contains(*p)) ||
                        !seen.insert(w) {
                    return false
                }
            }
        }
    }
    !seen.iter().any(|w|
                PREFIXES.split_whitespace().any(|p|
                        seen.contains(format!("{p}{w}").as_str())))
}
fn letters(s: &str) -> String {
    normalize(s, true).chars().filter(|c| letter(*c)).map(fold).collect()
}
fn holds(p: &str, s: &str) -> bool {
    p.split_whitespace().flat_map(parts).any(|w|
            {
                let l = letters(w);
                let stem =
                    ["ies", "es", "s",
                                        "y"].iter().find_map(|end|
                                l.strip_suffix(end)).unwrap_or(&l);
                s.contains(stem)
            })
}
fn usable(pairs: &[Pair], rows: &[Option<[Passage; 2]>]) -> bool {
    if pairs.is_empty() { return false }
    let mut used = HashSet::new();
    for [a, b] in rows.iter().flatten() {
        let (x, y) = (letters(&a.raw), letters(&b.raw));
        for pair in pairs {
            if holds(&pair.1, &x) || holds(&pair.0, &y) { return false }
            if holds(&pair.0, &x) { used.insert(pair); }
        }
    }
    let overlap =
        |x: &str, y: &str| holds(x, &letters(y)) || holds(y, &letters(x));
    !used.iter().any(|(a, b)|
                used.iter().any(|(c, d)| overlap(a, c) != overlap(b, d)))
}
fn fig(s: &str) -> bool {
    let (whole, decimal) =
        s.split_once('.').map_or((s, None), |(a, b)| (a, Some(b)));
    let digits =
        |s: &str| !s.is_empty() && s.bytes().all(|b| b.is_ascii_digit());
    if decimal.is_some_and(|s| !digits(s)) { return false }
    if whole.is_empty() { return decimal.is_some() }
    if digits(whole) { return true }
    let mut chunks = whole.split(',');
    let head = chunks.next().unwrap();
    digits(head) && head.len() <= 3 && !head.starts_with('0') &&
        chunks.all(|w| w.len() == 3 && digits(w))
}
fn at(s: &[char], i: usize) -> char { s.get(i).copied().unwrap_or('\0') }
fn address(s: &[char]) -> bool {
    for (i, &c) in s.iter().enumerate() {
        let prev = at(s, i.wrapping_sub(1));
        if c == '@' && alnum(at(s, i + 1)) ||
                    c == ':' && alnum(prev) && at(s, i + 1) == '/' &&
                        at(s, i + 2) == '/' ||
                c == '.' && prev != '.' && letter(at(s, i + 1)) &&
                    letter(at(s, i + 2)) {
            return true
        }
        if !alnum(prev) && (c == 'w' || c == 'W' || c == 'm' || c == 'M') {
            let tail = s[i..].iter().copied().take(7).map(fold).collect::<String>();
            if tail.starts_with("www.") && alnum(at(s, i + 4)) ||
                    tail == "mailto:" && alnum(at(s, i + 7)) {
                return true
            }
        }
    }
    false
}
fn sentence(s: &[char]) -> bool {
    s.iter().rev().find(|&&c|
                !has(CLOSING, &c.to_string())).is_some_and(|&c| ".?!…".contains(c))
}
fn reference(s: &[char]) -> bool {
    let n = s.iter().take_while(|&&c| alnum(c) || c == '#').count();
    let head: String = s.iter().take(4).copied().map(fold).collect();
    n > 0 && at(s, n) == ';' ||
        ["#", "quot", "apos", "amp", "lt",
                        "gt"].iter().any(|p| head.starts_with(p))
}
#[derive(Clone,Debug)]
struct Token {
    s: String,
    gap: String,
    kind: &'static str,
    pair: usize,
    initial: bool,
    starts: bool,
}
impl Token {
    fn word(s: &str) -> Self {
        Self {
            s: s.to_owned(),
            gap: " ".into(),
            kind: "word",
            pair: 0,
            initial: false,
            starts: false,
        }
    }
}
struct Passage {
    raw: String,
    text: Vec<char>,
    end: String,
    addr: HashMap<usize, usize>,
    locked: bool,
    items: Vec<Token>,
}
impl Passage {
    fn new(raw: &str, many: bool) -> Self {
        let a: Vec<_> = raw.chars().collect();
        let mut s = vec![];
        let mut addr = HashMap::new();
        let add =
            |out: &mut Vec<char>, chunk: &[char]|
                out.extend(normalize(&chunk.iter().collect::<String>().replace("\r\n",
                                    "\n"), false).chars());
        let (mut i, mut last) = (0, 0);
        while i < a.len() {
            if white(a[i]) { i += 1; continue }
            let mut j = i;
            while i < a.len() && !white(a[i]) { i += 1 }
            if address(&a[j..i]) {
                let mut k = i;
                while j < k && !alnum(a[j]) && a[j] != '@' { j += 1 }
                while j < k && !alnum(a[k - 1]) && a[k - 1] != '/' { k -= 1 }
                if j < k {
                    add(&mut s, &a[last..j]);
                    addr.insert(s.len(), k - j);
                    s.extend_from_slice(&a[j..k]);
                    last = k
                }
            }
        }
        add(&mut s, &a[last..]);
        if !many {
            let n = s.iter().rev().take_while(|&&c| white(c)).count();
            if n == 1 || n == 2 && sentence(&s[..s.len() - n]) {
                s.truncate(s.len() - n)
            }
        }
        let locked =
            !addr.is_empty() ||
                s.iter().enumerate().any(|(i, &c)|
                        (!white(c) && FIXED.contains(c)) ||
                                        "\t\n\u{b}\u{c}\r\u{85}\u{2028}\u{2029}".contains(c) ||
                                    "'’".contains(c) && !alnum(at(&s, i.wrapping_sub(1))) ||
                                c == '&' && reference(&s[i + 1..]) ||
                            many && white(c) &&
                                (i == 0 || i + 1 == s.len() || white(s[i + 1])));
        Self {
            raw: raw.into(),
            text: s,
            end: String::new(),
            addr,
            locked,
            items: vec![],
        }
    }
    fn cut(&mut self, free: bool, apos: bool) {
        if free {
            let s = &self.text;
            let mut out = vec![];
            let mut i = 0;
            while i < s.len() {
                if !white(s[i]) {
                    let c = s[i];
                    out.push(if apos && c == '’' &&
                                    letter(at(s, i.wrapping_sub(1))) && letter(at(s, i + 1)) {
                            '\''
                        } else { c });
                    i += 1;
                    continue
                }
                let j = i;
                while i < s.len() && white(s[i]) { i += 1 }
                if at(s, j.wrapping_sub(1)).is_ascii_digit() &&
                        at(s, i).is_ascii_digit() {
                    out.extend_from_slice(&s[j..i])
                } else if i - j == 1 || i - j == 2 && sentence(&s[..j]) {
                    if j > 0 { out.push(' ') }
                } else { out.extend_from_slice(&s[j..i]) }
            }
            self.text = out;
        }
        let s = &self.text;
        let mut initial = true;
        let mut pending = true;
        let mut i = 0;
        loop {
            let j = i;
            while i < s.len() && white(s[i]) { i += 1 }
            let mut gap: String = s[j..i].iter().collect();
            if i == s.len() { self.end = gap; break }
            if self.items.is_empty() { gap.insert(0, '^') }
            let c = s[i];
            let mut k = i + 1;
            let mut kind = "word";
            if let Some(n) = self.addr.get(&i) {
                k = i + n;
                kind = "addr"
            } else if !supported(c) {
                kind = "other";
                while k < s.len() && !self.addr.contains_key(&k) &&
                        !supported(s[k]) {
                    k += 1
                }
            } else if alnum(c) ||
                    c == '.' && at(s, k).is_ascii_digit() &&
                        (!gap.is_empty() ||
                                self.items.last().is_some_and(|t|
                                        has(OPENING, &t.s) || has(CURRENCY, &t.s) ||
                                            has("- – — −", &t.s))) {
                while k < s.len() && !self.addr.contains_key(&k) {
                    let d = s[k];
                    if !(alnum(d) ||
                                        "'-".contains(d) && alnum(s[k - 1]) && alnum(at(s, k + 1))
                                    ||
                                    ",.".contains(d) && s[k - 1].is_ascii_digit() &&
                                        at(s, k + 1).is_ascii_digit()) {
                        break
                    }
                    k += 1
                }
            } else { kind = "mark" }
            let starts = pending && !gap.is_empty();
            if starts { pending = false; }
            self.items.push(Token {
                    s: s[i..k].iter().collect(),
                    gap,
                    kind,
                    pair: 0,
                    initial: kind == "word" && initial,
                    starts,
                });
            if kind == "word" {
                initial = false
            } else if kind == "mark" && ".?!…".contains(c) {
                let mut j = k;
                while j < s.len() && has(CLOSING, &s[j].to_string()) {
                    j += 1
                }
                if j == s.len() || white(s[j]) { initial = true; pending = true; }
            }
            i = k
        }
    }
}
fn follows(a: &[Token], i: usize) -> bool {
    a.get(i + 1).is_some_and(|t| t.gap.is_empty() && fig(&t.s))
}
fn block_mixed(rows: &[Option<[Passage; 2]>], side: usize,
    blocked: &mut Codes) {
    let mut seen = HashMap::new();
    let mut mark =
        |k: &'static str, v: String|
            {
                if seen.insert(k, v.clone()).is_some_and(|o| o != v) {
                    blocked.insert(k);
                }
            };
    for row in rows.iter().flatten() {
        let a = &row[side].items;
        for (i, t) in a.iter().enumerate() {
            let s = lower(&t.s);
            if i > 0 && has("$ £", &a[i - 1].s) && t.gap.is_empty() &&
                        fig(&s) &&
                    s.split('.').next().unwrap().replace(',', "").len() >= 4 {
                mark("money", s.contains(',').to_string())
            }
            match s.as_str() {
                "not" | "cannot" => mark("not", "long".into()),
                _ if s.ends_with("n't") => mark("not", "short".into()),
                "percent" => mark("share", "word".into()),
                "%" if i > 0 && fig(&a[i - 1].s) =>
                    mark("share", t.gap.is_empty().to_string()),
                "-" | "−" if follows(a, i) => mark("minus", s),
                "rose" | "increased" => mark("rise", s),
                "fell" | "decreased" => mark("fall", s),
                _ => (),
            }
        }
    }
}
fn word(a: &[Token], i: usize) -> &str {
    a.get(i).filter(|t| t.pair == 0).map_or("", |t| &t.s)
}
fn gap(a: &[Token], i: usize) -> &str { a.get(i).map_or("^", |t| &t.gap) }
fn transform(p: &mut Passage, pairs: &[Pair], side: usize, blocked: &Codes,
    alone: bool) {
    let a = &mut p.items;
    let n = a.len();
    for i in 0..n {
        if a[i].pair != 0 { continue }
        for (j, (left, right)) in pairs.iter().enumerate() {
            let words: Vec<_> =
                if side == 0 {
                            left
                        } else { right }.split_whitespace().collect();
            let end = i + words.len();
            if end > n { continue }
            if i == 0 {
                if end == n && p.end.is_empty() ||
                        end < n && gap(a, end).is_empty() {
                    continue
                }
            } else if !has(DETERMINERS, &first(word(a, i - 1))) ||
                        a[i].gap != " " ||
                    gap(a, end).is_empty() &&
                        !(has(". , ; : ? !", word(a, end)) &&
                                    !gap(a, end + 1).is_empty()) {
                continue
            }
            if words.iter().enumerate().all(|(k, &w)|
                        (if i + k == 0 {
                                    first(&a[0].s) == w
                                } else { word(a, i + k) == w }) &&
                            (k == 0 || a[i + k].gap == " ")) {
                for t in &mut a[i..end] { t.pair = j + 1 }
                break
            }
        }
    }
    let mut out: Vec<Token> = vec![];
    let mut start = 0;
    let w = |j| word(a, j);
    let space = |j| gap(a, j);
    let ended =
        |j: usize|
            j + 1 == n ||
                space(j + 1).is_empty() && has(". , ;", w(j + 1)) &&
                    !space(j + 2).is_empty();
    let closed =
        |j: usize|
            ended(j) || space(j + 1) == " " && has("of in from to", w(j + 1));
    for (i, item) in a.iter().enumerate() {
        let mut t = item.clone();
        if t.starts { start = i }
        let (s, prev, prior) =
            (w(i), w(i.wrapping_sub(1)), w(i.wrapping_sub(2)));
        if !blocked.contains("money") && has("$ £", prev) && t.gap.is_empty()
                            && fig(s) && s.contains(',') &&
                    has("is are was were be to from by at of cost costs paid",
                        prior) && ended(i) {
            t.s = s.replace(',', "")
        }
        if !blocked.contains("not") && s.ends_with("n't") {
            let l = first(s);
            let thing =
                i - start == 2 && prior == "The" &&
                    (has(THINGS, prev) ||
                            has(THINGS, prev.strip_suffix('s').unwrap_or(prev)));
            let mut k = i + 1 + usize::from(w(i + 1) == "yet");
            let mut allowed = STATES;
            if has(HAVE, &l) {
                if w(k) == "been" {
                    k += 1
                } else { allowed = "opened closed changed" }
            }
            let end =
                k + 1 == n || w(k + 1) == "." && !space(k + 2).is_empty();
            let simple =
                alone && has(ACTION, &l) && has(VERBS, w(i + 1)) &&
                    !a.iter().enumerate().any(|(j, u)|
                                {
                                    let lo = lower(&u.s);
                                    j < i &&
                                            (u.kind == "mark" ||
                                                            has("do does did has have had is are was were be need needs as what who which that",
                                                                &lo) || lo.ends_with("n't") || has("N U P K", group(&lo).0))
                                        || j > i && has("but only", &lo)
                                });
            if simple ||
                    (has(BE, &l) || has(HAVE, &l)) && thing &&
                            has(allowed, w(k)) && end {
                if l == "can't" {
                    t.s = format!("{}annot",&s[..1])
                } else {
                    t.s =
                        if l == "won't" {
                            format!("{}ill",&s[..1])
                        } else { s[..s.len() - 3].into() };
                    out.push(t);
                    t = Token::word("not")
                }
            }
        }
        if s == "%" && !blocked.contains("share") &&
                                    matches!(t.gap.as_str(),""|" ") && fig(prev) &&
                            !prev.contains(',') &&
                        prev.split('.').next().unwrap().len() <= 3 && closed(i) &&
                (has("is are was were", prior) || has(CHANGE, prior) ||
                        has("by to", prior) && has(CHANGE, w(i.wrapping_sub(3)))) {
            t = Token::word("percent")
        }
        if s == "−" && !blocked.contains("minus") && t.gap == " " &&
                    follows(a, i) &&
                (i == 1 && prev == "At" ||
                        i - start == 3 && w(i - 3) == "The" &&
                                    has("temperature reading balance", prior) &&
                                has("is was", prev) &&
                            (closed(i + 1) ||
                                    has("% ° percent degree degrees", w(i + 2)) &&
                                        matches!(space(i+2),""|" "))) {
            t.s = "-".into()
        }
        if t.pair != 0 && out.last().is_some_and(|v| v.pair == t.pair) {
            let v = out.last_mut().unwrap();
            v.s.push(' ');
            v.s.push_str(&t.s)
        } else { out.push(t) }
    }
    *a = out;
}

/// On refusal the first entry of texts is always the exact original.
pub fn check(original: &str, rewording: &str, pairs: &[Pair],
    evaluate: Option<&mut Evaluator<'_>>) -> Result {
    run(&[original.to_owned()], &[(0, rewording.to_owned())], pairs, evaluate,
        false)
}
/// A failed sentence refuses the complete set, including otherwise valid edits.
pub fn check_set(originals: &[String], rewordings: &[(usize, String)],
    pairs: &[Pair], evaluate: Option<&mut Evaluator<'_>>) -> Result {
    run(originals, rewordings, pairs, evaluate, true)
}
impl Result {
    fn refuse(mut self, code: &'static str) -> Self {
        self.reasons.push(code);
        self
    }
}
fn run(originals: &[String], rewordings: &[(usize, String)], pairs: &[Pair],
    evaluate: Option<&mut Evaluator<'_>>, many: bool) -> Result {
    let mut result =
        Result {
            verdict: "refused",
            texts: originals.to_vec(),
            refused_indexes: vec![],
            reasons: vec![],
            ruleset: "ng-ruleset-1".into(),
            semantic_status: "not-run",
        };
    if !valid(pairs) {
        result.ruleset.push_str("+invalid");
        return result.refuse("configuration-invalid")
    }
    if !pairs.is_empty() {
        let mut lines =
            pairs.iter().map(|(a, b)|
                        format!("{a}\t{b}\n")).collect::<Vec<_>>();
        lines.sort();
        result.ruleset.push('+');
        result.ruleset.push_str(&digest(&lines.concat()));
    }
    let n = originals.len();
    if !(1..=100).contains(&n) { return result.refuse("input-invalid") }
    let mut ordered = rewordings.to_vec();
    ordered.sort_by_key(|t| t.0);
    if ordered.len() != n || ordered.iter().enumerate().any(|(i, t)| i != t.0)
        {
        return result.refuse("set-mismatch")
    }
    let proposals = ordered.into_iter().map(|(_, s)| s).collect::<Vec<_>>();
    let mut rows =
        originals.iter().zip(&proposals).map(|(a, b)|
                    {
                        if [a,
                                            b].iter().any(|s|
                                    s.chars().count() > 10000 || s.chars().all(white)) {
                            None
                        } else {
                            Some([Passage::new(a, many), Passage::new(b, many)])
                        }
                    }).collect::<Vec<_>>();
    let free = rows.iter().flatten().flatten().all(|p| !p.locked);
    let apos =
        !(0..2).any(|j|
                    ['\'',
                                    '’'].into_iter().all(|c|
                            rows.iter().flatten().any(|row|
                                    row[j].text.windows(3).any(|s|
                                            letter(s[0]) && s[1] == c && letter(s[2])))));
    for p in rows.iter_mut().flatten().flatten() { p.cut(free, apos) }
    let mut blocked = Codes::new();
    for j in 0..2 { block_mixed(&rows, j, &mut blocked) }
    let allowed = if free && usable(pairs, &rows) { pairs } else { &[] };
    if !free { blocked.extend(["rise", "fall"]) }
    let mut all = Codes::new();
    for (i, row) in rows.iter_mut().enumerate() {
        let codes =
            if let Some(row) = row {
                if free {
                    for (j, p) in row.iter_mut().enumerate() {
                        let alone =
                            (i == 0 || originals[i - 1].ends_with(['.', '?', '!'])) &&
                                (i + 1 == n || p.raw.ends_with(['.', '?', '!']));
                        transform(p, allowed, j, &blocked, alone);
                    }
                }
                compare::reasons(&row[0], &row[1], &blocked)
            } else { Codes::from(["input-invalid"]) };
        if !codes.is_empty() {
            result.refused_indexes.push(i);
            all.extend(codes)
        }
    }
    result.reasons =
        ORDER.split_whitespace().filter(|c| all.contains(c)).collect();
    if !result.reasons.is_empty() { return result }
    if let Some(judge) = evaluate {
        for (i, (a, b)) in originals.iter().zip(&proposals).enumerate() {
            match std::panic::catch_unwind(std::panic::AssertUnwindSafe(||
                            judge(a, b))) {
                Ok(Judgment::Faithful) => result.semantic_status = "passed",
                Ok(Judgment::Unfaithful) => {
                    result.semantic_status = "refused";
                    result.refused_indexes.push(i);
                    return result.refuse("evaluator-refused")
                }
                _ => {
                    result.semantic_status = "unavailable";
                    result.refused_indexes.push(i);
                    return result.refuse("evaluator-unavailable")
                }
            }
        }
    }
    result.texts = proposals;
    result.verdict = "accepted-by-checks";
    result
}
