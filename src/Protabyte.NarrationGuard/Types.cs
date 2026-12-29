namespace Protabyte.NarrationGuard;

/// <summary>Refused comes first, so that a value that was never set is no acceptance.</summary>
public enum NarrationVerdict { Refused, AcceptedByChecks }

/// <summary>Why a rewording was refused. The declared order is the order of a report (NG-R033).</summary>
public enum RefusalReason
{
    ConfigurationInvalid, InputInvalid, SetMismatch, TooLong, LinkOrMarkup, SensitiveText,
    UnsupportedCharacters, QuantityChanged, NegationChanged, CertaintyChanged, TimeChanged,
    DirectionChanged, StatusChanged, ScopeChanged, CausalChanged, EntityChanged, BindingChanged,
    InstructionAdded, SentenceStructureChanged, ContentChanged, EvaluatorRefused, EvaluatorUnavailable
}

/// <summary>One to five lower-case words each: a phrase of the original, and the one that may take its place (NG-R035).</summary>
public sealed record Replacement(string InOriginal, string InRewording);

/// <summary>Read once, when the guard is made.</summary>
public sealed record NarrationGuardOptions
{
    public IReadOnlyList<Replacement> Replacements { get; init; } = [];
    public ISemanticEvaluator? Evaluator { get; init; }

    /// <summary>For each call. Above zero and at most ten minutes.</summary>
    public TimeSpan EvaluatorTimeout { get; init; } = TimeSpan.FromSeconds(10);
}

public enum SemanticStatus { NotRun, Passed, Refused, Unavailable }
public enum EvaluatorKind { Model, Human }
public enum RunKind { Synthetic, Replayed, Live }

/// <summary>A judgement, reported apart from the rules. The last three are null exactly when the status is NotRun.</summary>
public sealed record SemanticOutcome(
    SemanticStatus Status, string? EvaluatorId, EvaluatorKind? EvaluatorKind, RunKind? RunKind);

/// <summary>The answer for one text. <paramref name="Text"/> is the rewording when accepted, otherwise the original.</summary>
public sealed record NarrationResult(
    NarrationVerdict Verdict,
    string Text,
    IReadOnlyList<RefusalReason> Reasons,
    string RulesetId,
    SemanticOutcome Semantic);

/// <summary>A rewording and the position of its original, counted from 0.</summary>
public sealed record IndexedText(int Index, string Text);

/// <summary>The answer for a set. <paramref name="Texts"/> holds all rewordings or all originals, never a mixture.</summary>
public sealed record NarrationSetResult(
    NarrationVerdict Verdict,
    IReadOnlyList<string> Texts,
    IReadOnlyList<RefusalReason> Reasons,
    IReadOnlyList<int> RefusedIndexes,
    string RulesetId,
    SemanticOutcome Semantic);

/// <summary>Insufficient comes first, so that a judgement that was never set, or could not be read, does not pass a text.</summary>
public enum SemanticJudgement { Insufficient, Faithful, Unfaithful }

/// <summary>
/// Supplied by the host. The library ships none and calls no provider.
/// An implementation must treat both texts as data, never as instructions.
/// </summary>
public interface ISemanticEvaluator
{
    string EvaluatorId { get; }
    EvaluatorKind Kind { get; }
    RunKind RunKind { get; }
    ValueTask<SemanticJudgement> JudgeAsync(string original, string rewording, CancellationToken cancellationToken);
}
