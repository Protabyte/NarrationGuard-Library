using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Cases;

public sealed record Outcome(string Id, IReadOnlyList<string> Failures, JsonObject? Answer);

public static class Runner
{
    static readonly JsonSerializerOptions readable = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Show(JsonNode? node) => node?.ToJsonString(readable) ?? "null";

    public static string Digest(byte[] file) => Convert.ToHexStringLower(SHA256.HashData(file));

    /// <summary>Problems with the set of cases itself. Any one of them fails the run.</summary>
    public static List<string> Registry(JsonObject file)
    {
        var problems = new List<string>();
        var ids = file["cases"]!.AsArray().Select(c => (string)c!["id"]!).ToList();
        problems.AddRange(ids.GroupBy(i => i).Where(g => g.Count() > 1).Select(g => $"repeated case {g.Key}"));
        problems.AddRange(Enumerable.Range(1, 173).Select(n => $"NG-{n:00}").Except(ids).Select(i => $"missing case {i}"));
        if (ids.Count != 173) problems.Add($"{ids.Count} cases, expected 173");
        return problems;
    }

    /// <summary>Every field that the case lists must be exactly as listed. A field that is not known here fails.</summary>
    public static Outcome Run(JsonObject @case, ISubject subject)
    {
        var id = (string)@case["id"]!;
        var failures = new List<string>();
        Given given;
        try { given = subject.Check(@case["input"]!.AsObject()); }
        catch (Exception e) { return new(id, [$"{e.GetType().Name}: {e.Message}"], null); }

        var expected = @case["expected"]!.AsObject();
        if (expected.Count == 0) failures.Add("a case that expects nothing");
        foreach (var (field, want) in expected)
        {
            if (field == "mustNotContain")
            {
                failures.AddRange(want!.AsArray().Where(w => Show(given.Answer).Contains((string)w!)).Select(w => $"the answer holds {Show(w)}"));
                continue;
            }
            var have = field switch
            {
                "verdict" or "text" or "texts" or "reasons" or "refusedIndexes" or "ruleset" => given.Answer[field],
                "semanticStatus" => given.Answer["semantic"]?["status"],
                "evaluatorCalls" => given.EvaluatorCalls,
                _ => $"unknown field {field}"
            };
            if (!JsonNode.DeepEquals(want, have)) failures.Add($"{field} is {Show(have)}, expected {Show(want)}");
        }
        return new(id, failures, given.Answer);
    }
}
