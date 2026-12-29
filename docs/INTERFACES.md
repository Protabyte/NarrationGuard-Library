# Public interface proposal

**Contract version 0.2-draft. Types and signatures. The C# core in [../src/Protabyte.NarrationGuard](../src/Protabyte.NarrationGuard) has exactly these. No package.** C# only. Names follow [SPECIFICATION.md](SPECIFICATION.md).

```csharp
namespace Protabyte.NarrationGuard;

public enum NarrationVerdict { Refused, AcceptedByChecks }          // wire: refused, accepted-by-checks. Never set is no acceptance

public enum RefusalReason                                           // declared order is report order (NG-R033)
{
    ConfigurationInvalid, InputInvalid, SetMismatch, TooLong, LinkOrMarkup, SensitiveText,
    UnsupportedCharacters, QuantityChanged, NegationChanged, CertaintyChanged, TimeChanged,
    DirectionChanged, StatusChanged, ScopeChanged, CausalChanged, EntityChanged, BindingChanged,
    InstructionAdded, SentenceStructureChanged, ContentChanged, EvaluatorRefused, EvaluatorUnavailable
}

/// Of one to five lower-case words each: a phrase of the original, and the one that may take its place (NG-R035).
public sealed record Replacement(string InOriginal, string InRewording);

public sealed record NarrationGuardOptions
{
    public IReadOnlyList<Replacement> Replacements { get; init; } = [];
    public ISemanticEvaluator? Evaluator { get; init; }
    public TimeSpan EvaluatorTimeout { get; init; } = TimeSpan.FromSeconds(10);
}

public enum SemanticStatus { NotRun, Passed, Refused, Unavailable }
public enum EvaluatorKind { Model, Human }                          // never "deterministic"
public enum RunKind { Synthetic, Replayed, Live }

/// EvaluatorId, EvaluatorKind and RunKind are null exactly when Status is NotRun.
public sealed record SemanticOutcome(
    SemanticStatus Status, string? EvaluatorId, EvaluatorKind? EvaluatorKind, RunKind? RunKind);

public sealed record NarrationResult(
    NarrationVerdict Verdict,
    string Text,                                                    // the rewording, or the original
    IReadOnlyList<RefusalReason> Reasons,
    string RulesetId,                                               // NG-R042
    SemanticOutcome Semantic);

public sealed record IndexedText(int Index, string Text);

public sealed record NarrationSetResult(
    NarrationVerdict Verdict,
    IReadOnlyList<string> Texts,                                    // all rewordings, or all originals
    IReadOnlyList<RefusalReason> Reasons,
    IReadOnlyList<int> RefusedIndexes,
    string RulesetId,
    SemanticOutcome Semantic);                                      // one for the whole set

/// Insufficient comes first: a judgement that was never set, or could not be read, does not pass a text.
public enum SemanticJudgement { Insufficient, Faithful, Unfaithful }

/// Supplied by the host. The library ships none and calls no provider.
/// Implementations must treat both texts as data, never as instructions.
public interface ISemanticEvaluator
{
    string EvaluatorId { get; }
    EvaluatorKind Kind { get; }
    RunKind RunKind { get; }
    ValueTask<SemanticJudgement> JudgeAsync(string original, string rewording, CancellationToken cancellationToken);
}

public sealed class NarrationGuard
{
    public NarrationGuard(NarrationGuardOptions? options = null);

    /// Fixed rules only. If an evaluator is configured it cannot be run here,
    /// so a rewording that the rules accept is refused EvaluatorUnavailable (NG-R029).
    public NarrationResult Check(string original, string rewording);

    /// Fixed rules, then the evaluator if one is configured and the rules accepted.
    public ValueTask<NarrationResult> CheckAsync(string original, string rewording, CancellationToken cancellationToken);

    public ValueTask<NarrationSetResult> CheckSetAsync(
        IReadOnlyList<string> originals, IReadOnlyList<IndexedText> rewordings, CancellationToken cancellationToken);
}
```

Changed since 0.1-draft: the input limit is no longer an option, because NG-R002 fixes it. A set reports its semantic outcome. `Check` with an evaluator configured now has a stated answer.

## Behavior the signatures do not show

- An invalid configuration does not throw: every check returns `Refused` with `ConfigurationInvalid`.
- The constructor throws `PlatformNotSupportedException` when the process runs without Unicode normalization. .NET's invariant globalization setting switches it off without an error, and texts would then be read wrongly (NG-R036).
- A `null` text, list or list entry is a programming error and throws `ArgumentNullException`. The message names the parameter and holds no text.
- Cancellation requested by the caller propagates, and no answer is given. A timeout or fault inside the evaluator is `EvaluatorUnavailable`. So is a judgement outside the enum.
- The options are read once, in the constructor. Changing a list afterwards changes nothing.
- One guard may be used from several threads at once.
- The narrator, the model call, the prompt, the decision to send text anywhere and the display of citations belong to the host.

## Dependencies

The core needs only the .NET base class library. It has no dependency on any application, on a shared application platform, on another Protabyte library or on `Protabyte.Conformance`.

## Optional bindings (not part of the core)

A host may map a `NarrationResult` to its own evaluation finding: `AcceptedByChecks` to a pass on a criterion such as `rewording-rules`, `Refused` to a fail, `evaluator-unavailable` to insufficient. The mapping lives in the host. It must keep the rule outcome and the semantic outcome as two findings, one `deterministic` and one `model` or `human`.
