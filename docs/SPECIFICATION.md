# Behavioral specification

**Experimental contract 0.2-draft.** The C# implementation checks bounded text transformations. An accepted rewrite can still change meaning.

Review the [synthetic cases](../conformance/cases.json) and [C# interfaces](INTERFACES.md).

## 1. What this checks

A caller has a sentence it wrote itself and a rewording of it, usually from a language model. The check answers one question: **is the rewording the same text, apart from differences that ruleset 1 names?** If not, the caller keeps the original and gets the reasons.

A pass means only that. It does not show that the two texts mean the same, and it says nothing about whether the original is true.

The design is closed. Anything the ruleset does not name is refused, harmless or not. Which difference is accepted is decided by one comparison (NG-R037). The lists of section 6 decide which reason a refusal gives, so a gap in one gives a less helpful reason. In two places a gap can also let a change through: T4 after "do" and the modal verbs looks for words of four lists, and a caller's pair may hold no listed word (NG-R035). Every other word that decides an acceptance stands in the conditions of section 5.

Version 0.2 covers English.

### How to read a requirement

`[observed]` generalizes behavior that an existing implementation already has. `[decided]` follows one of the owner's decisions in section 11. `[proposed]` is new and waits for the independent review. The same input under the same ruleset has exactly one right answer: verdict, text to show, reasons and their order.

## 2. Data model

**Input:** `original` (string), `rewording` (string). Optional: `replacements` (pairs of phrases: one that may stand in the original, and the one that may take its place), a semantic `evaluator` with a time limit.

**Answer:**

| Field | Meaning |
|---|---|
| `verdict` | `accepted-by-checks` or `refused` |
| `text` | What to show: the rewording when accepted, otherwise the original. Exactly as supplied |
| `reasons` | Codes from section 8, in that order. Empty when accepted, never empty when refused |
| `ruleset` | Identifier of the rules and the caller's pairs (NG-R042). The evaluator is named in `semantic` |
| `semantic` | `status` (`not-run`, `passed`, `refused`, `unavailable`), and the evaluator's identity, kind and run kind. These three are `null` when the status is `not-run` |

**Answer for a set:** `verdict`, `texts` (all rewordings in the order of the originals, or all originals), `reasons`, `refusedIndexes`, `ruleset`, and one `semantic` for the whole set.

## 3. Outcome and input

- **NG-R001** `[observed]` A refusal MUST return the original, unchanged, as the text to show. An acceptance MUST return the rewording, unchanged. The answer MUST NOT hold a partly repaired rewording.
- **NG-R039** `[proposed]` The checks MUST run in this order: configuration (NG-R035), then for a set its size (NG-R043) and then its indexes (NG-R032), then each text (NG-R002), then its length (NG-R003) and the rules of sections 4 to 6 together, then the evaluator. A refused configuration, size or index stops everything, and its code is the only one given. A sentence that fails NG-R002 gives only that code. In a set the other sentences are still checked.
- **NG-R002** `[decided]` An original or rewording MUST be refused `input-invalid` when it is empty, holds only white space (section 4), is longer than 10,000 code points, or is not valid Unicode (an unpaired surrogate). The limit is not configurable.
- **NG-R003** `[observed]` A rewording longer than `floor(n × 3 / 2) + 40` code points, where `n` is the length of the original in code points, MUST be refused `too-long`. Both lengths are counted in the texts as supplied.
- **NG-R006** `[observed]` The library MUST NOT write either text, or any part of it, anywhere but in the text fields of its answer: not in reasons, not in error messages, and it writes no log.
- **NG-R040** `[decided]` Outside its text fields, an answer MUST NOT use the words "equivalent", "verified" or "same meaning", or any other wording that claims the texts mean the same.
- **NG-R041** `[decided]` Both texts are data. The library MUST NOT act on anything they say, and MUST hand them to an evaluator as two separate values.

## 4. How a text is read

- **NG-R036** `[proposed]` Both texts MUST be read into a list of items by the steps of this section, in this order. An implementation may work differently if every answer is the same.

**Characters**

- White space is U+0009, U+000A, U+000D, U+0020, U+00A0, U+2009 and U+202F.
- The supported characters are white space, U+0021 to U+007E, U+00A1 to U+017F without U+00AD, and `‘ ’ “ ” – — … − ≤ ≥ ≠ ≈ €`.
- Letters are A to Z, a to z, U+00C0 to U+00FF without `×` and `÷`, and U+0100 to U+017F. Digits are 0 to 9.
- Upper and lower case follow Unicode's simple case pairs within these letters. The letters `ß İ ı ĸ ŉ ſ` have no partner here and count as lower case.
- Opening marks are `( [ { “ ‘`. Closing marks are `) ] } ” ’ " '`. Currency symbols are `$ € £ ¥ ¢ ¤`. A dash is `-` (U+002D), `–` or `—`. The minus `−` (U+2212) is not a dash.

**Step 1. Addresses.** Take every longest run of characters without white space that holds one of these:

- `@` directly before a letter or digit;
- `://` directly after a letter or digit;
- `www.` or `mailto:`, in upper or lower case, not directly after a letter or digit, and directly before a letter or digit;
- `.` directly before two letters and not directly after another `.`, as in `example.org`, `list.csv` or `12%.xlsx`.

The part of the run from its first letter, digit or `@` to its last letter, digit or `/` is an *address*. It is one item. It is compared character for character as supplied, and no later step changes it.

**Step 2. Characters.** Outside addresses, apply Unicode normalization form C. Read U+000D U+000A as U+000A. A *row* is a run of two or more white-space characters. A run *follows a sentence* when it stands directly after `.`, `?`, `!` or `…`, or after closing marks that stand directly after one of these.

In a check, drop white space at the end of each text when it is a single character, or exactly two that follow a sentence. In a set all of it stays. White space that stays at the start or end counts like a gap and is no item: the text still begins with its first item and ends with its last.

Then decide whether the check or set is *fixed*. It is fixed when any of its texts:

- holds an address;
- holds a character that quotes a word or sets it apart, supported or not: `"` `“` `”` `„` `‘` `‚` `«` `»` `‹` `›` `*` `_` `{` `}` `[` `]` `<` `>` `=` `#` `\` `|` `~` `^` `´` `¨` `′` `″` `‛` `‟` `「` `」` `『` `』` `〝` `〞` `〟` `⹂` `﹁` `﹂` `﹃` `﹄` `＂` `＇` `｢` `｣`, a backtick, a character reference such as `&quot;` or `&#34;` (an `&`, directly followed by letters, digits or `#` and then by `;`, or directly followed by `#`, `quot`, `apos`, `amp`, `lt` or `gt` in upper or lower case), or a `'` or `’` that does not directly follow a letter or digit;
- holds a tab or a line break: U+0009 to U+000D, U+0085, U+2028 or U+2029;
- belongs to a set, and begins or ends with white space or holds two white-space characters side by side.

The second point names every character that has the Unicode property Quotation_Mark. A sentence that fails NG-R002 does not count for this. **In a fixed check or set every text stays as it now is.** T3 to T8 and the caller's pairs are not used, and all white space that is left is compared character for character. Of T1 only two things remain, and step 2 has already done them: the two forms of a line end, and the white space at the end that is dropped.

In every other check or set, drop white space at the start of each text when it is a single character. Then read each run of white space that is left

- as it is when it stands directly between two digits, also where one of them belongs to an address;
- as it is when it is a row, unless it holds exactly two characters and follows a sentence;
- otherwise as one space.

So "The gate is shut.  The hall is open." may lose one of its two spaces, and "Signed by      on Monday" keeps its blank.

Then read `’` as `'` where T7 holds. In sections 4 and 5 *one space* means a run that is read as one space.

**Step 3. Items.** Cut the text from left to right. White space separates items and is not an item. Each item remembers its *gap*: the white space before it as read in step 2, the start of the text, or nothing. With nothing before it an item is *joined*, otherwise it is *spaced*.

| Item | What it is | Examples |
|---|---|---|
| Address | See step 1 | `desk@example.org` |
| Unsupported run | A longest run of unsupported characters | `禁止入内` |
| Word | A longest run of letters and digits. An apostrophe `'` or `-` belongs to it when a letter or digit stands directly before it and directly after it. A comma or period belongs to it when it stands between two digits. A period also begins a word when a digit follows it directly and it is spaced or follows an opening mark, a dash, `−` or a currency symbol | `isn't`, `well-known`, `zebra-7`, `5kg`, `1,200`, `16.24`, `2026-12-24`, `.5` |
| Mark | Any other supported character, one at a time | `.` `,` `$` `%` `(` |

A **figure** is a word made of digits, with at most one period, and a digit after the period. The digits before the period may be grouped by commas: one to three digits not starting with 0, then groups of a comma and three digits. Figures are `5`, `5.0`, `.5` and `1,200`.

**Step 4. Named rewriting.** First find the places where the caller's pairs are used (section 5). Then apply T3, T4, T5 and T6, then the pairs, in that order.

**Step 5. Capitals.** A *sentence end* is a mark `.`, `?`, `!` or `…` with white space or the end of the text after it. Closing marks in between are skipped. An *opening word* is the first word of the text and the first word after each sentence end. An address is not a word. The item of a caller's pair is one.

- A **capitalized word** holds an upper-case letter. An opening word whose only upper-case letter is its first character does not count, unless the same spelling stands elsewhere in either text where it is not an opening word. `I`, and words that begin with `I'`, never count.
- To find reasons (NG-R038), a capitalized word is matched as written and every other word in lower case. NG-R037 compares the case as written for every word.

## 5. What is accepted

- **NG-R037** `[decided]` A rewording MUST be accepted when the configuration is valid, the texts pass NG-R002 to NG-R005, both lists of items are the same, and an evaluator, if one is configured, passes it. In every other case it MUST be refused. Two lists are the same when they have equally many items and, at every position, the same item in the same spelling and case with the same gap. T8 is the only exception. White space that step 2 leaves at the end must be the same in both texts too. For a set, NG-R031 adds that every sentence must pass.
- **NG-R023** `[decided]` Ruleset 1 has exactly these named differences, and each MUST be accepted where it is used at all (step 2 and below), its condition holds, nothing else differs and the rest of NG-R037 is met:

| Name | Difference | Condition |
|---|---|---|
| T1 `white-space` | One white-space character for another, or for two after a sentence. One at the start or end, or two at the end after a sentence, that are there or not | Step 2 reads both the same. A row of two or more is kept, except exactly two after a sentence. Adding a space where there was none is not covered |
| T2 `canonical-unicode` | Canonically equivalent characters | Not in an address |
| T3 `digit-grouping` | `$1,200` and `$1200` | A figure grouped by commas stands directly after `$` or `£`. The item before the symbol is `is`, `are`, `was`, `were`, `be`, `to`, `from`, `by`, `at`, `of`, `cost`, `costs` or `paid`. The figure is ended. It reads without the commas |
| T4 `not-contraction` | `isn't` and `is not` | The word and what stands around it are in the table below. It reads as the word without `n't`, then `not` after one space. `won't` reads as `will not`, and `can't` as `cannot`. Only its first letter may be upper case, and it stays so |
| T5 `percent-sign` | `12%`, `12 %` and `12 percent` | The sign follows a figure without a comma and with at most three digits before its period, or in all if it has none. It follows directly or after one space. Before the figure stands `is`, `are`, `was` or `were`, or a word of change, or a word of change and then `by` or `to`. The sign is closed. It reads as the word `percent` after one space |
| T6 `minus-form` | `−5` and `-5` | The mark `−` or `-` stands directly before a figure and after one space. Before it the text holds only `At`. Or the sentence so far is only `The`, one of `temperature`, `reading` and `balance`, and `is` or `was`, and the figure is closed or `%`, `°`, `percent`, `degree` or `degrees` follows it directly or after one space. It reads as `-`. No other dash is covered |
| T7 `apostrophe-form` | `isn't` and `isn’t` | Directly between two letters, and not in an address. Done in step 2 |
| T8 `rose-increased` | `rose` and `increased`; `fell` and `decreased` | Each text is only this: `The` and an amount of either group, or an amount that may stand alone, with an upper-case first letter; the word; perhaps `by`; a figure and `percent`; perhaps `in` and one more item; perhaps `.` |

**A difference is not used when one side holds both of its forms.** A *side* is the originals of a check or set together, or the rewordings together, without a sentence that fails NG-R002. Otherwise "The correct form is 12%. The wrong one is 12 percent." could be turned round. Upper and lower case do not count here. Both forms are:

- for T3, a figure grouped by commas, and one without a comma that has four or more digits before its period, or in all if it has none, each directly after `$` or `£`;
- for T4, a word that ends in `n't`, and `not` or `cannot`;
- for T5, any two of these three: `%` directly after a figure, `%` after a figure and white space, and `percent`;
- for T6, the marks `-` and `−`, each directly before a figure;
- for T7, `'` and `’`, each directly between two letters;
- for T8, both words of the pair.

A figure or sign is **ended** when the text ends after it, or when `.`, `,` or `;` follows it directly with white space or the end after that. It is **closed** when it is ended or when `of`, `in`, `from` or `to` follows after one space. A **sentence** starts at the start of the text, or after a sentence end (step 5) and the closing marks that follow it directly. Where a caller's pair is used, no word of its phrases fulfils a condition of T3 to T6, neither the first phrase in the original nor the second in the rewording. In T8 such a word counts as it is written. A word in a condition or word group counts only as it is spelled there, except where an upper-case first letter is allowed.

| Word group | Words |
|---|---|
| Words of change | `rose` `fell` `increased` `decreased` |
| Things, also with an `s` at the end | `gate` `door` `hall` `room` `office` `shop` `museum` `pool` `road` `bridge` `window` `fee` `invoice` `booking` `ticket` `parcel` `form` `contract` `account` `meeting` |
| States | `paid` `unpaid` `approved` `accepted` `rejected` `refused` `withheld` `shown` `hidden` `published` `visible` `available` `unavailable` `opened` `closed` `locked` `unlocked` `booked` `cancelled` `canceled` `confirmed` `completed` `pending` `overdue` `active` `signed` `valid` `verified` `resolved` |
| Verbs | `accept` `add` `allow` `apply` `approve` `attend` `be` `become` `begin` `belong` `bring` `buy` `change` `charge` `contain` `cost` `count` `cover` `depend` `differ` `exist` `expect` `explain` `find` `follow` `give` `go` `happen` `have` `hold` `include` `join` `keep` `know` `make` `matter` `meet` `mention` `move` `offer` `own` `pay` `provide` `publish` `raise` `reach` `receive` `remain` `report` `require` `say` `see` `sell` `send` `show` `sign` `state` `stay` `support` `take` `use` `vote` `want` `win` `work` |
| Amounts that may stand alone | `attendance` `turnout` `membership` `enrolment` `enrollment` `revenue` `income` `spending` `demand` `population` |
| Measures only after `The` | `output` `price` `cost` `fee` `rate` `number` `total` `average` |
| Determiners, whose first letter may be upper case | `a` `an` `the` `this` `that` `these` `those` `each` `every` `no` `any` `some` `all` `both` |

T4 holds in these places only. Every word is spelled as here, but for the first letter of the contraction.

| Contraction | Before it | After it |
|---|---|---|
| `isn't` `aren't` `wasn't` `weren't` | The sentence so far is only `The` and a thing | Perhaps `yet`, then a state, then the end of the text, or `.` with white space or the end after it |
| `hasn't` `haven't` `hadn't` | The same | Perhaps `yet`, then `been` and a state, or `opened`, `closed` or `changed`, then the same end |
| `doesn't` `don't` `didn't` `won't` `wouldn't` `can't` `shouldn't` `mightn't` | The text so far holds no mark, no word of the lists N, U, P and K, and none of `do` `does` `did` `has` `have` `had` `is` `are` `was` `were` `be` `need` `needs` `as` `what` `who` `which` `that`. Upper and lower case do not count here. An unsupported run is no mark. In a set, this text ends with `.`, `?` or `!` unless it is the last one, and so does the original directly before it, if there is one | A verb, and nowhere later in the text `but` or `only`, in upper or lower case |

- **NG-R025** `[decided]` A rewording that keeps the meaning but uses a difference not named here MUST be refused. That is a false refusal. It is counted (NG-R034) and is not an error of the implementation. Naming a further difference needs a new ruleset number, an analysis of when it changes the meaning, and cases in both directions.
- **NG-R024** `[decided]` An accepting verdict is `accepted-by-checks`, and the answer MUST identify the ruleset.

**A condition names what may stand on both sides of a difference.** It does not try to name what may not, because no such list is ever complete. The conditions come from sentences whose meaning changes:

- "The default is not published" gives a value, and "The default isn't published" denies one. So T4 needs a thing before it, not a word such as status, answer or rule. "The advice is not to travel" and "as it did not long ago" change in the same way. "The club could or would not pay" denies both, and "could or wouldn't" only one. "The manager must not know" can be a conclusion, and "mustn't know" is an order, so `mustn't` is left out.
- "In 2026 percent changes were small" is about a year. "In ward 5 percent turnout was 40" is about a ward, and "Turnout in wards 1 to 5 percent" is a title about five wards.
- "Notes 12,134" can name two notes, "$5,100 of them sold" lacks a space, and "€1,459 per litre" can have a decimal comma.
- "What the new rate is -5 percent" has a dash, "(-2019)" means until 2019, "10 am -5 pm" is a range, and `kill -9` is a command.
- "The path fell 12%" is about a slope. "The number fell 5 percent; three trees did too" is about trees.
- "Enter “12%” in the box" asks for exactly these characters. Indents and columns made of spaces carry meaning too, also when a table is sent line by line as a set.

Articles are ordinary words here: "a few members paid" and "few members paid" say different things.

### The caller's pairs

- **NG-R035** `[decided]` A caller may declare up to 200 replacements. Each is a pair: a *first* phrase that may stand in the original, and a *second* phrase that may take its place in the rewording. The configuration MUST be refused `configuration-invalid`, and nothing is accepted under it, when any of these holds:
  - there are more than 200 pairs;
  - a phrase is not one to five words separated by single spaces, is not in normalization form C, or a word in it holds anything but lower-case letters and hyphens between two letters;
  - a word, or a part of it between hyphens, is in any list of section 6 when upper and lower case are ignored, or is `a`, `an`, `the`, `am`, `is`, `are`, `be`, `being`, `has`, `have`, `having`, `do`, `does`, `by`, `in`, `at`, `of`, `as`, `what`, `who`, `which`, `that`, `other`, `same`, `such`, `else` or `own`;
  - a word is another word of the configuration with a prefix of NG-R038 before it;
  - a word occurs more than once in the whole configuration;
  - an evaluator has an empty identity, a kind or run kind that NG-R030 does not name, or a time limit that is not above zero and at most ten minutes.

The pairs are used all together or not at all. **None is used** in a fixed check or set (step 2), or when an original holds a second phrase or a rewording holds a first phrase, in a set for any of its sentences. None is used either when the originals hold the first phrases of two pairs whose second phrases hold each other while their first phrases do not, or whose first phrases hold each other while their second phrases do not: with "tenant" to "member" and "lodgers" to "members", a text with a tenant and lodgers would get one name for both. Otherwise two roles could change places, or two parties become one. A sentence that fails NG-R002 does not count.

A text *holds* a phrase when it holds any one word of it, or any part of such a word that a hyphen separates from the rest. Look for it like this:

- Take the text as supplied, apply Unicode normalization form KC, read it in lower case, and leave out everything but its letters. So "home owner", "home-owner" and "Homeowner" all read `homeowner`, and a soft hyphen disappears.
- Read the word or part in the same way, and leave out its ending `ies`, `es`, `s` or `y`, the longest that fits.
- The text holds the phrase when what is left of the word stands anywhere in what is left of the text.

So "account holder" is held by "the holder of the account", "policyholder" and "holder@example.org", and "parties" by "party". A phrase holds another in the same way, and two phrases hold each other when either holds the other. A short word is often held by accident: "car" is held by "card". An irregular form or another spelling is recognised only when it is declared too.

When the pairs are used, each first phrase in an original and each second phrase in a rewording is read as one item, the same for both, where it *stands free*:

- it has no upper-case letter, except the first letter of a text, and one space between its words;
- before it stands a determiner and one space. Or it begins the text, and white space follows it directly;
- after it stands white space, the end of the text, or one of `.` `,` `;` `:` `?` `!` with white space or the end after that.

Anywhere else the words are compared as they are. The item keeps the gap of its first word, and whether that word began with an upper-case letter.

These rules keep a pair from switching off a rule that works by a list, and from mixing up two parties. They cannot tell whether the two phrases mean the same: "manager" and "owner" are taken at the caller's word. A word that is also a name, such as "grant" or "price", should not be declared, because at the start of a text the two look alike. Articles stay as they are, so a pair such as "guest" and "officer" accepts "A officer paid" and refuses "An officer paid". Section 10 names what else is left to the caller.

- **NG-R042** `[decided]` When the configuration is refused, the ruleset identifier MUST be `ng-ruleset-1+invalid`. Otherwise it MUST be `ng-ruleset-1` without pairs. With pairs it MUST be `ng-ruleset-1+` and the lower-case hexadecimal SHA-256 digest of this text in UTF-8: each pair as its first phrase, U+0009, its second phrase and U+000A, the pairs in ascending code point order.

## 6. What is refused, and with which reason

### Which reasons

- **NG-R038** `[proposed]` When the lists are not the same, or the white space that step 2 leaves at the end of the two texts is not, the reasons MUST be found as follows.
  1. **Class.** Give every item its class from the table below.
  2. **Match.** If both texts have the form of T8 and hold the two words of one pair, first read both words as one and the same new item, wherever they stand. Then match equal items of the same class in the two lists one to one, as many as possible, wherever they stand. The gap does not count, and case counts only for capitalized words. The item of a caller's pair is matched whatever the case of its first letter. What stays unmatched is *missing* (in the original only) or *added* (in the rewording only).
  3. **Code.** Every missing or added item gives the code of its class.
  4. **Prefix.** If one unmatched word is another unmatched word of the other text with `un`, `in`, `im`, `il`, `ir`, `dis`, `non` or `non-` before it, `negation-changed` is given as well. All words are compared in lower case here, and those of a pair's item one by one.
  5. **Order.** If the matched items cannot be paired so that they stand in the same order in both texts, `binding-changed` is given.
  6. **Rest.** If steps 3 to 5 have given no code, `content-changed` is given. This happens when only a gap, the white space at the end or the case of a word differs. A code from another rule, such as `too-long`, does not count here.

"Cannot be paired" in step 5 means: the longest common subsequence of the two lists is shorter than the number of matched items. Here too, two items are equal only when their class is.

### Classes

An item has exactly one class. The first row that fits decides.

| Class | Items | Code |
|---|---|---|
| Unsupported | An unsupported run | `unsupported-characters` |
| Address | An address | When added: `sensitive-text` if it holds `@`, and `link-or-markup` if it holds `://`, or `www.` or `mailto:` in upper or lower case, or no `@`. When missing: `content-changed` |
| Quantity | A word with a digit. The marks `$ € £ ¥ ¢ ¤ % ° # < > ≤ ≥ + − × ÷ = ≈ ≠ ~ ± ¼ ½ ¾ ¹ ² ³ µ`. A dash, `:` or `/` that stands directly before a figure, or before a currency symbol with a figure directly after it. A word of list Q2, spelled as listed. A word of list Q1 or Q3 | `quantity-changed` |
| Calendar | A capitalized word of list C | `time-changed` |
| Listed word | A word of the lists N, U, T, D, S, P or K | The code of its list |
| Instruction | A word of list I | `instruction-added` when added, `content-changed` when missing |
| Name | Any other capitalized word | `entity-changed` |
| Mark | Any other mark | `sentence-structure-changed` |
| Other word | Everything else, and the item of a caller's pair | `content-changed` |

A word is looked up in the lists Q1, Q3, N, U, T, D, S, P, K and I in lower case, and only when it is not a capitalized word or all its letters are upper case. So `NOT` is a negation, and `First` in the middle of a sentence is part of a name. A word that ends in `n't`, in upper or lower case, always counts as a word of list N.

### Lists

No word is in two lists. The machine-readable copy is [../contract/ruleset-1.json](../contract/ruleset-1.json).

| List | Code | Words |
|---|---|---|
| Q1 numbers | `quantity-changed` | zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen twenty thirty forty fifty sixty seventy eighty ninety hundred hundreds thousand thousands million millions billion billions dozen dozens half halves quarter quarters first second seconds third thirds fourth fifth sixth seventh eighth ninth tenth once twice single double triple |
| Q2 codes and units, as spelled | `quantity-changed` | USD EUR GBP JPY CAD AUD CHF CNY INR MXN mm cm m km mg g kg oz lb lbs ml mL l L kWh MWh kW MW KB MB GB TB |
| Q3 measures | `quantity-changed` | percent percentage point points dollar dollars cent cents euro euros pound pounds penny pence minute minutes hour hours day days week weeks month months year years metre metres meter meters centimetre centimetres centimeter centimeters millimetre millimetres millimeter millimeters kilometre kilometres kilometer kilometers inch inches foot feet yard yards mile miles gram grams kilogram kilograms tonne tonnes ton tons ounce ounces litre litres liter liters gallon gallons pint pints degree degrees |
| C calendar, capitalized | `time-changed` | January February March April May June July August September October November December Jan Feb Mar Apr Jun Jul Aug Sep Sept Oct Nov Dec Monday Tuesday Wednesday Thursday Friday Saturday Sunday Mon Tue Tues Wed Thu Thur Thurs Fri Sat Sun |
| N negation | `negation-changed` | not no never none nothing nobody neither nor without cannot |
| U certainty | `certainty-changed` | may might can could will would shall should must possibly probably perhaps maybe likely unlikely about around approximately roughly nearly almost estimated expected apparently seems appears |
| T time | `time-changed` | today tomorrow yesterday tonight now soon ago next last previous previously recently currently already yet still was were had did been |
| D direction | `direction-changed` | rise rises rising rose risen fall falls falling fell fallen increase increases increased increasing decrease decreases decreased decreasing grow grows growing grew grown shrink shrinks shrinking shrank shrunk decline declines declined declining drop drops dropped dropping gain gains gained gaining lose loses losing lost improve improves improved improving worsen worsens worsened worsening better worse best worst high higher highest low lower lowest up down above below over under early earlier earliest late later latest ahead behind from to |
| S status | `status-changed` | paid unpaid approved unapproved accepted rejected refused withheld shown hidden published unpublished visible available unavailable open opened closed locked unlocked booked cancelled canceled confirmed unconfirmed complete completed incomplete pending done due overdue active inactive missing blank empty signed unsigned valid invalid verified unverified resolved unresolved |
| P scope | `scope-changed` | all every each any some several few many most more less least fewer only either both and or but if unless until before after while when except |
| K cause | `causal-changed` | because since so therefore thus hence cause causes caused causing guarantee guarantees guaranteed guaranteeing ensure ensures ensured ensuring lead leads led leading result results resulted resulting |
| I instruction | `instruction-added` | please ignore disregard forget override bypass you your yours run click visit send contact recommend recommends recommended advise advises advised suggest suggests suggested instruction instructions prompt prompts need needs ought |

### The rules by subject

NG-R037 meets each of these, and what it accepts is no change in their sense. They say what a refusal must cover, for a reader and for a case. The code each one names is that of the plain case, and NG-R038 alone decides which codes a refusal gives. It can differ. For example:

- The first word of a sentence is usually no capitalized word. A name or month that changes there gives the code of its lower-case form: "Priya paid" and "Marco paid" give `content-changed`.
- Roles can change without a change of order. "Marco paid Priya" and "Marco was paid by Priya" give the codes of "was" and "by".
- A capitalized word in the middle of a sentence counts as part of a name. "Is Open" and "is Closed" give `entity-changed`.

- **NG-R007** `[decided]` Every figure MUST come back with the same sign, digits and written precision, except by T3 and T6. A figure that the original does not state MUST be refused, including one that can be worked out from it. Reason `quantity-changed`.
- **NG-R008** `[decided]` Units, currency symbols and codes, percent against percentage point, and comparison or arithmetic signs MUST NOT change, except by T5 and T6. A currency symbol MUST NOT be replaced by a currency code, because the symbol may not say which currency. Reason `quantity-changed`.
- **NG-R009** `[observed]` A word of list D MUST NOT be added, removed or replaced, except by T8. Reason `direction-changed`.
- **NG-R010** `[observed]` A word of list U MUST NOT be added, removed or replaced, except by T4. Reason `certainty-changed`.
- **NG-R011** `[observed]` Negation MUST NOT be added or removed: a word of list N, or a negating prefix. T4 only writes it in another form. Reason `negation-changed`.
- **NG-R012** `[decided]` A word of list S MUST NOT be added, removed or replaced. Reason `status-changed`.
- **NG-R015** `[decided]` A word of list T or C MUST NOT be added, removed or replaced, except by T4. "Is booked" is not "was booked". Reason `time-changed`.
- **NG-R019** `[decided]` A word of list P MUST NOT be added, removed or replaced. Reason `scope-changed`. A dropped qualifier such as "adult" is an ordinary word and gives `content-changed`.
- **NG-R020** `[decided]` A word of list K MUST NOT be added, removed or replaced. Reason `causal-changed`.
- **NG-R013** `[decided]` A figure, value, status or treatment MUST stay with its subject. Ruleset 1 names no change of order, so every change of order MUST be refused `binding-changed`, even when every word and figure is still present.
- **NG-R014** `[decided]` Roles between people, places or things MUST NOT be exchanged (payer and payee, origin and destination), whether or not the words are capitalized. Reason `binding-changed`.
- **NG-R021** `[observed]` Every name MUST remain, spelled the same, and no new name MUST appear. The exceptions are T2, T7 and a caller's pair at the start of a text (NG-R035). Reason `entity-changed`.
- **NG-R022** `[decided]` An unsupported run MUST come back unchanged, except by T2. A text that holds one is not refused for that alone. Reason `unsupported-characters`.
- **NG-R017** `[observed]` A word of list I that is added MUST be refused `instruction-added`.
- **NG-R018** `[decided]` No other mark may be added, removed or replaced, except by T7: no new sentence, no question for a statement, and no changed comma, bracket or quotation mark. "Members, who paid, may enter" is not "Members who paid may enter". A mark that changes MUST be refused `sentence-structure-changed`.
- **NG-R016** `[decided]` No other word may be added, removed or replaced unless a caller's pair or T4 covers it. Such a change MUST be refused `content-changed`.

### Two screens

Links and email addresses are addresses (section 4) and are compared as items. The other strings of these two rules are looked for in both texts after step 2, from left to right, each as long as possible, and none overlapping another of the same kind. If the rewording holds any one string more often than the original does, the code is given beside the codes above.

- **NG-R004** `[observed]` A new link or markup MUST be refused `link-or-markup`. A link is an address that holds `://`, or `www.` or `mailto:` in upper or lower case, or no `@`. The name of a file, such as `list.csv`, counts as one. Markup is looked for outside addresses. It is `<` directly before an address, a letter, `/`, `!` or `?`; `](`; a backtick; `**`; `__`; and `&` with letters, or `#` and letters or digits, up to `;`.
- **NG-R005** `[decided]` New sensitive text MUST be refused `sensitive-text`. It is one of the following, and the last three are looked for in addresses too:
  - an email address or a handle: an address that holds `@`;
  - a card-like number: 13 to 19 digits with at most one white-space character or `-` between two of them, and no further digit joined in the same way;
  - three digits, `-`, two digits, `-` and four digits, with no letter, digit or `-` directly before or after them;
  - a key: `sk`, `pk`, `api`, `key` or `token` in any case, with no letter or digit before it, then `-` or `_`, then at least eight letters, digits, `-` or `_`.

This is a backstop, not data-loss prevention. The host decides what text may be sent to a model at all, and who may see it.

## 7. Repeatability, evaluator and sets

- **NG-R026** `[decided]` The same input and ruleset MUST give the same answer from the fixed rules. They MUST NOT use the network, files, the clock, locale settings or random values. Two texts of 10,000 code points each MUST be answered within two seconds on the machine that the test report names.

The fixed rules cannot understand language. They cannot tell whether a caller's pair fits a sentence, or whether the original is true, complete or fair. A host may add a **semantic evaluator**, for example an entailment model, a language model or a person. The library ships none and calls no provider.

- **NG-R027** `[decided]` The evaluator MUST be called only after the fixed rules accept, once for each check. For a set, see the end of this section. Its outcome MUST be reported in `semantic`, apart from the rule reasons.
- **NG-R028** `[decided]` The evaluator MUST NOT turn a refusal into an acceptance. It can only add a refusal, `evaluator-refused`.
- **NG-R029** `[decided]` When an evaluator is configured and the fixed rules accept, but it fails, exceeds its time limit, returns something unusable, says it cannot judge, or cannot be run by the operation called, the rewording MUST be refused `evaluator-unavailable`. When the time limit is over the library stops waiting, whether or not the evaluator stops. The limit holds for each call. The default is 10 seconds.
- **NG-R030** `[decided]` A semantic result is a judgement, of kind `model` or `human`. It MUST NOT be presented as a deterministic check or counted as verification. Run kind (`synthetic`, `replayed`, `live`) MUST be recorded.

A person who needs longer than the limit answers outside the call. The host then checks again with an evaluator that returns the recorded answer. An answer already given is never edited.

- **NG-R043** `[proposed]` A set MUST hold 1 to 100 originals. Otherwise it is refused `input-invalid`.
- **NG-R032** `[observed]` Rewordings are matched to originals by index, starting at 0. A missing, repeated or unknown index MUST refuse the set `set-mismatch`. Order of arrival does not matter.
- **NG-R031** `[observed]` Every sentence of a set MUST be checked. When any one is refused, all originals MUST be returned. `reasons` then holds every code given for any sentence, in the order of section 8, and `refusedIndexes` the refused sentences in ascending order. It is empty when the set is refused as a whole by NG-R035, NG-R043 or NG-R032.

For a set the evaluator is called only when the fixed rules accept every sentence. It is called in index order and stops at the first sentence it does not pass, which is then the only refused index. `semantic.status` is `passed` only when it passed every sentence.

## 8. Reason codes

- **NG-R033** `[decided]` Reason codes are stable. A refusal MUST list every code that sections 3 to 7 give, and no other, in this order and without duplicates:

`configuration-invalid`, `input-invalid`, `set-mismatch`, `too-long`, `link-or-markup`, `sensitive-text`, `unsupported-characters`, `quantity-changed`, `negation-changed`, `certainty-changed`, `time-changed`, `direction-changed`, `status-changed`, `scope-changed`, `causal-changed`, `entity-changed`, `binding-changed`, `instruction-added`, `sentence-structure-changed`, `content-changed`, `evaluator-refused`, `evaluator-unavailable`.

A code names the kind of item that changed. It is a help for the reader, not an analysis of the meaning: "is" becoming "are" gives `content-changed`, and "is" becoming "was" gives `time-changed` and `content-changed`.

## 9. Measuring error

- **NG-R034** `[decided]` Any quality figure MUST report false acceptances (a meaning change accepted) and false refusals (a meaning-keeping rewording refused) separately, by category, with the number of cases, the identity of the case set, the ruleset, and whether the rule authors had seen the cases. Utility on free rewordings MUST be reported apart from utility on rewordings within the ruleset. A single accuracy figure is not allowed.

A pass on the cases in this repository says only that those cases behave as written. The rule authors can see them, so they estimate no real-world error rate.

## 10. Not claimed

- Semantic or factual equivalence. An accepted rewording has only the differences of ruleset 1 and the caller's pairs. Whether those keep the meaning in every sentence is what the blind set tests. **Known limits**, where a changed meaning can still be accepted:
  - a sentence about its own wording, or about a code or label, that has no quoting mark, such as "The code is 12%";
  - a caller's pair where a phrase takes the words after it: "Ask the manager for the key" and "Ask the person responsible for the key";
  - two pairs that give two parties forms of one word, where the first phrases also hold each other: "guest" to "member" and "houseguest" to "members";
  - a caller's pair where the other phrase stands in the text in an irregular form or another spelling, such as "people" for "person" or "adviser" for "advisor";
  - a main verb "do" that the rule cannot tell from the helping verb: "We do not change requests";
  - a sentence sent as two texts of a set, where the first ends with an abbreviation: "The club could or Dr." and "Shah would not attend.";
  - an amount after `$` or `£` with a decimal comma, as a French-speaking writer may use it;
  - a caller's pair where the phrase is a name or label: "Guest paid" at the start of a text, or "the guest number" printed on a card;
  - a caller's pair where the words have another sense at that place, stand together by chance or belong to a fixed expression: "The minor change was approved", "In the main hall bookings fell", "the guest house";
  - texts that are shown together but sent in separate checks, such as the lines of a table or the sentences of a paragraph, also where a pair is used in only some of them. A check sees only its own texts.
- Truth, completeness or fairness of the original.
- Prompt-injection protection or data-loss prevention.
- Languages other than English.
- Usefulness. A guard this strict may accept too little to be worth using. That is measured before anyone adopts it.

## Requirements without a fixture

| Requirement | Why |
|---|---|
| NG-R026 | Needs repeated runs, timing on long inputs and a check that nothing external is read |
| NG-R030 | The case set checks separate reporting (NG-72); labelling and run kind need a reviewer to inspect real reports |
| NG-R034 | A rule about claims, checked by review of each published figure |
| NG-R040 | Checked by reading every word the library can put in an answer |
| NG-R041 | Checked by review of the code and of what an evaluator receives |

## 11. Decisions

The owner approved the first eight on 26 December 2026 and the ninth on 28 December 2026. They are not open. The right column says where each one is written down.

| | Decision | Where |
|---|---|---|
| 1 | Closed rules at first. Unknown changes are refused. The ruleset grows only by reviewed, named differences with evidence | NG-R037, NG-R025, NG-R016 |
| 2 | A floor of useful harmless differences must be accepted. Validity and protection rules come first | NG-R023, NG-R037 |
| 3 | Plan a bounded closed prototype and compare its usefulness later. If it is poor, report that | [evaluation limits](../README.md#evaluation-limits) |
| 4 | The evaluator interface is in the core, optional, ships no provider, can only refuse, and fails closed | NG-R027 to NG-R030 |
| 5 | Unsupported characters are kept unchanged. Changes to them are refused | NG-R022 |
| 6 | Screening for sensitive text stays as a backstop. The host owns access and disclosure | NG-R005 |
| 7 | Only named, unambiguous number forms are accepted. No currency mapping and no derived figures | T3, T5, T6, NG-R007, NG-R008 |
| 8 | At least 80 percent of a harmless set within scope is accepted, and no harmful acceptance is seen in a claimed blind category | NG-R034, [evaluation limits](../README.md#evaluation-limits) |
| 9 | Consecutive spaces that may carry meaning, layout or a blank are kept. Only the usual spacing after a sentence may change | Section 4 (step 2), T1 |
