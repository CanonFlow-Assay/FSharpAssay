# WP2 finding identity and actionable scope

WP2 starts from reviewed WP1 integration commit `40205927b743c4fdaf51519499dbf5d75a9418d9`, tree `f8e9c10ae4bf6f666b3ca6cd249ab5abc03dbb62`. The original producer receipt and its SARIF replayed byte for byte on the pinned SwaggerProvider source. An instrumented copy logged the evaluated project, target, source, complete range, and rule for every emission.

## Original repeated rows

| Measurement | Count |
| --- | ---: |
| Original findings | 13,860 |
| Distinct rows in the legacy projection | 4,200 |
| Legacy repeats explained by extra project or target contexts | 9,584 |
| Legacy repeats explained by different end locations within a context | 76 |
| Repeated full observations in the same context | 0 |

`ProvidedTypes.fs` is linked by two projects. Each project evaluates `net10.0`
and `netstandard2.0`, so one source-level range can legitimately appear in four
contexts. The workspace graph produced two observations. Each had a specific
physical source, and neither contributed a repeated row. The raw trace and
classification ledger in the PR evidence record the calculation for each
repeated projection. All eight repeated WP0 projections also match positions
where the WP1 trace records multiple end locations within a project target.

## Evidence shape

The JSON receipt retains its authority schema and exposes `observation.id`
with the version and coordinates under `findings[].observation`. SARIF carries
the same ID as `partialFingerprints.fsAssayObservation`, the complete range,
and the observation payload. Human-readable output identifies the file, project
and target where available, and the end location for each observation.

The CLI coalesces identical built-in emissions within a file evaluation. It
retains distinct project targets, complete ranges and graph or plugin emissions.
When identical coordinates remain without sufficient evidence of equivalence,
each retained emission has a deterministic ordinal. Scope summaries derive
from the same source and finding rows in JSON, SARIF and the console.

The source origin is independent of the coverage disposition. Evaluated Paket
metadata identifies linked third-party sources. Generated and policy-excluded
entries stay in the receipt. Workspace-only observations retain their actual
source when the graph supplies one. The named-enum repair applies to constants
that FCS types as an enum and that source code names as a literal enum member.
Numeric literals and numeric enum conversions retain their observations.
The development replay removed 554 `FSA-AI10` observations through this rule
repair. The identity projection removed zero SwaggerProvider observations as
duplicates. The retained policy and the 39/40 coverage measurement continue to
determine what the case establishes.

The observation identity and summary calculations operate on immutable values.
The CLI and MSBuild adapters collect evaluated source membership, source text
metadata and physical diagnostic locations before normalization.

## Requalification and review

Use the pinned SDKs and offline environment in the [WP1 replay guide](WP1_WORKSPACE_COVERAGE.md). Restore and build the locked release graph. Run the ordinary and direct stable entry points, the eight package gates, registered verification with fresh artifacts, the changed F# scope check, and the full self-audit. Use `--configuration Release` for the pinned SwaggerProvider case. Independently restore and build two clean roots, compare the JSON and SARIF bytes, and check the scope summaries and each observation ID against the console and SARIF output. Retain the original VSTest report and the registered producer result.

Kimi can reproduce the original context trace, the observation identity tests,
and both SwaggerProvider runs from the commands and receipts attached to the
WP2 pull request.
