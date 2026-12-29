using static Protabyte.NarrationGuard.Characters;

namespace Protabyte.NarrationGuard;

/// <summary>
/// The named differences T3 to T6 and T8 and the caller's pairs (section 5), for one check or set.
/// Each condition stands in its own method. What none of them names stays a difference and is refused.
/// </summary>
internal sealed class Differences
{
    readonly bool grouping, contraction, percent, minus, rise, fall, pairs;
    readonly Configuration configuration;
    readonly IReadOnlyList<Pair> usable;

    /// <param name="configuration">The caller's pairs.</param>
    /// <param name="isFixed">In a fixed check or set nothing here is used.</param>
    /// <param name="originals">Every original that passed NG-R002, cut into items.</param>
    /// <param name="rewordings">Their rewordings.</param>
    public Differences(Configuration configuration, bool isFixed, IReadOnlyList<Passage> originals, IReadOnlyList<Passage> rewordings)
    {
        this.configuration = configuration;
        usable = configuration.Pairs;
        if (isFixed) return;

        // A difference is not used when one side holds both of its forms.
        bool Usable(params Func<List<Item>, int, bool>[] forms) => !HoldsTwo(originals, forms) && !HoldsTwo(rewordings, forms);
        grouping = Usable(
            (items, i) => IsMoney(items, i) && Figure.Of(items[i]) is { Grouped: true },
            (items, i) => IsMoney(items, i) && Figure.Of(items[i]) is { Grouped: false, WholeDigits: >= 4 });
        contraction = Usable(
            (items, i) => IsContraction(items[i]),
            (items, i) => Lower(items[i].Text) is "not" or "cannot");
        percent = Usable(
            (items, i) => IsPercentSign(items, i) && items[i].IsJoined,
            (items, i) => IsPercentSign(items, i) && !items[i].IsJoined,
            (items, i) => Lower(items[i].Text) == "percent");
        minus = Usable(
            (items, i) => items[i].IsMark("-") && FigureFollows(items, i),
            (items, i) => items[i].IsMark("−") && FigureFollows(items, i));
        rise = Usable((items, i) => Lower(items[i].Text) == "rose", (items, i) => Lower(items[i].Text) == "increased");
        fall = Usable((items, i) => Lower(items[i].Text) == "fell", (items, i) => Lower(items[i].Text) == "decreased");
        pairs = PairsAreUsed(originals, rewordings);
    }

    static bool HoldsTwo(IReadOnlyList<Passage> side, Func<List<Item>, int, bool>[] forms) =>
        forms.Count(form => side.Any(text => Enumerable.Range(0, text.Items.Count).Any(i => form(text.Items, i)))) > 1;

    /// <summary>Whether a word ends in n't, in upper or lower case.</summary>
    public static bool IsContraction(Item item) => item.Kind == ItemKind.Word && Lower(item.Text).EndsWith("n't", StringComparison.Ordinal);

    // A word directly after $ or £.
    static bool IsMoney(List<Item> items, int i) => i > 0 && items[i].IsJoined && items[i - 1].IsMark("$£");

    static bool IsPercentSign(List<Item> items, int i) => i > 0 && items[i].IsMark("%") && Figure.Of(items[i - 1]) is not null;

    /// <summary>Whether a figure stands directly after this item.</summary>
    public static bool FigureFollows(List<Item> items, int i) =>
        i + 1 < items.Count && items[i + 1].IsJoined && Figure.Of(items[i + 1]) is not null;

    /// <summary>Step 4 for one text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="isOriginal">Which phrase of a pair is looked for.</param>
    /// <param name="standsAlone">In a set, whether this text and the original before it end as sentences do.</param>
    public List<Item> Read(Passage text, bool isOriginal, bool standsAlone)
    {
        var items = pairs ? MarkUses(text, isOriginal) : text.Items;
        if (grouping) items = [.. items.Select((item, i) => IsGrouping(items, i) ? item with { Text = item.Text.Replace(",", "") } : item)];
        if (contraction) items = [.. items.SelectMany((item, i) => IsNotContraction(items, i, standsAlone) ? Expand(item) : [item])];
        if (percent) items = [.. items.Select((item, i) => IsShare(items, i) ? new Item(ItemKind.Word, "percent", Item.OneSpace) : item)];
        if (minus) items = [.. items.Select((item, i) => IsMinus(items, i) ? item with { Text = "-" } : item)];
        return pairs ? JoinUses(items) : items;
    }

    // ---- What may stand around a difference

    static bool EndsClause(List<Item> items, int next) => next == items.Count || !items[next].IsJoined;

    // The text ends after this item, or . , or ; follows directly with white space or the end after that.
    static bool IsEnded(List<Item> items, int i) => i + 1 == items.Count
        || items[i + 1].IsJoined && items[i + 1].IsMark(".,;") && EndsClause(items, i + 2);

