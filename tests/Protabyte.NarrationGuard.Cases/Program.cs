using System.Text.Json;
using System.Text.Json.Nodes;
using Cases;

var root = AppContext.BaseDirectory;
while (!File.Exists(Path.Combine(root, "conformance", "cases.json")))
    root = Path.GetDirectoryName(root.TrimEnd(Path.DirectorySeparatorChar)) ?? throw new InvalidOperationException("no conformance/cases.json above the program");
JsonObject Load(params string[] path) => JsonNode.Parse(File.ReadAllText(Path.Combine([root, .. path])))!.AsObject();

if (args is ["invariant"]) return NativeChecks.RefusesWithoutNormalization();

// The contract files must be the reviewed ones. A changed expected answer can never pass unnoticed.
var problems = new List<string>();
foreach (var (path, digest) in Load("tests", "Protabyte.NarrationGuard.Cases", "pins.json")["sha256"]!.AsObject())
    if (Runner.Digest(File.ReadAllBytes(Path.Combine(root, path))) != (string)digest!) problems.Add($"{path} is not the pinned file");
var file = Load("conformance", "cases.json");
problems.AddRange(Runner.Registry(file));
foreach (var p in problems) Console.WriteLine($"FAIL {p}");
if (problems.Count > 0) return 1;

if (args is ["self-test"]) return SelfTest.Run(file, Load("conformance", "controls.json"));
if (args is ["checks"]) return NativeChecks.Run(root, file, Load("contract", "ruleset-1.json"));
if (args is not ([] or ["answers", _])) { Console.WriteLine("usage: [self-test | checks | invariant | answers <file>]"); return 2; }

var outcomes = file["cases"]!.AsArray().Select(c => Runner.Run(c!.AsObject(), new LibrarySubject())).ToList();
if (args is ["answers", var target])
    File.WriteAllText(target, JsonSerializer.Serialize(outcomes.ToDictionary(o => o.Id, o => o.Answer), new JsonSerializerOptions { WriteIndented = true }) + "\n");
foreach (var o in outcomes.Where(o => o.Failures.Count > 0))
{
    Console.WriteLine($"FAIL {o.Id}");
    foreach (var f in o.Failures) Console.WriteLine($"     {f}");
}
var failedCases = outcomes.Count(o => o.Failures.Count > 0);
Console.WriteLine($"Cases: {outcomes.Count} run once each, {outcomes.Count - failedCases} pass, {failedCases} fail.");
return failedCases == 0 ? 0 : 1;
