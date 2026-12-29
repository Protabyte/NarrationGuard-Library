using System.Text;
using static Protabyte.NarrationGuard.Characters;

namespace Protabyte.NarrationGuard;

internal enum ItemKind { Address, Unsupported, Word, Mark }

/// <summary>
/// One item of a text (section 4, step 3). The gap is the white space before it, <see cref="Joined"/> when there
/// is none, or <see cref="Start"/> and the white space for the first item of a text.
/// </summary>
internal sealed record Item(ItemKind Kind, string Text, string Gap)
{
    public const string Joined = "", OneSpace = " ", Start = "^";

    /// <summary>Set while the item is a word of a caller's phrase that is used here, and on the item that replaces it.</summary>
    public Use? Use { get; init; }

    public bool IsJoined => Gap == Joined;

    /// <summary>Whether this is the word or mark, for a condition. A word of a caller's pair fulfils none.</summary>
    public bool Is(string text) => Use is null && Text == text;
    public bool Is(HashSet<string> words) => Use is null && words.Contains(Text);

    public bool IsMark(string anyOf) => Kind == ItemKind.Mark && anyOf.Contains(Text[0]);
}

/// <summary>One place where the caller's pair with this number is used.</summary>
internal sealed class Use(int pair)
{
    public int Pair => pair;
}

/// <summary>A word made of digits, with at most one period and with or without commas between groups.</summary>
internal readonly record struct Figure(bool Grouped, int WholeDigits)
{
    public static Figure? Of(Item item)
    {
        if (item.Kind != ItemKind.Word) return null;
        var text = item.Text;
        var period = text.IndexOf('.');
        var whole = period < 0 ? text : text[..period];
        if (period >= 0 && (period == text.Length - 1 || !text[(period + 1)..].All(IsDigit))) return null;
        if (whole.All(IsDigit)) return new(false, whole.Length);
        var groups = whole.Split(',');
        return groups.All(g => g.Length > 0 && g.All(IsDigit)) && groups[0].Length <= 3 && groups[0][0] != '0'
            && groups.Skip(1).All(g => g.Length == 3)
            ? new(true, groups.Sum(g => g.Length))
            : null;
    }
}

/// <summary>One text while it is read. <see cref="Text"/> is the text as step 2 leaves it.</summary>
internal sealed class Passage
{
    public string Supplied { get; }
    public string Text { get; private set; }
    public List<Item> Items { get; private set; } = [];

    /// <summary>The white space that step 2 leaves at the end.</summary>
    public string End { get; private set; } = "";

    // For each character of Text, whether it belongs to an address. Two addresses never touch.
    bool[] inAddress;

    public bool InAddress(int at) => inAddress[at];

    /// <summary>Step 1, then the first part of step 2: normalization and line ends, outside addresses.</summary>
    public Passage(string supplied)
    {
        Supplied = supplied;
        var text = new StringBuilder(supplied.Length);
        var marks = new List<bool>(supplied.Length);
        void Take(string part, bool address)
        {
            text.Append(part);
            for (var i = 0; i < part.Length; i++) marks.Add(address);
        }
        void TakeOther(int from, int to) =>
            Take(Normalize(supplied[from..to], NormalizationForm.FormC).Replace("\r\n", "\n", StringComparison.Ordinal), false);

        var done = 0;
        for (var i = 0; i < supplied.Length;)
        {
            if (IsWhite(supplied[i])) { i++; continue; }
            var end = i;
            while (end < supplied.Length && !IsWhite(supplied[end])) end++;
            if (HoldsAddress(supplied, i, end))
            {
                int first = i, last = end - 1;
                while (!IsLetterOrDigit(supplied[first]) && supplied[first] != '@') first++;
                while (!IsLetterOrDigit(supplied[last]) && supplied[last] != '/') last--;
                TakeOther(done, first);
                Take(supplied[first..(last + 1)], true);
                done = last + 1;
            }
            i = end;
        }
        TakeOther(done, supplied.Length);
        Text = text.ToString();
        inAddress = [.. marks];
    }

