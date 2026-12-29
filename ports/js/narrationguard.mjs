import { createHash } from "node:crypto";
import { readFileSync } from "node:fs";
const r = JSON.parse(
  readFileSync(new URL("../../contract/ruleset-1.json", import.meta.url)),
);
const g = r.wordGroups,
  change = g["words of change"],
  groups = new Map(r.lists.flatMap((l) => l.words.map((w) => [w, l])));
const lower = (s) => s.replace(/[A-ZÀ-ÖØ-ÞĀ-įı-ſ]/g, (c) => c.toLowerCase()),
  first = (s) => lower(s.slice(0, 1)) + s.slice(1);
const is = (s, list) => list.split(" ").includes(s);
const forbidden = new Set(
  [...groups.keys()]
    .map(lower)
    .concat(
      "a an the am is are be being has have having do does by in at of as what who which that other same such else own".split(
        " ",
      ),
    ),
);
const parts = (w) => (w.includes("-") ? [w, ...w.split("-")] : [w]);
function valid(pairs) {
  const seen = new Set();
  if (pairs.length > 200) return false;
  for (const pair of pairs) {
    if (!Array.isArray(pair) || pair.length !== 2) return false;
    for (const phrase of pair) {
      if (typeof phrase !== "string" || phrase.split(" ").length > 5)
        return false;
      for (const w of phrase.split(" ")) {
        if (
          !/^[A-Za-zÀ-ÖØ-öø-ſ]+(?:-[A-Za-zÀ-ÖØ-öø-ſ]+)*$/.test(w) ||
          lower(w) !== w ||
          seen.has(w) ||
          parts(w).some((p) => forbidden.has(p))
        )
          return false;
        seen.add(w);
      }
    }
  }
  return ![...seen].some((w) =>
    r.negatingPrefixes.some((p) => seen.has(p + w)),
  );
}
const letters = (s) =>
  lower(s.normalize("NFKC").replace(/[^A-Za-zÀ-ÖØ-öø-ſ]/g, ""));
function usable(pairs, sides) {
  const held = (p, s) =>
    p
      .split(" ")
      .flatMap(parts)
      .some((w) => s.includes(letters(w).replace(/(ies|es|s|y)$/, "")));
  const texts = sides.map((side) => side.map((p) => letters(p.raw)));
  if (
    pairs.some((pair) =>
      texts.some((ts, i) => ts.some((t) => held(pair[1 - i], t))),
    )
  )
    return [];
  const used = pairs.filter(([p]) => texts[0].some((t) => held(p, t)));
  const overlap = (a, b) => held(a, letters(b)) || held(b, letters(a));
  return used.some(([a, b]) =>
    used.some(([c, d]) => overlap(a, c) !== overlap(b, d)),
  )
    ? []
    : pairs;
}
const white = /[ \t\r\n\u00a0\u2009\u202f]/,
  letter = /[a-zA-ZÀ-ÖØ-öø-ſ]/,
  alnum = (c) => !!c && (letter.test(c) || /[0-9]/.test(c));
const fig = (s) =>
  /^(?:(?:\d+|[1-9]\d{0,2}(?:,\d{3})+)(?:\.\d+)?|\.\d+)$/.test(s);
const ends = (s) => /[.?!…][)\]}”’"']*$/.test(s);
const isAddr =
  /@[a-z0-9À-ÖØ-öø-ſ]|[a-z0-9À-ÖØ-öø-ſ]:\/\/|(?<![a-z0-9À-ÖØ-öø-ſ])(?:www\.|mailto:)[a-z0-9À-ÖØ-öø-ſ]|(?<!\.)\.[a-zÀ-ÖØ-öø-ſ]{2}/i;
