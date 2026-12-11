# FSA-C05

**Incomplete Pattern Match (FS0025)**

Catalogue severity Major. Policy class experimental. Related rule FSA-F02.

## Normative scope

FSA-C05 projects F# compiler diagnostic FS0025 from the diagnostics supplied
for an analyzed file. On the CLI a finding uses the compiler range and keeps
its evaluated project and target framework. Separate target evaluations keep
separate observations. This is a compiler-backed observation about a match
that can leave an input unmatched. An unmatched input can raise
`MatchFailureException`.

The same projection applies to compiler-reported union, list, Boolean,
integer, enum, guarded, null, and active patterns. The held-out corpus also
exercises function patterns and `match!`. Compiler diagnostic FS0025 governs
the projection across these forms.

## Boundaries and non-claims

- An analysis result describes the evaluated source, compiler configuration
  and target. Runtime reachability and domain completeness require separate
  evidence. For example, a wildcard can cover the current cases and absorb a
  future union case.
- Exception-handler coverage requires a separate assessment of which
  exceptions should propagate or be handled. The held-out `try/with` catches
  `FormatException` and lets `OverflowException` propagate. The compiler
  supplied zero FS0025 diagnostics for that handler on both targets, so the
  projection produced zero C05 findings.
- The compiler controls warning suppression and severity. The corpus
  preserves a partial match with `#nowarn "25"`. Both targets emitted zero
  FS0025 diagnostics for that source and the runtime control exercised the
  unmatched case.
- With `<WarningsAsErrors>25</WarningsAsErrors>`, the same 24 source/target
  diagnostics became build errors. The installed CLI analyzed eight files,
  marked the 12 affected files compiler-incomplete, and recorded incomplete
  C05 evidence. The build exited 1. The CLI check returned `Inconclusive`,
  exit 2, and zero C05 findings for that configuration.
- The editor SDK entry point forwards available check-file diagnostics to the
  same projection. An editor context without check-file results supplies an
  empty diagnostic list. Live editor-host parity, scheduling and diagnostic
  visibility are outside the executed qualification in this dossier.

## Remediation

Read the compiler's example of an uncovered input. Add a branch that follows
the caller's contract and test both the uncovered case and existing cases.
Returning a default value or adding a wildcard can change a failure into a
successful result. Explicit cases preserve the opportunity to review a new
union case. A wildcard can be justified for a deliberate fallback after
testing its behavior. Evaluate exception-handling changes separately.

## Held-out evidence

The [checked-in corpus](../../eng/fsa-c05) preserves the 20 reviewed sources,
the two .NET target frameworks and the frozen expectations from issue #7.
The compiled suite exercises 20 behavior controls per target and checkout.
In the ordinary configuration the installed CLI matched all 24 actual FS0025
warning locations and recorded zero extra C05 findings for the other 16
source/target cases. Six scans across two checkout roots analyzed all 20
sources and reproduced JSON and SARIF byte for byte. Each scan used strict
commit, tree and policy validation and canonical readback.

The frozen reviewer result remains **38/40**. Both differing expectations
were for `TryWith.fs`. The independent adjudication identifies them as
invalid expectations for an FS0025 projection and retains their original
values. The observed compiler-to-C05 result is **24/24**. [Independent review](http://localhost:3000/arun/FSharpAssay/issues/7)

Run the producer qualification from a clean committed checkout under the
pinned SDK 11.0.100 with the .NET 10 and .NET 11 reference packs and the
locked dependencies available. Use a fresh directory for each run.

```sh
dotnet fsi --warnaserror+ --exec eng/qualify-refresh.fsx <fresh-package-evidence>
dotnet fsi --warnaserror+ --exec eng/qualify-fsa-c05.fsx <fresh-package-evidence> <fresh-c05-evidence>
```

The second command uses the installed package from the first command. It
retains the compiler logs, raw JSON and SARIF, frozen matrix, both target
assemblies' behavior results and the warning-as-error control. The replay
exits 0 after checking the recorded adjudication and exact diagnostic
projection. The analysis receipts remain `Inconclusive` with the registered
suite `notRun`. The dossier covers the recorded fixtures and runtime and
compiler configuration. Human Gate C admission requires a separate decision.
