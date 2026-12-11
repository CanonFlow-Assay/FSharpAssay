# WP4 rule qualification

WP4 starts from the reviewed WP3 integration commit
`c991d073a2ce6dbea55eb131b1fefa202bc8eab4` and tree
`cd04ff786f8c0e6a956178b6eb088b1b3bf28831`. The installed WP3 package used
for this baseline was built from the identical reviewed tree.

The existing [rule inventory](../refresh/rule-audit.json) and
[M3 classification](../contracts/fsassay-rule-classification-v1.json) agree
with all 93 rule entries in the fresh baseline receipt. The locked Release
build passed without warnings. The stable solution scan analyzed 39 of 39
eligible files and returned `Inconclusive` with the required suite `notRun`.

| Policy class | Entries | Baseline rule evidence status |
| --- | ---: | --- |
| Experimental | 35 | `completed` |
| Prototype | 36 | `unavailable` |
| Dummy | 22 | `unavailable` |
| Blocking and advisory | 0 | No entries |

The baseline status records analyzer evidence availability for this scan.
Qualification of a rule requires its own dossier and executed specimens.

## First packaged pilot

The SDK-style .NET 11 fixture compiled all 11 files. The incomplete match
produced the expected compiler warning FS0025. FsAssay analyzed all 11 files
and returned `Inconclusive` with the required suite `notRun`. Two fixture
checkout roots produced byte-identical JSON and SARIF. The separate behavioral
checks exercised guarded option access, both partial option forms and both
match forms.

| Rule | Observed result |
| --- | --- |
| [FSA-C02](../rules/FSA-C02.md) | Five of seven expectations matched. The analyzer reported an immutable option accessed through `Option.get` after an `Option.isSome` guard and missed unchecked F# `option.Value`. The behavioral checks confirmed that the guard handled `None` and unchecked `option.Value` raised on `None`. |
| [FSA-C05](../rules/FSA-C05.md) | Four of four expectations matched. The finding projected the compiler's FS0025 warning. Complete and wildcard matches and an FS0025 lookalike in source text produced zero findings. |

The first fixture configuration requested a `core` project class. The loader
classified the project as `other`. The retained receipt records the unsupported
project, and the fresh pilot policy names `other` for that fixture.

| Receipt | SHA-256 |
| --- | --- |
| Integration baseline | `1df81b2536caccae6c83d99585df830d7b7f4cd650851a8aaf9755859c27409d` |
| Packaged pilot | `0a6b90766d596756b6b65facbcf3d4a83f1d946fa3864035639b8e9c83aef293` |

The kickoff archive retains the raw receipts, compiler output, specimen
source, commands, inventory and checksums.

## FSA-C05 review follow-up

The [FSA-C05 dossier](../rules/FSA-C05.md) incorporates the independently
reviewed corpus from issue #7. The title describes the FS0025 projection, and
the existing diagnostic identities survive the wording correction. The
producer replay retains the 38/40 frozen result and the exception-handler
adjudication alongside 24/24 compiler projection parity and the
warning-as-error control. Live editor-host parity is an explicit limit.

The focused [FSA-C02 dossier](../rules/FSA-C02.md) defines the typed guard and
property scope, preserves the pilot defects and describes the packaged replay.
Independent review of the updated dossier and Human Gate C are separate gates
in the [production handoff](FSASSAY_CODEX_PRODUCTION_HANDOFF.md#wp4--build-a-rule-qualification-pipeline).

The [direct domain-effect dossier](../rules/DOMAIN_EFFECTS_QUALIFICATION.md)
records the FSA2022 and FSA-C15 scope, retained baseline defects,
configured boundaries, packaged matrix and SwaggerProvider held-out corpus.

## FSA-C16 mutable collection qualification

The [FSA-C16 dossier](../rules/FSA-C16.md) records the counterfeited
framework constructor and missed public results from the PR #11 package.
The matrix distinguishes constructor ranges, public results backed by
compiler signatures, bounded local algorithms and collections exposed as
interfaces or wrapped values. It retains the explicit signature coverage
gap and the unexecuted editor host. Kimi reviews the scoped evidence and
Arun retains the authority decision.

## Architecture graph qualification

The [architecture dossier](../rules/ARCHITECTURE_GRAPH_QUALIFICATION.md)
records the FSA2017, FSA-ARCH01 and FSA-ARCH02 qualification. It retains
the collapsed baseline and scopes the candidate observations to evaluated
F# module edges with a declared layer order. The independently authored
writer cycle retains its project and target contexts. FSA2016 stays dummy.
