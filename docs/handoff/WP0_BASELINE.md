# WP0 baseline reproduction

WP0 records the unchanged FsAssay producer and the pinned SwaggerProvider case. The baseline supports a comparison with later changes. Its release-candidate assessment is **Not qualified**.

## Bound inputs

| Input | Observed identity |
| --- | --- |
| FsAssay integration commit | `eccfe7c4c885ca86f2ab660c5c64038e5f7dc0a6` |
| FsAssay integration tree | `3f13980728d1017d4a7f18788600f9ba601bb0bb` |
| Reference producer | Commit `5f28e0d6c83d68aaeb701c73c7efb1e4057b11f7`, tree `16392eaaa5cf10467b46c30caf7ce075af7b3a85`. The integration commit adds only the collaboration files. |
| Producer SDK and runtime | SDK `11.0.100`, runtime `11.0.0`, FCS assembly `43.13.404.0` |
| Producer configuration SHA-256 | `3cd530eadb8a7c733bbb528618cac51052f73c2db0b2abdd428704b9c3e1e288` |
| Producer policy SHA-256 | Locked file `8d56642dd0ab2ad4d2b58e7f4ef1b05acaec26e73f7e9940eae3cc7e43ea29c7`, canonical receipt policy `490d1c02e3a09bd52ef3eb51ccd11b8cb3f391009de538789bf67ec6617c1c9c` |
| Rebuilt local package SHA-256 | `FsAssay.Cli.1.0.4.nupkg` `92858a0dfe15db1fddff8eae8ea72c5f04b898ac588d9d8c9ce3088ac985890e` |
| SwaggerProvider source | Commit `caabeaf80f977918b6f623775d79d5e850d8577c`, tree `830b092f7b1819fbe9436c9ddc127f3dfef7b077`, SDK `10.0.301` |
| SwaggerProvider configuration SHA-256 | `1eefe14ecb9666a33d1d5a61604797a49c82f0a82e3d867fa83182f7bf06dfe7` |
| SwaggerProvider policy SHA-256 | Locked file `6ad3d7d524e5d47b54b84da4a9242ac5ac12002e09d54c9210753915f8e5fc82`, canonical receipt policy `e8a22c161c05cf11152e8dd93bef6ef59525fa120dc3d4c80f24b86449003f1f` |

The SwaggerProvider configuration uses the shell profile and names the two core namespaces. The policy registers `swagger-unit`. The two files stay untracked in the replay to preserve the case identity. Git detects them, and the receipt records a dirty worktree. The tracked SwaggerProvider inputs match the pinned commit. Both policies admit zero blocking and advisory rules.

## Producer results

| Check | Evidence |
| --- | --- |
| Lock inventory and full locked restore | Exit 0. Six projects restored from local sources. |
| Full Release build | Exit 0. Zero warnings and errors. |
| Stable ordinary and direct entry points | Both exit 0. Each ran 125 tests with 125 passed, zero failed and zero skipped. |
| Repository self-audit | Both analyzer calls exited 2 with `Inconclusive`, non-authoritative. It loaded six projects in the workspace, supported four, analyzed all 39 eligible files, and left the registered tests `notRun`. The local workflow step validated and byte-compared both JSON, SARIF and toolchain outputs, exit 0. |
| Registered stable `verify` | Exit 1, authoritative `Fail`. The TRX records 124 passed and one failed. The FSA-TDD04 literal Git-path test expected one `Architecture` observation and received zero. |
| Registered test command run directly | Exit 0. With a fresh TRX directory, the captured child arguments produced 125 passed, zero failed and zero skipped. |
| Isolated registered `verify` repeat | Exit 0, authoritative `Pass`. The full TRX records 125 passed, zero failed and zero skipped. A targeted direct run of the literal Git-path test also passed. |
| Refresh package qualification | Exit 0. Eight gates completed. The locally installed CLI verified 13 tests each in the .NET 11 and .NET 10 consumers. The .NET 11 repeat produced byte-identical JSON and SARIF. |

The existing package qualifier retains its deliberate failure, skipped-test, invalid-source and surviving-mutation controls. Those controls and the producer's observed failure have separate receipts. The first stable verification ran alongside package qualification. The isolated repeat had the same producer and policy identities. The cause of the intermittent test failure remains open and blocks integration under the retained-test gate. The two unsupported self-audit projects are `FsAssay.Desktop` and `FsAssay.TypeGym`. Security and scale qualification are later gates.

## SwaggerProvider results

