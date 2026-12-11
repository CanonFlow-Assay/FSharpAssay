# FSA-C16 — Known mutable collection construction and public results

The diagnostic ID, Minor severity and message `Catalogue Violation: Direct
use of known mutable collection` are stable. The rule provides experimental
evidence for Shape New `SN-IMM`. The qualification lock requests C16 as
experimental. The inherited repository and application locks classify it as
prototype. Both blocking and advisory admission lists are empty.

## Normative scope

- A reached typed constructor of framework `Dictionary<_,_>`, `List<_>`,
  `HashSet<_>` or `ConcurrentDictionary<_,_>` reports at the constructor
  expression. The declaring type and its recognized framework assembly
  identity must match. `ResizeArray<_>` is a .NET list.
- A source-declared public module value, function, method or getter with a
  matching concrete result type reports at the declaration. An F# type
  abbreviation can resolve to the same framework type. A compiler symbol
  match in the public signature is required. Accessibility reported solely
  by an implementation symbol is insufficient for names hidden by an
  `.fsi`. Callers that supply only a typed implementation tree retain the
  constructor check.
- Construction and public result are two occurrences. A local collection
  used to calculate a scalar or produce a snapshot can still yield the
  constructor observation. The public-result observation describes a type
  available to callers. A fresh result and a returned alias share that
  static property.
- Existing profile and configuration rules apply. A shell project takes
  precedence over namespaces. A shell namespace takes precedence over
  a core project. A core namespace can select core within a project.
  With explicit selectors the classifier retains the existing core
  behavior at unmatched identities. Without selectors the configured
  profile applies. Source coverage and compiler evidence remain visible.

## Boundaries

The rule evaluates typed nodes from the existing traversal. Field and
record layouts, compiler-generated local functions, wrapped return types,
interfaces, erased values, callbacks as values, arrays, F# lists and
unlisted collections fall outside the direct-result scope. A parameter
that the API only reads gives no result observation. A comment, literal
or same-name application type supplies no framework symbol. Mutable
members through a generic constraint, field writes and collection mutation
calls can occur beyond this scope.

The detector performs no general alias, escape, data-flow or deep
immutability analysis. An interface or read-only view can still refer to a
mutable object. An empty finding set gives no proof about hidden mutation
or callers' observed behavior.

The executed CLI inputs use FSharp.Compiler.Service 43.13.404 and SDK
11.0.100. The fixture covers .NET 10 and .NET 11 references. The
independently authored SwaggerProvider sources exercise .NET 10 and
.NET Standard 2.0 references. The `.fsi` file participates in compilation
and determines exported symbols. The implementation-tree scanner reports
that signature file as compiler-incomplete. Live editor integration was
unexecuted. The host inventory found VS Code without an installed F# host.

## Remediation risks

When a caller should own its result, consider an immutable snapshot or a
documented copy. Verify equality and ordering, custom comparers, duplicate
handling, allocation, latency and the shared updates the caller expects.
Wrapping a collection in a read-only view can preserve aliasing. A
measured local algorithm, cache or framework adapter can need mutation.
Use the actual lifetime and caller contracts to decide whether it belongs
at a shell boundary.

## Executed evidence

The [frozen fixture, repeat procedure and held-out anchors](../../eng/fsa-c16/README.md)
were committed at `bced9de653930897661365b4146e135fd594509b` before analyzer
edits. The reviewed PR #11 package is the pre-change producer. An initial
fixture run matched 68 of 88 expected cases. The expanded frozen matrix
matched 74 of 96. Across both targets the baseline produced two counterfeit
constructor observations and missed 20 public-result observations.

The direct Release probe matched 96 of 96 cases. It kept all 76 genuine
baseline observations, including 14 C16 constructor observations. It
removed the two counterfeit observations and added the 20 public results.
Both fixture targets executed 29 compiled behavior checks each. These
include local duplicate handling, copy ownership, exposed aliases and a
read-only view observing mutation. The ordinary scan analyzed all ten
implementation files. Its separate signature evidence and unrun registered
suite kept the receipt `Inconclusive` at exit 2.

The direct Release held-out scan matched 74 of 74 source, project and
target expectations on unchanged SwaggerProvider code. All 12,822
observations and the JSON and SARIF bytes matched its prior core-profile
receipt. The PR records the independently installed candidate's package
hash, dual-root scans, preserved adapter outcomes and validation results.
Kimi's independent review is a separate evidence step.
