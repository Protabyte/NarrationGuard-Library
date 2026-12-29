// Package narrationguard checks proposed rewrites using the experimental ruleset 1.
package narrationguard

import (
	"crypto/sha256"
	"fmt"
	"golang.org/x/text/unicode/norm"
	"regexp"
	"slices"
	"strings"
	"unicode"
	"unicode/utf8"
)

type Indexed struct {
	Index int
	Text  string
}
type Pair [2]string
type Evaluator func(original, rewording string) string
type Result struct {
	Verdict        string
	Texts          []string
	RefusedIndexes []int
	Reasons        []string
	Ruleset        string
	SemanticStatus string
}

const white = " \t\r\n\u00a0\u2009\u202f"
const alphabet = "A-Za-zÀ-ÖØ-öø-ſ"
const alpha = alphabet + "0-9"

var plain = regexp.MustCompile("^[" + alphabet + "]+(-[" + alphabet + "]+)*$")
var figure = regexp.MustCompile("^(([0-9]+|[1-9][0-9]{0,2}(,[0-9]{3})+)(\\.[0-9]+)?|\\.[0-9]+)$")
var address = regexp.MustCompile("(?i)@[" + alpha + "]|[" + alpha + "]://|(^|[^" + alpha + "])(www\\.|mailto:)[" + alpha + "]|(^|[^.])\\.[" + alphabet + "]{2}")
var reference = regexp.MustCompile("(?i)&([" + alpha + "#]+;|#|quot|apos|amp|lt|gt)")
var listed = func() map[string]bool {
	m := map[string]bool{}
	for _, l := range []string{listQ1, listQ2, listQ3, listC, listN, listU, listT, listD, listS, listP, listK, listI, "a an the am is are be being has have having do does by in at of as what who which that other same such else own"} {
		for _, w := range strings.Fields(l) {
			m[lower(w)] = true
		}
	}
	return m
}()

func has(list, s string) bool {
	return s != "" && !strings.Contains(s, " ") && strings.Contains(" "+list+" ", " "+s+" ")
}
func digit(c rune) bool { return c >= '0' && c <= '9' }
func letter(c rune) bool {
	return c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= 'À' && c <= 'ſ' && c != '×' && c != '÷'
}
func alnum(c rune) bool { return letter(c) || digit(c) }
func space(c rune) bool { return strings.ContainsRune(white, c) }
func supported(c rune) bool {
	return space(c) || c >= '!' && c <= '~' || c >= '¡' && c <= 'ſ' && c != '\u00ad' || strings.ContainsRune("‘’“”–—…−≤≥≠≈€", c)
}
func fold(c rune) rune {
	if c == 'İ' || !letter(c) {
		return c
	}
	return unicode.ToLower(c)
}
func lower(s string) string { return strings.Map(fold, s) }
func first(s string) string {
	if s == "" {
		return ""
	}
	c, n := utf8.DecodeRuneInString(s)
	return string(fold(c)) + s[n:]
}
func parts(w string) []string {
	if strings.Contains(w, "-") {
		return append([]string{w}, strings.Split(w, "-")...)
	}
	return []string{w}
}
func valid(pairs []Pair) bool {
	if len(pairs) > 200 {
		return false
	}
	seen := map[string]bool{}
	for _, pair := range pairs {
		for _, phrase := range pair {
			words := strings.Split(phrase, " ")
			if len(words) > 5 {
				return false
			}
			for _, w := range words {
				if !plain.MatchString(w) || lower(w) != w || seen[w] {
					return false
				}
				for _, p := range parts(w) {
					if listed[p] {
						return false
					}
				}
				seen[w] = true
			}
		}
	}
	for w := range seen {
		for _, p := range strings.Fields(prefixes) {
			if seen[p+w] {
				return false
			}
		}
	}
	return true
}
func letters(s string) string {
	return strings.Map(func(c rune) rune {
		if letter(c) {
			return fold(c)
		}
		return -1
	}, norm.NFKC.String(s))
}
func holds(phrase, text string) bool {
	for _, w := range strings.Fields(phrase) {
		for _, p := range parts(w) {
			stem := letters(p)
			for _, e := range []string{"ies", "es", "s", "y"} {
				if strings.HasSuffix(stem, e) {
					stem = strings.TrimSuffix(stem, e)
					break
				}
			}
			if strings.Contains(text, stem) {
				return true
			}
		}
	}
	return false
}
func usable(pairs []Pair, sides [2][]*passage) []Pair {
	if len(pairs) == 0 {
		return nil
	}
	used := map[Pair]bool{}
	for j, side := range sides {
		for _, p := range side {
			text := letters(p.raw)
			for _, pair := range pairs {
				if holds(pair[1-j], text) {
					return nil
				}
				if j == 0 && holds(pair[0], text) {
					used[pair] = true
				}
			}
		}
	}
	overlap := func(a, b string) bool { return holds(a, letters(b)) || holds(b, letters(a)) }
	for a := range used {
		for b := range used {
			if a != b && overlap(a[0], b[0]) != overlap(a[1], b[1]) {
				return nil
			}
		}
	}
	return pairs
}

