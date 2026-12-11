# Direct domain effects

This WP4 packet qualifies the direct known sinks of [FSA2022](FSA2022.md)
and [FSA-C15](FSA-C15.md) from integration commit
`468a689a49174e947fcfa79f797a5f9263268ecb`, tree
`441e4f32f6ce1272c756491b31c63e40571db8c4`. The
[frozen scope and matrices](../../eng/domain-effects/README.md) were committed
at `1abc2cf46ddca7900e268bf837de54eb907e98fc` before the analyzer changed.

Both rules are experimental under the qualification fixture policy. The
repository's inherited policy calls FSA2022 experimental and FSA-C15
prototype. The repository and held-out application locks keep those
reviewed class partitions. All exercised policies have zero blocking or
advisory admissions.

## Interpreting an observation

The rules observe typed calls and selected constructor overloads that
the existing expression visitor reaches. They qualify operations whose
declaring member and framework assembly match the named boundary. BCL
identity uses the assembly name and public key token reported by FCS.
FSA-C15's retained EF Core entries use the defining assembly name.

A source path or string literal gives no sink evidence. A reader over a
caller-supplied stream can sit over memory, a file or a network stream.
An `HttpClient` can use an injected handler that performs its own
transport. The rule examines the declared operation and any explicitly
qualified receiver type. It makes no transitive effect or runtime purity
claim. Review resource ownership, cancellation, exceptions and evaluation
order when moving an operation into an adapter or behind a port.

The package exercises both project and namespace selectors with three
projects. The separate shell-profile control uses the same source tree
and a configuration with no selectors. The existing classifier keeps
its documented core default for observations when selectors are present.
The suite exercises real file I/O in a temporary directory, an in-memory
stream and an injected HTTP handler within the fixture process.

## Retained defects and qualification

The baseline package analyzed all ten sources on .NET 10 and .NET 11.
Its selector matrix produced 148 FSA2022 and FSA-C15 observations. It
matched all 46 expected direct observations and produced 102 surplus
observations. These included path manipulation, in-memory adapters,
HTTP setup, explicit shell code and source-defined types named
`System.IO.File` and `DbContext`. Under the shell-profile control it
produced 132 FSA2022 observations. The raw baseline receipts are retained.

The first typed candidate missed `Files.fs:17` on both targets. FCS
declares `ReadByte` on `Stream` and reports the receiver as
`FileStream`. The retained diagnostic trace establishes both facts.
The candidate uses that immediate receiver type for selected inherited
file-backed stream operations. The first standalone regression also
exposed an `IDisposable` reference mismatch for `StreamReader` in
script-derived options. The standalone regression exercises constructor
selection, and the locked multi-target project retains the disposed
reader behavior controls.

The installed matrix requires 46 observations in each of six scans,
byte-identical JSON and SARIF across two roots, and 104 compiled controls.
The shell-profile control requires zero observations from these two rules
with all ten sources analyzed.

The independently authored [held-out corpus](../../eng/domain-effects/held-out.json)
fixes 32 line and project-target cases on the original SwaggerProvider
revision. It includes resolved HTTP sends, file metadata and reads, path
manipulation, HTTP request construction, stream adapters and a Paket-linked
file deletion. The replay retains prior raw receipts, reconciles the
targeted observation delta and checks every unrelated observation for
identity and payload equality. The direct replay matched all 32 cases
with 39/40 source coverage. It retained 12,822 existing observation
records, including the catalogue observations and FSA-F08, and removed
524 FSA2022 records. The removed records cover configured shell code
and operations outside the frozen typed-sink scope. Compiler, coverage
and test-adapter outcomes remain separate evidence.

## Replay and limits

With the pinned SDK, .NET 10 and .NET 11 runtimes, and offline package
inputs, run the following from a clean producer checkout. Use fresh
absolute evidence paths outside that checkout.

```sh
export DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1 GIT_TERMINAL_PROMPT=0
dotnet restore FsAssay.slnx --locked-mode
dotnet build FsAssay.slnx --no-restore --configuration Release
dotnet fsi --warnaserror+ --exec eng/qualify-refresh.fsx "$package_evidence"
dotnet fsi --warnaserror+ --exec eng/qualify-domain-effects.fsx "$package_evidence" "$domain_evidence"
```

The qualification uses the installed CLI. The editor extension inventory
contains no supported F# analyzer host, and editor integration remains
unexecuted. EF Core provider execution, unspecified libraries and
construction overloads, indirect effects, and sources or expression
shapes the compiler visitor does not reach remain outside the qualified
claim. Independent review and Human Gate C remain separate decisions.
