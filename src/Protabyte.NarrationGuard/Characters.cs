using System.Text;

namespace Protabyte.NarrationGuard;

/// <summary>The characters of section 4. Fixed here, so that no locale or library version can change them.</summary>
internal static class Characters
{
    public static bool IsWhite(char c) => c is '\t' or '\n' or '\r' or ' ' or '\u00A0' or '\u2009' or '\u202F';

    public static bool IsDigit(char c) => c is >= '0' and <= '9';

    public static bool IsLetter(char c) =>
        c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '\u00C0' and <= '\u017F' and not '×' and not '÷';

    public static bool IsLetterOrDigit(char c) => IsLetter(c) || IsDigit(c);

    public static bool IsSupported(char c) =>
        IsWhite(c) || c is >= '!' and <= '~' or >= '\u00A1' and <= '\u017F' and not '\u00AD' || "‘’“”–—…−≤≥≠≈€".Contains(c);

    /// <summary>The simple case pairs within these letters. ß İ ı ĸ ŉ ſ have none and stay as they are.</summary>
    public static char Lower(char c) => c switch
    {
        >= 'A' and <= 'Z' => (char)(c + 32),
        >= '\u00C0' and <= '\u00DE' and not '×' => (char)(c + 32),
        '\u0130' => c,
        '\u0178' => '\u00FF',
        >= '\u0100' and <= '\u0137' or >= '\u014A' and <= '\u0177' => (char)(c | 1),
        >= '\u0139' and <= '\u0148' or >= '\u0179' and <= '\u017E' => (char)(c + (c & 1)),
        _ => c
    };

    public static bool IsUpper(char c) => Lower(c) != c;

    public static string Lower(string text) => string.Create(text.Length, text, (span, t) =>
    {
        for (var i = 0; i < span.Length; i++) span[i] = Lower(t[i]);
    });

    /// <summary>
    /// Unicode normalization of a valid text. .NET's Normalize throws for the valid code point U+FFFE, so the parts
    /// between are normalized. No character joins with another across it.
    /// </summary>
    public static string Normalize(string text, NormalizationForm form) =>
        string.Join('\uFFFE', text.Split('\uFFFE').Select(part => part.Normalize(form)));

    /// <summary>The word with its first letter in lower case, for the words whose first letter may be upper case.</summary>
    public static string LowerFirst(string word) => IsUpper(word[0]) ? Lower(word[0]) + word[1..] : word;

    /// <summary>Whether <paramref name="lower"/>, a text in lower case, stands at this place in upper or lower case.</summary>
    public static bool StandsAt(string text, int at, string lower)
    {
        if (at + lower.Length > text.Length) return false;
        for (var i = 0; i < lower.Length; i++)
            if (Lower(text[at + i]) != lower[i]) return false;
        return true;
    }
}
