package narrationguard

import (
	"regexp"
	"strings"
	"unicode/utf8"
)

var markup = regexp.MustCompile("\x60|<[" + alphabet + "/!?]|\\]\\(|\\*\\*|__|&(#[" + alpha + "]+|[" + alphabet + "]+);")
var card = regexp.MustCompile("[0-9]([" + white + "-]?[0-9])*")
var grouped = regexp.MustCompile("[0-9]{3}-[0-9]{2}-[0-9]{4}")
var secret = regexp.MustCompile("(?i)(sk|pk|api|key|token)[_-][" + alpha + "_-]{8,}")

func screens(p *passage) map[string]int {
	m := map[string]int{}
	a := []rune(p.text)
	for start, n := range p.addr {
		for i := start; i < start+n; i++ {
			a[i] = 'X'
		}
	}
	for _, v := range markup.FindAllString(string(a), -1) {
		if v[0] == '<' {
			v = "<"
		}
		m["m"+v]++
	}
	for _, v := range card.FindAllString(p.text, -1) {
		n := 0
		for _, c := range v {
			if digit(c) {
				n++
			}
		}
		if n >= 13 && n <= 19 {
			m["c"+v]++
		}
	}
	for i, re := range []*regexp.Regexp{grouped, secret} {
		for _, pos := range re.FindAllStringIndex(p.text, -1) {
			prev, _ := utf8.DecodeLastRuneInString(p.text[:pos[0]])
			next, _ := utf8.DecodeRuneInString(p.text[pos[1]:])
			if alnum(prev) || i == 0 && (prev == '-' || next == '-' || alnum(next)) {
				continue
			}
			m["s"+p.text[pos[0]:pos[1]]]++
		}
	}
	return m
}

type key struct {
	code, s string
	pair    int
}

func classify(a []token, i int, elsewhere, verbs map[string]bool) key {
	t := a[i]
	s := t.s
	lo := lower(s)
	k := key{s: s}
	switch t.kind {
	case "addr":
		k.code = "address"
	case "other":
		k.code = "unsupported-characters"
	case "mark":
		money := i+1 < len(a) && a[i+1].gap == "" && has(currency, a[i+1].s)
		if has(quantity, s) || has(before, s) && (follows(a, i) || money && follows(a, i+1)) {
			k.code = "quantity-changed"
		} else {
			k.code = "sentence-structure-changed"
		}
	default:
		if t.pair != 0 {
			return key{"content-changed", "", t.pair}
		}
		if verbs[s] {
			return key{code: "direction-changed"}
		}
		_, n := utf8.DecodeRuneInString(s)
		cap := lo != s && s != "I" && !strings.HasPrefix(s, "I'") && (!t.initial || lower(s[n:]) != s[n:] || elsewhere[s])
		if !cap {
			k.s = lo
		}
		exact, _ := group(s)
		id, code := group(lo)
		if cap && strings.IndexFunc(s, func(c rune) bool { return letter(c) && fold(c) == c }) >= 0 {
			id = ""
		}
		switch {
		case strings.IndexFunc(s, digit) >= 0 || exact == "Q2" || has("Q1 Q3", id):
			k.code = "quantity-changed"
		case cap && exact == "C":
			k.code = "calendar"
		case strings.HasSuffix(lo, "n't"):
			k.code = "negation-changed"
		case has("N U T D S P K I", id):
			k.code = code
		case cap:
			k.code = "entity-changed"
		default:
			k.code = "content-changed"
		}
	}
	return k
}
func reordered(a, b []key, count int) bool {
	if count < 2 {
		return false
	}
	best := make([]int, len(b)+1)
	for _, x := range a {
		diag := 0
		for j, y := range b {
			above := best[j+1]
			if x == y {
				best[j+1] = diag + 1
			} else {
				best[j+1] = max(above, best[j])
			}
			diag = above
		}
	}
	return best[len(b)] < count
}
func reasons(a, b *passage, blocked map[string]bool) map[string]bool {
	codes := map[string]bool{}
	if utf8.RuneCountInString(b.raw) > utf8.RuneCountInString(a.raw)*3/2+40 {
		codes["too-long"] = true
	}
	old := screens(a)
	for k, v := range screens(b) {
		if v > old[k] {
			if k[0] == 'm' {
				codes["link-or-markup"] = true
			} else {
				codes["sensitive-text"] = true
			}
		}
	}
	x, y := a.items, b.items
	p, q := verb(x), verb(y)
	verbs := map[string]bool{}
	if p >= 0 && q >= 0 {
		u, v := x[p].s, y[q].s
		if u != v && (!blocked["rise"] && has("rose increased", u) && has("rose increased", v) || !blocked["fall"] && has("fell decreased", u) && has("fell decreased", v)) {
			verbs[u] = true
			verbs[v] = true
		}
	}
	same := a.end == b.end && len(x) == len(y)
	if same {
		for i, t := range x {
			u := y[i]
			if t.gap != u.gap || t.kind != u.kind || t.pair != u.pair || t.pair != 0 && (first(t.s) == t.s) != (first(u.s) == u.s) || t.pair == 0 && t.s != u.s && !(len(verbs) > 0 && p == i && q == i) {
				same = false
				break
			}
		}
	}
	if same {
		return codes
	}
	elsewhere := map[string]bool{}
	sides := [2][]token{x, y}
	for _, side := range sides {
		for _, t := range side {
			if t.kind == "word" && !t.initial {
				elsewhere[t.s] = true
			}
		}
	}
	var keys [2][]key
	for j, side := range sides {
		for i := range side {
			keys[j] = append(keys[j], classify(side, i, elsewhere, verbs))
		}
	}
	words := [2]map[string]bool{{}, {}}
	common := 0
	diff := map[string]bool{}
	for j, side := range sides {
		counts := map[key]int{}
		for _, k := range keys[1-j] {
			counts[k]++
		}
		for i, t := range side {
			k := keys[j][i]
			if counts[k] > 0 {
				counts[k]--
				if j == 0 {
					common++
				}
				continue
			}
			lo := lower(t.s)
			if t.kind == "word" {
				for _, w := range strings.Fields(lo) {
					words[j][w] = true
				}
			}
			switch {
			case k.code == "address" && j == 1:
				if strings.Contains(lo, "@") {
					diff["sensitive-text"] = true
				}
				if !strings.Contains(lo, "@") || strings.Contains(lo, "://") || strings.Contains(lo, "www.") || strings.Contains(lo, "mailto:") {
					diff["link-or-markup"] = true
				}
			case k.code == "address" || k.code == "instruction-added" && j == 0:
				diff["content-changed"] = true
			case k.code == "calendar":
				diff["time-changed"] = true
			default:
				diff[k.code] = true
			}
		}
	}
	for i, set := range words {
		for w := range set {
			for _, p := range strings.Fields(prefixes) {
				if words[1-i][p+w] {
					diff["negation-changed"] = true
				}
			}
		}
	}
	if reordered(keys[0], keys[1], common) {
		diff["binding-changed"] = true
	}
	if len(diff) == 0 {
		diff["content-changed"] = true
	}
	for k := range diff {
		codes[k] = true
	}
	return codes
}
