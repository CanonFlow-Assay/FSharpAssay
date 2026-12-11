# WP7Z consolidated evidence index

The package and runtime evidence is bound to integration commit
`4099ecbfc711b0551e868a885e54287d8dea7cb0`, tree
`958b8fd3a1e1e0cd0bb5a19b4e6ebe2504528375`. The documentation review head
is recorded separately in the attachment index. Each archive has a
member-level `MANIFEST.sha256`. Hashes verify content identity. They are
not signatures or provenance.

[Final assessment](WP7Z_RELEASE_ASSESSMENT.md) · [Closure Gantt](WP7Z_GANTT.md)

## Final release evidence

The WP7Z pull request links the attachment comment with verified download
handles and archive SHA-256 values. Match the archive name and member
path to the claim below. The release metadata in `binding/closure.json`
records the result and evidence scope for this exact integration commit.

| Claim | WP7Z archive and raw evidence |
| --- | --- |
| Locked restore, clean Release build, 155/155 on both stable routes and all eight package gates | `WP7Z-01-producer-4099ecb.zip` · `producer/commands.jsonl`, `qualification/qualification.json`, `qualification/stable-tests.stdout.log`, `qualification/direct-tests.stdout.log` |
| Authoritative registered verification and canonical strict readback | `WP7Z-01-producer-4099ecb.zip` · `producer/stable-verify.json`, `producer/stable-verify.sarif`, `producer/stable-test-evidence/0/results.trx`, `strict/pins.json` and readback log |
| Exact installed release payload and unequal-root package normalization | `WP7Z-01-producer-4099ecb.zip` · `local-packages/release/FsAssay.Cli.1.0.4.nupkg`, `cross-root/comparison.json`, `metadata/summary.json`, `binding/package-agreement.json` |
| Offline installation, socket-denied control, loopback verification and rollback | `WP7Z-02-operational-4099ecb.zip` · `offline/receipt.json`, `offline/loopback-replay/receipt.json`, `rollback/summary.json` and the three stage receipts |
| Fail-closed schema, unsafe path and report-replacement controls | `WP7Z-02-operational-4099ecb.zip` · `schema/schema-results.json`, `consumer/report-results.json`, `staged-reports/` and their raw receipts |
| Current release-security outcome and historical failures | `WP7Z-03-security-4099ecb.zip` · `after/request.json`, `after/result/receipt.json`, `after/result/fsharp-security.json`, `after/result/execution.json`, all three native scanner outputs, `before/raw-wp6f/`, and `path-refusal/` |
| SwaggerProvider coverage and both producer routes | `WP7Z-04-applications-4099ecb.zip` · `swagger/replay/check-a/`, `check-b/`, `verify-legacy/` and `verify-xunit/` under the same replay directory |
| Sonde native and supported producers, non-pass controls and canonical pairs | `WP7Z-04-applications-4099ecb.zip` · `sonde/two-root-comparison.json`, `sonde/native/`, `sonde/xunit/`, `sonde/controls/`, and `sonde/validation/` |
| Approved two-worker workload and six canonical scans | `WP7Z-05-scale-4099ecb.zip` · `scale/summary.json`, `scale/settings.json`, `scale/registered/batches.json`, raw process samples and all available `scale/repeat/` JSON/SARIF pairs |
| Cancellation, deadline, resource and process ownership | `WP7Z-05-scale-4099ecb.zip` · `linux-controls/`, `interruption/candidate-sigterm/receipt.json`, `interruption/candidate-sigkill/summary.json`, and cleanup traces |

## WP0 to WP4 evidence

