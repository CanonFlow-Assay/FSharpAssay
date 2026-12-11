# WP3 registered test adapters

Choose a producer in the policy lock for each required test. A requirement with
no producer field uses the existing `mtp-trx` adapter. To select xUnit, register
the executable test project and set the minimum number of passing tests for
that suite.

```json
{
  "id": "unit",
  "project": "tests/Application.Tests/Application.Tests.fsproj",
  "minimumPassed": 20,
  "producer": "xunit-v3-xml"
}
```

Restore the project before running verification. The verifier evaluates the
Release target and output assembly with MSBuild, then builds Release without
restore. Each registration needs a single evaluated target framework and an
executable assembly. Split-target execution and VSTest report ingestion are
outside this contract.

| Selector | Qualified execution | Report |
| --- | --- | --- |
| `mtp-trx` | Expecto with the Microsoft Testing Platform TRX extension. Calls the project's Release entry point with `dotnet run` and the evaluated framework. | TRX with reconciled counters, result and definition IDs, assembly path, and execution window. |
| `xunit-v3-xml` | xUnit.v3 4.0.3 with the matching in-process console package and runtime assembly. Calls `dotnet <assembly> -result-xml <report>` without test filters. | xUnit XML schema 3 for one matching assembly and target, with reconciled execution dates, collection counts, test results, and process exit status. |

The verifier uses argument arrays and runs trusted build and test code.
Discovery has a 30-second deadline per evaluation. Build and test execution
each have a five-minute deadline. On timeout or cancellation the verifier
attempts to terminate the running process tree and bounds its cleanup wait.
Process records distinguish normal exit, timeout and cancellation. Each log
stream retains up to 256 Ki UTF-16 code units with an explicit truncation flag.

Each registration writes its own fresh directory under `--test-artifacts`.
Read `registration.json` for the selected adapter, the per-stage command and
process records for invocation and timing, `binding.json` for project and
executable input identities, and `report.json` for the raw report SHA-256.
The verifier checks that the report was absent before execution and reads a
regular report of at most 16 MiB. XML DTDs are prohibited. Reports and their
timestamps must match the current run. Project and executable input hashes
must agree before and after test execution. Keep this directory with the
canonical JSON and SARIF receipts when sharing review evidence.

An unavailable registered producer or a project shape outside the adapter
contract leaves explicit missing evidence and a `notRun` test. Valid xUnit
reports can record zero tests, which also leaves `notRun`. A completed run with
skips or fewer passing tests than required is `Inconclusive` when other evidence
has no higher-precedence failure. A suite with both failures and skips returns
`Fail` with both reason codes and `authoritative: false`.
Missing or malformed reports, mismatched identity, contradictory counts or
exits, build failures, timeouts and cancellations contribute `ToolFailure`.
The existing authority reducer combines those facts with the rest of the
verification evidence.

The SwaggerProvider compatibility replay uses the pinned upstream revision
`caabeaf80f977918b6f623775d79d5e850d8577c`. The legacy comparisons use its
original project and policy inputs. A separate checkout adds the pinned
xUnit.v3 package to the test project and selects `xunit-v3-xml` in its local
policy. Both routes retain the original F# test sources. Coverage and test
outcomes are recorded separately in the review artifacts.
