# Protabyte NarrationGuard

**v0 · Experimental source previews** · C#, Go, JavaScript, Python and Rust · Apache-2.0

Who lent money to whom? A rewrite can keep every word and still reverse the roles. NarrationGuard compares an English sentence with a proposed rewrite using explicit rules. When it refuses a change, it returns the original sentence and the reasons.

Do not rely on it to protect meaning: it [failed its blind test](#evaluation-limits).

See the [four native ports](ports/README.md) for quickstarts and a five-language comparison. The ports support deterministic checks and synchronous local evaluators. C# also offers cancellation and evaluator timeouts.

## Try a role reversal

```sh
dotnet run --project examples/Quickstart
```

```text
Refused (BindingChanged)
Priya lent Marco 20 dollars.
```

The [example](examples/Quickstart/Program.cs) checks the result as well as printing it. Follow the same example through case NG-01 in the [synthetic cases](conformance/cases.json), requirement NG-R014 in the [behavior contract](docs/SPECIFICATION.md) and the [implementation](src/Protabyte.NarrationGuard).

## Verify the preview

For C#, run `sh check.sh` from the repository root with .NET SDK 10. No external package or model account is needed. The script checks the pinned inputs and runner, native behavior, handling of disabled Unicode normalization and the 173 ordinary cases.

| For | Start here |
|---|---|
| Calling the library | [C# interface](docs/INTERFACES.md) |
| Reviewing human-readable examples | [Gherkin features](features) |
| Building another runner | [Capability](contract/capability.json), [suite](contract/suite.json), [data types](contract/types.schema.json), [rules](contract/ruleset-1.json) |

The runner reads case data directly. Feature files illustrate the behavior. The contract uses the experimental 0.2-draft vocabulary. See the [Protabyte specification](https://github.com/Protabyte/Specification-for-Autonomous-Systems) for the broader approach.

## Evaluation limits

**Keep the original authoritative.** AcceptedByChecks means the configured checks allowed the edit. **The rules failed their one blind test.** On 28 December 2026 the C# version accepted 29 of 59 rewrites that changed the meaning in ways its rules are meant to catch. The limit was zero. It accepted none of 200 other meaning-changing rewrites and all 100 harmless ones within its scope, but none of 100 harmless free rewordings. The cause is not known. The other languages follow the same rules and were not part of that test. The ordinary cases cannot establish semantic fidelity. Do not approve or publish content automatically on the strength of this result.

An optional evaluator may add a refusal. No model provider is included. Use synthetic text when experimenting and review the [security guidance](SECURITY.md) before reporting an issue.