type token struct {
	s, gap, kind    string
	pair            int
	initial, starts bool
}
type passage struct {
	raw, text, end string
	items          []token
	addr           map[int]int
	locked         bool
}

func at(a []rune, i int) rune {
	if i < 0 || i >= len(a) {
		return 0
	}
	return a[i]
}
func sentence(a []rune) bool {
	i := len(a) - 1
	for i >= 0 && has(closing, string(a[i])) {
		i--
	}
	return i >= 0 && strings.ContainsRune(".?!…", a[i])
}
func parse(raw string, many bool) *passage {
	p := &passage{raw: raw, addr: map[int]int{}}
	var s []rune
	a := []rune(raw)
	add := func(x []rune) { s = append(s, []rune(norm.NFC.String(strings.ReplaceAll(string(x), "\r\n", "\n")))...) }
	last := 0
	for i := 0; i < len(a); {
		if space(a[i]) {
			i++
			continue
		}
		start := i
		for i < len(a) && !space(a[i]) {
			i++
		}
		if address.MatchString(string(a[start:i])) {
			end := i
			for start < end && !alnum(a[start]) && a[start] != '@' {
				start++
			}
			for end > start && !alnum(a[end-1]) && a[end-1] != '/' {
				end--
			}
			if start < end {
				add(a[last:start])
				p.addr[len(s)] = end - start
				s = append(s, a[start:end]...)
				last = end
			}
		}
	}
	add(a[last:])
	if !many {
		k := len(s)
		for k > 0 && space(s[k-1]) {
			k--
		}
		if len(s)-k == 1 || len(s)-k == 2 && sentence(s[:k]) {
			s = s[:k]
		}
	}
	p.text = string(s)
	p.locked = len(p.addr) > 0 || reference.MatchString(p.text)
	for i, c := range s {
		if has(fixed, string(c)) || strings.ContainsRune("\t\n\v\f\r\u0085\u2028\u2029", c) || (c == '\'' || c == '’') && !alnum(at(s, i-1)) || many && space(c) && (i == 0 || i+1 == len(s) || space(at(s, i+1))) {
			p.locked = true
		}
	}
	return p
}
func (p *passage) cut(free, apos bool) {
	s := []rune(p.text)
	if free {
		var out []rune
		for i := 0; i < len(s); {
			if !space(s[i]) {
				c := s[i]
				if apos && c == '’' && letter(at(s, i-1)) && letter(at(s, i+1)) {
					c = '\''
				}
				out = append(out, c)
				i++
				continue
			}
			j := i
			for i < len(s) && space(s[i]) {
				i++
			}
			switch {
			case digit(at(s, j-1)) && digit(at(s, i)):
				out = append(out, s[j:i]...)
			case i-j == 1 || i-j == 2 && sentence(s[:j]):
				if j > 0 {
					out = append(out, ' ')
				}
			default:
				out = append(out, s[j:i]...)
			}
		}
		s = out
		p.text = string(s)
	}
	initial, pending := true, true
	for i := 0; ; {
		start := i
		for i < len(s) && space(s[i]) {
			i++
		}
		gap := string(s[start:i])
		if i == len(s) {
			p.end = gap
			break
		}
		if len(p.items) == 0 {
			gap = "^" + gap
		}
		k := i + 1
		c := s[i]
		kind := "word"
		switch {
		case p.addr[i] > 0:
			k = i + p.addr[i]
			kind = "addr"
		case !supported(c):
			kind = "other"
			for k < len(s) && p.addr[k] == 0 && !supported(s[k]) {
				k++
			}
		case alnum(c) || c == '.' && digit(at(s, k)) && (gap != "" || has(opening+" "+currency+" - – — −", p.items[len(p.items)-1].s)):
			for k < len(s) && p.addr[k] == 0 {
				d := s[k]
				if !alnum(d) && !((d == '\'' || d == '-') && alnum(s[k-1]) && alnum(at(s, k+1))) && !((d == ',' || d == '.') && digit(s[k-1]) && digit(at(s, k+1))) {
					break
				}
				k++
			}
		default:
			kind = "mark"
		}
		t := token{s: string(s[i:k]), gap: gap, kind: kind}
		if pending && gap != "" {
			t.starts = true
			pending = false
		}
		if kind == "word" {
			t.initial = initial
			initial = false
		} else if kind == "mark" && strings.ContainsRune(".?!…", c) {
			j := k
			for j < len(s) && has(closing, string(s[j])) {
				j++
			}
			if j == len(s) || space(s[j]) {
				initial = true
				pending = true
			}
		}
		p.items = append(p.items, t)
		i = k
	}
}
func follows(a []token, i int) bool {
	return i+1 < len(a) && a[i+1].gap == "" && figure.MatchString(a[i+1].s)
}
func blockMixed(side []*passage, blocked map[string]bool) {
	seen := map[string]string{}
	mark := func(k, v string) {
		if old, ok := seen[k]; ok && old != v {
			blocked[k] = true
		}
		seen[k] = v
	}
	for _, p := range side {
		for i, t := range p.items {
			s := lower(t.s)
			a := p.items
			if i > 0 && has("$ £", a[i-1].s) && t.gap == "" && figure.MatchString(s) && len(strings.ReplaceAll(strings.Split(s, ".")[0], ",", "")) >= 4 {
				mark("money", fmt.Sprint(strings.Contains(s, ",")))
			}
			switch {
			case strings.HasSuffix(s, "n't"):
				mark("not", "short")
			case has("not cannot", s):
				mark("not", "long")
			case s == "percent":
				mark("share", "word")
			case s == "%" && i > 0 && figure.MatchString(a[i-1].s):
				mark("share", fmt.Sprint(t.gap == ""))
			case has("- −", s) && follows(a, i):
				mark("minus", s)
			case has("rose increased", s):
				mark("rise", s)
			case has("fell decreased", s):
				mark("fall", s)
			}
		}
	}
}
func (p *passage) transform(pairs []Pair, side int, blocked map[string]bool, alone bool) {
	a := p.items
	n := len(a)
	w := func(i int) string {
		if i < 0 || i >= n || a[i].pair != 0 {
			return ""
		}
		return a[i].s
	}
	gap := func(i int) string {
		if i < 0 || i >= n {
			return "^"
		}
		return a[i].gap
	}
	ended := func(i int) bool { return i+1 == n || gap(i+1) == "" && has(". , ;", w(i+1)) && gap(i+2) != "" }
	closed := func(i int) bool { return ended(i) || gap(i+1) == " " && has("of in from to", w(i+1)) }
	for i, t := range a {
		if t.pair != 0 {
			continue
		}
	nextPair:
		for j, pair := range pairs {
			words := strings.Fields(pair[side])
			end := i + len(words)
			if end > n {
				continue
			}
			if i == 0 {
				if end == n && p.end == "" || end < n && gap(end) == "" {
					continue
				}
			} else if !has(determiners, first(w(i-1))) || t.gap != " " || gap(end) == "" && !(has(". , ; : ? !", w(end)) && gap(end+1) != "") {
				continue
			}
			for k, word := range words {
				x := w(i + k)
				if i+k == 0 {
					x = first(x)
				}
				if word != x || k > 0 && gap(i+k) != " " {
					continue nextPair
				}
			}
			for k := i; k < end; k++ {
				a[k].pair = j + 1
			}
			break
		}
	}
	var out []token
	start := 0
	for i, t := range a {
		if t.starts {
			start = i
		}
		s, prev, prior := w(i), w(i-1), w(i-2)
		if !blocked["money"] && has("$ £", prev) && t.gap == "" && figure.MatchString(s) && strings.Contains(s, ",") && has("is are was were be to from by at of cost costs paid", prior) && ended(i) {
			t.s = strings.ReplaceAll(s, ",", "")
		}
		if !blocked["not"] && strings.HasSuffix(s, "n't") {
			word := first(s)
			thing := i-start == 2 && prior == "The" && (has(things, prev) || has(things, strings.TrimSuffix(prev, "s")))
			k := i + 1
			if w(k) == "yet" {
				k++
			}
			state := states
			if has(have, word) {
				if w(k) == "been" {
					k++
				} else {
					state = "opened closed changed"
				}
			}
			end := k+1 == n || w(k+1) == "." && gap(k+2) != ""
			simple := alone && has(action, word) && has(verbs, w(i+1))
			if simple {
				for j, u := range a {
					lo := lower(u.s)
					id, _ := group(lo)
					if j < i && (u.kind == "mark" || has("do does did has have had is are was were be need needs as what who which that", lo) || strings.HasSuffix(lo, "n't") || has("N U P K", id)) || j > i && has("but only", lo) {
						simple = false
						break
					}
				}
			}
			if simple || (has(be, word) || has(have, word)) && thing && has(state, w(k)) && end {
				if word == "can't" {
					t.s = s[:1] + "annot"
				} else {
					t.s = s[:len(s)-3]
					if word == "won't" {
						t.s = s[:1] + "ill"
					}
					out = append(out, t)
					t = token{s: "not", gap: " ", kind: "word"}
				}
			}
		}
		if s == "%" && !blocked["share"] && (t.gap == "" || t.gap == " ") && figure.MatchString(prev) && !strings.Contains(prev, ",") && len(strings.Split(prev, ".")[0]) <= 3 && closed(i) && (has("is are was were "+change, prior) || has("by to", prior) && has(change, w(i-3))) {
			t = token{s: "percent", gap: " ", kind: "word"}
		}
		if s == "−" && !blocked["minus"] && t.gap == " " && follows(a, i) && (i == 1 && prev == "At" || i-start == 3 && w(i-3) == "The" && has("temperature reading balance", prior) && has("is was", prev) && (closed(i+1) || has("% ° percent degree degrees", w(i+2)) && (gap(i+2) == "" || gap(i+2) == " "))) {
			t.s = "-"
		}
		if t.pair != 0 && len(out) > 0 && out[len(out)-1].pair == t.pair {
			out[len(out)-1].s += " " + t.s
		} else {
			out = append(out, t)
		}
	}
	p.items = out
}
func verb(a []token) int {
	if len(a) < 4 {
		return -1
	}
	i := 1
	if a[0].s == "The" && has(amounts+" "+measures, a[1].s) {
		i = 2
	} else if first(a[0].s) == a[0].s || !has(amounts, first(a[0].s)) {
		return -1
	}
	k := i + 1
	if a[k].s == "by" {
		k++
	}
	if !has(change, a[i].s) || k+1 >= len(a) || !figure.MatchString(a[k].s) || a[k+1].s != "percent" {
		return -1
	}
	k += 2
	if k < len(a) && a[k].s == "in" {
		k += 2
	}
	if k < len(a) && a[k].s == "." {
		k++
	}
	if k == len(a) {
		return i
	}
	return -1
}

