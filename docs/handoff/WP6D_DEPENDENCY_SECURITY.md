# WP6D dependency and security qualification

The packet starts at integration merge
`bbbc7ad3e665cd70589f76255dbec09adb48dc0c`, tree
`f3cd0e90cc65531fa05cc27ee491908c9920d256`. FsAssay analysis and
SecurityAssay evaluation retain independent receipts and outcomes.

## Frozen behavior

The inventory reconciled 20 tracked lock files with their Git blobs.
Four use NuGet format 1 and 16 use format 2. A file-only restore of the
Refresh application accepted the original format 1 bytes. Stale project
requests against both formats returned NU1004. The required-lock gate
rejected a missing tracked lock.

The historical request refused a changed evaluator DLL. The replay used
a clean SecurityAssay build and the preserved local scanner image,
catalogue, policy and November 15 database. NuGet format 1 and npm
format 3 executed all three scanners at the recorded historical instant.
The standard policy returned `Fail` for an observed High dependency
finding and for a redacted synthetic Critical detector fixture.

The frozen adapter returned exit 0 when a fixture policy blocking only
Critical findings produced a scoped M0 `Pass` with a High finding. Two
isolated protocol fault controls returned exit 0 with missing scanner
evidence or an inspection digest different from the scanned bytes.
These controls exercise the adapter contract separately from actual
scanner runs.

## Candidate gate

The adapter keeps the original scanner receipt and reports a separate
`securityDecision`. It blocks High and Critical findings and preserves
native tool failure precedence. It checks the inspection's receipt
digest against the parsed bytes and the file after inspection. A
claimed `Pass` requires declared inputs, completed Gitleaks, Syft and
Grype observations, and empty missing-evidence and tool-failure arrays.

Malformed, absent and contradictory locks preserve native
`Inconclusive` evidence. When inspection cannot bind the declared
inputs, the adapter reports `ToolFailure`. The exact candidate's
package-producing NuGet format 2 locks remain unsupported by the
security evaluator. A current-time run also records an expired database
freshness window. Both conditions block the required release-security
check. Historical fixture success applies to its own inputs and time.

The evidence includes file-only restore and an ordinary packaged FsAssay
analysis with no security scanner invocation, plus actual scanner
creation and inspection under the pinned offline image. Restore,
provisioning and evaluation have separate evidence. The scanner parses
declared lock metadata and known matches. Native and transitive
deployment coverage outside those declared inputs requires separate
evidence.

## Release procedure draft

1. Pin the candidate commit, tree, unsigned package digest and package
   inventory. Reconcile independent builds and the exact consumer
   receipts before moving the artifact into the release process.
2. Supply complete security coverage for the release dependency set
   with an approved database at the release evaluation time. Require the
   scoped security gate to pass with no High or Critical findings.
3. After owner approval, load the approved author signing identity on
   the designated signing host. The pinned SDK supports
   `dotnet nuget sign` with `--output` to stage signed bytes separately
   from the unsigned qualification artifact. Record the approved signer
   fingerprint, timestamp and digest of the resulting archive.
4. Verify the staged bytes with `dotnet nuget verify --all` and the
   approved certificate fingerprint. Match the signed artifact and
   unsigned source/package record through their bound identities.
5. The existing M7 hosted workflow documents build provenance and subject
   verification. Bind the digest to the exact artifact covered by that
   attestation and verify the repository, workflow and candidate commit.
   The locally installed GitHub CLI lacks the attestation subcommand.

The unsigned archive check and command help are retained with the
qualification evidence. Signing, attestation execution, publication and
release decisions belong to the owner workflow.
