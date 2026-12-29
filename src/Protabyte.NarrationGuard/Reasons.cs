using static Protabyte.NarrationGuard.Characters;

namespace Protabyte.NarrationGuard;

/// <summary>Which reasons a refusal gives (section 6). Nothing here can accept a rewording.</summary>
internal static class Reasons
{
    enum Class { Unsupported, Address, Quantity, Calendar, Listed, Instruction, Name, Mark, Other, VerbOfAmount }

    /// <summary>What two items must share to be matched. A pair's item is known by the number of its pair.</summary>
    readonly record struct Key(Class Class, string Text, int Pair = -1);

    readonly record struct Classed(Key Key, RefusalReason WhenAdded, RefusalReason WhenMissing);

    /// <summary>NG-R038, for two lists of items that are not the same, or two texts that end in different white space.</summary>
    public static HashSet<RefusalReason> Of(List<Item> from, List<Item> to, string[]? verbPair)
    {
        var (missingFrom, addedTo) = (Classify(from, to, verbPair), Classify(to, from, verbPair));
        var missing = Unmatched(missingFrom, addedTo);
        var added = Unmatched(addedTo, missingFrom);
        var codes = new HashSet<RefusalReason>();

        foreach (var i in missing) codes.Add(missingFrom[i].WhenMissing);
        foreach (var i in added)
            if (to[i].Kind == ItemKind.Address)
            {
                if (to[i].Text.Contains('@')) codes.Add(RefusalReason.SensitiveText);
                if (IsLink(to[i].Text)) codes.Add(RefusalReason.LinkOrMarkup);
            }
            else codes.Add(addedTo[i].WhenAdded);

        if (DifferByAPrefix(WordsOf(from, missing), WordsOf(to, added))) codes.Add(RefusalReason.NegationChanged);
        if (LongestCommonOrder(missingFrom, addedTo) < from.Count - missing.Count) codes.Add(RefusalReason.BindingChanged);
        if (codes.Count == 0) codes.Add(RefusalReason.ContentChanged);
        return codes;
    }

    /// <summary>NG-R004: whether an address is a link.</summary>
    static bool IsLink(string address) => !address.Contains('@') || address.Contains("://", StringComparison.Ordinal)
        || Enumerable.Range(0, address.Length).Any(i => StandsAt(address, i, "www.") || StandsAt(address, i, "mailto:"));

    // ---- Classes

    static Classed[] Classify(List<Item> items, List<Item> other, string[]? verbPair)
    {
        bool[] opening = OpeningWords(items), openingInOther = OpeningWords(other);
        var elsewhere = items.Where((_, i) => !opening[i]).Concat(other.Where((_, i) => !openingInOther[i]))
            .Where(item => item.Kind == ItemKind.Word).Select(item => item.Text).ToHashSet(StringComparer.Ordinal);
        return [.. items.Select((item, i) => Classify(items, i, IsCapitalized(item, opening[i], elsewhere), verbPair))];
    }

    // The first word of the text, and the first word after each sentence end.
    static bool[] OpeningWords(List<Item> items)
    {
        var opening = new bool[items.Count];
        var expected = true;
        for (var i = 0; i < items.Count; i++)
            if (items[i].Kind == ItemKind.Word) (opening[i], expected) = (expected, false);
            else if (Differences.IsSentenceEnd(items, i, out _)) expected = true;
        return opening;
    }

    static bool IsCapitalized(Item item, bool opening, HashSet<string> elsewhere)
    {
        var text = item.Text;
        if (item.Kind != ItemKind.Word || !text.Any(IsUpper) || text == "I" || text.StartsWith("I'", StringComparison.Ordinal)) return false;
        return !opening || text.Skip(1).Any(IsUpper) || elsewhere.Contains(text);
    }

