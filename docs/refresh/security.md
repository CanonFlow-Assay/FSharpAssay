# FSharp SecurityAssay adapter

`fsassay security <request.json> <fresh-output>` calls SecurityAssay
`scan` and `advise` through an explicit .NET host. It checks the pinned
evaluator DLL, process exit, request inputs, and inspection digest for the
same receipt bytes. It writes the original receipt and inspection into
`fsharp-security.json`, alongside the native SBOM, SARIF, receipt and logs.
The result is independent of FsAssay analysis and rule admission.

The adapter exit follows `securityDecision.outcome`. High and Critical
findings block with `Fail` and exit 1 even when a scanner policy accepts
them. The original verdict and finding IDs are retained. `ToolFailure`
keeps precedence and exits 3. `Inconclusive` exits 2 when evidence is
incomplete and no blocking finding is established. A scanner `Pass`
requires declared inputs, all three completed scanner observations, and
no missing or failed evidence. A contradiction or receipt inspection
mismatch returns `ToolFailure`.

The request uses absolute paths and an explicit UTC evaluation instant. Duplicate/unknown fields, producer mismatches, reused output directories and symlinked request/output paths fail closed.

```json
{
  "schema": "fsharp-security-request/0.1",
  "dotnet": "/absolute/compatible-dotnet/dotnet",
  "engine": "/absolute/SecurityAssay.dll",
  "engineSha256": "<exact 64-character SHA-256 of SecurityAssay.dll>",
  "sourceRoot": "/absolute/FSharpApplication",
  "manifest": "/absolute/inputs.json",
  "policy": "/absolute/approved-policy/m0.json",
  "toolchain": "/absolute/approved-policy/toolchain.lock.json",
  "catalog": "/absolute/asvs/catalog.json",
  "bundle": "/absolute/approved-offline-bundle",
  "asOf": "2026-11-15T17:00:00Z"
}
```

The manifest is SecurityAssay's `security-assay-inputs/0.1` registry of
individual `source`, `config`, `nuget-lock`, or `npm-lock` files. Declare
F# source as `source`. Evaluation inspects local snapshots of the declared
bytes.

The reviewed evaluator accepts original NuGet format 1 and format 2 locks
and npm format 3 locks. Format 2 preserves the target framework, resolved
package, Direct, Transitive or CentralTransitive role, and SHA-512 integrity
from the declared lock. The full SBOM includes first-party projects. The
vulnerability input covers versioned dependencies with bound lock provenance.

WP6E uses the [evaluator lock](../../eng/securityassay-evaluator.lock.json).
It binds the integrated source tree, SDK, evaluator binaries and historical
policy, scanner and catalog inputs. The ordinary `security` command continues
to take the explicit evaluator hash from the caller's request. The [WP6E
dossier](../handoff/WP6E_NUGET_FORMAT2_SECURITY.md) records the historical
finding counts and current-time stale result. Current release security
requires an approved fresh database and coverage of the exact release scope.

Provisioning is a separate online operation using checksum-verified official scanner archives and a fresh database. Evaluation uses only the pinned local container image, disabled networking and declared-byte snapshots. This refresh uses a separate cache and policy copy under ignored artifacts; committed SecurityAssay policies and previous bundles are preserved. The exact SecurityAssay SDK is isolated from the F# SDK. Reproducing that historical preview toolchain does not assert current runtime support or production qualification.

For local integration controls run `dotnet fsi --warnaserror+ --exec eng/qualify-refresh-security.fsx <request-directory> <fresh-output>`.
Supply `<case>.request.json` for `clean`, `secret`, `vulnerable`, `stale`,
`missing`, `format2-clean`, `format2` and `format2-stale`. The last two
requests declare the original Runner and Analyzer locks. Use the approved
historical instant for `format2` and an explicit current UTC instant for
`format2-stale`. The qualifier retains scanner outcomes, deterministic
repeats, and artifact and evaluator tamper controls. The secret fixture
uses a synthetic detector specimen.

Scanner M0 covers declared secrets, inventory and known vulnerability matches. It does not establish authorization, injection safety, cryptographic correctness, package publisher authenticity, complete ASVS compliance or application-security certification. A local receipt digest is integrity evidence, not a signature or independent attestation.
