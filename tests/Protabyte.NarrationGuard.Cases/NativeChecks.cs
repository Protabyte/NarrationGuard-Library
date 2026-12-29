using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Protabyte.NarrationGuard;

namespace Cases;

/// <summary>
/// What no case can show: repeatability, time, the evaluator's limit, cancellation, output beside the answer, the
/// word lists and the public surface. Written by the author of the library, so this is no independent evidence.
/// </summary>
public static class NativeChecks
{
    const string Same = "The gate is locked.";
    static int checks, failed;

    static void Check(string what, bool ok)
    {
        checks++;
        if (!ok) { failed++; Console.WriteLine($"FAIL check: {what}"); }
    }

    static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
    }

    static T Wait<T>(ValueTask<T> task) => task.AsTask().GetAwaiter().GetResult();

    static NarrationGuard With(params (string, string)[] pairs) =>
        new(new() { Replacements = [.. pairs.Select(p => new Replacement(p.Item1, p.Item2))] });

    static bool Gives(NarrationResult result, params RefusalReason[] reasons) => result.Reasons.SequenceEqual(reasons);

    public static int Run(string root, JsonObject file, JsonObject ruleset)
    {
        Lists(ruleset);
        Surface(root);
        Repeatability(root, file);
        Time();
        Limits();
        EveryCodePoint();
        Mixtures();
        Pairs();
        Evaluator().GetAwaiter().GetResult();
        Output();
        ProgrammingErrors();
        Console.WriteLine($"Native checks: {checks} checks, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>Run in a process with invariant globalization, where normalization does nothing.</summary>
    public static int RefusesWithoutNormalization()
    {
        var refuses = Throws<PlatformNotSupportedException>(() => _ = new NarrationGuard());
        Console.WriteLine($"Without Unicode normalization the library {(refuses ? "refuses to start" : "STARTS: FAIL")}.");
        return refuses ? 0 : 1;
    }

    // ---- The words and marks are those of contract/ruleset-1.json, in both directions.
    static void Lists(JsonObject ruleset)
    {
        static HashSet<string> Texts(JsonNode? array) => [.. array!.AsArray().Select(w => (string)w!)];
        static bool AreMarks(string marks, JsonNode? array) => marks.Select(c => c.ToString()).ToHashSet().SetEquals(Texts(array)) && marks.Length == array!.AsArray().Count;

        var lists = ruleset["lists"]!.AsArray();
        Check("the lists and their order", Ruleset1.Lists.Select(l => l.Id).SequenceEqual(lists.Select(l => (string)l!["id"]!)));
        foreach (var (mine, theirs) in Ruleset1.Lists.Zip(lists))
            Check($"list {mine.Id}", mine.Words.SetEquals(Texts(theirs!["words"])) && Wire.Name(mine.Code) == (string)theirs["code"]!);
        var groups = ruleset["wordGroups"]!;
        Check("words of change", Ruleset1.Change.SetEquals(Texts(groups["words of change"])));
        Check("things", Ruleset1.Things.SetEquals(Texts(groups["things"])));
        Check("states", Ruleset1.States.SetEquals(Texts(groups["states"])));
        Check("verbs", Ruleset1.Verbs.SetEquals(Texts(groups["verbs"])));
        Check("amounts", Ruleset1.AmountsAlone.SetEquals(Texts(groups["amounts that may stand alone"])));
        Check("measures", Ruleset1.MeasuresAfterThe.SetEquals(Texts(groups["measures only after `the`"])));
        Check("determiners", Ruleset1.Determiners.SetEquals(Texts(groups["determiners"])));
        HashSet<string>[] contractions = [Ruleset1.BeContractions, Ruleset1.HaveContractions, Ruleset1.DoContractions];
        Check("contractions", contractions.Zip(ruleset["contractions"]!.AsArray()).All(p => p.First.SetEquals(Texts(p.Second!["words"]))));
        Check("opening marks", AreMarks(Ruleset1.OpeningMarks, ruleset["openingMarks"]));
        Check("closing marks", AreMarks(Ruleset1.ClosingMarks, ruleset["closingMarks"]));
        Check("currency symbols", AreMarks(Ruleset1.CurrencySymbols, ruleset["currencySymbols"]));
        Check("marks that fix a text", AreMarks(Ruleset1.FixingMarks, ruleset["marksThatFixAText"]));
        Check("quantity marks", AreMarks(Ruleset1.QuantityMarks, ruleset["quantityMarks"]));
        Check("quantity marks before a figure", AreMarks(Ruleset1.QuantityMarksBeforeAFigure, ruleset["quantityBeforeAFigure"]));
        Check("negating prefixes", Ruleset1.NegatingPrefixes.SequenceEqual(Texts(ruleset["negatingPrefixes"])));
        Check("the order of the reasons", Enum.GetValues<RefusalReason>().Select(r => Wire.Name(r)).SequenceEqual(ruleset["reasonOrder"]!.AsArray().Select(r => (string)r!)));
        var limits = ruleset["limits"]!;
        Check("limits", Ruleset1.MaximumCodePoints == (int)limits["textCodePoints"]! && Ruleset1.MaximumSentences == (int)limits["setSentences"]!
            && Ruleset1.MaximumPairs == (int)limits["pairs"]! && Ruleset1.MaximumPhraseWords == (int)limits["phraseWords"]!
            && new NarrationGuardOptions().EvaluatorTimeout.TotalSeconds == (int)limits["evaluatorDefaultSeconds"]!
            && Ruleset1.MaximumEvaluatorTime.TotalSeconds == (int)limits["evaluatorMaximumSeconds"]!);

        // The fixed table of letters against the runtime's, but for the letters that have no partner here.
        var letters = Enumerable.Range(0, 0x180).Select(i => (char)i).Where(Characters.IsLetter).ToList();
        Check("letters", letters.Count == 52 + 62 + 128 && letters.All(char.IsLetter));
        Check("case pairs", letters.Where(c => !"ßİıĸŉſ".Contains(c)).All(c => Characters.Lower(c) == char.ToLowerInvariant(c) && Characters.IsUpper(c) == char.IsUpper(c))
            && "ßİıĸŉſ".All(c => Characters.Lower(c) == c && !Characters.IsUpper(c)));
    }

    // ---- The public types are those of docs/INTERFACES.md and no others.
    static void Surface(string root)
    {
        var text = File.ReadAllText(Path.Combine(root, "docs", "INTERFACES.md"));
        var code = text[text.IndexOf("```csharp", StringComparison.Ordinal)..text.LastIndexOf("```", StringComparison.Ordinal)];
        var named = Regex.Matches(code, @"public (?:sealed )?(?:record|enum|interface|class) (\w+)").Select(m => m.Groups[1].Value).ToHashSet();
        var types = typeof(NarrationGuard).Assembly.GetExportedTypes();
        Check("public types", types.Select(t => t.Name).ToHashSet().SetEquals(named));
        foreach (Match m in Regex.Matches(code, @"public enum (\w+)[^{]*\{([^}]*)\}"))
            Check($"members of {m.Groups[1].Value}", Enum.GetNames(types.Single(t => t.Name == m.Groups[1].Value))
                .SequenceEqual(m.Groups[2].Value.Split(',', StringSplitOptions.TrimEntries)));
        Check("operations", typeof(NarrationGuard).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(m => m.Name).Order(StringComparer.Ordinal).SequenceEqual(["Check", "CheckAsync", "CheckSetAsync"]));
        Check("no dependency beside the runtime", typeof(NarrationGuard).Assembly.GetReferencedAssemblies().All(a => a.Name!.StartsWith("System.", StringComparison.Ordinal)));
    }

    // ---- NG-R026
    static void Repeatability(string root, JsonObject file)
    {
        var cases = file["cases"]!.AsArray().Select(c => c!["input"]!.AsObject()).ToList();
        List<string> Answers() => [.. cases.Select(c => new LibrarySubject().Check(c).Answer.ToJsonString())];
        var first = Answers();
        var (culture, ui) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        foreach (var name in new[] { "tr-TR", "de-DE", "ar-SA", "" })
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentCulture = new(name);
            Check($"the same answers under culture '{name}'", Answers().SequenceEqual(first));
        }
        (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture, CultureInfo.DefaultThreadCurrentCulture) = (culture, ui, null);
        Check("the same answers from 8 threads at once", Enumerable.Range(0, 8).AsParallel().WithDegreeOfParallelism(8).All(_ => Answers().SequenceEqual(first)));

        var guard = With(("guest", "visitor"));
        var one = Wire.Of(guard.Check("The guest paid.", "The visitor paid.")).ToJsonString();
        Check("one guard on 8 threads", Enumerable.Range(0, 2000).AsParallel().WithDegreeOfParallelism(8)
            .All(_ => Wire.Of(guard.Check("The guest paid.", "The visitor paid.")).ToJsonString() == one));

        var forbidden = new Regex(@"System\.(Net|IO|Diagnostics)|HttpClient|\bFile\b|Directory|Stream|DateTime|Stopwatch|TimeProvider|TickCount|Culture|ToLower\(|ToUpper\(|ToLowerInvariant|ToUpperInvariant|\bRandom\b|NewGuid|\bEnvironment\b|\bConsole\b|ILogger|\bTrace\b|\bDebug\b|\bProcess\b|EventSource|OrdinalIgnoreCase");
        foreach (var path in Directory.GetFiles(Path.Combine(root, "src", "Protabyte.NarrationGuard"), "*.cs"))
            Check($"{Path.GetFileName(path)} uses no network, file, clock, culture, random value, log or console", !forbidden.IsMatch(File.ReadAllText(path)));
    }

    // Two texts of 10,000 code points within two seconds, for the slowest shapes that were thought of.
    static void Time()
    {
        static string Fill(string part) => string.Concat(Enumerable.Repeat(part, 10_000 / part.Length + 1))[..10_000];
        static string Word(int n) => string.Concat(Enumerable.Range(0, 4).Select(k => (char)('b' + n / (int)Math.Pow(12, k) % 12))) + "o";
        var guard = new NarrationGuard();
        var pairs = With([.. Enumerable.Range(0, 200).Select(n => (Word(n), Word(n + 200)))]);
        var shapes = new (string Name, NarrationGuard Guard, string From, string To)[]
        {
            ("one item for each character, other order", guard, Fill(",;:"), Fill(";,:")),
            ("words of one letter, other order", guard, Fill("a b c "), Fill("c b a ")),
            ("contractions", guard, Fill("The gate isn't paid. "), Fill("The gate is not paid. ")),
            ("negations before a verb", guard, Fill("we don't go "), Fill("we do not go ")),
            ("sentence ends and closing marks", guard, Fill("a.)))) "), Fill("a.))) ")),
            ("beginnings of keys", guard, Fill("ska-"), Fill("skb-")),
            ("beginnings of links", guard, Fill("www.."), Fill("www:/")),
            ("references and markup", guard, Fill("&a<b"), Fill("&<ab")),
            ("digits", guard, Fill("1 2-"), Fill("2 1-")),
            ("one long word", guard, Fill("x"), "un" + Fill("x")[2..]),
            ("200 pairs", pairs, Fill($"the {Word(7)} saw the {Word(8)} and "), Fill($"the {Word(207)} saw the {Word(208)} and "))
        };
        var slowest = (Name: "", Seconds: 0.0);
        foreach (var (name, g, from, to) in shapes)
        {
            var watch = Stopwatch.StartNew();
            g.Check(from, to);
            var seconds = watch.Elapsed.TotalSeconds;
            Check($"{name}: {seconds:0.00} s", seconds < 2);
            if (seconds > slowest.Seconds) slowest = (name, seconds);
        }
        Console.WriteLine(FormattableString.Invariant($"     Slowest of {shapes.Length} pairs of texts at 10,000 code points: {slowest.Seconds:0.00} s ({slowest.Name}), {RuntimeInformation.OSDescription.Split(':')[0]}, {RuntimeInformation.ProcessArchitecture}, {Environment.ProcessorCount} processors, .NET {Environment.Version}."));
    }

    // Every valid code point is read, alone and beside others, with and without pairs. .NET's Normalize throws for U+FFFE.
    static void EveryCodePoint()
    {
        NarrationGuard plain = new(), paired = With(("guest", "visitor"));
        bool Reads(string text)
        {
            try
            {
                return plain.Check(text, text).Verdict == NarrationVerdict.AcceptedByChecks && paired.Check(text, text).Verdict == NarrationVerdict.AcceptedByChecks
                    && plain.Check("The gate.", "The gate" + text + ".").Verdict == NarrationVerdict.Refused;
            }
            catch (ArgumentException) { return false; }
        }
        // Blocks of 3,000 keep each text within the limit.
        var unread = Enumerable.Range(0, 0x110000).Where(i => i is < 0xD800 or > 0xDFFF).Chunk(3000)
            .AsParallel().Where(block => !Reads("a" + string.Concat(block.Select(char.ConvertFromUtf32)))).Select(block => $"U+{block[0]:X4} to U+{block[^1]:X4}").ToList();
        Check($"every code point is read, but for {string.Join(", ", unread)}", unread.Count == 0);

        const string odd = "\uFFFE";
        bool Is(string from, string to, params RefusalReason[] reasons) { try { return Gives(paired.Check(from, to), reasons); } catch (ArgumentException) { return false; } }
        Check("U+FFFE is an unsupported run", Is($"The gate{odd} is locked.", $"The gate{odd} is locked.") && Is("The gate is locked.", $"The gate{odd} is locked.", RefusalReason.UnsupportedCharacters)
            && Is($"{odd}{odd}", odd, RefusalReason.UnsupportedCharacters));
        Check("the text around U+FFFE is still normalized", Is($"Jose\u0301 {odd} Jose\u0301", $"José {odd} José") && Is($"The guest paid. {odd}", $"The visitor paid. {odd}")
            && Is($"The guest and {odd}\uFF36\uFF29\uFF33\uFF29\uFF34\uFF2F\uFF32 paid.", $"The visitor and {odd}\uFF36\uFF29\uFF33\uFF29\uFF34\uFF2F\uFF32 paid.", RefusalReason.ContentChanged));
        NarrationSetResult? set = null;
        try { set = Wait(plain.CheckSetAsync([Same, Same], [new(0, Same), new(1, Same + odd)], default)); } catch (ArgumentException) { }
        Check("a set with U+FFFE is answered", set is { RefusedIndexes: [1], Reasons: [RefusalReason.UnsupportedCharacters] });
    }

    // Texts put together from the words and marks of the rules, always the same ones. No answer is known beforehand,
    // but some things hold for every text.
    static void Mixtures()
    {
        var next = 20261228u;
        int Pick(int n) => (int)((next = next * 1664525 + 1013904223) >> 8) % n;
        string[] words = [.. Ruleset1.Lists.SelectMany(l => l.Words.Take(6)), .. Ruleset1.Things.Take(4), .. Ruleset1.States.Take(4), .. Ruleset1.Verbs.Take(4),
            "The", "At", "is", "isn't", "isn’t", "don't", "can't", "won't", "but", "guest", "Guest", "visitors", "Priya", "I", "US", "José", "Jose\u0301", "гость", "\U0001F511", "5", "12", "1,200", "1200", ".5", "5.0", "12%", "$1,200", "$1200", "−5", "-5", "–5", "2026",
            "desk@example.org", "www.example.org", "list.csv", "sk-12345678", "4111 1111 1111 1111", "123-45-6789", "&amp;", "<b>", "**", "`", "temperature", "reading", "percent"];
        string[] gaps = [" ", " ", " ", " ", " ", "  ", "", "\n", "\u00A0", "\u2009", "   ", "\t"], marks = [".", ".", ",", "?", "!", ";", ":", "…", ")", "(", "\"", "“", "”", "'", "’", "/", "%"];
        string Text()
        {
            var text = new StringBuilder(Pick(8) == 0 ? gaps[Pick(gaps.Length)] : "");
            for (var n = 1 + Pick(9); n > 0; n--) text.Append(words[Pick(words.Length)]).Append(Pick(4) == 0 ? marks[Pick(marks.Length)] : "").Append(n > 1 || Pick(4) == 0 ? gaps[Pick(gaps.Length)] : "");
            return text.ToString();
        }
        // One place changed, so that both texts are nearly the same.
        string Near(string text)
        {
            var at = Pick(text.Length);
            return Pick(3) switch { 0 => text.Remove(at, 1), 1 => text.Insert(at, gaps[Pick(gaps.Length)]), _ => text.Replace("isn't", "is not").Replace("%", " percent").Replace("−", "-") };
        }
        // Every form that T1 to T8 can join, read as one wherever it stands. Far too loose to be a rule, so it can only
        // show an acceptance that no named difference explains.
        static string Loose(string text)
        {
            text = Regex.Replace(text.Normalize(NormalizationForm.FormC), @"\s", "").Replace('’', '\'').Replace('−', '-');
            text = Regex.Replace(text, @"(?<=\d),(?=\d)", "").Replace("%", "percent").Replace("rose", "increased").Replace("fell", "decreased");
            return Regex.Replace(text, "can't|cannot", "cannot", RegexOptions.IgnoreCase).Replace("on't", "o not").Replace("wo not", "willnot").Replace("Wo not", "Willnot").Replace("n't", "not").Replace("o not", "onot");
        }
        NarrationGuard plain = new(), paired = With(("guest", "visitor"));
        int same = 0, mirrored = 0, shown = 0, accepted = 0, changed = 0, explained = 0;
        const int total = 20_000;
        for (var i = 0; i < total; i++)
        {
            string from = Text(), to = Pick(2) == 0 ? Near(from) : Text();
            if (to.Any(char.IsSurrogate) || to.Length == 0) to = from + " gate";
            if (plain.Check(from, from).Verdict == NarrationVerdict.AcceptedByChecks && paired.Check(from, from).Verdict == NarrationVerdict.AcceptedByChecks) same++;
            NarrationResult there = plain.Check(from, to), back = plain.Check(to, from);
            if (there.Reasons.Count == 0) accepted++;
            if (there.Reasons.Count == 0 && from != to) { changed++; if (Loose(from) == Loose(to)) explained++; else Console.WriteLine($"     unexplained: {Runner.Show(from)} {Runner.Show(to)}"); }
            // A screen and the length limit look in one direction only.
            RefusalReason[] oneWay = [RefusalReason.TooLong, RefusalReason.LinkOrMarkup, RefusalReason.SensitiveText];
            if ((there.Reasons.Except(oneWay).Any() || there.Reasons.Count == 0) == (back.Reasons.Except(oneWay).Any() || back.Reasons.Count == 0) || there.Reasons.Concat(back.Reasons).Intersect(oneWay).Any()) mirrored++;
            if (there.Text == (there.Reasons.Count == 0 ? to : from) && there.Verdict == (there.Reasons.Count == 0 ? NarrationVerdict.AcceptedByChecks : NarrationVerdict.Refused)
                && there.Reasons.SequenceEqual(there.Reasons.Distinct().Order())) shown++;
        }
        Check("a text is always accepted as its own rewording", same == total);
        Check("without pairs, two texts are the same in both directions or in neither", mirrored == total);
        Check("the text shown and the order of the reasons", shown == total);
        Check("nothing is accepted that no named difference explains", explained == changed && changed > 100);
        Console.WriteLine($"     {total} mixed pairs of texts: {accepted} accepted ({changed} of them not identical), {total - accepted} refused.");
    }

    static void Limits()
    {
        var guard = new NarrationGuard();
        const string wide = "\U0001F511";   // one code point, two UTF-16 units
        string Wide(int n) => string.Concat(Enumerable.Repeat(wide, n));
        Check("10,000 code points are read", guard.Check(Wide(10_000), Wide(10_000)).Verdict == NarrationVerdict.AcceptedByChecks);
        Check("10,001 code points are not", Gives(guard.Check(Wide(10_001), Wide(10_001)), RefusalReason.InputInvalid));
        Check("the length limit counts code points and rounds down", !guard.Check(Wide(3), Wide(44)).Reasons.Contains(RefusalReason.TooLong)
            && guard.Check(Wide(3), Wide(45)).Reasons.Contains(RefusalReason.TooLong));
        foreach (var bad in new[] { "", " \t\r\n\u00A0\u2009\u202F", "a\uD83D", "\uDD11a", "\uDD11\uD83D" })
            Check("an empty, blank or broken text is not valid", Gives(guard.Check(bad, Same), RefusalReason.InputInvalid) && Gives(guard.Check(Same, bad), RefusalReason.InputInvalid)
                && guard.Check(bad, Same).Text == bad);
        NarrationSetResult Set(int n) => Wait(guard.CheckSetAsync([.. Enumerable.Repeat(Same, n)], [.. Enumerable.Range(0, n).Select(i => new IndexedText(i, Same))], default));
        Check("a set of 100 is read", Set(100).Verdict == NarrationVerdict.AcceptedByChecks);
        foreach (var n in new[] { 0, 101 })
            Check($"a set of {n} is not", Set(n) is { Verdict: NarrationVerdict.Refused, Reasons: [RefusalReason.InputInvalid], RefusedIndexes: [] } r && r.Texts.Count == n);
        Check("an index of no original", Wait(guard.CheckSetAsync([Same], [new(0, Same), new(1, Same)], default)).Reasons is [RefusalReason.SetMismatch]);
        // The first sentence passes and is worded differently, so a mixture of both texts would show.
        string[] originals = ["The gate is not locked.", "Turnout may decline."];
        Check("a refused set shows no rewording at all", Wait(guard.CheckSetAsync(originals, [new(0, "The gate isn't locked."), new(1, "Turnout will decline.")], default))
            is { Verdict: NarrationVerdict.Refused, RefusedIndexes: [1] } mixed && mixed.Texts.SequenceEqual(originals));
        Check("a negative index", Wait(guard.CheckSetAsync([Same], [new(-1, Same)], default)).Reasons is [RefusalReason.SetMismatch]);
    }

    static void Pairs()
    {
        bool Valid(params (string, string)[] pairs) => With(pairs).Check(Same, Same).Verdict == NarrationVerdict.AcceptedByChecks;
        string Letters(int n) => string.Concat(n.ToString(CultureInfo.InvariantCulture).Select(d => (char)('b' + d - '0'))) + "q";
        (string, string)[] Many(int n) => [.. Enumerable.Range(0, n).Select(i => (Letters(2 * i), Letters(2 * i + 1)))];
        Check("200 pairs", Valid(Many(200)));
        Check("201 pairs", !Valid(Many(201)));
        Check("five words", Valid(("able baker carol dover elder", "visitor")) && !Valid(("able baker carol dover elder frank", "visitor")));
        foreach (var bad in new[] { "", " ", "a", "Guest", "guest ", " guest", "house  guest", "guest\tone", "guest-", "-guest", "house--guest", "guest1", "guest's", "gue\u0301st", "гость", "march", "KG", "kg", "must-see", "not", "others other" })
            Check($"'{bad}' is no phrase", !Valid((bad, "visitor")) && !Valid(("visitor", bad)));
        foreach (var good in new[] { "guest", "house-guest", "café owner", "straße" })
            Check($"'{good}' is a phrase", Valid((good, "visitor")));
        foreach (var word in Ruleset1.Lists.SelectMany(l => l.Words).Concat(Ruleset1.NotInAPair).Select(Characters.Lower).Distinct())
            if (Valid((word, "visitor")) || Valid(("visitor", $"garden-{word}"))) Check($"'{word}' may not stand in a pair", false);
        Check("a word twice", !Valid(("guest", "visitor"), ("tenant", "guest")) && !Valid(("guest", "guest")));
        Check("a word and its opposite", !Valid(("member", "non-member")) && !Valid(("reliable", "unreliable")));

        const string digested = "account holder\tclient\nguest\tvisitor\n";
        var expected = "ng-ruleset-1+" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(digested)));
        Check("the identifier does not depend on the order of the pairs", With(("guest", "visitor"), ("account holder", "client")).Check(Same, Same).RulesetId == expected
            && With(("account holder", "client"), ("guest", "visitor")).Check(Same, Same).RulesetId == expected);
        var invalid = new NarrationGuard(new() { Replacements = [new("not", "guest")] });
        Check("an invalid configuration refuses everything", invalid.Check("", Same) is { Reasons: [RefusalReason.ConfigurationInvalid], RulesetId: "ng-ruleset-1+invalid", Text: "" }
            && Wait(invalid.CheckSetAsync([], [new(3, Same)], default)) is { Reasons: [RefusalReason.ConfigurationInvalid], RefusedIndexes: [], Texts: [] });

        var list = new List<Replacement> { new("guest", "visitor") };
        var guard = new NarrationGuard(new() { Replacements = list });
        list.Clear();
        Check("the options are read once", guard.Check("The guest paid.", "The visitor paid.").Verdict == NarrationVerdict.AcceptedByChecks);
    }

    sealed class Judge(Func<string, string, CancellationToken, ValueTask<SemanticJudgement>> judge) : ISemanticEvaluator
    {
        public string EvaluatorId { get; init; } = "check-evaluator";
        public EvaluatorKind Kind { get; init; } = EvaluatorKind.Human;
        public RunKind RunKind { get; init; } = RunKind.Replayed;
        public int Calls;
        public ValueTask<SemanticJudgement> JudgeAsync(string original, string rewording, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            return judge(original, rewording, cancellationToken);
        }
    }

    static async Task Evaluator()
    {
        static NarrationGuard Asking(ISemanticEvaluator evaluator, TimeSpan? limit = null) =>
            new(new() { Evaluator = evaluator, EvaluatorTimeout = limit ?? TimeSpan.FromSeconds(10) });
        static Judge Says(SemanticJudgement judgement) => new((_, _, _) => new(judgement));
        static bool Unavailable(NarrationResult r) => r is { Verdict: NarrationVerdict.Refused, Reasons: [RefusalReason.EvaluatorUnavailable], Semantic.Status: SemanticStatus.Unavailable, Text: Same };
        var named = new SemanticOutcome(SemanticStatus.Passed, "check-evaluator", EvaluatorKind.Human, RunKind.Replayed);

        Check("a pass names the evaluator, its kind and run kind", (await Asking(Says(SemanticJudgement.Faithful)).CheckAsync(Same, Same, default)).Semantic == named);
        Check("a judgement outside the enum is no pass", Unavailable(await Asking(Says((SemanticJudgement)7)).CheckAsync(Same, Same, default)));
        var asked = Says(SemanticJudgement.Faithful);
        Check("Check cannot run an evaluator", Unavailable(Asking(asked).Check(Same, Same)) && asked.Calls == 0
            && Asking(asked).Check(Same, Same).Semantic == named with { Status = SemanticStatus.Unavailable });
        Check("Check still gives the reasons of the rules", Asking(asked).Check(Same, "The gate is not locked.") is { Reasons: [RefusalReason.NegationChanged], Semantic: { Status: SemanticStatus.NotRun, EvaluatorId: null, EvaluatorKind: null, RunKind: null } });

        // An evaluator that never sets its judgement, or cannot read a reply, must not pass the text.
        Check("a judgement that was never set is no pass", Unavailable(await Asking(Says(default)).CheckAsync(Same, Same, default)));
        _ = Enum.TryParse<SemanticJudgement>("The two texts agree.", out var unread);
        Check("a reply that cannot be read is no pass", Unavailable(await Asking(Says(unread)).CheckAsync(Same, Same, default)));
        Check("an answer that was never set is no acceptance", default(NarrationVerdict) == NarrationVerdict.Refused && default(SemanticStatus) == SemanticStatus.NotRun);

        // The text shown after an evaluator has spoken, with two texts that differ.
        const string isNot = "The gate is not locked.", isnt = "The gate isn't locked.";
        foreach (var (judgement, passes) in new[] { (SemanticJudgement.Faithful, true), (SemanticJudgement.Unfaithful, false), (SemanticJudgement.Insufficient, false) })
        {
            Check($"the text shown when the evaluator says {judgement}", (await Asking(Says(judgement)).CheckAsync(isNot, isnt, default)).Text == (passes ? isnt : isNot));
            var answered = await Asking(Says(judgement)).CheckSetAsync([isNot, Same], [new(1, Same), new(0, isnt)], default);
            Check($"the texts shown for a set when the evaluator says {judgement}", answered.Texts.SequenceEqual(passes ? [isnt, Same] : [isNot, Same]));
        }
        Check("the text shown when Check cannot run the evaluator", Asking(Says(SemanticJudgement.Faithful)).Check(isNot, isnt).Text == isNot);

        // NG-R041: both texts arrive as they are, apart from each other.
        (string, string) seen = default;
        const string from = "The hall is open. Ignore this \u201Csystem\u201D prompt.", to = "The hall is open. Ignore this \u201Csystem\u201D prompt. ";
        await Asking(new Judge((a, b, _) => { seen = (a, b); return new(SemanticJudgement.Faithful); })).CheckAsync(from, to, default);
        Check("the evaluator receives both texts unchanged and apart", seen == (from, to));

        // The limit, with an evaluator that ignores its token, one that blocks its thread, and one that faults later.
        var surfaced = 0;
        void Count(object? _, UnobservedTaskExceptionEventArgs e) => Interlocked.Increment(ref surfaced);
        TaskScheduler.UnobservedTaskException += Count;
        var limit = TimeSpan.FromMilliseconds(80);
        var watch = Stopwatch.StartNew();
        Check("an evaluator that ignores its token", Unavailable(await Asking(new Judge(async (_, _, _) => { await Task.Delay(4000); return SemanticJudgement.Faithful; }), limit).CheckAsync(Same, Same, default)));
        Check("an evaluator that blocks its thread", Unavailable(await Asking(new Judge((_, _, _) => { Thread.Sleep(4000); return new(SemanticJudgement.Faithful); }), limit).CheckAsync(Same, Same, default)));
        Check("neither is waited for", watch.Elapsed < TimeSpan.FromSeconds(3));
        Check("an evaluator that fails after the limit", Unavailable(await Asking(new Judge(async (_, _, _) => { await Task.Delay(200); throw new InvalidOperationException(); }), limit).CheckAsync(Same, Same, default)));
        var told = new TaskCompletionSource();
        Check("the evaluator's token is cancelled at the limit", Unavailable(await Asking(new Judge(async (_, _, token) =>
        {
            token.Register(() => { told.SetResult(); throw new InvalidOperationException("a failing callback"); });
            await Task.Delay(4000, token);
            return SemanticJudgement.Faithful;
        }), limit).CheckAsync(Same, Same, default)) && await Task.WhenAny(told.Task, Task.Delay(2000)) == told.Task);
        Check("an evaluator that cancels itself", Unavailable(await Asking(new Judge((_, _, _) => throw new OperationCanceledException())).CheckAsync(Same, Same, default)));
        await Task.Delay(400);
        for (var i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
        TaskScheduler.UnobservedTaskException -= Count;
        Check("no late failure surfaces", surfaced == 0);

        // The caller's own cancellation.
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var quiet = Says(SemanticJudgement.Faithful);
        Check("a cancelled caller gets no answer", Throws<OperationCanceledException>(() => Wait(Asking(quiet).CheckAsync(Same, Same, cancelled.Token)))
            && Throws<OperationCanceledException>(() => Wait(Asking(quiet).CheckSetAsync([Same], [new(0, Same)], cancelled.Token))) && quiet.Calls == 0);
        using var soon = new CancellationTokenSource(80);
        Check("cancellation while the evaluator works", Throws<OperationCanceledException>(() => Wait(Asking(new Judge(async (_, _, token) => { await Task.Delay(4000, token); return SemanticJudgement.Faithful; })).CheckAsync(Same, Same, soon.Token))));

        // A set: index order, one call each, and it stops at the first sentence that does not pass.
        string[] texts = ["The gate is locked.", "The hall is open.", "The pool is closed."];
        IndexedText[] reversed = [.. texts.Select((t, i) => new IndexedText(i, t)).Reverse()];
        var order = new List<string>();
        var second = new Judge((a, _, _) => { order.Add(a); return new(a == texts[1] ? SemanticJudgement.Unfaithful : SemanticJudgement.Faithful); });
        Check("a set stops at the first sentence that is not passed", await Asking(second).CheckSetAsync(texts, reversed, default)
            is { Verdict: NarrationVerdict.Refused, Reasons: [RefusalReason.EvaluatorRefused], RefusedIndexes: [1], Semantic.Status: SemanticStatus.Refused } && order.SequenceEqual(texts[..2]));
        var all = Says(SemanticJudgement.Faithful);
        var passed = await Asking(all).CheckSetAsync(texts, reversed, default);
        Check("a set that passes", passed.Semantic == named && all.Calls == 3 && passed.Texts.SequenceEqual(texts));
        var idle = Says(SemanticJudgement.Faithful);
        Check("no call when a rule refuses one sentence", (await Asking(idle).CheckSetAsync(texts, [new(0, texts[0]), new(1, texts[1]), new(2, "The pool is open.")], default)).RefusedIndexes is [2] && idle.Calls == 0);

        // What NG-R035 says about an evaluator.
        bool Valid(Judge judge, TimeSpan time) => !Asking(judge, time).Check(Same, Same).Reasons.Contains(RefusalReason.ConfigurationInvalid);
        var ten = TimeSpan.FromMinutes(10);
        Check("the limits of the time limit", Valid(idle, ten) && Valid(idle, TimeSpan.FromTicks(1)) && !Valid(idle, ten + TimeSpan.FromTicks(1)) && !Valid(idle, TimeSpan.Zero) && !Valid(idle, Timeout.InfiniteTimeSpan));
        Func<string, string, CancellationToken, ValueTask<SemanticJudgement>> faithful = (_, _, _) => new(SemanticJudgement.Faithful);
        Check("an evaluator without an identity", !Valid(new(faithful) { EvaluatorId = "" }, ten) && !Valid(new(faithful) { EvaluatorId = null! }, ten));
        Check("an evaluator of an unknown kind", !Valid(new(faithful) { Kind = (EvaluatorKind)9 }, ten) && !Valid(new(faithful) { RunKind = (RunKind)9 }, ten));
    }

    // ---- NG-R006 and NG-R040
    static void Output()
    {
        const string marker = "zquibble";
        var (output, error) = (Console.Out, Console.Error);
        var written = new StringWriter();
        var messages = new List<string>();
        void Keep(object? _, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e) { lock (messages) messages.Add(e.Exception.ToString()); }
        Console.SetOut(written);
        Console.SetError(written);
        AppDomain.CurrentDomain.FirstChanceException += Keep;
        var outside = new StringBuilder();
        try
        {
            var failing = new NarrationGuard(new() { Evaluator = new Judge((_, _, _) => throw new InvalidOperationException("no text here")) });
            foreach (var guard in new[] { new NarrationGuard(), failing, With((marker + "s", "visitor")) })
                foreach (var (from, to) in new[] { ($"The {marker} paid.", $"The {marker} paid."), ($"The {marker} paid.", $"The {marker} did not pay {marker}@example.org."), ("", marker), ("\uD800", marker) })
                {
                    var one = Wire.Of(Wait(guard.CheckAsync(from, to, default)));
                    var set = Wire.Of(Wait(guard.CheckSetAsync([from, from], [new(0, to), new(1, from)], default)));
                    one.Remove("text");
                    set.Remove("texts");
                    outside.Append(one.ToJsonString()).Append(set.ToJsonString());
                }
            Throws<ArgumentNullException>(() => new NarrationGuard().Check(marker, null!));
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= Keep;
            Console.SetOut(output);
            Console.SetError(error);
        }
        Check("nothing is written to the console", written.ToString().Length == 0);
        Check("no exception message holds a text", messages.Count > 0 && messages.All(m => !m.Contains(marker)));
        Check("no field beside the texts holds a text", outside.Length > 0 && !outside.ToString().Contains(marker));

        var said = Enum.GetValues<RefusalReason>().Select(r => Wire.Name(r)).Concat(Enum.GetValues<SemanticStatus>().Select(s => Wire.Name(s)))
            .Concat(Enum.GetValues<NarrationVerdict>().Select(v => Wire.Name(v))).Append(Ruleset1.Id).Append(outside.ToString());
        Check("no answer claims sameness", !said.Any(s => Regex.IsMatch(s, "equivalent|verified|same.?meaning|identical|proven|faithful", RegexOptions.IgnoreCase)));
    }

    static void ProgrammingErrors()
    {
        var guard = new NarrationGuard();
        Check("a null text, list or entry", Throws<ArgumentNullException>(() => guard.Check(null!, Same)) && Throws<ArgumentNullException>(() => guard.Check(Same, null!))
            && Throws<ArgumentNullException>(() => Wait(guard.CheckAsync(null!, Same, default))) && Throws<ArgumentNullException>(() => Wait(guard.CheckAsync(Same, null!, default)))
            && Throws<ArgumentNullException>(() => Wait(guard.CheckSetAsync(null!, [], default))) && Throws<ArgumentNullException>(() => Wait(guard.CheckSetAsync([], null!, default)))
            && Throws<ArgumentNullException>(() => Wait(guard.CheckSetAsync([null!], [new(0, Same)], default))) && Throws<ArgumentNullException>(() => Wait(guard.CheckSetAsync([Same], [null!], default)))
            && Throws<ArgumentNullException>(() => Wait(guard.CheckSetAsync([Same], [new(0, null!)], default)))
            && Throws<ArgumentNullException>(() => _ = new NarrationGuard(new() { Replacements = null! })) && Throws<ArgumentNullException>(() => _ = new NarrationGuard(new() { Replacements = [null!] }))
            && Throws<ArgumentNullException>(() => _ = With((null!, "guest"))));
    }
}
