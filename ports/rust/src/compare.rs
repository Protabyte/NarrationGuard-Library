use super::*;

fn verb(a: &[Token]) -> Option<usize> {
    if a.len() < 4 { return None }
    let w = |i: usize| a.get(i).map_or("", |t| t.s.as_str());
    let i =
        if w(0) == "The" && (has(AMOUNTS, w(1)) || has(MEASURES, w(1))) {
            2
        } else if first(w(0)) != w(0) && has(AMOUNTS, &first(w(0))) {
            1
        } else { return None };
    let mut k = i + 1 + usize::from(w(i + 1) == "by");
    if !has(CHANGE, w(i)) || !fig(w(k)) || w(k + 1) != "percent" {
        return None
    }
    k += 2;
    if w(k) == "in" { k += 2 }
    if w(k) == "." { k += 1 }
    (k == a.len()).then_some(i)
}

fn screens(p: &Passage) -> HashMap<(char, String), usize> {
    let mut counts = HashMap::new();
    let s = &p.text;
    let mut add =
        |kind: char, i: usize, j: usize|
            {
                *counts.entry((kind,
                                    s[i..j].iter().collect::<String>())).or_default() += 1
            };
    let mut i = 0;
    while i < s.len() {
        if let Some(n) = p.addr.get(&i) { i += n; continue }
        let c = s[i];
        let next = at(s, i + 1);
        let n =
            match c {
                '\u{60}' => 1,
                '<' if
                    p.addr.contains_key(&(i + 1)) || letter(next) ||
                        "/!?".contains(next) => 1,
                ']' if next == '(' => 2,
                '*' | '_' if next == c => 2,
                '&' => {
                    let numbered = next == '#';
                    let start = i + 1 + usize::from(numbered);
                    let mut j = start;
                    while !p.addr.contains_key(&j) &&
                            (letter(at(s, j)) || numbered && at(s, j).is_ascii_digit())
                        {
                        j += 1
                    }
                    if j > start && at(s, j) == ';' { j + 1 - i } else { 0 }
                }
                _ => 0,
            };
        if n > 0 { add('m', i, i + n) }
        i += n.max(1)
    }
    i = 0;
    while i < s.len() {
        if !s[i].is_ascii_digit() { i += 1; continue }
        let start = i;
        let mut digits = 1;
        loop {
            let j =
                i + 1 +
                    usize::from(white(at(s, i + 1)) || at(s, i + 1) == '-');
            if !at(s, j).is_ascii_digit() { break }
            i = j;
            digits += 1
        }
        if (13..=19).contains(&digits) { add('c', start, i + 1) }
        i += 1
    }
    let joins = |c| alnum(c) || c == '-';
    for (i, chunk) in s.windows(11).enumerate() {
        if !joins(at(s, i.wrapping_sub(1))) && !joins(at(s, i + 11)) &&
                chunk.iter().enumerate().all(|(k, c)|
                        if k == 3 || k == 6 {
                            *c == '-'
                        } else { c.is_ascii_digit() }) {
            add('g', i, i + 11)
        }
    }
    i = 0;
    while i < s.len() {
        if !alnum(at(s, i.wrapping_sub(1))) {
            let head: String =
                s[i..].iter().take(5).copied().map(fold).collect();
            if let Some(name) =
                    ["sk", "pk", "api", "key",
                                    "token"].iter().find(|n| head.starts_with(**n)) {
                let start = i + name.len();
                let mut j = start;
                if matches!(at(s,start),'-'|'_') {
                    while joins(at(s, j)) || at(s, j) == '_' { j += 1 }
                    if j - start >= 9 { add('s', i, j); i = j; continue }
                }
            }
        }
        i += 1
    }
    counts
}
#[derive(PartialEq,Eq,Hash)]
struct Key(&'static str, String, usize);
fn classify(a: &[Token], i: usize, elsewhere: &HashSet<&str>, verbs: &[&str])
    -> Key {
    let t = &a[i];
    let s = t.s.as_str();
    let simple = |code| Key(code, s.into(), 0);
    match t.kind {
        "addr" => return simple("address"),
        "other" => return simple("unsupported-characters"),
        "mark" => {
            let money =
                a.get(i +
                            1).is_some_and(|u| u.gap.is_empty() && has(CURRENCY, &u.s));
            return simple(if has(QUANTITY, s) ||
                            has(BEFORE, s) &&
                                (follows(a, i) || money && follows(a, i + 1)) {
                        "quantity-changed"
                    } else { "sentence-structure-changed" })
        }
        _ => (),
    }
    if t.pair != 0 { return Key("content-changed", String::new(), t.pair) }
    if verbs.contains(&s) {
        return Key("direction-changed", String::new(), 0)
    }
    let lo = lower(s);
    let cap =
        lo != s && s != "I" && !s.starts_with("I'") &&
            (!t.initial || s.chars().skip(1).any(|c| fold(c) != c) ||
                    elsewhere.contains(s));
    let (id, code) =
        if !cap || s.chars().all(|c| !letter(c) || fold(c) != c) {
            group(&lo)
        } else { ("", "") };
    let reason =
        if s.bytes().any(|c| c.is_ascii_digit()) || has(LISTQ2, s) ||
                has("Q1 Q3", id) {
            "quantity-changed"
        } else if cap && has(LISTC, s) {
            "calendar"
        } else if lo.ends_with("n't") {
            "negation-changed"
        } else if has("N U T D S P K I", id) {
            code
        } else if cap { "entity-changed" } else { "content-changed" };
    Key(reason, if cap { s.into() } else { lo }, 0)
}
fn reordered(a: &[Key], b: &[Key], count: usize) -> bool {
    if count < 2 { return false }
    let mut best = vec![0usize;b.len()+1];
    for x in a {
        let mut diag = 0;
        for (j, y) in b.iter().enumerate() {
            let above = best[j + 1];
            best[j + 1] = if x == y { diag + 1 } else { above.max(best[j]) };
            diag = above;
        }
    }
    best[b.len()] < count
}
pub(super) fn reasons(a: &Passage, b: &Passage, blocked: &Codes) -> Codes {
    let mut codes = Codes::new();
    if b.raw.chars().count() > a.raw.chars().count() * 3 / 2 + 40 {
        codes.insert("too-long");
    }
    let old = screens(a);
    for (k, v) in screens(b) {
        if v > old.get(&k).copied().unwrap_or(0) {
            codes.insert(if k.0 == 'm' {
                    "link-or-markup"
                } else { "sensitive-text" });
        }
    }
    let (x, y) = (&a.items, &b.items);
    let mut verbs = vec![];
    let mut pos = None;
    if let (Some(i), Some(j)) = (verb(x), verb(y)) {
        let (u, v) = (x[i].s.as_str(), y[j].s.as_str());
        if u != v &&
                (!blocked.contains("rise") && has("rose increased", u) &&
                            has("rose increased", v) ||
                        !blocked.contains("fall") && has("fell decreased", u) &&
                            has("fell decreased", v)) {
            verbs = vec![u,v];
            if i == j { pos = Some(i) }
        }
    }
    if a.end == b.end && x.len() == y.len() &&
            x.iter().zip(y).enumerate().all(|(i, (t, u))|
                    t.gap == u.gap && t.kind == u.kind && t.pair == u.pair &&
                        if t.pair != 0 {
                            (first(&t.s) == t.s) == (first(&u.s) == u.s)
                        } else { t.s == u.s || pos == Some(i) }) {
        return codes
    }
    let elsewhere =
        x.iter().chain(y).filter(|t|
                        t.kind == "word" &&
                            !t.initial).map(|t| t.s.as_str()).collect();
    let keys =
        [x,
                    y].map(|a|
                (0..a.len()).map(|i|
                            classify(a, i, &elsewhere, &verbs)).collect::<Vec<_>>());
    let mut diff = Codes::new();
    let mut common = 0;
    let mut words: [HashSet<String>; 2] = Default::default();
    for (side, a) in [x, y].iter().enumerate() {
        let mut counts = HashMap::new();
        for k in &keys[1 - side] { *counts.entry(k).or_insert(0) += 1 }
        for (t, k) in a.iter().zip(&keys[side]) {
            let n = counts.entry(k).or_insert(0);
            if *n > 0 { *n -= 1; if side == 0 { common += 1 } continue }
            let lo = lower(&t.s);
            if t.kind == "word" {
                words[side].extend(lo.split_whitespace().map(str::to_owned))
            }
            match k.0 {
                "address" if side == 1 => {
                    if lo.contains('@') { diff.insert("sensitive-text"); }
                    if !lo.contains('@') || lo.contains("://") ||
                                lo.contains("www.") || lo.contains("mailto:") {
                        diff.insert("link-or-markup");
                    }
                }
                "address" | "instruction-added" if side == 0 => {
                    diff.insert("content-changed");
                }
                "calendar" => { diff.insert("time-changed"); }
                code => { diff.insert(code); }
            }
        }
    }
    if words.iter().enumerate().any(|(j, set)|
                set.iter().any(|w|
                        PREFIXES.split_whitespace().any(|p|
                                words[1 - j].contains(&format!("{p}{w}"))))) {
        diff.insert("negation-changed");
    }
    if reordered(&keys[0], &keys[1], common) {
        diff.insert("binding-changed");
    }
    if diff.is_empty() { diff.insert("content-changed"); }
    codes.extend(diff);
    codes
}
