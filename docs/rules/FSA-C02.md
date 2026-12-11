# FSA-C02 · Partial reference-option access

FSA-C02 is a core-profile experimental observation. Its stable display message
is `Option.get / .Value Without Guard`. It retains its existing rule ID,
catalogue severity and relationship to FSA-C09. The approved blocking and
advisory lists remain empty.

## Normative scope

Report a typed call to FSharp.Core's `Option.get` or a reference option's
`.Value` getter when the analyzer lacks a recognized presence guard for its
operand. A type abbreviation of `option<'T>` has the same meaning. Resolve
the operation using its compiler symbol, owning entity and assembly. Ignore
`ValueOption.get`, `voption.Value`, unrelated `.Value` members (including
`Nullable<_>`, `Lazy<_>` and `KeyValuePair<_,_>`), lookalike declarations
and compiler-generated union payload extraction. Comments and string literals
carry no semantic evidence.

A guard applies to the same immutable local binding or parameter, identified by
the compiler symbol. A direct `Option.isSome value` or `value.IsSome` predicate
establishes presence in its true branch. A direct `Option.isNone value` or
`value.IsNone` establishes it in its false branch. Each branch inherits any
enclosing facts, including inside a closure that captures the immutable binding.
A short-circuit operand can be a selected branch of a compiler conditional.
The result branches of a compound predicate get no additional fact from that
compound predicate. A guard on a different binding, a mutable variable, a
module/member value, or a re-evaluated expression proves no presence.

The contract is limited to these typed conditional branches. Inference from
pattern tests, alias relationships, known initializers, pipeline arguments,
Boolean rewrites, assertions and caller contracts is outside the qualified
scope. A reported access can be safe under one of these invariants. The detector
result applies to visited typed expressions and the configured profile.

The visitor also evaluates C02 in a compiler-generated instance function of
a class when the parsed source has a class-local `let` binding with the same
identifier, the exact declaration range in that file and explicit arguments.
This path follows specific typed expression forms, including arrays used to
lower interpolation. It uses the same type, lexical-guard and profile checks
as ordinary analysis. Static class-local functions, function-valued bindings
without explicit arguments, synthesized bindings with no matching source and
analysis without a matching parse tree are outside the added scope. Ordinary
array traversal remains outside the qualified coverage.

A file counted as analyzed can contain unvisited declarations or expression
forms. Signatures, missing references, unsupported source shapes and compiler
failures can leave file evidence incomplete. The qualification target is the
packaged CLI and its pinned compiler configuration. Live editor-host parity
is unqualified.

## Behavior and repair

`Option.get None` raises `ArgumentException` and an instance `option.Value`
access raises `NullReferenceException` on `None` in the qualified runtimes.
Choose remediation based on how callers handle absence. Pattern binding can
reuse a presence check and extract its payload in one operation. `Option.bind`
can carry absence through an option-returning operation. Introducing a default
can change a failure into successful completion. Preserve exception behavior,
evaluation order and single-evaluation guarantees when required by callers.
An option guard proves the presence of the case. The payload can itself be null.

## Qualification inputs

The integrated baseline is `fbef00a14e256438405d07929295b1550a61e419`.
The corresponding pre-fix installed package reports the guarded access in
`GuardedGet.fs` and misses unchecked `.Value` in `OptionProperty.fs`. Its
unchanged `OptionGet.fs` finding is an identity anchor. The original JSON,
SARIF, commands, compiler output and executed behavior controls are retained
with the review evidence.

The [frozen matrix](../../eng/fsa-c02/expectations.json) identifies expected
finding lines per target and named negative specimens. The project pairs
presence guards, wrong branches, symbol and mutability boundaries, lookalikes,
framework properties, and a configured shell boundary with compiled behavior
controls. The [independently authored source manifest](../../eng/fsa-c02/held-out.json)
pins SwaggerProvider positions and distinguishes the original application policy
from a separate core-profile characterization for rule qualification.