    static bool IsClosed(List<Item> items, int i) => IsEnded(items, i)
        || items[i + 1].Gap == Item.OneSpace && items[i + 1].Is(Ruleset1.AfterClosed);

    /// <summary>
    /// A sentence end: . ? ! or … with white space or the end of the text after it. Closing marks in between are
    /// skipped. <paramref name="next"/> is the first item after it and them.
    /// </summary>
    public static bool IsSentenceEnd(List<Item> items, int i, out int next)
    {
        next = i + 1;
        if (!items[i].IsMark(Ruleset1.SentenceEnds)) return false;
        while (next < items.Count && items[next].IsJoined && items[next].IsMark(Ruleset1.ClosingMarks)) next++;
        return EndsClause(items, next);
    }

    static int SentenceStart(List<Item> items, int i)
    {
        var start = 0;
        for (var k = 0; k < i; k++)
            if (IsSentenceEnd(items, k, out var next) && next <= i) start = next;
        return start;
    }

    // ---- T3

    static bool IsGrouping(List<Item> items, int i) =>
        i > 1 && IsMoney(items, i) && Figure.Of(items[i]) is { Grouped: true } && items[i - 2].Is(Ruleset1.BeforeMoney) && IsEnded(items, i);

    // ---- T4

    static bool IsNotContraction(List<Item> items, int i, bool standsAlone)
    {
        if (!IsContraction(items[i])) return false;
        var word = LowerFirst(items[i].Text);
        if (Ruleset1.BeContractions.Contains(word)) return FollowsAThing(items, i) && IsStateToTheEnd(items, i + 1, "");
        if (Ruleset1.HaveContractions.Contains(word)) return FollowsAThing(items, i) && IsStateToTheEnd(items, i + 1, "been");
        return Ruleset1.DoContractions.Contains(word) && standsAlone && items.Take(i).All(MayStandBeforeDo)
            && i + 1 < items.Count && items[i + 1].Is(Ruleset1.Verbs)
            && !items.Skip(i + 1).Any(item => Lower(item.Text) is "but" or "only");
    }

    // The sentence so far is only The and a thing.
    static bool FollowsAThing(List<Item> items, int i) =>
        i - SentenceStart(items, i) == 2 && items[i - 2].Is("The")
        && (items[i - 1].Is(Ruleset1.Things) || items[i - 1].Use is null && items[i - 1].Text.EndsWith('s') && Ruleset1.Things.Contains(items[i - 1].Text[..^1]));

    // Perhaps yet, then a state (after "been", when that is given), then the end of the text or a period that ends the sentence.
    static bool IsStateToTheEnd(List<Item> items, int next, string been)
    {
        bool At(Func<Item, bool> holds) => next < items.Count && holds(items[next]);
        if (At(item => item.Is("yet"))) next++;
        if (been.Length > 0 && !At(item => item.Is(been)))
        {
            if (!At(item => item.Is("opened") || item.Is("closed") || item.Is("changed"))) return false;
        }
        else
        {
            if (been.Length > 0) next++;
            if (!At(item => item.Is(Ruleset1.States))) return false;
        }
        next++;
        return next == items.Count || items[next].IsMark(".") && EndsClause(items, next + 1);
    }

    static bool MayStandBeforeDo(Item item)
    {
        var word = Lower(item.Text);
        return item.Kind != ItemKind.Mark && !Ruleset1.NotBeforeDo.Contains(word) && !IsContraction(item)
            && Ruleset1.ListOf(word)?.Id is not ("N" or "U" or "P" or "K");
    }

    static Item[] Expand(Item item) => LowerFirst(item.Text) switch
    {
        "can't" => [item with { Text = item.Text[0] + "annot" }],
        "won't" => [item with { Text = item.Text[0] + "ill" }, new(ItemKind.Word, "not", Item.OneSpace)],
        _ => [item with { Text = item.Text[..^3] }, new(ItemKind.Word, "not", Item.OneSpace)]
    };

    // ---- T5

    static bool IsShare(List<Item> items, int i) =>
        i > 1 && items[i].IsMark("%") && items[i].Gap is Item.Joined or Item.OneSpace
        && Figure.Of(items[i - 1]) is { Grouped: false, WholeDigits: <= 3 }
        && (items[i - 2].Is(Ruleset1.BeforeShare) || items[i - 2].Is(Ruleset1.Change)
            || i > 2 && (items[i - 2].Is("by") || items[i - 2].Is("to")) && items[i - 3].Is(Ruleset1.Change))
        && IsClosed(items, i);

    // ---- T6

