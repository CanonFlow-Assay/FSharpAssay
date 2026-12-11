# WP6E native NuGet format-2 security

The packet resumes at FSharpAssay integration
`5515b4bdde6779bb26b97586eea4468466522f79`, tree
`c0d9bc509498c26b16c6cdee759ca3f14855663e`. The earlier blocked claim
at `404b49ceb19f8edc9ea255373976f0464f55d434` remains in branch history.
[Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/19#issuecomment-225)

## Evaluator identity

The [evaluator lock](../../eng/securityassay-evaluator.lock.json) binds
SecurityAssay `31306b72a05a0715ae1e379cc6f42d9a29ffe623` and tree
`a4aaf5810dbd8db7615814536ee49a024066a146`. The tree matches Kimi's
reviewed commit `cde6113079d83297d3c6b87bb6801f3318055c9c`. Two clean
checkouts of the merge produced byte-identical evaluator and evidence-core
DLLs and PDBs with SDK 11.0.100 and the locked compiler path map.
[SecurityAssay review evidence](http://localhost:3000/arun/SecurityAssay/pulls/1#issuecomment-220)

Rebuild the evaluator in a clean detached checkout with the pinned SDK.
Use a file-only NuGet configuration for locked restore. Build Release
with `--no-restore` and the recorded path map. Compare both DLLs against
the evaluator lock before writing the requests.

```sh
project=src/SecurityAssay/SecurityAssay.csproj
dotnet restore "$project" --locked-mode --configfile "$FILE_ONLY_NUGET_CONFIG"
dotnet build "$project" -c Release --no-restore "-p:PathMap=$PWD=/_/SecurityAssay"
```

## Security evidence

The frozen evaluator returned `Inconclusive` with exit 2 for the original
Runner and Analyzer locks before starting any scanner. The WP6E gate uses
those exact Git-backed lock bytes. It expects `Fail` with exit 1 and 24 High
plus two Medium findings at `2026-11-15T17:03:58Z`. A current-time request
with the same files returns `Inconclusive` with exit 2 when the database
is stale. The approved database was built at `2026-11-15T06:19:39Z`.

SecurityAssay reads the original NuGet version-2 JSON. It preserves package
and framework identities, roles and integrity metadata in the SBOM, and
keeps provenance-bound first-party project references out of vulnerability
matching. The SecurityAssay receipt and the independent FSharpAssay security
decision both remain available for review. See the [replay procedure](../refresh/security.md).

The historical scan covers the declared locks and known vulnerabilities at
the pinned evaluation instant. Current release security remains open until
the owner authorizes a fresh database and verifies the full release scope.
