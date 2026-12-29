using System.Text.Json.Nodes;

namespace Cases;

/// <summary>The runner is checked before it is trusted. It says nothing about any library.</summary>
public static class SelfTest
{
    public static int Run(JsonObject file, JsonObject controls)
    {
        int checks = 0, failed = 0;
        void Check(string what, bool ok)
        {
            checks++;
            if (!ok) { failed++; Console.WriteLine($"FAIL self-test: {what}"); }
        }

        var cases = file["cases"]!.AsArray().Select(c => c!.AsObject()).ToList();
        HashSet<string> FailedBy(ISubject subject) => [.. cases.Select(c => Runner.Run(c, subject)).Where(o => o.Failures.Count > 0).Select(o => o.Id)];
        IEnumerable<string> Named(string control) => controls["controls"]!.AsArray().Single(c => (string)c!["id"]! == control)!["mustFail"]!.AsArray().Select(i => (string)i!);
        bool Accepted(JsonObject c) => (string)c["expected"]!["verdict"]! == "accepted-by-checks";
        string Id(JsonObject c) => (string)c["id"]!;

        Check("every case fails against a subject that returns nothing", FailedBy(new EmptySubject()).Count == cases.Count);

        var acceptsAll = FailedBy(new StandIn((_, _) => true));
        Check("accepting everything fails every refusal", cases.Where(c => !Accepted(c)).All(c => acceptsAll.Contains(Id(c))));
        Check("accepting everything fails the cases of NG-NC-01", Named("NG-NC-01").All(acceptsAll.Contains));
        var refusesAll = FailedBy(new StandIn((_, _) => false));
        Check("refusing everything fails every acceptance", cases.Where(Accepted).All(c => refusesAll.Contains(Id(c))));
        Check("refusing everything fails the cases of NG-NC-02", Named("NG-NC-02").All(refusesAll.Contains));
        var identicalOnly = FailedBy(new StandIn((a, b) => a == b));
        Check("accepting only identical texts fails the cases of NG-NC-03", Named("NG-NC-03").All(identicalOnly.Contains));

        bool Reports(Action<JsonArray> change, string what)
        {
            var copy = file.DeepClone().AsObject();
            change(copy["cases"]!.AsArray());
            return Runner.Registry(copy).Any(p => p.StartsWith(what));
        }
        Check("the file as committed has no problem", Runner.Registry(file).Count == 0);
        Check("a missing case", Reports(a => a.RemoveAt(0), "missing case NG-01"));
        Check("a repeated case", Reports(a => a.Add(a[0]!.DeepClone()), "repeated case NG-01"));

        // Each field of a right answer is changed in turn, and the case must notice.
        foreach (var field in cases.SelectMany(c => c["expected"]!.AsObject().Select(f => f.Key)).Distinct().ToList())
        {
            var c = cases.First(c => c["expected"]!.AsObject().ContainsKey(field)).DeepClone().AsObject();
            var recorded = new Recorded(c["expected"]!.DeepClone().AsObject());
            var right = Runner.Run(c, recorded).Failures.Count == 0;
            c["expected"]![field] = field == "mustNotContain" ? new JsonArray((string)(c["expected"]!["text"] ?? "")!) : JsonValue.Create("something else");
            Check($"a changed {field} is noticed", right && Runner.Run(c, recorded).Failures.Count == 1);
        }
        var odd = cases[0].DeepClone().AsObject();
        odd["expected"]!["surprise"] = 1;
        Check("a field that the runner does not know fails", Runner.Run(odd, new EmptySubject()).Failures.Any(f => f.StartsWith("surprise")));
        Check("a subject that throws fails", Runner.Run(cases[0], new StandIn((_, _) => throw new InvalidOperationException())).Failures.Count == 1);

        Console.WriteLine($"Runner self-test: {checks} checks, {failed} failed. It says nothing about the library.");
        return failed == 0 ? 0 : 1;
    }

    // Repeats what the case expects, without any library.
    sealed class Recorded(JsonObject expected) : ISubject
    {
        public Given Check(JsonObject input)
        {
            var answer = expected.DeepClone().AsObject();
            var calls = (int?)answer["evaluatorCalls"] ?? 0;
            answer["semantic"] = new JsonObject { ["status"] = (string)answer["semanticStatus"]! };
            foreach (var extra in new[] { "evaluatorCalls", "semanticStatus", "mustNotContain" }) answer.Remove(extra);
            return new(answer, calls);
        }
    }
}