    static bool IsMinus(List<Item> items, int i)
    {
        if (!items[i].IsMark("−") || items[i].Gap != Item.OneSpace || !FigureFollows(items, i)) return false;
        if (i == 1 && items[0].Is("At")) return true;
        return i - SentenceStart(items, i) == 3 && items[i - 3].Is("The") && items[i - 2].Is(Ruleset1.SignedMeasures)
            && (items[i - 1].Is("is") || items[i - 1].Is("was"))
            && (IsClosed(items, i + 1) || items[i + 2].Is(Ruleset1.SignedUnits) && items[i + 2].Gap is Item.Joined or Item.OneSpace);
    }

    // ---- T8

    /// <summary>The place of the verb when the text has the form of T8, otherwise -1. A pair's word counts as written.</summary>
    static int VerbOfAmount(List<Item> items)
    {
        bool At(int i, Func<string, bool> holds) => i < items.Count && holds(items[i].Text);
        int verb;
        if (At(0, t => t == "The") && At(1, t => Ruleset1.AmountsAlone.Contains(t) || Ruleset1.MeasuresAfterThe.Contains(t))) verb = 2;
        else if (At(0, t => IsUpper(t[0]) && Ruleset1.AmountsAlone.Contains(LowerFirst(t)))) verb = 1;
        else return -1;
        if (!At(verb, Ruleset1.Change.Contains)) return -1;
        var next = verb + 1;
        if (At(next, t => t == "by")) next++;
        if (next >= items.Count || Figure.Of(items[next]) is null || !At(next + 1, t => t == "percent")) return -1;
        next += 2;
        if (At(next, t => t == "in")) next = next + 1 < items.Count ? next + 2 : -1;
        if (next < 0) return -1;
        if (At(next, t => t == ".")) next++;
        return next == items.Count ? verb : -1;
    }

    /// <summary>When T8 may be used between these two texts: the two places of the verb, and the two words.</summary>
    public (int From, int To, string[] Words)? VerbPair(List<Item> from, List<Item> to)
    {
        int a = VerbOfAmount(from), b = VerbOfAmount(to);
        if (a < 0 || b < 0) return null;
        string x = from[a].Text, y = to[b].Text;
        bool Are(string one, string two) => x == one && y == two || x == two && y == one;
        return rise && Are("rose", "increased") || fall && Are("fell", "decreased") ? (a, b, [x, y]) : null;
    }

    // ---- The caller's pairs

    bool PairsAreUsed(IReadOnlyList<Passage> originals, IReadOnlyList<Passage> rewordings)
    {
        if (usable.Count == 0) return false;
        var from = originals.Select(t => Phrase.LettersOf(t.Supplied)).ToList();
        var to = rewordings.Select(t => Phrase.LettersOf(t.Supplied)).ToList();
        if (usable.Any(p => from.Any(p.Second.IsHeldBy) || to.Any(p.First.IsHeldBy))) return false;
        var held = usable.Where(p => from.Any(p.First.IsHeldBy)).ToList();
        return !held.Any(p => held.Any(q => p != q
            && Phrase.HoldEachOther(p.First, q.First) != Phrase.HoldEachOther(p.Second, q.Second)));
    }

    // Marks the words of each phrase that stands free, so that they fulfil no condition of T3 to T6.
    List<Item> MarkUses(Passage text, bool isOriginal)
    {
        var items = text.Items.ToList();
        for (var i = 0; i < items.Count; i++)
            for (var p = 0; p < usable.Count; p++)
            {
                var words = (isOriginal ? usable[p].First : usable[p].Second).Words;
                if (!StandsFree(text, i, words)) continue;
                var use = new Use(p);
                for (var k = i; k < i + words.Length; k++) items[k] = items[k] with { Use = use };
                i += words.Length - 1;
                break;
            }
        return items;
    }

    static bool StandsFree(Passage text, int i, string[] words)
    {
        var items = text.Items;
        var end = i + words.Length;
        if (end > items.Count) return false;
        for (var k = 0; k < words.Length; k++)
        {
            var written = i + k == 0 ? LowerFirst(items[0].Text) : items[i + k].Text;
            if (written != words[k] || k > 0 && items[i + k].Gap != Item.OneSpace) return false;
        }
        var whiteFollows = end < items.Count ? !items[end].IsJoined : text.End.Length > 0;
        if (i == 0) return whiteFollows;
        return Ruleset1.Determiners.Contains(LowerFirst(items[i - 1].Text)) && items[i].Gap == Item.OneSpace
            && (EndsClause(items, end) || items[end].IsMark(".,;:?!") && EndsClause(items, end + 1));
    }

    static List<Item> JoinUses(List<Item> items)
    {
        var joined = new List<Item>(items.Count);
        foreach (var item in items)
            if (item.Use is not null && joined.Count > 0 && joined[^1].Use == item.Use)
                joined[^1] = joined[^1] with { Text = $"{joined[^1].Text} {item.Text}" };
            else joined.Add(item);
        return joined;
    }
}
