# Release follow-up for cross-root package reproducibility

The Codex and Kimi packs from the reviewed WP5 source
`2c255c3ab8f41c30eb09a70359a1c0019801a368` differ in both
`FsAssay.Analyzers.dll` and `FsAssay.Runner.dll`. The archived zip
member comparison retains both DLL digests.

Two independently restored and built clean checkouts of integration
merge `e08c0b210270dca44aac2a8cc0f17858dbb70edf` at paths of equal
length produced identical member bytes. Their raw zip digests differ.
A probe at a substantially longer checkout path reproduced differences
in both DLLs. Its package manifest also differed in the generated
repository branch field. Package metadata normalization and PE member
comparison remain separate evidence.

Release qualification requires independently built archives from clean
roots with different path lengths and equivalent Git and toolchain
metadata. Retain the product member hashes and the normalized package
hash. The release owner retains the decision on the reproducibility
fix and NuGet publication.

## WP6A reproduction and correction

The retained defect reproduced at integration commit
`1cb137e582d24704ce4eca3a92501fd6a2d08464`, tree
`8c78643684e8790d87829025a8a54b18b9c57cf9`. Two detached checkouts of
78 and 260 characters used the same local Git origin, dependency inputs
and pinned SDK 11.0.100. Locked restores, Release builds, packs and
normalization completed. Raw and normalized comparisons both exited 1.
Only the two product DLL members differed.

The CodeView paths and Portable PDB checksum payloads agreed. Their
checksum-record offsets differed by 364 bytes in each DLL. That is twice
the checkout path length difference. The pinned compiler allocated debug
space from the original absolute PDB path before applying the path map.
Both the embedded-PDB and explicit relative-PDB trials reproduced the
DLL difference. The upstream PE writer sizes the portable debug record
from the mapped path. [F# compiler PE writer](https://github.com/dotnet/fsharp/blob/main/src/Compiler/AbstractIL/ilwrite.fs#L3723-L3737)

On the pinned SDK, the Release targets stage the two products' default
portable PDBs in separate temporary directories of equal path length.
The compiler maps those directories to stable symbol paths. After a
successful compile the targets move the PDBs into their normal intermediate
paths. The staging trial matched every raw and normalized package member
across checkouts of 84 and 266 characters. Both portable PDB files also
matched their pre-change bytes. The existing normalizer continues to
compare complete member content.

Repacking the same assembly on a named local branch changed only
`FsAssay.Cli.nuspec` before the correction. The CLI package uses its
declared repository URL and the source commit. It does not infer package
identity from the current branch name. Explicit branch metadata remains
a distinct package input. The repeat-package gate now also compares
normalized archives from independently restored and compiled unequal
roots, including a named-branch checkout.

The qualification binds the installed archive hash, product member hashes
and offline consumer receipt separately. Raw zip identity is reported
separately because the existing normalizer handles container metadata.
The staging workaround applies to default portable Release symbols on
SDK 11.0.100. It requires a temporary directory short enough for the
fixed-length staging path and outside the source path maps. An interrupted
build can leave its isolated staging directory in the caller's temporary
storage. Qualification covers the tested Linux toolchain and portable
symbol path. Other host platforms, signing, rollback and the remaining
WP6 security and operational gates require separate evidence.
