using System.Security.Cryptography;
using System.Text;
using static Protabyte.NarrationGuard.Characters;

namespace Protabyte.NarrationGuard;

/// <summary>The caller's pairs and evaluator, read once and checked by NG-R035.</summary>
internal sealed class Configuration
{
    public bool IsValid { get; }
    public string RulesetId { get; }
    public IReadOnlyList<Pair> Pairs { get; } = [];
    public ISemanticEvaluator? Evaluator { get; }
    public TimeSpan EvaluatorTimeout { get; }
    public string? EvaluatorId { get; }
    public EvaluatorKind EvaluatorKind { get; }
    public RunKind RunKind { get; }

    public Configuration(NarrationGuardOptions options)
    {
        ArgumentNullException.ThrowIfNull(options.Replacements);
        var replacements = options.Replacements.ToArray();
        foreach (var replacement in replacements)
        {
            ArgumentNullException.ThrowIfNull(replacement, nameof(options.Replacements));
            ArgumentNullException.ThrowIfNull(replacement.InOriginal);
            ArgumentNullException.ThrowIfNull(replacement.InRewording);
        }
        Evaluator = options.Evaluator;
        EvaluatorTimeout = options.EvaluatorTimeout;
        if (Evaluator is not null) (EvaluatorId, EvaluatorKind, RunKind) = (Evaluator.EvaluatorId, Evaluator.Kind, Evaluator.RunKind);

        IsValid = PairsAreValid(replacements) && EvaluatorIsValid();
        if (IsValid) Pairs = [.. replacements.Select(r => new Pair(new(r.InOriginal), new(r.InRewording)))];
        RulesetId = !IsValid ? Ruleset1.Id + "+invalid"
            : replacements.Length == 0 ? Ruleset1.Id
            : $"{Ruleset1.Id}+{Digest(replacements)}";
    }

    bool EvaluatorIsValid() => Evaluator is null
        || !string.IsNullOrEmpty(EvaluatorId) && Enum.IsDefined(EvaluatorKind) && Enum.IsDefined(RunKind)
        && EvaluatorTimeout > TimeSpan.Zero && EvaluatorTimeout <= Ruleset1.MaximumEvaluatorTime;

    static bool PairsAreValid(Replacement[] replacements)
    {
        if (replacements.Length > Ruleset1.MaximumPairs) return false;
        var words = new HashSet<string>(StringComparer.Ordinal);
        foreach (var phrase in replacements.SelectMany(r => new[] { r.InOriginal, r.InRewording }))
        {
            var own = phrase.Split(' ');
            if (own.Length > Ruleset1.MaximumPhraseWords) return false;
            foreach (var word in own)
                if (!IsPlainWord(word) || Parts(word).Any(IsListed) || !words.Add(word)) return false;
        }
        return !words.Any(w => Ruleset1.NegatingPrefixes.Any(p => words.Contains(p + w)));
    }

    // Lower-case letters, and hyphens between two letters. No such word can be anything but normalization form C.
    static bool IsPlainWord(string word) => word.Length > 0
        && word.Split('-').All(part => part.Length > 0 && part.All(c => IsLetter(c) && !IsUpper(c)));

    static bool IsListed(string word) => Ruleset1.AllListedInLowerCase.Contains(word) || Ruleset1.NotInAPair.Contains(word);

    /// <summary>A word, and each part of it that a hyphen separates from the rest.</summary>
    public static IEnumerable<string> Parts(string word) => word.Contains('-') ? word.Split('-').Prepend(word) : [word];

    // NG-R042. The words hold no character outside the basic plane, so ordinal order is code point order.
    static string Digest(Replacement[] replacements) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Concat(replacements.Select(r => $"{r.InOriginal}\t{r.InRewording}\n").Order(StringComparer.Ordinal)))));
}

internal sealed record Pair(Phrase First, Phrase Second);

/// <summary>A phrase of a caller's pair, and how to find out whether a text holds it.</summary>
internal sealed class Phrase(string text)
{
    static readonly string[] endings = ["ies", "es", "s", "y"];
    readonly string letters = LettersOf(text);
    readonly string[] stems = [.. text.Split(' ').SelectMany(Configuration.Parts).Select(StemOf)];

    public string[] Words { get; } = text.Split(' ');

    /// <summary>Whether a text holds any word of this phrase, or any part of one.</summary>
    public bool IsHeldBy(string lettersOfText) => stems.Any(s => lettersOfText.Contains(s, StringComparison.Ordinal));

    public static bool HoldEachOther(Phrase a, Phrase b) => a.IsHeldBy(b.letters) || b.IsHeldBy(a.letters);

    /// <summary>What is left of a text: its letters in lower case, after normalization form KC.</summary>
    public static string LettersOf(string text) =>
        Lower(string.Concat(Normalize(text, NormalizationForm.FormKC).Where(IsLetter)));

    static string StemOf(string word)
    {
        var letters = LettersOf(word);
        var ending = endings.FirstOrDefault(e => letters.EndsWith(e, StringComparison.Ordinal));
        return ending is null ? letters : letters[..^ending.Length];
    }
}
