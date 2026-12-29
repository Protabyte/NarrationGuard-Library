using static Protabyte.NarrationGuard.Characters;

namespace Protabyte.NarrationGuard;

/// <summary>
/// The strings of NG-R004 and NG-R005 that are no addresses. They are looked for in both texts after step 2, from
/// left to right. A code is given when the rewording holds any one of them more often than the original does.
/// </summary>
internal static class Screens
{
    public static void Add(Passage original, Passage rewording, ISet<RefusalReason> codes)
    {
        if (HoldsMore(Markup)) codes.Add(RefusalReason.LinkOrMarkup);
        if (HoldsMore(CardNumbers) || HoldsMore(GroupedNumbers) || HoldsMore(Keys)) codes.Add(RefusalReason.SensitiveText);

        bool HoldsMore(Func<Passage, IEnumerable<string>> find)
        {
            var before = find(original).CountBy(s => s).ToDictionary(StringComparer.Ordinal);
            return find(rewording).CountBy(s => s).Any(s => s.Value > before.GetValueOrDefault(s.Key));
        }
    }

    // Outside addresses.
    static IEnumerable<string> Markup(Passage passage)
    {
        var text = passage.Text;
        for (var i = 0; i < text.Length;)
        {
            var length = passage.InAddress(i) ? 0 : MarkupAt(passage, i);
            if (length > 0) yield return text.Substring(i, length);
            i += Math.Max(length, 1);
        }
    }

    static int MarkupAt(Passage passage, int at)
    {
        var text = passage.Text;
        char After(int i) => i < text.Length && !passage.InAddress(i) ? text[i] : ' ';
        switch (text[at])
        {
            case '`': return 1;
            case '<': return at + 1 < text.Length && (passage.InAddress(at + 1) || IsLetter(text[at + 1]) || "/!?".Contains(text[at + 1])) ? 1 : 0;
            case ']': return After(at + 1) == '(' ? 2 : 0;
            case '*' or '_': return After(at + 1) == text[at] ? 2 : 0;
            case '&':
                var numbered = After(at + 1) == '#';
                var start = numbered ? at + 2 : at + 1;
                var end = start;
                while (numbered ? IsLetterOrDigit(After(end)) : IsLetter(After(end))) end++;
                return end > start && After(end) == ';' ? end + 1 - at : 0;
            default: return 0;
        }
    }

    // 13 to 19 digits with at most one white-space character or hyphen between two of them, and no further digit joined so.
    static IEnumerable<string> CardNumbers(Passage passage)
    {
        var text = passage.Text;
        for (var i = 0; i < text.Length; i++)
        {
            if (!IsDigit(text[i])) continue;
            int start = i, digits = 1;
            while (true)
            {
                var next = i + 1 < text.Length && (IsWhite(text[i + 1]) || text[i + 1] == '-') ? i + 2 : i + 1;
                if (next >= text.Length || !IsDigit(text[next])) break;
                (i, digits) = (next, digits + 1);
            }
            if (digits is >= 13 and <= 19) yield return text[start..(i + 1)];
        }
    }

    // Three digits, two and four with hyphens between them, and no letter, digit or hyphen directly before or after.
    static IEnumerable<string> GroupedNumbers(Passage passage)
    {
        var text = passage.Text;
        const string shape = "000-00-0000";
        bool Joins(int i) => i >= 0 && i < text.Length && (IsLetterOrDigit(text[i]) || text[i] == '-');
        for (var i = 0; i + shape.Length <= text.Length; i++)
            if (!Joins(i - 1) && !Joins(i + shape.Length)
                && shape.Select((c, k) => c == '-' ? text[i + k] == '-' : IsDigit(text[i + k])).All(fits => fits))
                yield return text.Substring(i, shape.Length);
    }

    // sk, pk, api, key or token with no letter or digit before it, - or _, then at least eight letters, digits, - or _.
    static IEnumerable<string> Keys(Passage passage)
    {
        var text = passage.Text;
        for (var i = 0; i < text.Length; i++)
        {
            if (i > 0 && IsLetterOrDigit(text[i - 1])) continue;
            var name = new[] { "sk", "pk", "api", "key", "token" }.FirstOrDefault(n => StandsAt(text, i, n));
            if (name is null) continue;
            var start = i + name.Length;
            var end = start;
            while (end < text.Length && (IsLetterOrDigit(text[end]) || text[end] is '-' or '_')) end++;
            if (end - start < 9 || text[start] is not ('-' or '_')) continue;
            yield return text[i..end];
            i = end - 1;
        }
    }
}