function passage(raw, many) {
  const addr = new Map();
  let s = "",
    last = 0;
  const fold = (t) => t.normalize("NFC").replaceAll("\r\n", "\n");
  for (const m of raw.matchAll(/[^ \t\r\n\u00a0\u2009\u202f]+/g)) {
    if (!isAddr.test(m[0])) continue;
    let a = m.index,
      b = a + m[0].length;
    while (!alnum(raw[a]) && raw[a] !== "@") a++;
    while (!alnum(raw[b - 1]) && raw[b - 1] !== "/") b--;
    s += fold(raw.slice(last, a));
    addr.set(s.length, b - a);
    s += raw.slice(a, b);
    last = b;
  }
  s += fold(raw.slice(last));
  if (!many) {
    const base = s.replace(/[ \t\r\n\u00a0\u2009\u202f]+$/, "");
    if (
      s.length - base.length === 1 ||
      (s.length - base.length === 2 && ends(base))
    )
      s = base;
  }
  const fixed =
    addr.size ||
    [...s].some((c) => r.marksThatFixAText.includes(c)) ||
    /[\t\n\v\f\r\x85\u2028\u2029]|(?<![a-z0-9À-ÖØ-öø-ſ])['’]|&(?:[a-z0-9À-ÖØ-öø-ſ#]+;|#|quot|apos|amp|lt|gt)/i.test(
      s,
    ) ||
    (many &&
      (white.test(s[0]) ||
        white.test(s.at(-1)) ||
        /[ \u00a0\u2009\u202f]{2}/.test(s)));
  return { raw, s, fixed, addr, items: [] };
}
const token = (s, gap, kind = "word") => ({ s, gap, kind, pair: -1 });
function cut(p, free, apos) {
  let { s, addr, items } = p;
  if (free) {
    s = s.replace(/[ \t\r\n\u00a0\u2009\u202f]+/g, (run, i, t) => {
      if (/\d/.test(t[i - 1]) && /\d/.test(t[i + run.length])) return run;
      if (run.length === 1) return i ? " " : "";
      return run.length === 2 && ends(t.slice(0, i)) ? " " : run;
    });
    if (apos)
      s = s.replace(/(?<=[a-zA-ZÀ-ÖØ-öø-ſ])’(?=[a-zA-ZÀ-ÖØ-öø-ſ])/g, "'");
  }
  p.s = s;
  let gap = "^",
    opening = true,
    pending = true;
  const bad = (c) =>
    /[^ \t\r\n\u00a0\u2009\u202f!-~¡-¬®-ſ‘’“”–—…−≤≥≠≈€]/.test(c);
  for (let i = 0; i < s.length; ) {
    if (white.test(s[i])) {
      gap += s[i++];
      continue;
    }
    let k = i + 1,
      kind = "word";
    if (addr.has(i)) {
      k = i + addr.get(i);
      kind = "addr";
    } else if (bad(s[i])) {
      while (k < s.length && !addr.has(k) && bad(s[k])) k++;
      kind = "other";
    } else if (
      alnum(s[i]) ||
      (s[i] === "." &&
        /\d/.test(s[k]) &&
        (gap ||
          [...r.openingMarks, ...r.currencySymbols, ..."-–—−"].includes(
            items.at(-1)?.s,
          )))
    ) {
      while (
        k < s.length &&
        !addr.has(k) &&
        (alnum(s[k]) ||
          ("'-".includes(s[k]) && alnum(s[k - 1]) && alnum(s[k + 1])) ||
          (",.".includes(s[k]) && /\d/.test(s[k - 1]) && /\d/.test(s[k + 1])))
      )
        k++;
    } else kind = "mark";
    const t = token(s.slice(i, k), gap, kind);
    if (pending && gap) {
      t.starts = true;
      pending = false;
    }
    if (kind === "word") {
      t.opening = opening;
      opening = false;
    }
    if (kind === "mark" && ".?!…".includes(t.s)) {
      let j = k;
      while (r.closingMarks.includes(s[j])) j++;
      if (j === s.length || white.test(s[j])) opening = pending = true;
    }
    items.push(t);
    gap = "";
    i = k;
  }
  p.end = gap;
}
const follows = (a, i) => a[i + 1]?.gap === "" && fig(a[i + 1].s);
function blockMixed(side, blocked) {
  const seen = new Map();
  function mark(k, v) {
    if (seen.has(k) && seen.get(k) !== v) blocked.add(k);
    seen.set(k, v);
  }
  for (const { items: a } of side)
    a.forEach((t, i) => {
      const s = lower(t.s);
      if (
        i &&
        ["$", "£"].includes(a[i - 1].s) &&
        !t.gap &&
        fig(s) &&
        s.split(".")[0].replaceAll(",", "").length >= 4
      )
        mark("money", s.includes(","));
      if (s.endsWith("n't") || is(s, "not cannot"))
        mark("not", s.endsWith("n't"));
      if (s === "percent" || (s === "%" && i && fig(a[i - 1].s)))
        mark("share", s === "percent" ? "word" : !!t.gap);
      if (["-", "−"].includes(s) && follows(a, i)) mark("minus", s);
      if (change.includes(s))
        mark(is(s, "rose increased") ? "rise" : "fall", s);
    });
}
function transform(p, pairs, side, blocked, alone) {
  const a = p.items,
    n = a.length,
    out = [];
  const word = (i) => (a[i]?.pair === -1 ? a[i].s : ""),
    boundary = (i) => a[i]?.gap !== "";
  const ended = (i) =>
    i + 1 === n ||
    (!boundary(i + 1) &&
      [".", ",", ";"].includes(word(i + 1)) &&
      boundary(i + 2));
  const closed = (i) =>
    ended(i) || (a[i + 1]?.gap === " " && is(word(i + 1), "of in from to"));
  a.forEach((t, i) => {
    if (t.pair >= 0) return;
    for (const [j, pair] of pairs.entries()) {
      const words = pair[side].split(" "),
        end = i + words.length;
      if (end > n) continue;
      if (
        i === 0
          ? !(end === n ? p.end : boundary(end))
          : !(
              g.determiners.includes(first(word(i - 1))) &&
              t.gap === " " &&
              (boundary(end) ||
                (".,;:?!".includes(word(end)) && boundary(end + 1)))
            )
      )
        continue;
      if (
        words.every(
          (w, k) =>
            (i + k ? word(i + k) : first(word(i + k))) === w &&
            (!k || a[i + k].gap === " "),
        )
      ) {
        for (let k = i; k < end; k++) a[k].pair = j;
        break;
      }
    }
  });
  let start = 0;
  a.forEach((t, i) => {
    if (t.starts) start = i;
    const s = word(i),
      prev = word(i - 1),
      before = word(i - 2);
    if (
      !blocked.has("money") &&
      ["$", "£"].includes(prev) &&
      !t.gap &&
      fig(s) &&
      s.includes(",") &&
      is(before, "is are was were be to from by at of cost costs paid") &&
      ended(i)
    )
      t.s = s.replaceAll(",", "");
    if (!blocked.has("not") && s.endsWith("n't")) {
      const [be, have, action] = r.contractions.map((c) =>
        c.words.includes(first(s)),
      );
      const thing =
        i - start === 2 &&
        before === "The" &&
        (g.things.includes(prev) || g.things.includes(prev.replace(/s$/, "")));
      let k = i + 1 + Number(word(i + 1) === "yet");
      const been = have && word(k) === "been";
      if (been) k++;
      const state = (
        have && !been ? ["opened", "closed", "changed"] : g.states
      ).includes(word(k));
      const end = k + 1 === n || (word(k + 1) === "." && boundary(k + 2));
      const simple =
        action &&
        alone &&
        g.verbs.includes(word(i + 1)) &&
        !a
          .slice(0, i)
          .some(
            (u) =>
              u.kind === "mark" ||
              is(
                lower(u.s),
                "do does did has have had is are was were be need needs as what who which that",
              ) ||
              lower(u.s).endsWith("n't") ||
              ["N", "U", "P", "K"].includes(groups.get(lower(u.s))?.id),
          ) &&
        !a.slice(i + 1).some((u) => is(lower(u.s), "but only"));
      if (simple || ((be || have) && thing && state && end)) {
        if (first(s) === "can't") t.s = s[0] + "annot";
        else {
          out.push({
            ...t,
            s: first(s) === "won't" ? s[0] + "ill" : s.slice(0, -3),
          });
          t = token("not", " ");
        }
      }
    }
    if (
      s === "%" &&
      !blocked.has("share") &&
      ["", " "].includes(t.gap) &&
      fig(prev) &&
      !prev.includes(",") &&
      prev.split(".")[0].length <= 3 &&
      closed(i) &&
      (is(before, "is are was were") ||
        change.includes(before) ||
        (is(before, "to by") && change.includes(word(i - 3))))
    )
      t = token("percent", " ");
    if (
      s === "−" &&
      !blocked.has("minus") &&
      t.gap === " " &&
      follows(a, i) &&
      ((i === 1 && prev === "At") ||
        (i - start === 3 &&
          word(i - 3) === "The" &&
          is(before, "temperature reading balance") &&
          is(prev, "is was") &&
          (closed(i + 1) ||
            (is(word(i + 2), "% ° percent degree degrees") &&
              ["", " "].includes(a[i + 2].gap)))))
    )
      t.s = "-";
    if (t.pair >= 0 && out.at(-1)?.pair === t.pair) out.at(-1).s += " " + t.s;
    else out.push(t);
  });
  p.items = out;
}
function verb(items) {
  const w = items.map((t) => t.s),
    amounts = g["amounts that may stand alone"];
  if (w.length < 4) return -1;
  const i =
    w[0] === "The" &&
    [...amounts, ...g["measures only after `the`"]].includes(w[1])
      ? 2
      : first(w[0]) !== w[0] && amounts.includes(first(w[0]))
        ? 1
        : -1;
  if (i < 0 || !change.includes(w[i])) return -1;
  let k = i + 1;
  if (w[k] === "by") k++;
  if (!fig(w[k]) || w[k + 1] !== "percent") return -1;
  k += 2;
  if (w[k] === "in") k += 2;
  if (w[k] === ".") k++;
  return k === w.length ? i : -1;
}
function classify(a, i, elsewhere, verbs) {
  const { s, kind, pair, opening } = a[i],
    lo = lower(s);
  if (kind === "other") return ["unsupported-characters", s];
  if (kind === "addr") return ["address", s];
  if (kind === "mark") {
    const money =
      a[i + 1]?.gap === "" && r.currencySymbols.includes(a[i + 1].s);
    return [
      r.quantityMarks.includes(s) ||
      (r.quantityBeforeAFigure.includes(s) &&
        (follows(a, i) || (money && follows(a, i + 1))))
        ? "quantity-changed"
        : "sentence-structure-changed",
      s,
    ];
  }
  if (pair >= 0) return ["content-changed", pair];
  if (verbs.includes(s)) return ["direction-changed", ""];
  const cap =
    lo !== s &&
    s !== "I" &&
    !s.startsWith("I'") &&
    (!opening || s.slice(1) !== lo.slice(1) || elsewhere.has(s));
  const match = cap ? s : lo,
    group =
      !cap || [...s].every((c) => !letter.test(c) || c !== lower(c))
        ? groups.get(lo)
        : null;
  if (
    /\d/.test(s) ||
    groups.get(s)?.id === "Q2" ||
    ["Q1", "Q3"].includes(group?.id)
  )
    return ["quantity-changed", match];
  if (cap && groups.get(s)?.id === "C") return ["calendar", s];
  if (lo.endsWith("n't")) return ["negation-changed", match];
  if (group && is(group.id, "N U T D S P K I")) return [group.code, match];
  return [cap ? "entity-changed" : "content-changed", match];
}
function screens({ s, addr }) {
  let masked = s;
  for (const [i, n] of addr)
    masked = masked.slice(0, i) + "X".repeat(n) + masked.slice(i + n);
  return [
    masked.match(
      /\x60|<(?=[A-Za-zÀ-ÖØ-öø-ſ/!?])|\]\(|\*\*|__|&(?:#[A-Za-zÀ-ÖØ-öø-ſ0-9]+|[A-Za-zÀ-ÖØ-öø-ſ]+);/g,
    ) || [],
    (s.match(/\d(?:[ \t\r\n\u00a0\u2009\u202f-]?\d)*/g) || []).filter((x) =>
      /^\d{13,19}$/.test(x.replace(/\D/g, "")),
    ),
    s.match(
      /(?<![a-zÀ-ÖØ-öø-ſ0-9-])\d{3}-\d{2}-\d{4}(?![a-zÀ-ÖØ-öø-ſ0-9-])/gi,
    ) || [],
    s.match(
      /(?<![a-zÀ-ÖØ-öø-ſ0-9])(?:sk|pk|api|key|token)[_-][a-zÀ-ÖØ-öø-ſ0-9_-]{8,}/gi,
    ) || [],
  ];
}
function unmatched(a, b) {
  const count = new Map();
  for (const k of b) count.set(k, (count.get(k) || 0) + 1);
  const missing = [];
  a.forEach((k, i) => {
    if (count.get(k)) count.set(k, count.get(k) - 1);
    else missing.push(i);
  });
  return missing;
}
function reordered(a, b, count) {
  if (count < 2) return false;
  const masks = new Map();
  b.forEach((k, i) => masks.set(k, (masks.get(k) || 0n) | (1n << BigInt(i))));
  let bits = 0n;
  for (const k of a) {
    const x = bits | (masks.get(k) || 0n);
    bits = x & ~(x - ((bits << 1n) | 1n));
  }
  return bits.toString(2).replaceAll("0", "").length < count;
}
function reasons(a, b, blocked) {
  const codes = new Set();
  if ([...b.raw].length > 1.5 * [...a.raw].length + 40) codes.add("too-long");
  const before = screens(a);
  screens(b).forEach((items, i) => {
    if (unmatched(items, before[i]).length)
      codes.add(i ? "sensitive-text" : "link-or-markup");
  });
  const x = a.items,
    y = b.items,
    p = verb(x),
    q = verb(y);
  let verbs = p >= 0 && q >= 0 ? [x[p].s, y[q].s] : [];
  const key = verbs.slice().sort().join(" ");
  if (
    !(
      (key === "increased rose" && !blocked.has("rise")) ||
      (key === "decreased fell" && !blocked.has("fall"))
    )
  )
    verbs = [];
  if (
    a.end === b.end &&
    x.length === y.length &&
    x.every((t, i) => {
      const u = y[i];
      return (
        t.kind === u.kind &&
        t.gap === u.gap &&
        t.pair === u.pair &&
        (t.pair >= 0
          ? (first(t.s) === t.s) === (first(u.s) === u.s)
          : t.s === u.s || (verbs.length && p === i && q === i))
      );
    })
  )
    return codes;
  const elsewhere = new Set(
    [...x, ...y].filter((t) => t.kind === "word" && !t.opening).map((t) => t.s),
  );
  const keys = [x, y].map((items) =>
    items.map((_, i) => JSON.stringify(classify(items, i, elsewhere, verbs))),
  );
  const diff = new Set(),
    words = [new Set(), new Set()];
  let common = 0;
  [x, y].forEach((items, side) => {
    const excess = unmatched(keys[side], keys[1 - side]);
    common = items.length - excess.length;
    for (const i of excess) {
      const { s, kind } = items[i],
        [code] = JSON.parse(keys[side][i]);
      if (kind === "word")
        lower(s)
          .split(" ")
          .forEach((w) => words[side].add(w));
      if (code === "address" && side) {
        if (s.includes("@")) diff.add("sensitive-text");
        if (!s.includes("@") || /:\/\/|www\.|mailto:/i.test(s))
          diff.add("link-or-markup");
      } else if (code === "address" || (code === "instruction-added" && !side))
        diff.add("content-changed");
      else diff.add(code === "calendar" ? "time-changed" : code);
    }
  });
  if (
    words.some((set, i) =>
      [...set].some((w) =>
        r.negatingPrefixes.some((p) => words[1 - i].has(p + w)),
      ),
    )
  )
    diff.add("negation-changed");
  if (reordered(...keys, common)) diff.add("binding-changed");
  if (!diff.size) diff.add("content-changed");
  return new Set([...codes, ...diff]);
}
export function check(request, evaluate) {
  if ("evaluator" in request)
    throw new TypeError("pass the evaluator callback separately");
  const many = "originals" in request,
    originals = many ? [...request.originals] : [request.original],
    pairs = request.replacements ?? [];
  let proposals,
    ruleset = r.ruleset,
    semanticStatus = "not-run";
  function result(codes, indexes = []) {
    const reasons = r.reasonOrder.filter((c) => codes.has(c)),
      kept = reasons.length ? originals : proposals;
    return {
      verdict: reasons.length ? "refused" : "accepted-by-checks",
      ...(many ? { texts: kept, refusedIndexes: indexes } : { text: kept[0] }),
      reasons,
      ruleset,
      semanticStatus,
    };
  }
  if (!valid(pairs)) {
    ruleset += "+invalid";
    return result(new Set(["configuration-invalid"]));
  }
  if (pairs.length)
    ruleset +=
      "+" +
      createHash("sha256")
        .update(
          pairs
            .map(([a, b]) => a + "\t" + b + "\n")
            .sort()
            .join(""),
        )
        .digest("hex");
  if (!originals.length || originals.length > 100)
    return result(new Set(["input-invalid"]));
  if (many) {
    const ordered = [...request.rewordings].sort((a, b) => a.index - b.index);
    if (
      ordered.length !== originals.length ||
      ordered.some((t, i) => t.index !== i)
    )
      return result(new Set(["set-mismatch"]));
    proposals = ordered.map((t) => t.text);
  } else proposals = [request.rewording];
  const errors = new Map(),
    read = new Map(),
    sides = [[], []];
  originals.forEach((s, i) => {
    const texts = [s, proposals[i]];
    if (
      texts.some(
        (t) =>
          !t.isWellFormed() ||
          [...t].length > 10000 ||
          [...t].every((c) => white.test(c)),
      )
    )
      errors.set(i, new Set(["input-invalid"]));
    else {
      const row = texts.map((t) => passage(t, many));
      read.set(i, row);
      row.forEach((p, j) => sides[j].push(p));
    }
  });
  const free = !sides.flat().some((p) => p.fixed),
    blocked = new Set();
  const apos = !sides.some((side) =>
    ["'", "’"].every((c) =>
      side.some((p) =>
        [...p.s].some(
          (v, i, a) =>
            v === c &&
            i &&
            i + 1 < a.length &&
            letter.test(a[i - 1]) &&
            letter.test(a[i + 1]),
        ),
      ),
    ),
  );
  for (const side of sides) {
    side.forEach((t) => cut(t, free, apos));
    blockMixed(side, blocked);
  }
  const allowed = free && pairs.length ? usable(pairs, sides) : [];
  if (!free) {
    blocked.add("rise");
    blocked.add("fall");
  }
  for (const [i, row] of read) {
    if (free)
      row.forEach((t, j) =>
        transform(
          t,
          allowed,
          j,
          blocked,
          (!i || /[.?!]$/.test(originals[i - 1])) &&
            (i === originals.length - 1 || /[.?!]$/.test(t.raw)),
        ),
      );
    const codes = reasons(...row, blocked);
    if (codes.size) errors.set(i, codes);
  }
  if (errors.size)
    return result(
      new Set([...errors.values()].flatMap((x) => [...x])),
      [...errors.keys()].sort((a, b) => a - b),
    );
  if (evaluate !== undefined)
    for (const [i, s] of originals.entries()) {
      let d;
      try {
        d = evaluate(s, proposals[i]);
      } catch {
        d = null;
      }
      if (d !== "faithful") {
        semanticStatus = d === "unfaithful" ? "refused" : "unavailable";
        return result(new Set(["evaluator-" + semanticStatus]), [i]);
      }
      semanticStatus = "passed";
    }
  return result(new Set());
}
