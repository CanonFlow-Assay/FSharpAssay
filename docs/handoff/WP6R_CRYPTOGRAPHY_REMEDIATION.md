# WP6R cryptography dependency remediation

WP6R updates System.Security.Cryptography.Pkcs and
System.Security.Cryptography.Xml from 9.0.0 to 9.0.21 on integration
`6882dedaa5b80d6c45cd5b026e07ed644408b23f`, tree
`d897b56023134becf1550c6fa48d2ff455175b1e`.
[Owner assignment](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-256)

## Before and change scope

The WP6F current-time assessment at 2026-12-11T02:16:40Z returned Fail,
exit 1, with 24 High and two Medium findings. Gitleaks, Syft and Grype
completed against the Analyzer and Runner NuGet locks. The database was
built at 2026-12-10T06:26:23Z. The policy blocks at High and allows five
days of database age. Grype identifies 9.0.21 as the common version that
addresses the reported findings in both packages.
[WP6F baseline and archive](http://localhost:3000/arun/FSharpAssay/pulls/21#issuecomment-249)

`Directory.Packages.props` declares the two package references and their
versions for FsAssay.Analyzers, the common project dependency. NuGet
regenerates the Analyzer, Desktop, Runner and Tests lock files. The two
packages are direct dependencies of the Analyzer and flow through the
existing project edges. A central transitive pinning trial also changed
Ionide resolution. That trial remains in the evidence. Scoped references
allow the original Ionide resolution and content hashes to stand.

The two archives were retrieved from the official NuGet file endpoint and
checked against their published SHA-512 metadata. The raw bytes and the
NuGet signed-package content hashes have separate bindings. The lock
comparison checks every tracked lock, including the Desktop Linux target.
There are no changed F# source files. Registered FsAssay verification
exercises the Release source scope with the updated dependency graph.

## Review evidence

The WP6R pull request carries the original Fail, exact restored and packaged
dependency identities, locked restore and Release build, both stable test
routes, eight package gates, registered verification, strict receipt
validation, and the relevant package, SwaggerProvider and Sonde replays.
The current-time offline security request keeps the reviewed WP6F evaluator,
scanner image, database and policy pins and declares the same two release
lock paths at the WP6R head. The Desktop and Tests locks also receive the
upgrade through their shared Analyzer reference.

Any High or Critical finding or incomplete security result blocks the
release assessment. WP7Z begins from the reviewed WP6R integration commit
and records the final production assessment and limitations.
