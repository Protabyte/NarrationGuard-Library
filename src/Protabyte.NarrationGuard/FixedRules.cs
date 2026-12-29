using static Protabyte.NarrationGuard.Characters;

namespace Protabyte.NarrationGuard;

/// <summary>One run of the fixed rules over a check or a set. Uses no network, file, clock, locale or random value.</summary>
internal static class FixedRules
{
    /// <summary>The codes of each sentence. A sentence without a code is accepted by the rules.</summary>
    public static IReadOnlyList<IReadOnlySet<RefusalReason>> Check(
        Configuration configuration, IReadOnlyList<(string Original, string Rewording)> sentences, bool isSet)
    {
        var codes = sentences.Select(_ => new HashSet<RefusalReason>()).ToList();
        var read = new List<(int Index, Passage From, Passage To)>();
        for (var i = 0; i < sentences.Count; i++)
            if (IsText(sentences[i].Original) && IsText(sentences[i].Rewording))
                read.Add((i, new(sentences[i].Original), new(sentences[i].Rewording)));
            else codes[i].Add(RefusalReason.InputInvalid);

        // Step 2 and 3. A sentence that fails NG-R002 counts for nothing here.
        List<Passage> originals = [.. read.Select(s => s.From)], rewordings = [.. read.Select(s => s.To)], all = [.. originals, .. rewordings];
        if (!isSet) all.ForEach(t => t.DropEnd());
        var isFixed = all.Any(t => t.Fixes(isSet));
        if (!isFixed)
        {
            all.ForEach(t => t.ReadWhiteSpace());
            // T7 is not used when one side holds both of its forms.
            bool HoldsBoth(List<Passage> side) => side.Any(t => t.HoldsBetweenLetters('\'')) && side.Any(t => t.HoldsBetweenLetters('’'));
            if (!HoldsBoth(originals) && !HoldsBoth(rewordings)) all.ForEach(t => t.ReadApostrophes());
        }
        all.ForEach(t => t.Cut());

        var differences = new Differences(configuration, isFixed, originals, rewordings);
        foreach (var (index, from, to) in read)
        {
            // T4 after "do": in a set this text ends as a sentence does unless it is the last, and so does the original before it.
            bool StandsAlone(Passage text) => !isSet
                || (index == sentences.Count - 1 || EndsSentence(text.Supplied)) && (index == 0 || EndsSentence(sentences[index - 1].Original));
            from.Replace(differences.Read(from, true, StandsAlone(from)));
            to.Replace(differences.Read(to, false, StandsAlone(to)));

            if (CodePoints(to.Supplied) > CodePoints(from.Supplied) * 3 / 2 + 40) codes[index].Add(RefusalReason.TooLong);
            var verbs = differences.VerbPair(from.Items, to.Items);
            if (!AreSame(from, to, verbs is { } v ? (v.From, v.To) : null))
                codes[index].UnionWith(Reasons.Of(from.Items, to.Items, verbs?.Words));
            Screens.Add(from, to, codes[index]);
        }
        return codes;
    }

    /// <summary>NG-R002.</summary>
    static bool IsText(string text)
    {
        for (var i = 0; i < text.Length; i++)
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) i++;
            else if (char.IsSurrogate(text[i])) return false;
        return !text.All(IsWhite) && CodePoints(text) <= Ruleset1.MaximumCodePoints;
    }

    static int CodePoints(string text) => text.Length - text.Count(char.IsLowSurrogate);

    static bool EndsSentence(string text) => text.Length > 0 && text[^1] is '.' or '?' or '!';

    /// <summary>NG-R037: the same items at every position with the same gaps, and the same white space at the end.</summary>
    static bool AreSame(Passage from, Passage to, (int From, int To)? verbs)
    {
        if (from.Items.Count != to.Items.Count || from.End != to.End) return false;
        for (var i = 0; i < from.Items.Count; i++)
        {
            Item a = from.Items[i], b = to.Items[i];
            if (a.Kind != b.Kind || a.Gap != b.Gap) return false;
            var same = verbs == (i, i) || (a.Use, b.Use) switch
            {
                (null, null) => a.Text == b.Text,
                ({ } x, { } y) => x.Pair == y.Pair && IsUpper(a.Text[0]) == IsUpper(b.Text[0]),
                _ => false
            };
            if (!same) return false;
        }
        return true;
    }
}
