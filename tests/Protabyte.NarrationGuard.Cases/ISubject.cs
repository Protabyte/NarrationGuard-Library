using System.Text.Json.Nodes;

namespace Cases;

/// <summary>An answer in the shape of contract/types.schema.json, and how often the evaluator was asked.</summary>
public sealed record Given(JsonObject Answer, int EvaluatorCalls);

/// <summary>What a case drives. The library is one subject. The runner's self-test uses others.</summary>
public interface ISubject
{
    Given Check(JsonObject input);
}

/// <summary>Answers every case in one fixed way, whatever the rules say. Cases have to fail against it.</summary>
public sealed class StandIn(Func<string, string, bool> accepts) : ISubject
{
    public Given Check(JsonObject input)
    {
        string[] from, to;
        if (input["original"] is { } original) (from, to) = ([(string)original!], [(string)input["rewording"]!]);
        else
        {
            from = [.. input["originals"]!.AsArray().Select(t => (string)t!)];
            to = [.. input["rewordings"]!.AsArray().Select(t => (string)t!["text"]!)];
        }
        int[] refused = [.. Enumerable.Range(0, from.Length).Where(i => i >= to.Length || !accepts(from[i], to[i]))];
        var shown = refused.Length == 0 ? to : from;
        var answer = new JsonObject { ["verdict"] = refused.Length == 0 ? "accepted-by-checks" : "refused" };
        if (input["original"] is not null) answer["text"] = shown[0];
        else
        {
            answer["texts"] = new JsonArray([.. shown.Select(t => JsonValue.Create(t))]);
            answer["refusedIndexes"] = new JsonArray([.. refused.Select(i => JsonValue.Create(i))]);
        }
        answer["reasons"] = refused.Length == 0 ? [] : new JsonArray("content-changed");
        answer["ruleset"] = "ng-ruleset-1";
        answer["semantic"] = new JsonObject { ["status"] = "not-run" };
        return new(answer, 0);
    }
}

/// <summary>Returns nothing. Every case has to fail against it.</summary>
public sealed class EmptySubject : ISubject
{
    public Given Check(JsonObject input) => new([], 0);
}