| Claim or retained result | Raw archive or receipt location |
| --- | --- |
| WP0 original intermittent 124/1 Fail and bounded exception | Original `stable-verify/receipt.json` and `stable-verify/test-evidence/0/results.trx` in the [baseline archive](http://localhost:3000/attachments/84e0f3ab-ee3d-4eac-9d87-066020367d53). The [owner exception](http://localhost:3000/arun/FSharpAssay/pulls/1#issuecomment-63) leaves attribution open. |
| WP0F independently closed Inconclusive attribution | Original and replay TRXs, Git queries and native traces in [the forensics archive](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-247). [Independent readback](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-250) |
| WP1 evaluated workspace, separate launch and parallel directory failure, 39/40 signature boundary | `WP1-remediation-diagnosis.zip`, `WP1-remediation-producer.zip` and `WP1-remediation-swagger.zip`. [PR #4 evidence](http://localhost:3000/arun/FSharpAssay/pulls/4#issuecomment-77) |
| WP2 9,660 repeated rows, observation identity, and first-party, linked, generated and excluded scope | `WP2-occurrence-diagnosis.zip` and JSON/SARIF pairs in `WP2-SwaggerProvider-checks.zip`. [PR #5 evidence](http://localhost:3000/arun/FSharpAssay/pulls/5#issuecomment-90) |
| WP3 failure plus skip, valid registered MTP and xUnit, and retained missing TRX | `WP3-remediation-producer.zip` plus the legacy and xUnit archives. [PR #6 evidence](http://localhost:3000/arun/FSharpAssay/pulls/6#issuecomment-103) |
| WP4 compiler FS0025 projection and failed held-out expectations | `WP4-FSA-C05-heldout.zip` and producer receipts. [C05 evidence](http://localhost:3000/arun/FSharpAssay/pulls/8#issuecomment-111) |
| WP4 direct option access and compiler-generated local-function boundary | `WP4-FSA-C02-rule-cases.zip` and `WP4-FSA-C02-remediation-held-out.zip`. [Original dossier](http://localhost:3000/arun/FSharpAssay/pulls/9#issuecomment-118) · [Focused remediation](http://localhost:3000/arun/FSharpAssay/pulls/10#issuecomment-126) |
| WP4 direct effect sinks within configured boundaries | Matrices and held-out corpus in the domain-effect archives. [FSA2022 and FSA-C15 evidence](http://localhost:3000/arun/FSharpAssay/pulls/11#issuecomment-134) |
| WP4 mutable collection construction and public exposure cases | `WP4-FSA-C16-matrix.zip` and `WP4-FSA-C16-retained-rules.zip`. [C16 evidence](http://localhost:3000/arun/FSharpAssay/pulls/12#issuecomment-144) |
| WP4 evaluated cycles and layer direction | `WP4-architecture-matrix.zip` and its retained-rule archive. FSA2016 remains dummy. [Architecture evidence](http://localhost:3000/arun/FSharpAssay/pulls/13#issuecomment-154) |
| Authority admission decision | Arun approved zero blocking/advisory admissions. The catalogue has 35 experimental, 36 prototype and 22 dummy rules. [Gate C decision](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-255) |

## WP5 to WP7 evidence

| Claim or retained result | Raw archive or receipt location |
| --- | --- |
| WP5 cold/warm and serial/parallel workload baseline | `WP5-baseline-profile.zip` and `WP5-baseline-git-reliability.zip`. [PR #14 evidence](http://localhost:3000/arun/FSharpAssay/pulls/14#issuecomment-164) |
| WP5B 17.3 GiB incident, workload bounds and interruption evidence | `WP5B-scale.zip` and `WP5B-reliability.zip`. [PR #15 evidence](http://localhost:3000/arun/FSharpAssay/pulls/15#issuecomment-172) · [Approved registered workload envelope](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-256) |
| WP6A failed cross-root DLL comparison and corrected DLL/PDB/package binding | `WP6A-reproducibility.zip` and `WP6A-offline-consumer.zip`, including original negative package comparison and socket isolation results. [PR #16 evidence](http://localhost:3000/arun/FSharpAssay/pulls/16#issuecomment-182) |
| WP6B three offline stages and archive/receipt rejection controls | `WP6B-rollback.zip` with stage receipts, manifest and native exits. [PR #17 evidence](http://localhost:3000/arun/FSharpAssay/pulls/17#issuecomment-190) |
| WP6C malformed schemes and report staging/replacement limitations | `WP6C-schema.zip` and `WP6C-reports.zip`, including stale output and symlink refusal. [PR #18 evidence](http://localhost:3000/arun/FSharpAssay/pulls/18#issuecomment-199) |
| WP6D supported dependency locks, missing evidence precedence and security protocol | `WP6D-dependency-security.zip` and schema/report archive. [PR #19 evidence](http://localhost:3000/arun/FSharpAssay/pulls/19#issuecomment-208) |
| WP6E native NuGet format 2 and retained historical and stale security results | `WP6E-02-security-d7ce66d.zip` with historical Fail and the then-current stale Inconclusive. [PR #20 evidence](http://localhost:3000/arun/FSharpAssay/pulls/20#issuecomment-228) |
| WP6F fresh vulnerable baseline before remediation | Fresh database build and Grype exit/finding evidence, including 24 High and two Medium findings and the initial setup refusals. [Kimi's raw baseline](http://localhost:3000/arun/FSharpAssay/pulls/21#issuecomment-249) |
| WP6R targeted 9.0.21 update and independent clean verification | `WP6R-01-before-after-security-9d35b1d.zip` and exact installed DLL evidence. [PR #23 evidence](http://localhost:3000/arun/FSharpAssay/pulls/23#issuecomment-258) · [Kimi's independent replay](http://localhost:3000/arun/FSharpAssay/pulls/23#issuecomment-260) |
| WP7A frozen Sonde project, unsupported native TRX and safe adversarial test controls | `WP7A-01-sonde-64ac57c.zip` and `WP7A-05-swaggerprovider-64ac57c.zip`. [PR #21 evidence](http://localhost:3000/arun/FSharpAssay/pulls/21#issuecomment-237) · [Independent replay](http://localhost:3000/arun/FSharpAssay/pulls/21#issuecomment-239) |

The original raw failures keep their own source and tool identities. A
fresh replay under another commit cannot overwrite a prior failure.
Local raw Sonde syscall traces contain synthetic fixture headers. The
attachment includes their file hashes and observed loopback addresses.
