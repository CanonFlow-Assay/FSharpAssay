# FSharpAssay verification and repair

Ordinary target invocation and `check` analyze without executing required tests. `verify` and `assess` build and run policy-registered test executables and validate their structured reports. The registered adapters support the Expecto Microsoft Testing Platform TRX route and the xUnit.v3 4.0.3 in-process XML route.

```sh
fsassay doctor
fsassay explain FSA-C02
fsassay check --configuration Release --out-json artifacts/check.json MyApplication.slnx
fsassay verify --out-json artifacts/verified.json --out-sarif artifacts/verified.sarif \
  --assessment-json artifacts/assessment.json --ratecard-md artifacts/report.md \
  --material-html artifacts/report.html --test-artifacts artifacts/fresh-tests MyApplication.slnx
fsassay assess --assessment-json artifacts/assessment.json MyApplication.slnx
fsassay verify --format msbuild MyApplication.slnx
```

`--out-json` retains authority receipt schema `fsassay-authority-receipt/1.1.0`; the additive `--assessment-json` envelope uses `fsassay-assessment/0.1` and embeds the unchanged receipt with input/producer bindings and bounded test failure detail. `assess` performs the same verification as `verify`. Invocation context belongs only to readable reports so canonical JSON/SARIF remain independent of output destinations. Arguments are data, not a shell command to paste.

Use a new `--test-artifacts` directory for each verification. Counter and result checks, failure handling, and producer registration are described in the [WP3 test adapter contract](../handoff/WP3_TEST_ADAPTERS.md).

Markdown and HTML flags produce authority reports. Use distinct normalized
targets outside declared inputs and the required-test evidence directory.
Report paths with symlinked targets or ancestors are refused. All requested
reports are staged before replacement.

Replacement is atomic for each file and the requested set is nontransactional.
A staging or replacement failure returns `ToolFailure` with exit 3. A staging
failure preserves existing reports. A replacement failure may remove an
already replaced file. Any earlier reports that remain are historical.
Use the invocation exit and its bound fresh evidence together.

Canonical JSON and SARIF omit local invocation paths. Markdown and HTML
include the working directory and arguments. Compare their bytes within
one checkout with the same invocation.

## Scan configuration and boundaries

Use `--configuration` to evaluate the same MSBuild configuration as the project build. Without the option, the scan uses MSBuild's default selection. If the project needs local reference assemblies or type providers, restore and build that configuration first. Required-test execution keeps its registered Release command.

For the qualified SDK-style projects, the workspace evaluates the discovered target frameworks separately under the selected configuration. A source with an incomplete evaluation in any loaded target stays compiler-incomplete. F# signature files remain compiler inputs and carry an explicit implementation-tree coverage limit in the receipt. The [authority contract](../contracts/AUTHORITY-CONTRACT-v1.md#compatibility-and-limitations) defines the evaluated project shapes covered by WP1.

The console and `scopeSummary` report unique source coverage and observation
counts by origin. Use a finding's `observation.id` to reconcile the JSON row
with its SARIF result. The observation context retains each evaluated project
and target and the complete diagnostic range. A policy exclusion remains
visible in `sources` alongside the file's origin.

Malformed, duplicate, unknown or null `.fsassayrc` values fail closed. Unknown CLI profiles are invalid evidence. Exclusions match path components and bounded globs, so `bin` cannot accidentally exclude `Combine`. A missing configuration uses explicit defaults; its absence is distinct from malformed content.

```json
{
  "profile": "core",
  "exclude": ["**/obj/**", "**/bin/**"],
  "coreProjects": ["Domain/Domain.fsproj"],
  "shellProjects": ["Adapters/Adapters.fsproj"],
  "coreNamespaces": ["Orders"],
  "shellNamespaces": ["Orders.Persistence"]
}
```

Projects are literal paths relative to the configuration directory. Normalized contradictory selectors are invalid. A selector must identify an already evaluated project; it cannot load extra code. Shell project wins, then shell namespace, core namespace, core project, default. Namespaces match compiler symbol identities and descendants with ordinal case. Projects use the host path comparison. Default retains core analysis behavior for observations. Explicit configured entity scope overrides source profile attributes; it does not change rule admission or suppress compiler/project/test/integrity evidence. Editor/SDK callers can reuse the pure classifier and the explicit analyzer API; automatic editor configuration discovery is not qualified.

## Repair procedure

1. Retain the failed receipt, test logs and process exit. Distinguish Fail, Inconclusive and ToolFailure.
2. Read the exact failed requirement, named test, supplied assertion or missing evidence item. Inspect callers and both sides of a threshold or state transition.
3. Repair the smallest justified source change. Preserve policy, original tests, minima and expected contracts. A new requirement uses an explicit retained red-to-green lifecycle in the application preview.
4. Rerun full configured verification with fresh evidence paths. Do not reuse a receipt after source, configuration, runtime or producer changes.
5. Review experimental findings and mutation survivors separately. Passing configured tests can coexist with an uncovered defect.

Failure details contain at most 20 names/messages, with names bounded to 1,024 UTF-16 units and messages to 4,096 without cutting a surrogate pair. Truncation is explicit. No console output, stack trace or guessed expected/actual value becomes assertion evidence. Keep credentials out of test messages.

The existing application preview retains its separate `ReadyForReview` state and uses ordinary engine analysis, so its embedded engine receipt remains Inconclusive when required tests are not run by the engine. This refresh does not reinterpret historical preview receipts or grant release approval.

Primary references: [Microsoft Testing Platform TRX reporting](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-platform-extensions-test-reports) and [F# compiler diagnostic FS0025](https://learn.microsoft.com/en-us/dotnet/fsharp/language-reference/compiler-messages/fs0025).
