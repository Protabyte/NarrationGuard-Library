using Protabyte.NarrationGuard;

var guard = new NarrationGuard();
const string original = "Priya lent Marco 20 dollars.";
var result = guard.Check(original, "Marco lent Priya 20 dollars.");
Console.WriteLine($"{result.Verdict} ({string.Join(", ", result.Reasons)})");
Console.WriteLine(result.Text);
return result.Verdict == NarrationVerdict.Refused
    && result.Text == original && result.Reasons.Contains(RefusalReason.BindingChanged) ? 0 : 1;
