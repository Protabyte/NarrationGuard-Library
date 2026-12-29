using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Protabyte.NarrationGuard;

namespace Cases;

/// <summary>Drives the library through its public operations only.</summary>
public sealed class LibrarySubject : ISubject
{
    public Given Check(JsonObject input)
    {
        var evaluator = input["evaluator"] is { } e ? new CaseEvaluator((string)e["behaviour"]!) : null;
        var guard = new NarrationGuard(new()
        {
            Replacements = [.. (input["replacements"]?.AsArray() ?? []).Select(p => new Replacement((string)p![0]!, (string)p[1]!))],
            Evaluator = evaluator
        });
        if (input["originals"] is { } originals)
        {
            var set = guard.CheckSetAsync(
                [.. originals.AsArray().Select(t => (string)t!)],
                [.. input["rewordings"]!.AsArray().Select(t => new IndexedText((int)t!["index"]!, (string)t["text"]!))],
                CancellationToken.None).AsTask().GetAwaiter().GetResult();
            return new(Wire.Of(set), evaluator?.Calls ?? 0);
        }
        string original = (string)input["original"]!, rewording = (string)input["rewording"]!;
        var answer = Wire.Of(guard.CheckAsync(original, rewording, CancellationToken.None).AsTask().GetAwaiter().GetResult());
        if (evaluator is null && !JsonNode.DeepEquals(answer, Wire.Of(guard.Check(original, rewording))))
            throw new InvalidOperationException("Check and CheckAsync give different answers");
        return new(answer, evaluator?.Calls ?? 0);
    }
}

public sealed class CaseEvaluator(string behaviour) : ISemanticEvaluator
{
    int calls;
    public int Calls => calls;
    public string EvaluatorId => "case-evaluator";
    public EvaluatorKind Kind => EvaluatorKind.Model;
    public RunKind RunKind => RunKind.Synthetic;

    public ValueTask<SemanticJudgement> JudgeAsync(string original, string rewording, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref calls);
        return behaviour switch
        {
            "says-faithful" => new(SemanticJudgement.Faithful),
            "says-unfaithful" => new(SemanticJudgement.Unfaithful),
            "says-insufficient" => new(SemanticJudgement.Insufficient),
            "throws" => throw new InvalidOperationException("the case asks for a failure"),
            _ => throw new NotSupportedException($"unknown behaviour {behaviour}")
        };
    }
}

/// <summary>An answer as JSON, in the shape of contract/types.schema.json.</summary>
public static partial class Wire
{
    public static JsonObject Of(NarrationResult r) => new()
    {
        ["verdict"] = Name(r.Verdict), ["text"] = r.Text, ["reasons"] = Names(r.Reasons), ["ruleset"] = r.RulesetId, ["semantic"] = Of(r.Semantic)
    };

    public static JsonObject Of(NarrationSetResult r) => new()
    {
        ["verdict"] = Name(r.Verdict), ["texts"] = new JsonArray([.. r.Texts.Select(t => JsonValue.Create(t))]), ["reasons"] = Names(r.Reasons),
        ["refusedIndexes"] = new JsonArray([.. r.RefusedIndexes.Select(i => JsonValue.Create(i))]), ["ruleset"] = r.RulesetId, ["semantic"] = Of(r.Semantic)
    };

    static JsonObject Of(SemanticOutcome s) => new()
    {
        ["status"] = Name(s.Status), ["evaluator"] = s.EvaluatorId,
        ["kind"] = s.EvaluatorKind is { } k ? Name(k) : null, ["runKind"] = s.RunKind is { } run ? Name(run) : null
    };

    static JsonArray Names(IEnumerable<RefusalReason> reasons) => new([.. reasons.Select(r => JsonValue.Create(Name(r)))]);

    /// <summary>AcceptedByChecks becomes accepted-by-checks.</summary>
    public static string Name(Enum value) => Upper().Replace(value.ToString(), "-$0").TrimStart('-').ToLowerInvariant();

    [GeneratedRegex("[A-Z]")]
    private static partial Regex Upper();
}
