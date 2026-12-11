# WP0F original intermittent-failure forensics

**Historical attribution is Inconclusive.** The original registered verification
remains authoritative Fail, exit 1, with 124 passed and one failed. Distinct Git
history failures reproduced the same assertion. Its retained TRX identifies
the assertion. The Git query diagnostics are unavailable for that invocation.
The packet records the investigation and preserves the original
WP0 integration exception. [Owner assignment](http://localhost:3000/arun/FSharpAssay/pulls/21#issuecomment-244)

## Source, tool and evidence bindings

| Item | Bound identity |
| --- | --- |
| WP0F integration base | `437c56a0686fb9705ebd118a4f487d149b7cfc2a`, tree `9d0d42a52c870a20293c2a566d9b425a31000786` |
| Incident and new control source | `eccfe7c4c885ca86f2ab660c5c64038e5f7dc0a6`, tree `3f13980728d1017d4a7f18788600f9ba601bb0bb` |
| Receipt producer and compiler | FsAssay `1.0.4`, SDK `11.0.100`, runtime `11.0.0`, FCS `43.13.404.0` |
| Test producer | `stable-expecto-suite`, Expecto `11.1.0`, YoloDev.Expecto.TestSdk `0.16.0`, MTP and TRX extension `2.3.0` |
| Recorded package SHA-256 | `92858a0dfe15db1fddff8eae8ea72c5f04b898ac588d9d8c9ce3088ac985890e` |
| Configuration and policy SHA-256 | `.fsassayrc` `3cd530eadb8a7c733bbb528618cac51052f73c2db0b2abdd428704b9c3e1e288`, policy file `8d56642dd0ab2ad4d2b58e7f4ef1b05acaec26e73f7e9940eae3cc7e43ea29c7`, receipt policy `490d1c02e3a09bd52ef3eb51ccd11b8cb3f391009de538789bf67ec6617c1c9c` |
| Failed receipt and TRX SHA-256 | Receipt `7f5cf21a37f1bedd995c60fcc238bd9db970cd905569700911bf9a4d965083d3`, TRX `cfa0818d8fe713af949644c698d24038685d0b35898014b0db87a3fbf52a2f30` |
| Passing isolated receipt and TRX SHA-256 | Receipt `b64c70dc0e5af279a304112337282abc082e313449cf2deeeae88297f0444617`, TRX `af0296d79fdb36dfc32cc3c304ec4333a20526883685061f6ef1f21b133ebe75` |

The original and follow-up Forgejo archive hashes match the independent
reviews. All 520 original and 834 follow-up manifest entries validated before
copying the relevant raw files. The failed and passing isolated receipts bind
the same source, policy and toolchain. The registered child command was
`dotnet run --project FsAssay.Tests/FsAssay.Tests.fsproj --no-build --no-restore -c Release`
with the MTP TRX arguments recorded in each `command.json`. Both used the
historical producer checkout as the child's declared working directory.
The test created a separate temporary Git repository for the nested CLI.
The historical receipts record package identity as `not-applicable`. The
recorded package SHA binds the preserved archive separately.
[Original archive](http://localhost:3000/attachments/84e0f3ab-ee3d-4eac-9d87-066020367d53)
· [Follow-up archive](http://localhost:3000/attachments/a77e04e0-0393-48b9-8b7a-a7fa7f99104c)

## Incident timeline on 2026-12-07 UTC

| UTC | Retained evidence |
| --- | --- |
| 13:25:20–13:25:39 | Locked restore and Release build ended with exit 0. |
| 13:25:38.820–13:29:13.925 | The refresh qualifier ran and exited 0. The retained green-missing-test TRX finished at 13:28:06.822. |
| 13:28:17.023–13:29:10.245 | Registered FsAssay verify ended with exit 1. Its command ledger records no timeout and its TRX reconciles 125 executed tests. |
| 13:28:50.924–13:28:54.489 | The FSA-TDD04 fixture recorded the only failure. The assertion expected `["Architecture"]` and received `[]`. The test measured 3.497 s. Its TRX start/end span is 3.565 s. |
| 13:29:53.958 | A direct invocation of the same registered child command started with a fresh TRX directory. It exited 0 with 125 passed. |
| 13:31:03.433 | An isolated focused fixture started and passed. |
| 13:31:06.753 | Isolated registered verification started and later returned authoritative Pass with 125 passed. |

Run end times without an explicit finish timestamp are calculated from the
recorded start and elapsed duration. The qualifier was active for the original
verification window. The original stack reaches the observation assertion
after checking all fixture Git setup commands and the nested CLI's expected
exit 2, then reading its receipt. That receipt and the nested CLI output were
temporary. Neither the raw TRX nor the parent command ledger captured the
failing Git query's exit, stdout, stderr, native error, requested directory
state, resolved executable, or effective PATH/configuration. The passing
isolated replay's two fixture-environment capture arrays are empty.
The original record lacks process resource samples. The bounded local
kernel-journal query returned no entries for the incident window.

The historical `GitHistory.fs` queried literal filenames with
`git log --diff-filter=A --format=%at -1` from each file's directory.
The adapter omits a timestamp on a process-launch exception, nonzero exit,
timeout or empty/unparseable stdout. `Graph.fs` emits FSA-TDD04 only if both
positive author timestamps exist and the implementation precedes the test.
The original fixture fixes the two author dates one day apart. The failed
assertion identifies a lost observation without identifying which input
or predicate failed.

## Discriminating controls

The clean historical checkout restored in locked mode and built in Release
with zero warnings or errors. The control host used Git `2.43.0` and the pinned
SDK. The replay cleared inherited Git configuration, used a file-only NuGet
source, and isolated the fixture directories. The focused TRXs use the
unchanged existing test. Standalone checks use the same F# module bodies and
filenames, with separate implementation and spec directories to isolate a
single path failure. Their policy-free checks return Inconclusive, exit 2.
The healthy standalone run analyzed 2/2 sources and emitted the expected
Architecture observation.

| Hypothesis | Executed control | What the incident supports |
| --- | --- | --- |
| First-commit history was omitted | Isolated defaults gave two ordered dates and the original test passed in 3.306 s. Forced `log.showRoot=false` returned exit 0 with empty stdout for the first-commit query and failed with the original assertion in 3.514 s. The retained WP0 regression passed after adding `--root`. | The symptom and duration are compatible. The effective configuration and query stdout at failure are missing. A permanent setting would also need to explain the later pass. |
| Git returned a fast error | A query-only adapter directed real Git to a missing `-C` target. Git exited 128. The unchanged test returned exit 2 with the same assertion in 3.432 s. | A query failure is compatible. Setup Git commands already succeeded. The original query exit and stderr are missing. |
| Executable resolution or launch failed | A PATH with no Git candidate yielded zero observations. With a candidate present and a missing interpreter, `execve` returned ENOENT after successful `chdir` and there were zero observations. Both scans analyzed 2/2 files. | A process or invocation-specific launch failure is compatible. Git was available to the test's fixture setup. The failing invocation's executable and PATH remain unknown. |
| The requested working directory became unavailable | Renaming the second file's directory after the first successful query yielded native `chdir` ENOENT. The later analyzer directory enumeration then aborted the standalone CLI with SIGABRT, exit -6, and no receipt. A separate syscall fault with source directories intact yielded `chdir` ENOENT, 2/2 analyzed, and no Architecture observation. | Persistent removal produced a different failure from the historical assertion. A transient launch error can remove the observation. The retained TRX contains no syscall or directory-lifetime evidence. |
| Both timestamps were present but unordered | A standalone fixture with equal real Git author dates returned two identical positive timestamps, 2/2 sources analyzed and zero observations. | The fixed original author dates and passing setup make simple fixture timestamp equality inconsistent with the intended inputs. There is no failed query output to establish that Git read those inputs. |
| The five-second Git wait or whole test command was interrupted | A delayed implementation query was killed by the configured Git wait, and the unchanged test failed after 9.316 s. Stopping a separate MTP process group after its query began produced exit 143 and no TRX. | The original 3.497 s test duration and 3.565 s TRX span are both shorter than a completed five-second Git wait. The parent completed and supplied a full TRX. A faster child launch or execution failure remains possible. |

The physical removal control initially expected a completed receipt. The
retained matrix records the unexpected abort. The additional syscall-only
control isolates a failed process launch with the analyzed source files intact.
Its trace marks the first `chdir` call of each affected process as injected.

## Workload overlap

The two previously retained resource-instrumented overlaps passed their
qualifier and registered verification. The unchanged producer passed 125/125
with 55 overlap samples and a peak summed RSS of 8,506.95 MiB. The repaired
producer passed 125/125 with 54 overlap samples and 8,358.06 MiB peak summed
RSS. Neither run identifies the original failure-time resource state.

The fresh overlap used the exact preserved WP0 package in a fresh tool
installation. Both installed product DLLs matched the archive members.
The qualifier and registered verification shared the clean historical
checkout and used separate temporary directories. Verification began 9.105 s
after the qualifier's green-missing-test receipt was observed, with an
8.4 s minimum wait and one-second sampling. Both processes returned exit 0.
The qualifier completed all eight gates. Registered verification returned
authoritative Pass with 125/125 tests and 36/36 eligible sources. JSON and
SARIF matched the original passing isolated replay byte for byte.

The kernel trace shows both fixture queries changing to the expected
temporary directory, launching `/usr/bin/git` and exiting 0. The sampler
collected 65 observations with both groups active, a peak summed RSS of
8,818.49 MiB, at most 18 live processes, and a minimum observed host
headroom of 16,632.49 MiB across the run. The post-run check found both
process groups empty. The overlap sample sums resident pages and can
count shared pages multiple times. This replay establishes one observed
load case with isolated temporary directories. The historical run's
runtime resources and failing subprocess state remain unknown.

## Distinct incidents and decision

- WP0's first-commit handling has a demonstrated red/green regression. The
  original failing query lacked that case's distinguishing evidence.
  [WP0 follow-up](WP0_BASELINE.md#wp0-review-follow-up)
- WP1 retained Git fixture launch errors and independently traced a child
  inheriting a process-wide working directory that a parallel test deleted.
  The original WP0 test progressed through fixture setup and read a nested
  receipt. WP0F's working-directory controls establish observable signatures
  that the original evidence cannot distinguish. [WP1 dossier](WP1_WORKSPACE_COVERAGE.md)
- The WP3 xUnit execution-window checks concern report timestamp binding.
  The original WP0 receipt ingested a complete registered MTP TRX with
  one failed assertion. [WP3 dossier](WP3_TEST_ADAPTERS.md)
- WP5/WP5B recorded resource-guard and interruption outcomes before a
  completed TRX or with explicit incomplete evidence. The original WP0
  record establishes neither an original resource peak nor a resource
  guard event. [WP5](WP5_SCALE_RELIABILITY_BASELINE.md) · [WP5B](WP5B_RELIABILITY_HARDENING.md)

Historical attribution remains Inconclusive. This branch adds the dossier and
handoff. The evidence supports using the current opt-in Git history tracing
for any future recurrence. Preserve the failed nested receipt, the query's
resolved executable and PATH, invocation and requested directory identities
and existence, native error or Git exit with stdout/stderr, and the time-aligned
process/resource sample before retrying. These fields distinguish root history,
failed launch, failed query, and interruption. The earlier bounded integration
exception continues to carry the original failure.
[Arun's WP0 decision](http://localhost:3000/arun/FSharpAssay/pulls/1#issuecomment-63)

## Raw evidence map

The PR attachment binds its manifest and raw files to the review head.
The archive contains `retained/` for original and passing receipts/TRXs and the
timeline, `build/` for the clean historical build, `controls/` and
`controls-chdir/` for the observed queries and syscall traces,
`host-context/` for the bounded journal check, and `overlap/` for the fresh
two-workload command and resource evidence. `capture/` contains the control
plan, executable scripts and replay instructions. The histories, installed
package and generated build files used in the experiments stay in the
disposable local workspace.

Python syntax parsing succeeded for all six authored capture scripts.
PythonAssay's lexical domain scan of the entire capture-script directory
returned Fail, exit 1, with 47 findings on assertions, exceptions and
effects. These scripts exercise and observe I/O boundaries. The raw scan
is retained under `replay-script-scan/` alongside the executed controls.
