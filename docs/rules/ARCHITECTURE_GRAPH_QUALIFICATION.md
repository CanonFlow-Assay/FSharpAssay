# WP4 architecture graph qualification

[FSA2017](FSA2017.md), [FSA-ARCH01](FSA-ARCH01.md), and
[FSA-ARCH02](FSA-ARCH02.md) provide experimental observations with zero
blocking or advisory admissions. FSA2016 remains dummy.

## Scope

The qualified CLI path builds a directed graph from scanned, evaluated
F# modules. The source vertex is the module in a specific project and
target framework. The edge uses a typed expression’s declaring module
and resolves it in the same evaluation or through the exact compiler
output path of an evaluated F# project reference. The destination must
have a scanned module declaration. References in child modules belong
to their own vertices.

FSA2017 produces one observation at each module on a directed cycle.
An explicit self-loop qualifies in the graph model. Ordinary recursion
inside one F# module creates no inter-module edge. A path into a cycle
does not place its source on the cycle.

FSA-ARCH01 observes a directed Domain-to-Infrastructure edge. FSA-ARCH02
observes an edge from an inner layer to an outer layer. Both rules can
apply to one edge. Complete, case-insensitive name segments define the
[fixed layer order](../../eng/architecture-graph/README.md#layer-mapping).
The first recognized segment controls the module, including nested
module names. Same-layer, downward and unknown-layer edges do not emit
layer observations.

One referenced destination supplies one edge, even when the module calls
it several times. Two distinct destinations can produce separate findings
at one declaration range. They have separate emission identities. Linked
source retains its project and target identities. The graph still spans
core and shell, while configured profiles govern file-level checks. No
scope exclusions or rule suppressions were added for this qualification.

## Reproduced baseline

The [frozen inputs](../../eng/architecture-graph/README.md) precede analyzer
edits at `c2e11fb658ae57e6c9ccf3d0dec4033d97976d8d`. The PR #12 package built the
four-project fixture for both targets and ran 25 compiled controls in
each. Its graph reduced the eight evaluations to one name-keyed view and
emitted 33 workspace-graph observations. It duplicated cycle reports
that described the same vertex, missed the `Pair` to `PairExtra` cycle,
classified `DomainPortrait` and `Metadata` through substrings, and
treated `API → Infrastructure` as upward while missing the inverse.
The direct graph control yielded nine cycle emissions for four cyclic
vertices, including two emissions for its explicit self-loop.

The Release probe matched all 60 frozen source/project/target cases.
It produced 10 FSA2017, 14 FSA-ARCH01 and 20 FSA-ARCH02 rows. All 116
unrelated baseline observations retained their full records and IDs.
Architecture rows from the collapsed workspace graph now carry the
source path, project and target for their evaluated occurrences. Rule
codes, messages and declaration ranges are unchanged for matching
semantic events. The strict observation schema and validators are
unchanged. The PR carries the final package, raw before/after receipts,
determinism checks and fresh producer and retained-rule gates.

## Independently authored code

The [frozen SwaggerProvider anchors](../../eng/architecture-graph/held-out.json)
cover 28 evaluated locations across first-party and Paket-linked modules on
.NET 10 and .NET Standard 2.0. The compiler independently confirmed both
selected typed calls on both applicable targets. Those module anchors
have no architecture findings.

The replay also recovered a cycle between Paket-linked
`BinaryWriter` and `BinaryWriter.Codebuf`. The compiler resolves
`EmitTopCode` at line 11946 toward `Codebuf` and `formatCodeLabel` at
line 11349 toward `BinaryWriter`. The old prefix filter dropped the
first edge. This [adjudication](../../eng/architecture-graph/held-out-adjudication.json)
adds evidence alongside the frozen anchors. Two vertices in each of two
projects and two targets account for precisely eight new FSA2017
observations. All 12,822 existing observations in the core-profile
receipt retained their full records and IDs.

## Boundaries and remediation

This graph represents reached typed module references in the evaluated
scope. Namespace containers, type-only signatures, project references
without a corresponding typed module edge, imported binaries without an
evaluated source declaration, arbitrary class dependency graphs, dynamic
dispatch and reflection are outside the claim. Unreached compiler shapes
can hide edges. The legacy syntax-only or standalone graph APIs do not
supply the project and target context qualified here. Live editor
behavior was unexecuted. The host inventory found no installed F# editor
host.

A module cycle can reflect nested helpers, intentional mutual recursion
or generated and vendored code. Inspect direction, ownership, the actual
target and behavior before altering an edge. Moving types or introducing
ports can alter initialization order, dependency inversion and runtime
behavior. Retain the compiled controls when moving a boundary. The rule
does not establish a runtime recursion failure, dependency depth,
whole-repository architecture governance or production readiness.