    // Whether text[start..end], a longest run without white space, holds an address.
    static bool HoldsAddress(string text, int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            bool LetterOrDigitAt(int at) => at < end && IsLetterOrDigit(text[at]);
            var afterLetterOrDigit = i > start && IsLetterOrDigit(text[i - 1]);
            if (text[i] == '@' && LetterOrDigitAt(i + 1)) return true;
            if (text[i] == ':' && afterLetterOrDigit && StandsAt(text, i, "://")) return true;
            if (!afterLetterOrDigit && (StandsAt(text, i, "www.") && LetterOrDigitAt(i + 4)
                                        || StandsAt(text, i, "mailto:") && LetterOrDigitAt(i + 7))) return true;
            if (text[i] == '.' && i + 2 < end && IsLetter(text[i + 1]) && IsLetter(text[i + 2])
                && !(i > start && text[i - 1] == '.')) return true;
        }
        return false;
    }

    /// <summary>In a check: drops the white space at the end when it is one character, or two after a sentence.</summary>
    public void DropEnd()
    {
        var start = Text.Length;
        while (start > 0 && IsWhite(Text[start - 1])) start--;
        var length = Text.Length - start;
        if (length != 1 && !(length == 2 && FollowsSentence(start))) return;
        Text = Text[..start];
        inAddress = inAddress[..start];
    }

    bool FollowsSentence(int at)
    {
        var i = at - 1;
        while (i >= 0 && Ruleset1.ClosingMarks.Contains(Text[i])) i--;
        return i >= 0 && Ruleset1.SentenceEnds.Contains(Text[i]);
    }

    /// <summary>Whether this text fixes the check or set that it belongs to.</summary>
    public bool Fixes(bool inSet)
    {
        for (var i = 0; i < Text.Length; i++)
        {
            var c = Text[i];
            if (inAddress[i] || Ruleset1.FixingMarks.Contains(c) || Ruleset1.LayoutCharacters.Contains(c)) return true;
            if (c == '&' && IsReference(i)) return true;
            if (c is '\'' or '’' && !(i > 0 && IsLetterOrDigit(Text[i - 1]))) return true;
            if (inSet && IsWhite(c) && (i == 0 || i == Text.Length - 1 || IsWhite(Text[i + 1]))) return true;
        }
        return false;
    }

    // A character reference such as &quot; or &#34; begins here, with or without its semicolon.
    bool IsReference(int at)
    {
        var end = at + 1;
        while (end < Text.Length && (IsLetterOrDigit(Text[end]) || Text[end] == '#')) end++;
        return end > at + 1 && end < Text.Length && Text[end] == ';'
            || new[] { "#", "quot", "apos", "amp", "lt", "gt" }.Any(name => StandsAt(Text, at + 1, name));
    }

    /// <summary>Reads the white space of a text that is not fixed. Such a text holds no address.</summary>
    public void ReadWhiteSpace()
    {
        var text = new StringBuilder(Text.Length);
        for (var i = 0; i < Text.Length;)
        {
            if (!IsWhite(Text[i])) { text.Append(Text[i++]); continue; }
            var end = i;
            while (end < Text.Length && IsWhite(Text[end])) end++;
            var run = Text[i..end];
            var betweenDigits = i > 0 && end < Text.Length && IsDigit(Text[i - 1]) && IsDigit(Text[end]);
            text.Append(
                betweenDigits ? run
                : run.Length == 1 ? i == 0 ? "" : Item.OneSpace
                : run.Length == 2 && FollowsSentence(i) ? Item.OneSpace
                : run);
            i = end;
        }
        Text = text.ToString();
        inAddress = new bool[Text.Length];
    }

    /// <summary>Whether this mark stands directly between two letters, outside addresses.</summary>
    public bool HoldsBetweenLetters(char mark) => Enumerable.Range(0, Text.Length).Any(i => Text[i] == mark && BetweenLetters(i));

    bool BetweenLetters(int at) =>
        !inAddress[at] && at > 0 && at + 1 < Text.Length && IsLetter(Text[at - 1]) && IsLetter(Text[at + 1]);

    /// <summary>T7: reads ’ as ' between two letters.</summary>
    public void ReadApostrophes() =>
        Text = string.Concat(Text.Select((c, i) => c == '’' && BetweenLetters(i) ? '\'' : c));

    /// <summary>Step 3: cuts the text into items.</summary>
    public void Cut()
    {
        for (var i = 0; ;)
        {
            var start = i;
            while (i < Text.Length && IsWhite(Text[i])) i++;
            var white = Text[start..i];
            if (i == Text.Length) { End = white; return; }
            var gap = Items.Count == 0 ? Item.Start + white : white;
            var (kind, end) = ItemAt(i, gap);
            Items.Add(new(kind, Text[i..end], gap));
            i = end;
        }
    }

    (ItemKind, int End) ItemAt(int at, string gap)
    {
        var end = at + 1;
        if (inAddress[at])
        {
            while (end < Text.Length && inAddress[end]) end++;
            return (ItemKind.Address, end);
        }
        bool Outside(int i) => i < Text.Length && !inAddress[i];
        if (!IsSupported(Text[at]))
        {
            while (Outside(end) && !IsSupported(Text[end])) end++;
            return (ItemKind.Unsupported, end);
        }
        var periodBegins = Text[at] == '.' && Outside(end) && IsDigit(Text[end]) && (gap != Item.Joined
            || Items[^1].IsMark(Ruleset1.OpeningMarks + Ruleset1.Dashes + "−" + Ruleset1.CurrencySymbols));
        if (!IsLetterOrDigit(Text[at]) && !periodBegins) return (ItemKind.Mark, end);
        for (; Outside(end); end++)
        {
            char c = Text[end], before = Text[end - 1], after = Outside(end + 1) ? Text[end + 1] : ' ';
            var belongs = IsLetterOrDigit(c)
                || c is '\'' or '-' && IsLetterOrDigit(before) && IsLetterOrDigit(after)
                || c is ',' or '.' && IsDigit(before) && IsDigit(after);
            if (!belongs) break;
        }
        return (ItemKind.Word, end);
    }

    /// <summary>Step 4 puts its reading in the place of the items.</summary>
    public void Replace(List<Item> items) => Items = items;
}
