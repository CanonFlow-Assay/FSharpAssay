# WP4 architecture graph frozen qualification

The producer baseline is the previous reviewed package. Its tree
`655f86b24e5037cb87efdfad879c5a07fda4029e` was integrated at `213de801aa4249377074463907101a5a24b7e078`.
The raw baseline retains the package, compiler, evaluated edges, legacy layer
matches, findings and each command exit before analyzer edits.

## Evaluated graph

The CLI project graph uses evaluated F# modules. A typed expression can
refer to a module in the same evaluation or a module in a directly
referenced F# project evaluation matched by its compiler reference path.
The referenced module must also have a scanned implementation declaration.
The source project and target framework accompany every finding.

Child modules own their own edges. Module names are matched exactly.
Repeated uses of one target module contribute one directed edge. Distinct
edges and project-target evaluations remain distinct. Local recursion
within one module is outside inter-module analysis. An explicit self-loop
in the graph model forms a cycle, as does a path through separate modules
back to its starting point. An incoming path alone leaves the caller
outside the cycle.

## Layer mapping

The first recognized complete segment in the compiler module name selects
the layer. Segment matching is case-insensitive. A substring inside
`DomainPortrait`, `Metadata` or a nested module name has no special
meaning.

| Layer from inner to outer | Segments |
| --- | --- |
| Domain | Domain |
| Service | Service |
| Infrastructure | Infrastructure, Infra, Data, DB |
| API | API, Controller |
| ONDC | ONDC |

FSA-ARCH01 observes a Domain-to-Infrastructure edge. FSA-ARCH02 observes
an inner-to-outer edge between mapped layers. Both can apply at one
location. Equal layers, outer-to-inner edges and unknown layer names
fall outside the layer checks. FSA2017 checks directed cycles regardless
of the layer names.

Graph checks describe dependency direction across both core and shell
modules. Changing the profile or declaring a shell project or namespace
still controls file-level rules. It leaves a typed architecture edge
visible when both endpoints are in the evaluated graph.

## Inputs and controls

The [frozen matrix](expectations.json) binds source, project, target,
declaration line and expected count by rule. The two linked evaluations
compile the same file with opposite conditional edges. The independent
[SwaggerProvider anchors](held-out.json) bind unchanged first-party and
Paket-linked modules and selected typed edges.

Materialize each `.fixture` file without its last extension. Run
`dotnet restore Qualification.slnx --locked-mode` and
`dotnet build Qualification.slnx -c Release --no-restore` with the pinned
SDK. Run `GraphDriver.dll` for each target. Scan the solution with the
installed local package three times in each of two independent roots,
then compare JSON and SARIF bytes. Replay with the shell profile and
without selectors to verify the graph boundary. The stable regression
also exercises explicit self-loops, duplicate edges and unreachable
or incoming vertices.

The rule evidence is experimental with zero blocking or advisory
admissions. FSA2016 remains dummy. The claim is bounded to the evaluated
module graph and the declared layer names. Live editor behavior requires
a supported host.