| Check | Evidence |
| --- | --- |
| Paket and NuGet restore | All restore commands exited 0. The full Paket step used the matched, locally provisioned lock and source closure. The solution restore ran in the fresh checkout. |
| Release build | Exit 0. 59 warnings and zero errors. |
| Original VSTest | Exit 0. TRX reports zero executed tests. |
| FsAssay `check` | Exit 2, non-authoritative `Inconclusive`. Four projects loaded, 5 of 40 eligible files analyzed, 35 compiler-incomplete, and `swagger-unit` `notRun`. |
| Observations | 3,171 in JSON and SARIF. 429 experimental, 2,742 prototype, 3,028 on Paket-linked files, and eight repeated rows beyond their first occurrence. |
| FsAssay `verify` | Exit 3, non-authoritative `ToolFailure`. The registered command did not emit the required TRX and `swagger-unit` stayed `notRun`. The original VSTest report came from a separate command. |
| Separate xUnit.v3 4.0.3 probe | Exit 0. XML reports 603 passed, one skipped with reason `no samples`, zero failed and zero runner errors. The disposable project adds only the runner package reference. |

Both JSON and SARIF reports from each SwaggerProvider FsAssay command are byte-identical to the corresponding independent review reports. The separate xUnit run supplies behavioral evidence for its copy of the project. The test adapter gap and the compiler-incomplete files remain open.

## Independent replay

Use a fresh worktree of the bound producer commit from the local Forgejo clone. Start with a clean detached Git status. Obtain the exact SDK installations and the package and Paket inputs from local caches. The case's Git blob revisions are fixed by `paket.lock`. The four linked files, their Paket revision markers, the generated import, the restore marker and both analysis inputs have SHA-256 records in `swagger-inputs/provisioned-input-sha256.stdout.log`.

Use the reproduced SDK host with both SDKs available, a fresh CLI home and package destination, and a local NuGet source. Clear inherited CI identity and MSBuild SDK overrides for both checkouts. This run used a local source override and disabled the online NuGet advisory fetch. It leaves dependency security evidence to the separately scoped security gate.

In the producer worktree, run the locked and package gates.

```bash
bash eng/assert-required-locks.sh
dotnet restore FsAssay.slnx --locked-mode
dotnet build FsAssay.slnx --configuration Release --no-restore
dotnet fsi eng/qualify-refresh.fsx "$WP0_OUTPUT/refresh-qualification"
```

The qualifier calls `eng/run-stable-tests.sh ordinary` and `eng/run-stable-tests.sh direct`, then installs the package from its new local feed. It retains every child invocation in `refresh-qualification/commands.json`. Run the local self-audit block from `.github/workflows/fsassay.yml` with `FSASSAY_APPROVED_HEAD_SHA` set to the base commit. `self-audit/run-workflow-audit.sh` retains the executed block with exit recording.

Use the installed `fsassay` with new output paths for the stable solution.

```bash
fsassay verify --out-json "$WP0_OUTPUT/stable-verify/receipt.json" \
  --out-sarif "$WP0_OUTPUT/stable-verify/results.sarif" \
  --out-toolchain "$WP0_OUTPUT/stable-verify/toolchain.json" \
  --test-artifacts "$WP0_OUTPUT/stable-verify/test-evidence" FsAssay.Stable.slnx
```

For SwaggerProvider, use separate clean clones at the recorded commit for the original run and the xUnit probe. Provision the locked NuGet packages, the `paket-files` tree and `.paket/Paket.Restore.targets` from verified local input bytes. Restore the manifest tools from a local NuGet config in each clone. The capture scripts show the local provisioning commands. Neither clone needs output from an existing build.

```bash
dotnet tool restore --configfile "$WP0_LOCAL_NUGET_CONFIG"
dotnet paket restore
dotnet restore SwaggerProvider.sln -m:1
dotnet build SwaggerProvider.sln --no-restore -c Release -m:1
dotnet test tests/SwaggerProvider.Tests/SwaggerProvider.Tests.fsproj --no-build --no-restore \
  -c Release --logger 'trx;LogFileName=unit.trx' --results-directory "$WP0_OUTPUT/swagger/vstest-trx"
fsassay check --out-json "$WP0_OUTPUT/swagger-assay/check.json" \
  --out-sarif "$WP0_OUTPUT/swagger-assay/check.sarif" SwaggerProvider.sln
fsassay verify --out-json "$WP0_OUTPUT/swagger-assay/verify.json" \
  --out-sarif "$WP0_OUTPUT/swagger-assay/verify.sarif" \
  --test-artifacts "$WP0_OUTPUT/swagger-assay/verify-test-evidence" SwaggerProvider.sln
```

Apply the recorded `xunit/xunit-probe-diff.stdout.log` only in the separate probe clone. Restore the test project, build it in Release with `--no-restore`, and run `dotnet tests/SwaggerProvider.Tests/bin/Release/net10.0/SwaggerProvider.Tests.dll -result-xml "$WP0_OUTPUT/xunit/xunit.xml"`. For each test route, compare report counters with the captured exit code.

## Evidence map

Validate the Forgejo attachment with `sha256sum -c SHA256SUMS` after extraction. The command ledgers record the exact arguments and working directories. `capture/` contains the local capture scripts. Local paths in the ledgers identify this run's directories and can be mapped to the reviewer's own worktrees.

