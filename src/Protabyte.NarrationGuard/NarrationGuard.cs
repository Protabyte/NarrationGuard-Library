using System.Text;

namespace Protabyte.NarrationGuard;

/// <summary>
/// Compares a sentence with its rewording under ruleset 1 and the caller's pairs. It accepts only when nothing
/// differs but the named differences, and otherwise returns the original with the reasons. An acceptance says no
/// more than that. One guard may be used from several threads at once.
/// </summary>
public sealed class NarrationGuard
{
    static readonly SemanticOutcome notRun = new(SemanticStatus.NotRun, null, null, null);
    readonly Configuration configuration;

    /// <exception cref="PlatformNotSupportedException">
    /// The process runs without Unicode normalization (invariant globalization). Texts would be read wrongly.
    /// </exception>
    public NarrationGuard(NarrationGuardOptions? options = null)
    {
        if ("e\u0301".Normalize(NormalizationForm.FormC) != "\u00E9" || "\uFF21".Normalize(NormalizationForm.FormKC) != "A")
            throw new PlatformNotSupportedException("NarrationGuard needs Unicode normalization, which invariant globalization switches off.");
        configuration = new(options ?? new());
    }

    /// <summary>
    /// The fixed rules only. A configured evaluator cannot be run here, so a rewording that the rules accept is
    /// then refused as EvaluatorUnavailable (NG-R029).
    /// </summary>
    public NarrationResult Check(string original, string rewording)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(rewording);
        return CheckRules(original, rewording) ?? (configuration.Evaluator is null
            ? Answer(original, rewording, [], notRun)
            : Answer(original, rewording, [RefusalReason.EvaluatorUnavailable], Outcome(SemanticStatus.Unavailable)));
    }

    /// <summary>The fixed rules, then the evaluator if one is configured and the rules accept.</summary>
    public ValueTask<NarrationResult> CheckAsync(string original, string rewording, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(rewording);
        return CheckTextAsync(original, rewording, cancellationToken);
    }

    /// <summary>Every sentence of a set. All rewordings are returned, or all originals.</summary>
    public ValueTask<NarrationSetResult> CheckSetAsync(
        IReadOnlyList<string> originals, IReadOnlyList<IndexedText> rewordings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(originals);
        ArgumentNullException.ThrowIfNull(rewordings);
        string[] from = [.. originals];
        IndexedText[] to = [.. rewordings];
        foreach (var text in from) ArgumentNullException.ThrowIfNull(text, nameof(originals));
        foreach (var text in to) ArgumentNullException.ThrowIfNull(text?.Text, nameof(rewordings));
        return CheckTextsAsync(from, to, cancellationToken);
    }

    // The refusal by the configuration or the rules, or null when they accept.
    NarrationResult? CheckRules(string original, string rewording)
    {
        if (!configuration.IsValid) return Answer(original, rewording, [RefusalReason.ConfigurationInvalid], notRun);
        var codes = FixedRules.Check(configuration, [(original, rewording)], isSet: false)[0];
        return codes.Count == 0 ? null : Answer(original, rewording, codes, notRun);
    }

    async ValueTask<NarrationResult> CheckTextAsync(string original, string rewording, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (CheckRules(original, rewording) is { } refusal) return refusal;
        if (configuration.Evaluator is null) return Answer(original, rewording, [], notRun);
        var status = await JudgeAsync(original, rewording, cancellationToken).ConfigureAwait(false);
        return Answer(original, rewording, CodesOf(status), Outcome(status));
    }

    async ValueTask<NarrationSetResult> CheckTextsAsync(string[] originals, IndexedText[] rewordings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!configuration.IsValid) return Refuse([RefusalReason.ConfigurationInvalid], [], notRun);
        if (originals.Length is 0 or > Ruleset1.MaximumSentences) return Refuse([RefusalReason.InputInvalid], [], notRun);
        if (!rewordings.Select(r => r.Index).Order().SequenceEqual(Enumerable.Range(0, originals.Length)))
            return Refuse([RefusalReason.SetMismatch], [], notRun);

        string[] texts = [.. rewordings.OrderBy(r => r.Index).Select(r => r.Text)];
        var codes = FixedRules.Check(configuration, [.. originals.Zip(texts)], isSet: true);
        int[] refused = [.. Enumerable.Range(0, texts.Length).Where(i => codes[i].Count > 0)];
        if (refused.Length > 0) return Refuse(codes.SelectMany(c => c), refused, notRun);

        if (configuration.Evaluator is not null)
            for (var i = 0; i < texts.Length; i++)
            {
                var status = await JudgeAsync(originals[i], texts[i], cancellationToken).ConfigureAwait(false);
                if (status != SemanticStatus.Passed) return Refuse(CodesOf(status), [i], Outcome(status));
            }
        return new(NarrationVerdict.AcceptedByChecks, texts, [], [], configuration.RulesetId,
            configuration.Evaluator is null ? notRun : Outcome(SemanticStatus.Passed));

        NarrationSetResult Refuse(IEnumerable<RefusalReason> reasons, int[] indexes, SemanticOutcome semantic) =>
            new(NarrationVerdict.Refused, originals, InOrder(reasons), indexes, configuration.RulesetId, semantic);
    }

    NarrationResult Answer(string original, string rewording, IEnumerable<RefusalReason> codes, SemanticOutcome semantic)
    {
        var reasons = InOrder(codes);
        return reasons.Length == 0
            ? new(NarrationVerdict.AcceptedByChecks, rewording, reasons, configuration.RulesetId, semantic)
            : new(NarrationVerdict.Refused, original, reasons, configuration.RulesetId, semantic);
    }

    // NG-R033: each code once, in the declared order.
    static RefusalReason[] InOrder(IEnumerable<RefusalReason> codes) => [.. codes.Distinct().Order()];

    // ---- The evaluator. It can only add a refusal.

    SemanticOutcome Outcome(SemanticStatus status) =>
        new(status, configuration.EvaluatorId, configuration.EvaluatorKind, configuration.RunKind);

    static RefusalReason[] CodesOf(SemanticStatus status) => status switch
    {
        SemanticStatus.Passed => [],
        SemanticStatus.Refused => [RefusalReason.EvaluatorRefused],
        _ => [RefusalReason.EvaluatorUnavailable]
    };

    /// <summary>
    /// Asks once and waits no longer than the limit, also when the evaluator blocks or ignores cancellation. Every
    /// failure is Unavailable. Only the caller's own cancellation leaves this method as an exception.
    /// </summary>
    async Task<SemanticStatus> JudgeAsync(string original, string rewording, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var stop = new CancellationTokenSource();   // never disposed: an evaluator that goes on may still use its token
        var judging = Task.Run(async () => await configuration.Evaluator!.JudgeAsync(original, rewording, stop.Token).ConfigureAwait(false), CancellationToken.None);
        try
        {
            return await judging.WaitAsync(configuration.EvaluatorTimeout, cancellationToken).ConfigureAwait(false) switch
            {
                SemanticJudgement.Faithful => SemanticStatus.Passed,
                SemanticJudgement.Unfaithful => SemanticStatus.Refused,
                _ => SemanticStatus.Unavailable
            };
        }
        catch (Exception)
        {
            Forget(judging);
            Forget(stop.CancelAsync());
            cancellationToken.ThrowIfCancellationRequested();
            return SemanticStatus.Unavailable;
        }
    }

    // A fault that comes after the answer surfaces nowhere.
    static void Forget(Task task) => task.ContinueWith(static t => _ = t.Exception,
        CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
}
