using System.Text.Json.Nodes;
using Cases;

var subject = new LibrarySubject();
while (Console.ReadLine() is string line)
{
    var input = JsonNode.Parse(line)!.AsObject();
    var result = subject.Check(input);
    // The ordinary case format projects status from the richer C# semantic record.
    result.Answer["semanticStatus"] = result.Answer["semantic"]!["status"]!.DeepClone();
    result.Answer.Remove("semantic");
    if (input.ContainsKey("evaluator")) result.Answer["evaluatorCalls"] = result.EvaluatorCalls;
    Console.WriteLine(result.Answer.ToJsonString());
}
