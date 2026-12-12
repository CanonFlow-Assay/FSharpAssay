# Compare two receipts for the same application

A customer submits an amount exactly at the approval limit. Should the application accept it?
The [sample requirements](../../playground/refresh/requirements.json) say yes. Find out whether the verifier actually ran that test.

## Prepare a clean checkout

Use a trusted, clean checkout of this repository. Run the commands from its root in Bash.
Install Git, Python 3, jq, the [pinned SDK](../../global.json) and both .NET 10 and 11 runtimes.
The compatibility sample needs .NET 10. A cold restore needs package feed access.

This exercise runs the full local [refresh qualifier](../../eng/qualify-refresh.sh).
It builds the tool, installs a local package and tests disposable consumer copies.
It also runs deliberate regressions. It publishes no packages.

```bash
git status --porcelain
dotnet --version
dotnet --list-runtimes
```

Expect an empty status and SDK `11.0.100`. Keep existing work in its own checkout.

## Produce fresh evidence

Keep this shell open. The qualifier requires an output path that does not exist yet.

```bash
lab="$(mktemp -d)"
out="$lab/qualification"
bash eng/qualify-refresh.sh "$out"
```

Wait for exit zero. If the command stops, inspect the terminal output and any retained logs.
A partial directory cannot establish a successful run. Choose a fresh directory for a retry.

## Compare analysis with execution

```bash
jq '{outcome, authoritative, tests, reasons, policy: .policy.sha256}' \
  "$out/analysis-not-run/receipt.json" "$out/baseline/receipt.json"
```

| Command | Tests | Outcome | Authoritative | Exit |
| --- | --- | --- | --- | --- |
| `check` | `notRun` | `Inconclusive` | false | 2 |
| `verify` | 13 passed | `Pass` | true | 0 |

Compare the two policy hashes. The same policy required execution in both cases.
Only verification produced the registered test evidence. The qualifier expects both exits.
Inspect `commands.json` for individual invocations and `qualification.json` for overall completion.

## Try to disprove your conclusion

Read the [test for the limit](../../playground/refresh/Refresh.Tests/Program.fs).
Then compare `baseline/receipt.json` with `surviving-mutation/receipt.json`.
Both pass. Which input did the tests miss?

[See the counterexample](../explanations/passing-mutant.md) · [Investigate a failure](../how-to/investigate.md) · [All guides](../README.md)
