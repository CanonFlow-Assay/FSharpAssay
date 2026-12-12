# FsAssay

FsAssay analyzes F# projects and runs registered tests under a locked policy.
It records which evidence supports the verdict and which evidence remains missing.
The analyzer uses FSharp.Compiler.Service, syntax checks and project graphs on .NET 11.

## Start here

**Did the required tests run?** Compare [two receipts from one approval workflow](docs/getting-started/first-verification.md).
Then see [why a passing suite missed a defect](docs/explanations/passing-mutant.md).

| I want to… | Start with |
| --- | --- |
| Try the packaged tool | [Small approval sample](playground/refresh/README.md) |
| Investigate a result | [Receipt guide](docs/reference/receipts.md) or [repair steps](docs/how-to/investigate.md) |
| Work through a PostgreSQL example | [Choose a playground](docs/playground.md) |
| Understand the design | [Architecture](ARCHITECTURE.md) and [documentation index](docs/README.md) |

Use the [locked policy](fsassay-policy.lock.json) to identify which rules count for this checkout.
The catalogue below includes historical entries.

## Evidence-bounded authority

The catalog contains 93 rule identifiers.
It lists 35 marked `Implemented`, 22 `Dummy`, and 36 `Prototype`.
The current policy admits **zero blocking and zero advisory rules**.
The [rule audit](docs/refresh/rule-audit.md) records the individual decisions.
The [M3 admission record](docs/contracts/M3-SHAPE-RULE-ADMISSION.md) explains why the 21 historical admissions no longer count.

Use [Shape New](docs/contracts/SHAPE-NEW-v1.md) for new code.
Use [Shape Converge](docs/contracts/SHAPE-CONVERGE-v1.md) for migration.
A clean scan cannot certify purity, correctness, security or readiness for production.

The [authority contract](docs/contracts/AUTHORITY-CONTRACT-v1.md) defines four outcomes.
The [receipt guide](docs/reference/receipts.md) maps them to exits.
An invalid invocation exits 64. A successful help command exits zero without verifying a project.

## Build and verify

The pinned SDK is `11.0.100` with F# 11. The packaged runner requires
a .NET 11 runtime. Stable qualification
uses the bounded solution and locked package graph:

```bash
dotnet restore FsAssay.Stable.slnx --locked-mode
dotnet build FsAssay.Stable.slnx --no-restore --configuration Release
bash eng/run-stable-tests.sh ordinary
```

Run the CLI against a project or directory:

```bash
dotnet run --project FsAssay.Runner/FsAssay.Runner.fsproj -- ./MyProject
```

Run only explicitly declared files and write canonical JSON:

```bash
fsassay ./MyProject --files ./MyProject/A.fs,./MyProject/B.fs --out-json artifacts/result.json
```

Consumer commands on the packaged CLI are:

```bash
fsassay help
fsassay doctor
fsassay explain FSA-C02
fsassay --out-json artifacts/result.json --out-sarif artifacts/result.sarif ./MyProject
fsassay --docs artifacts/rules
```

`help`, `--help` and `-h` show the same instructions.
`doctor` reports local toolchain identities. `explain` describes a catalogue rule.
`--docs` writes the catalogue. None of these commands verifies a project.

Ordinary target invocation and `check` leave required tests unexecuted.
`verify` and `assess` execute registered tests. Only run them on trusted projects.
The [test adapter contract](docs/handoff/WP3_TEST_ADAPTERS.md) describes the supported reports.
`.fsassayrc` selects source boundaries. The policy lock defines required evidence.
See [configuration and repair](docs/refresh/usage.md) for defaults and invalid settings.

M4 qualifies installation from a local candidate feed without publishing it:

```bash
dotnet new tool-manifest
dotnet tool install FsAssay.Cli --version 1.0.4 --source /path/to/local/feed
dotnet tool run fsassay -- doctor
dotnet tool uninstall FsAssay.Cli
```

Analysis runs offline by default without telemetry or source uploads.
Package installation and restore may contact configured feeds.
The explicit `--serve` listener falls outside offline analysis.

## Refresh verification and security

The [refresh retrospective](docs/refresh/retrospective.md) records qualification and a SQLite dependency repair.
The [security adapter](docs/refresh/security.md) retains the independent SecurityAssay verdict.

```sh
fsassay verify --out-json artifacts/verified.json --assessment-json artifacts/assessment.json MyApplication.slnx
fsassay security /absolute/security-request.json /absolute/fresh-evidence
bash eng/qualify-refresh.sh artifacts/refresh/my-fresh-qualification
```

## Playground and investigations

Browse the [playground index](playground/README.md) for the packaged consumer and experimental examples.
Run `dotnet fsi --warnaserror+ --exec playground/decision-assist/Run.fsx` to compare test selections.
The six cases include invalid candidates and failed baselines.
Advice cannot change an analyzer verdict.

## Product identity and boundaries

The inherited version is `1.0.4`. Use revision and archive identities to distinguish builds.

| Historical stage | Source revision | Change |
| --- | --- | --- |
| Read-only baseline | `1f25f3088a4a6fb7db980410bc5a2a767de57f2e` | Original import. |
| M1 | `f773b3090ffd86cb5600fdaf3aca20ec9cc19606` | Qualification repair. |
| M2 | `13e2314ec8676aaf224440d6a46d3196ac84d2ef` | Draft authority contract and deterministic receipt. |
| M3 | `8da5c3305489d0ac4d07339c400b5fdd7ebed1b1` | Shape, classification and baseline governance. |

M4 qualified a local candidate without publishing it.
That candidate included the license, README, commit and SourceLink metadata.
It had an independent build comparison and a separate provenance attestation.
The unsigned package limitation remains in the M4 record under `NU3004`.

The stable qualification covers the analyzer and CLI runner.
The plugin build supplies regression evidence only.
See [product boundaries](docs/PRODUCT-BOUNDARIES.md) for frozen experiments.

## Scope

Heuristics can miss defects or report false positives. Each test covers specific behavior.
See the [Apache 2.0 license](LICENSE).

## Estate evidence

The estate plan targets `FsAssay.Stable.slnx` with SDK `11.0.100`. It
restores locked dependencies, builds the solution, and retains the raw
`verify` receipt and TRX evidence. Keep an ordinary `check` result with its
`notRun` test evidence when you need the analysis-only comparison. The
current policy has zero blocking and zero advisory admissions.