- `producer/`, `refresh-qualification/`, `test-results/` and `audit/` contain lock, compiler, test, package-consumer and self-audit evidence.
- `stable-verify/`, `stable-verify-control/` and `stable-verify-isolated/` contain the producer's registered failure, direct control and isolated passing repeat.
- `swagger/`, `swagger-assay/`, `swagger-inputs/` and `xunit/` contain the independent application replay and checksums.
- The raw package and disposable build workspaces remain in ignored local storage. The attachment carries their relevant logs, hashes and receipts.

See the [production handoff](FSASSAY_CODEX_PRODUCTION_HANDOFF.md) for the qualification gates and decision rights.

## WP0 review follow-up

Kimi requested failure-time Git diagnostics and a bounded replay of the qualifier and registered stable verification running together. The original registered failure and its passing controls remain in the first evidence archive. [Kimi’s review](http://localhost:3000/arun/FSharpAssay/pulls/1#issuecomment-51)

### Reproduced defect

The original Git history query relied on Git's default treatment of the first commit. On Git 2.43.0, `log.showRoot=false` made `git log --diff-filter=A` return exit 0 and empty stdout for `Invoice [current].fs`, which was added in the first commit. The later `Invoice tests.fs` query returned its expected timestamp. The nested CLI analyzed both files but omitted the expected FSA-TDD04 observation.

The runner now passes `--root` on the literal-path query. The existing fixture sets `log.showRoot=false` in its temporary repository and still requires the single `Architecture` finding. It also checks the two query records and their timestamps. The fixture failed before the flag was added and passed after it was added.

`FSASSAY_TRACE_GIT_HISTORY=1` writes opt-in JSON lines to stderr. The fixture includes the nested CLI exit, stdout, and stderr in its failure message. Successful process launches record the Git exit code, timeout flag, stdout, and stderr for each query. The configuration control produced byte-identical JSON and SARIF with tracing off and on.

### Replay scope

- The unchanged workload uses producer commit `eccfe7c4c885ca86f2ab660c5c64038e5f7dc0a6`. The repaired producer uses commit `9e0bb8aeb45255ccdaa48d54091b75a8e44930eb` and tree `0615a1f94274930e9f651a743ceaa3823942d222`. Both use SDK `11.0.100` and FCS `43.13.404.0`.
- The overlap driver starts the existing refresh qualifier in a detached checkout and launches registered verification from the same checkout about 8.4 seconds after the `green-missing-test/receipt.json` checkpoint appears. This aligns the replay with the recorded package-qualification phase of the original run. It samples process counts and live aggregate RSS, plus host load and available memory, roughly once per second.
- The focused control uses the real CLI and a temporary Git history. The follow-up archive contains the exact commands, fixture diffs, raw TRXs, process samples, candidate and tool identities, and receipt checksums.

| Run | Observed result |
| --- | --- |
| Unchanged producer, overlapping qualifier and registered `verify` | Qualifier exit 0. Authoritative `Pass`, exit 0, with 125 tests passed. Captured 55 samples with both workloads active. |
| Root-commit regression before the fix | Test exit 2. One failure. Git reported a successful query with empty stdout for the first-commit file. |
| Root-commit regression after the fix | Test exit 0. One passed. Both timestamp results and the FSA-TDD04 observation were present. |
| Repaired producer, overlapping qualifier and registered `verify` | Qualifier exit 0 with all eight gates. Authoritative `Pass`, exit 0, with 125 tests passed and all 36 eligible stable sources analyzed. Captured 54 samples with both workloads active. |
| Repaired producer, full repository self-audit | Both scans `Inconclusive`, exit 2. 39 eligible sources analyzed, two unsupported projects. The workflow assertions and byte comparisons exited 0. |
| Repaired producer, pinned SwaggerProvider | `check` returned `Inconclusive`, exit 2, with 5 of 40 eligible files analyzed. `verify` returned `ToolFailure`, exit 3, because the required TRX was absent. Both JSON and SARIF pairs matched the original baseline bytes. |

The candidate archive was `FsAssay.Cli.1.0.4.nupkg` with SHA-256 `d1006be1ec7ec303f6ee4e8a8068776dda80af2b540ee479e2ce8bb0e1fa5b4f`. The locked restore and full Release build exited 0. The ordinary and direct stable entry points each passed 125 tests. The qualifier installed the candidate archive into a fresh tool directory.

The self-audit reported 1,362 observations, six more than the original audit. The increase comes from sequencing and file-path observations in the Git adapter and the effectful test fixture. The analysis retains the existing rule policy. SwaggerProvider retained 3,171 observations, including 3,028 on Paket-linked files and eight repeated rows.

The original intermittent failure remains unattributed. The original TRX predates query capture. Its retained `Fail` continues to require independent review before integration.
