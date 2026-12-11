# FSA-C16 frozen qualification inputs

The producer baseline is the package built from the reviewed PR #11 tree
`df272883d7dde5c934829c531a666d4a53c2dc58`, integrated at
`623448ede7911b779972dc36335f2bcbd133722d`. The raw baseline records the producer package hash,
compiler diagnostics, exit codes, findings, JSON and SARIF before analyzer edits.

## Acceptance scope

- A visited typed constructor of .NET `Dictionary<_,_>`, `List<_>`,
  `HashSet<_>` or `ConcurrentDictionary<_,_>` yields one observation at the
  existing expression range. F# `ResizeArray<_>` denotes the .NET list.
  The defining type and framework assembly identity must agree. Bounded
  local allocations still yield constructor observations.
- A source-declared public module value, function, method or getter with
  one of those concrete types as its direct typed result yields an
  observation at the declaration. F# type abbreviations resolve to the
  underlying result. A matching signature must expose declarations in
  signature-controlled files. Construction and public result are separate
  occurrences, even on one line.
- A private or internal API, an implementation-only symbol hidden by a
  signature, a compiler-lowered local function, a lookalike, a parameter-only
  use and a collection wrapped in another return type give no public-result
  observation. The cases also include interfaces, `obj`, closures, fields,
  ordinary F# lists, arrays and unlisted collections.
- The existing typed visitor, profile and configured core/shell selector
  behavior govern both forms. Shell selectors leave compiler and workspace
  evidence intact. Comments and strings carry no typed evidence.
- A public result describes an API type. Whether it returns a fresh object
  or an alias is a behavioral question. No alias, data flow or
  escape analysis is part of this qualification.

## Frozen inputs and execution

[expectations.json](expectations.json) pins expected counts at source and
line for every target. The fixture policy requests experimental C16 with
zero blocking and advisory entries. Producer and SwaggerProvider policies
retain their existing partitions.

Materialize each `.fixture` file without its final extension. Build
`Qualification.slnx` with the pinned SDK, `dotnet restore --locked-mode`
and `dotnet build --configuration Release --no-restore`. Run the built
`MutableDriver.dll` for each target. Run the installed `fsassay check` against
the solution three times in each of two independent fixture roots. Compare
JSON and SARIF bytes. A separate shell-only configuration exercises all
the same source files. The signature contributes to compilation and
symbol visibility. The signature file itself remains explicitly
compiler-incomplete for implementation-tree scanning.

[held-out.json](held-out.json) pins independently authored SwaggerProvider
and Paket-linked source bytes, including a compiler-lowered local and a
dictionary binding hidden by the project signature. Evaluate both targets
in each declared project. The complete prior application and domain-effect
receipts serve as identity controls beyond the frozen lines.