// Check compares one sentence. Texts has exactly one entry.
func Check(original, rewording string, pairs []Pair, evaluate Evaluator) Result {
	return check([]string{original}, []Indexed{{0, rewording}}, pairs, evaluate, false)
}

// CheckSet returns every original on any refusal.
func CheckSet(originals []string, rewordings []Indexed, pairs []Pair, evaluate Evaluator) Result {
	return check(originals, rewordings, pairs, evaluate, true)
}
func judge(e Evaluator, a, b string) (d string) {
	defer func() {
		if recover() != nil {
			d = ""
		}
	}()
	return e(a, b)
}
func check(originals []string, rewordings []Indexed, pairs []Pair, evaluate Evaluator, many bool) Result {
	result := Result{"refused", append([]string{}, originals...), []int{}, []string{}, "ng-ruleset-1", "not-run"}
	refuse := func(code string) Result { result.Reasons = append(result.Reasons, code); return result }
	if !valid(pairs) {
		result.Ruleset += "+invalid"
		return refuse("configuration-invalid")
	}
	if len(pairs) > 0 {
		lines := []string{}
		for _, p := range pairs {
			lines = append(lines, p[0]+"\t"+p[1]+"\n")
		}
		slices.Sort(lines)
		result.Ruleset += fmt.Sprintf("+%x", sha256.Sum256([]byte(strings.Join(lines, ""))))
	}
	n := len(originals)
	if n == 0 || n > 100 {
		return refuse("input-invalid")
	}
	if len(rewordings) != n {
		return refuse("set-mismatch")
	}
	proposals := make([]string, n)
	seen := make([]bool, n)
	for _, t := range rewordings {
		if t.Index < 0 || t.Index >= n || seen[t.Index] {
			return refuse("set-mismatch")
		}
		seen[t.Index] = true
		proposals[t.Index] = t.Text
	}
	rows := make([][2]*passage, n)
	var sides [2][]*passage
	free, apos := true, true
	ok := func(s string) bool {
		return utf8.ValidString(s) && utf8.RuneCountInString(s) <= 10000 && strings.Trim(s, white) != ""
	}
	for i, s := range originals {
		if !ok(s) || !ok(proposals[i]) {
			continue
		}
		for j, text := range []string{s, proposals[i]} {
			p := parse(text, many)
			rows[i][j] = p
			sides[j] = append(sides[j], p)
			free = free && !p.locked
		}
	}
	for _, side := range sides {
		forms := map[rune]bool{}
		for _, p := range side {
			a := []rune(p.text)
			for i, c := range a {
				if (c == '\'' || c == '’') && letter(at(a, i-1)) && letter(at(a, i+1)) {
					forms[c] = true
				}
			}
		}
		if len(forms) > 1 {
			apos = false
		}
	}
	blocked := map[string]bool{}
	for _, side := range sides {
		for _, p := range side {
			p.cut(free, apos)
		}
		blockMixed(side, blocked)
	}
	if free {
		pairs = usable(pairs, sides)
	} else {
		blocked["rise"] = true
		blocked["fall"] = true
	}
	ends := func(s string) bool { return len(s) > 0 && strings.ContainsAny(s[len(s)-1:], ".?!") }
	all := map[string]bool{}
	for i, row := range rows {
		codes := map[string]bool{"input-invalid": true}
		if row[0] != nil {
			if free {
				for j, p := range row {
					p.transform(pairs, j, blocked, (i == 0 || ends(originals[i-1])) && (i+1 == n || ends(p.raw)))
				}
			}
			codes = reasons(row[0], row[1], blocked)
		}
		if len(codes) > 0 {
			result.RefusedIndexes = append(result.RefusedIndexes, i)
			for k := range codes {
				all[k] = true
			}
		}
	}
	for _, k := range strings.Fields(order) {
		if all[k] {
			result.Reasons = append(result.Reasons, k)
		}
	}
	if len(result.Reasons) > 0 {
		return result
	}
	if evaluate != nil {
		for i, s := range result.Texts {
			switch judge(evaluate, s, proposals[i]) {
			case "faithful":
				result.SemanticStatus = "passed"
				continue
			case "unfaithful":
				result.SemanticStatus = "refused"
			default:
				result.SemanticStatus = "unavailable"
			}
			result.RefusedIndexes = []int{i}
			return refuse("evaluator-" + result.SemanticStatus)
		}
	}
	result.Verdict = "accepted-by-checks"
	result.Texts = proposals
	return result
}