    // The first row of the table that fits decides.
    static Classed Classify(List<Item> items, int i, bool capitalized, string[]? verbPair)
    {
        static Classed Always(Class c, string text, RefusalReason code) => new(new(c, text), code, code);

        var item = items[i];
        var text = item.Text;
        switch (item.Kind)
        {
            case ItemKind.Unsupported: return Always(Class.Unsupported, text, RefusalReason.UnsupportedCharacters);
            case ItemKind.Address: return Always(Class.Address, text, RefusalReason.ContentChanged);   // an added one: see Of
            case ItemKind.Mark:
                return Ruleset1.QuantityMarks.Contains(text[0]) || Ruleset1.QuantityMarksBeforeAFigure.Contains(text[0]) && AmountFollows(items, i)
                    ? Always(Class.Quantity, text, RefusalReason.QuantityChanged)
                    : Always(Class.Mark, text, RefusalReason.SentenceStructureChanged);
        }
        if (item.Use is not null) return new(new(Class.Other, "", item.Use.Pair), RefusalReason.ContentChanged, RefusalReason.ContentChanged);
        if (verbPair is not null && verbPair.Contains(text)) return Always(Class.VerbOfAmount, "", RefusalReason.DirectionChanged);

        var lower = Lower(text);
        var matched = capitalized ? text : lower;
        // Looked up in lower case only when it is no capitalized word, or when all its letters are upper case.
        var listed = !capitalized || text.Where(IsLetter).All(IsUpper) ? Ruleset1.ListOf(lower) : null;
        if (text.Any(IsDigit) || Ruleset1.ListOf(text)?.Id == "Q2" || listed?.Id is "Q1" or "Q3") return Always(Class.Quantity, matched, RefusalReason.QuantityChanged);
        if (capitalized && Ruleset1.ListOf(text)?.Id == "C") return Always(Class.Calendar, matched, RefusalReason.TimeChanged);
        if (Differences.IsContraction(item)) return Always(Class.Listed, matched, RefusalReason.NegationChanged);
        if (listed?.Id is "N" or "U" or "T" or "D" or "S" or "P" or "K") return Always(Class.Listed, matched, listed.Code);
        if (listed?.Id == "I") return new(new(Class.Instruction, matched), RefusalReason.InstructionAdded, RefusalReason.ContentChanged);
        return capitalized ? Always(Class.Name, matched, RefusalReason.EntityChanged) : Always(Class.Other, matched, RefusalReason.ContentChanged);
    }

    // A figure directly after this mark, or a currency symbol with a figure directly after it.
    static bool AmountFollows(List<Item> items, int i) => Differences.FigureFollows(items, i)
        || i + 1 < items.Count && items[i + 1].IsJoined && items[i + 1].IsMark(Ruleset1.CurrencySymbols) && Differences.FigureFollows(items, i + 1);

    // ---- Matching

    // The items of one list that find no equal item in the other, each of which may be taken once.
    static List<int> Unmatched(Classed[] list, Classed[] other)
    {
        var left = new Dictionary<Key, int>();
        foreach (var item in other) left[item.Key] = left.GetValueOrDefault(item.Key) + 1;
        var unmatched = new List<int>();
        for (var i = 0; i < list.Length; i++)
            if (left.GetValueOrDefault(list[i].Key) is var count and > 0) left[list[i].Key] = count - 1;
            else unmatched.Add(i);
        return unmatched;
    }

    static HashSet<string> WordsOf(List<Item> items, List<int> unmatched) => unmatched
        .Where(i => items[i].Kind == ItemKind.Word).SelectMany(i => Lower(items[i].Text).Split(' ')).ToHashSet(StringComparer.Ordinal);

    static bool DifferByAPrefix(HashSet<string> a, HashSet<string> b) => Ruleset1.NegatingPrefixes.Any(prefix =>
        a.Any(word => b.Contains(prefix + word)) || b.Any(word => a.Contains(prefix + word)));

    /// <summary>The length of the longest common subsequence. Time grows with the product of the lengths, memory with one.</summary>
    static int LongestCommonOrder(Classed[] from, Classed[] to)
    {
        var numbers = new Dictionary<Key, int>();
        int Number(Classed item) => numbers.TryGetValue(item.Key, out var n) ? n : numbers[item.Key] = numbers.Count;
        int[] a = [.. from.Select(Number)], b = [.. to.Select(Number)];
        var best = new int[b.Length + 1];
        foreach (var item in a)
        {
            var diagonal = 0;
            for (var j = 0; j < b.Length; j++)
            {
                var above = best[j + 1];
                best[j + 1] = item == b[j] ? diagonal + 1 : Math.Max(above, best[j]);
                diagonal = above;
            }
        }
        return best[^1];
    }
}
