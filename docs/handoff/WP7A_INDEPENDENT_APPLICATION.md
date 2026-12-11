# WP7A independent-application qualification

The packet starts at FSharpAssay integration
`a6f6de39236a52adbb136d90756b96b6e531eac2`, tree
`e2dc632b7335a420cbc6723f1e6077a7bfd34693`. This packet assesses the
candidate for review while the release-security gate remains open.
[Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/20#issuecomment-235)

## Frozen application

Sonde is an Open Knowledge Format probe CLI with a functional core, a
command-line adapter and an end-to-end test project. Use the existing
local checkout at `/home/arun/Developer/CanonFlow-Engineering/sonde`,
commit `e9795e88485bb9c1386439a36af7a5a2dd932a15`, tree
`eff0f38f746e99bf118330efc4d589e1ed961026`, and target `Sonde.slnx`.
Its first commit was recorded on 10 December 2026. The last WP4 rule
qualification merge `242641af4a8f6e7701de0e9af630ffa3a07d8099` was
recorded on 9 December. The WP4 handoffs and fixture inventory contain no
Sonde reference. This is an independent application from a local Git
checkout.

Retain Sonde's .NET 10.0.115 SDK and `net10.0` target. Use .NET
11.0.100 for the FsAssay producer. Keep Sonde's original package locks,
`.fsassayrc`, policy, three project files and F# test sources in the
native baseline. The evidence pack records the configuration hashes,
file-only source and runtime identities. The test fixture uses local
HTTP and a temporary SQLite database.

## Native baseline

Locked restore and the Release build succeeded. Both VSTest and the
original direct executable ran 17 tests and passed 17. The independently
packed integration build analyzed 14/14 F# files across three projects.
Its `check` returned Inconclusive with exit 2 because required tests
were unexecuted. Its `verify` returned ToolFailure with exit 3. The
test executable emitted TRX, and FsAssay rejected it for a missing
execution window. The native result remains part of the qualification.

The separate protocol fixture selects the existing FsAssay
`xunit-v3-xml` producer with xUnit.v3 4.0.3 in disposable checkouts.
It carries the original application and test source bytes, the same
SDK and target framework, and the original minimum test count. Its
project, lock and policy changes are recorded in the evidence. The
fixture verifies the supported producer boundary in the application
context.

## Replay and assessment

In each checkout, restore from a file-only feed and build Release before
calling the separately installed candidate. Give `verify` a fresh
test-artifact directory. Run the native and protocol-fixture checks in
two clean checkout roots and compare complete JSON and SARIF for each
route. Retain test report bytes and project and source counts alongside
the normalized receipts.

Use disposable Git commits for the deliberate failing, zero-test,
skipped, mixed failure/skip, invalid-source and unsupported-producer
fixtures. Re-submit an earlier report directory to the freshness gate
and challenge the receipt validator with one field changed in a valid
receipt. The review evidence includes these raw inputs and outcomes.

Preserve the retained producer and package gates, SwaggerProvider
coverage and adapter outcomes, and both SecurityAssay evaluation
times. The approved historical database reported 24 High and two
Medium findings against the original FSharpAssay format-2 locks.
Current-time evaluation of the same locks stays Inconclusive for
database freshness. Arun retains the release and security decisions.
