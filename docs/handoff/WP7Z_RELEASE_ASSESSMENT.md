# WP7Z release-candidate assessment

**Technical qualification passed for the declared local scope.** Independent review and owner integration are
pending. WP7Z does not authorize production release.

The qualification subject is FsAssay.Cli 1.0.4 from integration
`4099ecbfc711b0551e868a885e54287d8dea7cb0`, tree
`958b8fd3a1e1e0cd0bb5a19b4e6ebe2504528375`. This assessment records that
commit's runtime evidence. The WP7Z branch is documentation and its
review head has a separate identity. [Owner assignment](http://localhost:3000/arun/FSharpAssay/pulls/23#issuecomment-265)

| Release binding | Verified identity |
| --- | --- |
| Exact locally installed archive for security, scale and independent consumers | FsAssay.Cli 1.0.4, raw SHA-256 `d3a6d48241f40a944bda784d421b75396a34ea4cd6a05d301601993908bfcf34` |
| Normalized archive SHA-256 | `ab6e57371587a350db642877e8f6da1c75abc67bb5a16cbae6dce83d7ae2380e` |
| Pinned producer toolchain | SDK `11.0.100`, runtime `11.0.0`, FCS `43.13.404.0` |
| Registered policy SHA-256 | `490d1c02e3a09bd52ef3eb51ccd11b8cb3f391009de538789bf67ec6617c1c9c` |
| Fresh Grype database | Built `2026-12-10T06:26:23Z`, SHA-256 `b747d548f89fe9f87f82a1245cc1cc176361853749e1081f23565f126657e6e9` |

The selected package is unsigned and unpublished. Its checksum binds its
bytes to this evidence. Hashes are not signatures or provenance. Signing,
provenance and publication require separate owner decisions.
[Consolidated evidence index](WP7Z_EVIDENCE_INDEX.md)

## Qualification and determinism

| Gate | Observed result |
| --- | --- |
| Locked restore and clean Release build | Both exited 0. |
| Stable ordinary, direct and package qualification | Both stable routes passed 155/155. All eight package gates passed. |
| Registered FsAssay verification | `Pass`, authoritative `true`. 155 tests passed. 39/39 eligible sources analyzed. |
| Strict and canonical receipt validation | 41 pinned receipts passed. This includes the preserved non-pass and cancellation outcomes. |
| Three scans in each of two independent checkout roots | All six complete JSON/SARIF pairs are byte-identical. Each check returned Inconclusive for required tests not run, with all 39 eligible sources analyzed and unique observation identities. |
| Packaged registered verification in those two roots | Both roots returned authoritative Pass with 155/155 and byte-identical JSON/SARIF. |
| Cross-root package reproducibility | All unequal-root package members, including both DLLs and PDBs, matched. Raw ZIP bytes differ. The normalized archives and the separately produced qualifier archive are byte-identical. |
| Offline installation and rollback | The exact installed release package passed the loopback-only consumer with 13/13. The socket-denied control retained Fail. Three fresh installation stages passed and seven negative rollback controls refused execution. |

Static analysis and verified test execution have separate meanings.
The six canonical checks and the full-solution audit preserve the
registered suite's unexecuted status. The full audit analyzed 42/42 eligible sources, recorded two unsupported project shapes, and returned Inconclusive. The supported
verification target is `FsAssay.Stable.slnx`. Policy, commit, tree,
package, source and test-producer bindings accompany the receipts.
[Producer and package evidence](WP7Z_EVIDENCE_INDEX.md#final-release-evidence)

## Current-time security

At `2026-12-11T05:46:42Z`, the offline replay of the declared Analyzer and
Runner NuGet locks returned **Pass** (exit 0).
Observed zero findings, with 0 missing-evidence entries and 0 tool failures. Scanner results were gitleaks Completed, syft Completed, grype Completed. The evaluator, scanner image, and policy use the
reviewed WP6F pins. The database was 23.339 hours old under the
five-day limit. High and Critical findings block this scope. Pkcs and Xml
were both resolved to 9.0.21 and the installed payload matched the reviewed
NuGet bytes. The database files were hash-checked before and after execution.

The earlier historical 24 High and two Medium findings, the then-stale
current-time Inconclusive, and the fresh vulnerable WP6F Fail remain
historical evidence. The first WP7Z invocation produced ToolFailure
because the manifest path traversed a symlink. The repeated scan used a
regular directory and the same manifest bytes, policy, and database.
The two results have separate evidence records.
[Security evidence](WP7Z_EVIDENCE_INDEX.md#final-release-evidence)

## Reliability and scale

The current two-worker registered sample recorded **98.10 seconds** and **8151.95 MiB** sampled aggregate peak RSS across 688 concurrent samples. The envelope result is **Pass**. The monitor recorded no surviving adopted process after cleanup.

The budget applies to the registered stable workload on the profiled Linux
host. The monitor records elapsed time, CPU, sampled aggregate resident
memory, process ownership and state growth. Aggregate RSS can count shared
pages more than once. WP5's earlier 17.3 GiB overlap incident and the WP5B
reduction remain preserved. The retained WP5 corpus includes a 1,010-file
synthetic case. Arun's 115-second and 11,008-MiB envelope applies to the
two-worker registered workload. [Owner budget decision](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-256)

The current process controls preserve ENOMEM, deadline and RSS
interruption, escaped-child cleanup, and simulated native cleanup refusal
with recovery. During actual compilation on the retained synthetic
fixture, SIGTERM produced an incomplete Inconclusive receipt and SIGKILL
left no receipt. The original WP0 intermittent test remains an
authoritative historical Fail. WP0F attributed it as **Inconclusive**.
The separately reproduced WP1 working-directory incident and the
root-commit Git control keep their own evidence.
[Scale and cleanup evidence](WP7Z_EVIDENCE_INDEX.md#final-release-evidence)
· [WP0F dossier](WP0F_ORIGINAL_FAILURE_FORENSICS.md)

PythonAssay returned Pass for the benchmark domain. Its lexical scan of
the temporary replay adapters returned Fail with 77 observations on
assertions, exceptions and I/O. That raw result accompanies the executed
process evidence in the scale archive.

## Retained application outcomes and limits

- SwaggerProvider's two rooted checks analyzed 39/40 files with
  byte-identical JSON and SARIF. The remaining signature file participates
  in compilation and lacks implementation-tree evidence. The legacy route
  retains ToolFailure for missing TRX. The opt-in xUnit route ran 603 passed
  and one skipped and remains non-authoritative Inconclusive.
- Sonde's native runs retain ToolFailure for a missing TRX execution window
  even though the report has 17 passed tests. The existing test-only xUnit
  fixture preserves the F# source and verified 17/17 in both roots.
  The six adversarial scenarios and the stale-output/refused receipt
  controls retain their native outcomes.
- The catalogue has **35 experimental, 36 prototype and 22 dummy rules**.
  Arun's Human Gate C decision admits **zero blocking and zero advisory**
  rules. Rule dossiers describe bounded cases. The rules and the catalogue
  confer no production authority.
- F# signatures can be compiler inputs without implementation-tree
  evidence. Script coverage for `.fsx` is incomplete. The local acceptance
  record does not qualify a live editor host or general workspace support.
  Desktop and TypeGym remain unsupported in the audit. Web, MCP,
  extension and other platform coverage are outside this qualification.
- Report replacement is atomic per file and nontransactional across the
  set. Forced termination can leave outputs absent and synchronous workspace
  work can defer cooperative cancellation. The release security Pass covers
  the two declared locks at the recorded instant.

[SwaggerProvider and Sonde evidence](WP7Z_EVIDENCE_INDEX.md#final-release-evidence)
· [Zero-admission decision](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-255)