The scope and expectations were committed at
`385b166d06b9ccc0f7ac9917f0243b6c1e723026` before editing the analyzer. The
first hostile fixture build bound the fully qualified calls to the actual
FSharp.Core module. The resulting behavior failure is retained. The corrected
fixture calls the lookalike from inside its own declaration. The frozen
file, target and finding-line expectations are unchanged.

## Reproduce the packaged qualification

Use the SDK pinned by the repository, .NET 10 and .NET 11 runtimes, and the
approved offline NuGet sources and package cache from the producer evidence.
Put the pinned `dotnet` and the system Git executable on `PATH`. Use a clean
candidate worktree and select new absolute output directories outside it.

```sh
export DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1 GIT_TERMINAL_PROMPT=0
dotnet restore FsAssay.slnx --locked-mode
dotnet build FsAssay.slnx --no-restore --configuration Release
dotnet fsi --warnaserror+ --exec eng/qualify-refresh.fsx "$package_evidence"
dotnet fsi --warnaserror+ --exec eng/qualify-fsa-c02.fsx "$package_evidence" "$c02_evidence"
dotnet fsi --warnaserror+ --exec eng/qualify-fsa-c02.fsx "$package_evidence" "$class_local_evidence" --class-locals
```

The C02 replay requires 38 observations at the frozen source, target and line
coordinates in each scan. It runs six installed-tool scans in two roots and
requires byte-identical JSON and SARIF. It validates the policy, fixture commit,
fixture tree and approved head before canonical readback. The two locked builds
treat compiler warnings as errors. The compiled executable runs 42 assertions
per target in each root. These results qualify the specified cases with the
pinned compiler and runtime combinations.

The held-out application replay keeps the existing 39/40 coverage boundary and
original producer outcomes under the application policy. The separate
`--profile core` replay loads the full solution to retain project and target
context. The original SwaggerProvider configuration and policy govern the
application replay.

The first held-out candidate matched six of eight frozen observation
expectations. The unchecked access at line 413 was missed on both targets.
FCS marks its containing function, `compileOperation`, as compiler-generated.
The existing declaration visitor skips that entire function. The results at
lines 247 and 314 therefore supply no independent evidence of guard recognition
or unrelated property identity. The access at line 667 is in a visited
declaration and appears on both targets. An exploratory array traversal added
512 unrelated observations and left line 413 uncovered. The frozen expectations,
both misses and the typed trace are retained for review. The packaged fixture
exercises the guard and framework cases in visited declarations.

### Class-local remediation

At integration commit `5ec31d114662e3360ecdbda8f1caead075e66633`, the
reviewed package reproduced 6/8 in two roots with byte-identical JSON and
SARIF. On both targets the compiler marks `compileOperation` as generated and
reports the same source range as the parsed class-local function. The C02-only
path recovers line 413 on both targets. The unchanged held-out manifest
matches 8/8. The two new SwaggerProvider observations are first-party C02
records. All 13,344 existing observation records retain their identities and
payloads. The project and source coverage remains 39/40.

The [class-local controls](../../eng/fsa-c02/class-locals/expectations.json)
require 14 observations across five analyzed sources on .NET 10 and .NET 11.
The old package reports two of these and misses the 12 class-local
observations. The candidate matches all 14 across six scans in two roots.
Both compiled assemblies execute 27 behavior controls per root. These cover
partial accesses, guard polarity and shadowing, interpolation, array elements,
framework and lookalike properties, shell scope and the retained static and
ordinary-array boundaries. The standalone regression uses `Lazy<int>` as its
framework control. The packaged project independently exercises
`Nullable<int>`.

Independent code and dossier review and any admission decision are separate
review outcomes. The [original 6/8 adjudication](../../eng/fsa-c02/held-out-adjudication.json) remains part of the [WP4 record](../handoff/WP4_RULE_QUALIFICATION.md).
