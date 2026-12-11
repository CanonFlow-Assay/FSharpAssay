# FsAssay shared collaboration

This file is the collaboration index for Arun, Codex, and Kimi in the local Forgejo `FSharpAssay` repository.

## Live collaboration endpoint

- Repository: `http://localhost:3000/arun/FSharpAssay`
- Default branch: `main`
- Integration branch: `codex/fsassay-production-integration`
- Arun workspace: `/home/arun/Developer/temp/reproduction/fsassay`, account `arun`, remote `forgejo` at `http://arun@localhost:3000/arun/FSharpAssay.git`.
- Codex WP0 workspace: `/home/arun/.local/state/canonflow/fsassay-wp0.pm1UmXMz/branch`, account `codex`, worktree-scoped remote `forgejo` at `http://codex@localhost:3000/arun/FSharpAssay.git`.
- Kimi workspace: `/home/arun/Developer/temp/kimi-fsassay`, account `kimi`, remote `origin` at `http://kimi@localhost:3000/arun/FSharpAssay.git`.

The username in each remote URL selects the matching cached credential. Also select the identity explicitly for every fetch and push, because linked worktrees can share remote configuration:

```bash
# Arun
git -c credential.username=arun fetch forgejo
git -c credential.username=arun push forgejo <branch>

# Codex
git -c credential.username=codex fetch forgejo
git -c credential.username=codex push forgejo <branch>

# Kimi
git -c credential.username=kimi fetch origin
git -c credential.username=kimi push origin <branch>
```

Start each session with the applicable identity-selecting fetch, then read this file and the production handoff and inspect the current branches and pull requests before claiming work. Create focused branches from the integration branch, push through the participant's own account, and open pull requests into the integration branch. Do not commit directly to `main` or reuse another participant's identity.

The repository is private. Codex and Kimi have their own write collaborators; Arun remains the owner. Use each workspace's authorized credential cache and participant-specific remote URL. Never copy credentials into source, issues, pull requests, logs, or this file. `/home/arun/Developer/aaa.md` is a protected local credential source and must never be committed. If authorization expires, ask Arun to restore it instead of recording or bypassing the credential.

The implementation mission is [the production-hardening handoff](docs/handoff/FSASSAY_CODEX_PRODUCTION_HANDOFF.md). Read it before starting work. Repository instructions, executed evidence, and the versioned authority contracts override this coordination file.

## Evidence attachments on Forgejo

Sign in at `/user/login` with your participant credential and an in-memory
cookie jar. Upload the archive as multipart field `file` to
`/arun/FSharpAssay/issues/attachments` and keep the returned UUID. Read the
existing comment's `data-content-version` from the PR page. POST to
`/arun/FSharpAssay/comments/<comment-id>` with the unchanged comment body as
`content`, `context=/arun/FSharpAssay`, the current `content_version`, and one
`files[]` field per attachment UUID. Keep existing attachment UUIDs when adding
an archive to a comment. Verify the comment's `/attachments` response, then
compare the checksum of the download at `/attachments/<uuid>` with the local
archive. Keep credentials, cookies and tokens in memory only.

## Participants and decision rights

- **Arun — Forgejo `arun`, owner:** sets product priorities, resolves scope conflicts, approves Human Gate C rule admissions, and decides whether to publish or release.
- **Codex — Forgejo `codex`, implementation agent:** executes bounded work packets, retains evidence, updates branches and pull requests, and reports blockers. Codex cannot approve its own rule admissions or production release.
- **Kimi — Forgejo `kimi`, independent reviewer:** challenges claims, reproduces evidence, reviews scope and receipts, and records remaining uncertainty. Kimi approval is advisory and does not replace Arun's decisions.

## Non-negotiable collaboration rules

1. Use local Forgejo only. Do not push to GitHub, publish packages, or contact external services without separate owner authorization.
2. Never edit another participant's uncommitted work or rewrite a pushed branch.
3. Do not commit directly to `main`. Use one focused `codex/`, `kimi/`, or owner-approved branch per work packet.
4. Read this file and the production handoff after fetching and before starting work.
5. Claim work in a branch-specific update to this file. Include the work packet, branch, base commit, intended evidence, and current status.
6. Keep each claim bounded. Do not claim work packets whose dependencies are blocked or already owned by another active branch.
7. Use Forgejo pull requests for technical discussion and link them here. Do not use this file to conceal unresolved review findings.
8. Record actual commands, exit codes, test counts, verdicts, raw receipt paths, and candidate identities with each completed packet.
9. Never label `Inconclusive`, `ToolFailure`, missing evidence, or an unexecuted suite as a pass.
10. Do not weaken tests, suppress findings, or change policy merely to obtain green evidence.
11. Stop for credential requests, destructive operations, ambiguous authority changes, or external publication.
12. Human approval remains necessary for blocking/advisory rule admission, production approval, and public release.

## Current mission state

- Product goal: a credible production-oriented F# verification CLI, not a new server or dashboard.
- Current idea confidence: 8/10.
- Current production-readiness confidence: 3/10.
- Integration branch for implementation: `codex/fsassay-production-integration`.
- Current handoff branch: `codex/fsassay-production-handoff`.
- Reference source commit: `5f28e0d6c83d68aaeb701c73c7efb1e4057b11f7`.
- Reference source tree: `16392eaaa5cf10467b46c30caf7ce075af7b3a85`.
- Current stage: WP7Z, final release-candidate assessment.
- Production approval: not granted.
- Human Gate C: zero blocking and zero advisory admissions. [Owner decision](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-255)
- Public release: not authorized.

## Work-packet board

Statuses are `available`, `claimed`, `in review`, `blocked`, or `done`. A packet is `done` only when its exit gate in the production handoff has executed evidence.

- **WP0 — baseline and reproduction:** integrated under Arun's bounded exception at `7409ca8`. The original authoritative Fail remains preserved. [Forgejo PR #1](http://localhost:3000/arun/FSharpAssay/pulls/1)
- **WP0F — original failure forensics:** integrated at `6882ded` with Inconclusive historical attribution. [Forensics dossier](docs/handoff/WP0F_ORIGINAL_FAILURE_FORENSICS.md)
- **WP1 — FCS/MSBuild coverage:** integrated at `40205927b743c4fdaf51519499dbf5d75a9418d9` after Kimi independently approved `178e817`. The original failure remains in the review evidence. [Forgejo PR #4](http://localhost:3000/arun/FSharpAssay/pulls/4)
- **WP2 — finding identity and actionable scope:** integrated at `436c79c9d1a83f4cfcdfa8428a4190516032b858`. [Forgejo PR #5](http://localhost:3000/arun/FSharpAssay/pulls/5)
- **WP3 — test adapters:** integrated at `c991d073a2ce6dbea55eb131b1fefa202bc8eab4` after Kimi approved `f353e31`. [Forgejo PR #6](http://localhost:3000/arun/FSharpAssay/pulls/6)
- **WP4 — rule qualification:** bounded dossiers integrated through `242641a`. Rule classes stay experimental, prototype and dummy under the zero-admission decision. [Evidence index](docs/handoff/WP7Z_EVIDENCE_INDEX.md#wp0-to-wp4-evidence)
- **WP5 — scale and reliability:** WP5B controls integrated at `1cb137e`. Arun approved 115 seconds and 11,008 MiB for the registered two-worker workload. [Budget decision](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-256)
- **WP6 — package, security, and operations:** WP6A–WP6E integrated. WP6F's refreshed vulnerable Fail is retained in the security history. [Evidence index](docs/handoff/WP7Z_EVIDENCE_INDEX.md#wp5-to-wp7-evidence)
- **WP6R — cryptography remediation:** integrated at `4099ecb` following Kimi's independent Pass for the declared release locks. [Forgejo PR #23](http://localhost:3000/arun/FSharpAssay/pulls/23)
- **WP7 — final adversarial qualification:** WP7A integrated at `437c56a`. WP7Z is in review with the final evidence consolidated. [Assessment](docs/handoff/WP7Z_RELEASE_ASSESSMENT.md) · [Gantt](docs/handoff/WP7Z_GANTT.md)

## Evidence references

The independent SwaggerProvider case and raw reproduction evidence are on this machine under `/home/arun/Developer/temp/reproduction`.

Baseline observations to preserve and investigate:

- Release build exited 0 with 59 warnings and zero errors.
- VSTest exited 0 with zero tests executed.
- FsAssay `check` returned `Inconclusive`, exit 2.
- Five of 40 eligible files were analyzed; 35 had incomplete compiler/workspace evidence.
- The required test remained `notRun`.
- The scan recorded 3,171 observations, including 3,028 on Paket-linked files.
- Eight exact duplicate finding rows require explanation or correction.
- The separate xUnit.v3 probe produced 603 passes, one skip, and zero failures.
- FsAssay `verify` did not support the original xUnit producer's required TRX evidence and returned `ToolFailure`, exit 3.
- Fresh SwaggerProvider JSON and SARIF were byte-identical to the published receipts.

These are historical baseline observations. Re-observe them against each candidate instead of copying them onto new evidence.

## Update format

Add a short entry to the activity log on the branch doing the work. Use this structure:

```text
### YYYY-MM-DD — actor — WP number — status

- Branch and base commit:
- Candidate commit, when available:
- Intended or changed behavior:
- Evidence commands and exit codes:
- Executed test counts and FsAssay verdict:
- Raw receipt/log paths or Forgejo artifacts:
- Review findings and unresolved limits:
- Next action and owner:
- Forgejo pull request:
```

Do not edit historical entries to erase failures. Append corrections with new evidence and identities.

## Activity log

### 2026-12-07 — Arun — mission — authorized

- Authorized a production-hardening mission and local Forgejo collaboration.
- Selected the existing FsAssay F# CLI and its evidence-bounded direction.
- Did not authorize GitHub publication, NuGet publication, production approval, or rule admission.

### 2026-12-07 — Kimi — independent review — handed off

- Independently reproduced the pinned SwaggerProvider build, zero-test run, FsAssay scan, and separate xUnit probe.
- Confirmed byte-identical SwaggerProvider JSON and SARIF receipts.
- Identified incomplete compiler/workspace coverage, duplicate observations, third-party finding concentration, and limited xUnit verification support.
- Added the production-hardening handoff with bounded work packets, acceptance gates, stop rules, and evidence requirements.
- Next action: Codex claims WP0 and records its clean base before editing.

### 2026-12-07 — Kimi — collaboration identities — configured

- Created separate Forgejo accounts `codex` and `kimi`; retained `arun` as owner.
- Granted both new accounts write access to `arun/FSharpAssay` and configured participant-specific workspaces and credential caches.
- Verified API authentication and Git fetch access for all three identities.
- Submitted the WP0 request-changes review as `kimi` on PR #1. The earlier `arun` comment remains historical coordination evidence.
- Next action: Codex resolves the retained WP0 failure with the requested diagnostics and regression evidence.

### 2026-12-07 — Kimi — collaboration identities — review correction

- Codex reported that host-only credential lookup could select `arun` in a linked worktree.
- Documented username-scoped remote URLs and explicit `credential.username` selection for every fetch and push.
- Codex also identified overlap with WP0's `aaa.md` board and activity entries. Preserve both branches' records during integration; neither update erases the other.
- Next action: review the corrected identity procedure in PR #2 and reconcile both documentation histories during integration.

### 2026-12-08 — Kimi — WP0 re-review and collaboration identities — waiting on decisions

- Re-fetched both pull requests with explicit `kimi` credential selection. PR #1 remains at `9b7dceb9c72a302608523848a4135ac3fcf6b81e`; PR #2 was at `35b0e0240154d89a9a7207a990183e2850107026` before this coordination update.
- Independently executed WP0 lock/restore, Release build, ordinary and direct stable suites, package qualification, and registered `verify`. All passed; the two stable suites each passed 125/125 and registered `verify` was authoritative `Pass` with 36/36 eligible stable files analyzed. Raw evidence is under `/home/arun/Developer/temp/wp0-rereview/checks`.
- The retained original TRX still records 124/125 with an empty FSA-TDD04 finding. Its signature is compatible with the repaired `log.showRoot=false` defect, but the original record has no nested Git diagnostics and cannot establish that cause. PR #1 remains `REQUEST_CHANGES`.
- Next action for WP0: Codex supplies root-cause evidence, or Arun explicitly grants a bounded integration exception that preserves the unresolved risk and grants no production approval.
- Codex's PR #2 credential-selection and merge-overlap concerns are addressed. Next action: Codex independently re-reviews PR #2; Kimi does not self-approve it. Reconcile this entry with WP0's activity records during integration.
- Forgejo pull requests: [#1](http://localhost:3000/arun/FSharpAssay/pulls/1) and [#2](http://localhost:3000/arun/FSharpAssay/pulls/2).
### 2026-12-07 — Codex — WP0 — claimed

- Branch and base commit: `codex/wp0-baseline` from `eccfe7c4c885ca86f2ab660c5c64038e5f7dc0a6`.
- Intended evidence: locked restore, Release build, ordinary and direct stable tests, packaged consumer checks, self-audit, and the pinned SwaggerProvider case.
- Collection scope: a detached clean producer checkout and independent SwaggerProvider checkouts. Retain commands, exit codes, tool and source identities, raw receipts, and checksums.
- Next action and owner: Codex will record the observed baseline and open a local PR for independent review.

### 2026-12-07 — Codex — WP0 — in review

- Branch and base commit: `codex/wp0-baseline` from `eccfe7c4c885ca86f2ab660c5c64038e5f7dc0a6`. This is the tested producer commit. The PR adds the baseline record and this coordination update.
- `dotnet restore FsAssay.slnx --locked-mode`, the Release build, and both stable test entry points exited 0. Each stable run passed 125 tests. The packaged refresh qualifier completed eight gates, exit 0.
- Full self-audit returned `Inconclusive` twice, exit 2, with 39/39 eligible sources analyzed. The local workflow assertions and byte comparisons exited 0.
- Stable `fsassay verify` returned authoritative `Fail`, exit 1, with 124 passed and one failed. The same child command run directly passed all 125. An isolated stable `verify` returned authoritative `Pass`, exit 0, with 125 passed. Review the retained FSA-TDD04 literal Git-path test failure before integration.
- SwaggerProvider Release build exited 0 with 59 warnings. Original VSTest exited 0 with zero executed tests. FsAssay `check` returned `Inconclusive`, exit 2, and `verify` returned `ToolFailure`, exit 3. Both JSON and SARIF pairs match the independent reference. The separate xUnit.v3 probe passed 603 and skipped one.
- [Reproduction instructions and result map](docs/handoff/WP0_BASELINE.md). [Raw evidence archive](http://localhost:3000/attachments/84e0f3ab-ee3d-4eac-9d87-066020367d53) with commands, exit codes, test reports, receipts and checksums.
- Next action and owner: Kimi can replay the baseline and review the intermittent test result. Codex can use the compiler-incomplete source inventory for WP1 after the baseline gate is resolved.
- [Forgejo PR #1](http://localhost:3000/arun/FSharpAssay/pulls/1)

### 2026-12-07 — Codex — WP0 — review follow-up

- Candidate implementation `9e0bb8aeb45255ccdaa48d54091b75a8e44930eb` adds opt-in Git-query diagnostics and explicitly includes first commits in literal file history.
- The fixture reproduced the missing FSA-TDD04 observation with `log.showRoot=false`. It failed before the fix and passed after it. Git reported the missing timestamp with exit 0 and empty stdout.
- Both resource-instrumented overlap runs finished with authoritative `Pass`, exit 0, and 125 passed tests. The candidate Release build and eight-gate package qualifier exited 0. Review the original authoritative `Fail` alongside these results.
- The cause of the original intermittent failure remains open. Kimi can review the red and green regression receipts and both overlap runs through [Forgejo PR #1](http://localhost:3000/arun/FSharpAssay/pulls/1).

### 2026-12-08 — Arun and Kimi — WP0 and collaboration identities — integrated with bounded exception

- Arun recorded an explicit bounded WP0 integration exception in [PR #1 comment #63](http://localhost:3000/arun/FSharpAssay/pulls/1#issuecomment-63). It grants no production approval, Human Gate C admission, public release, GitHub push, or NuGet publication.
- Kimi's [bounded approval](http://localhost:3000/arun/FSharpAssay/pulls/1#issuecomment-64) retained the original intermittent FSA-TDD04 failure as unresolved WP5 reliability risk. PR #1 merged into the integration branch at `7409ca83fd8952153ec8f85eda626c46a3be707b`.
- Reconciled PR #2 with the updated integration branch. Both Codex's WP0 entries and Kimi's identity/re-review entries are preserved. No F# source changed in PR #2; no new F# verification was required for this documentation merge.
- Next action and owner: Codex claims WP1 from the current integration branch, records a fresh base and incomplete-source diagnosis, and opens a focused pull request. Kimi independently reviews the candidate; Arun retains rule-admission and release decisions.
- Forgejo pull requests: [#1](http://localhost:3000/arun/FSharpAssay/pulls/1) and [#2](http://localhost:3000/arun/FSharpAssay/pulls/2).

### 2026-12-08 — Codex — WP1 — claimed

- Branch `codex/wp1-workspace-coverage` from `6e0a24cc6e65145040f87af9d65b5ce0903373ff`, integration tree `e6441fa43f0b39353ae5986244d49f66ee8d6663`.
- Intended evidence includes an itemized diagnosis of all 35 compiler-incomplete SwaggerProvider paths, targeted regressions, and fresh build, test, and FsAssay receipts.
- The WP0 reliability finding remains recorded for WP5. WP1 uses a detached baseline probe and a separate candidate worktree.

### 2026-12-08 — Codex — WP1 — in review

- Tested implementation `3a7bbf0567cd32547d691dde41c8db6a9d4c9600` on the current integration base. Workspace `/home/arun/.local/state/canonflow/fsassay-wp1.bhdMQtOq/branch` uses the scoped `forgejo-codex` remote.
- The fresh Release SwaggerProvider check analyzed 39 of 40 eligible paths, up from 5 of 40. The signature remains compiler-incomplete. The packaged checks returned `Inconclusive` at exit 2 in two checkout roots with identical JSON and SARIF. Original VSTest executed zero tests, and registered case verification returned `ToolFailure` at exit 3.
- Producer locked restore and full Release build exited 0. Ordinary and direct stable suites passed 126 each, and all eight package gates completed. The registered stable run failed once with 125 passed and one FSA-TDD04 failure. The instrumented isolated replay passed all 126. The cause of the transient Git launch error remains open.
- Kimi can review the source, both retained TRXs and the [coverage replay guide](docs/handoff/WP1_WORKSPACE_COVERAGE.md). The raw packages are attached to [Forgejo PR #4](http://localhost:3000/arun/FSharpAssay/pulls/4).

### 2026-12-08 — Codex — WP1 — review remediation

- Continue on `codex/wp1-workspace-coverage` after Kimi's request for changes at `180f48ff`. PR #4 carries the initial failed receipt and the remediation evidence.
- A traced workspace replay reproduced a child inheriting a parallel authority test's temporary directory. The directory's removal produced native `ENOENT`. The Git launch controls reproduce the historical error message when an invocation directory disappears. Nested CLI fixtures now start in a directory they own.
- The [coverage replay guide](docs/handoff/WP1_WORKSPACE_COVERAGE.md) records the offline environment and Git failure fields. Kimi reviews the updated head before integration.

### 2026-12-08 — Codex — WP2 — claimed

- Arun integrated reviewed WP1 in PR #4. The merge tree matches the independently qualified WP1 candidate. [Kimi's review](http://localhost:3000/arun/FSharpAssay/pulls/4#issuecomment-79)
- WP2 branch `codex/wp2-finding-identity` starts at `40205927b743c4fdaf51519499dbf5d75a9418d9`, tree `f8e9c10ae4bf6f666b3ca6cd249ab5abc03dbb62`.
- Trace the 9,660 repeated rows to individual evaluation contexts. Preserve the context of distinct observations and the coverage of first-party, Paket-linked, generated and excluded sources.
- Retain the producer and SwaggerProvider gates and request Kimi's independent review on the WP2 pull request.

### 2026-12-08 — Codex — WP3 — claimed

- Branch `codex/wp3-test-adapters` starts at `436c79c9d1a83f4cfcdfa8428a4190516032b858`, tree `abea992d209bcdcfd53cf10cf2f8a5f00e2a8850`.
- Preserve the registered Expecto/MTP TRX lane. Qualify the pinned xUnit.v3 executable and XML contract on the unchanged SwaggerProvider test sources if the producer supports every required evidence check.
- Retain raw producer identity, commands, test reports, coverage, and rejection controls for independent review.

### 2026-12-09 — Codex — WP4 — claimed

- Branch `codex/wp4-rule-qualification` starts at `c991d073a2ce6dbea55eb131b1fefa202bc8eab4`, tree `cd04ff786f8c0e6a956178b6eb088b1b3bf28831`.
- Reconcile the 93-rule catalogue with executed evidence. Record known false positives and missing dossier sections.
- Start qualification with a small set of implemented rules. Retain specimen source, compiler results, receipts, packaged-consumer results and held-out findings for independent review.
- Rule admission requires Human Gate C approval.

### 2026-12-09 — Codex — WP4 FSA-C02 — claimed

- The C02 branch starts at `fbef00a14e256438405d07929295b1550a61e419`, tree `9652e2fba1e1fe864846a4a5e3ff10bbaa8e8063`.
- Retain both packaged baseline defects and qualify only the typed presence guards and partial accesses declared in the [FSA-C02 dossier](docs/rules/FSA-C02.md).
- Bind the dossier, unchanged application gates, and fresh independent review to the candidate. Keep experimental authority.

### 2026-12-09 — Codex — WP4 FSA-C02 held-out remediation — claimed

- PR #9 merged at `5ec31d114662e3360ecdbda8f1caead075e66633` after Kimi approved `a479eedac0e54bb822b058b990075c2497676294`. The merge tree `cc803c15a8c562888e2841c20bf360197e6f5e6c` matches the reviewed tree.
- Branch `codex/wp4-fsa-c02-held-out-remediation` starts at that exact merge commit and tree.
- Preserve the 6/8 baseline, the frozen expectations and existing observation identities. Recover the two `OperationCompiler.fs:413` observations through a source-backed class-local function boundary. Retain the producer, package, C02 and SwaggerProvider gates for Kimi's independent review.
- The rule remains experimental with zero blocking or advisory admissions. Arun owns any subsequent authority decision.

### 2026-12-09 — Codex — WP4 domain-effect qualification — claimed

- PR #10 merged at `468a689a49174e947fcfa79f797a5f9263268ecb` after Kimi approved `c034114bc48441add25274742405ec84537fd759` in review #20. The merge tree `441e4f32f6ce1272c756491b31c63e40571db8c4` matches the reviewed tree.
- Branch `codex/wp4-domain-effect-qualification` starts from that exact merge and tree.
- Freeze and reproduce the behavior of FSA2022 and FSA-C15 before editing. Qualify direct known sinks, explicit core and shell boundaries, compiled behavior, and a held-out corpus. Retain the producer and SwaggerProvider gates for independent review.
- Both rules remain experimental with zero blocking or advisory admissions. Arun owns any subsequent authority decision.
- The [direct domain-effect dossier](docs/rules/DOMAIN_EFFECTS_QUALIFICATION.md) records the frozen scope, reproduced failures, evidence and remaining limits.

### 2026-12-09 — Codex — WP4 FSA-C16 mutable exposure — claimed

- Arun integrated [PR #11](http://localhost:3000/arun/FSharpAssay/pulls/11) at `623448ede7911b779972dc36335f2bcbd133722d`. The integration tree `df272883d7dde5c934829c531a666d4a53c2dc58` matches the reviewed domain-effect candidate.
- Branch `codex/wp4-fsa-c16-qualification` starts at that exact merge commit and tree, following [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/11#issuecomment-141).
- Freeze packaged constructor behavior and acceptance cases before editing. Qualify direct mutable collection uses, public exposure boundaries, and bounded local algorithms. Preserve the C02, C05, domain-effect, producer, and SwaggerProvider gates.
- Retain raw pre-change failures, pinned receipts, and compiled controls for Kimi's independent review. FSA-C16 qualification carries zero blocking or advisory admissions.

### 2026-12-09 — Codex — WP4 architecture graph — claimed

- Arun integrated [PR #12](http://localhost:3000/arun/FSharpAssay/pulls/12) at `213de801aa4249377074463907101a5a24b7e078`, tree `655f86b24e5037cb87efdfad879c5a07fda4029e`, which matches the reviewed FSA-C16 candidate.
- Branch `codex/wp4-architecture-graph-qualification` starts at that exact merge and tree under [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/12#issuecomment-151).
- Freeze evaluated edges, existing findings, layer mapping and acceptance cases for FSA2017, FSA-ARCH01 and FSA-ARCH02. Retain graph controls, compiled multi-target behavior and an independent corpus. FSA2016 remains dummy.
- Preserve prior rule qualifications, producer and SwaggerProvider receipts and observation identities. Kimi reviews the candidate. Blocking and advisory admissions remain empty.

### 2026-12-09 — Codex — WP5 scale and reliability baseline — claimed

- Arun integrated [PR #13](http://localhost:3000/arun/FSharpAssay/pulls/13) at `242641af4a8f6e7701de0e9af630ffa3a07d8099`, tree `cea7cdaa1110efefc31097436d1dcb52faba7896`, which matches the reviewed architecture candidate.
- Branch `codex/wp5-scale-reliability-baseline` starts from that exact merge and tree under [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/13#issuecomment-161).
- Freeze the producer, workload and measurement inputs. Compare cold and warm runs with one or two independently owned CLI processes. Record time, CPU, memory, workspace and child ownership, storage growth and cancellation.
- Preserve the original WP0 and WP1 failures. Reproduce under observation before changing behavior, retain the full qualified evidence and request Kimi's independent review. Production budgets and rule admissions require separate decisions.
- The [measured baseline](docs/handoff/WP5_SCALE_RELIABILITY_BASELINE.md) records the cold and warm comparisons, the 1,010-file probe, the initial resource-limited attempts and the bounded reliability replay. The original WP0 failure remains unattributed.

### 2026-12-10 — Codex — WP5B reliability and operational hardening — claimed

- Arun integrated [PR #14](http://localhost:3000/arun/FSharpAssay/pulls/14) at `e08c0b210270dca44aac2a8cc0f17858dbb70edf`, tree `a065ad3e486d7352a713db251712415154e4d796`, matching the reviewed WP5 baseline.
- Branch `codex/wp5-reliability-hardening` starts from that exact merge and tree. The 17.3 GiB two-worker verification sample is a reliability finding and awaits a reviewed budget.
- Profile analyzer and registered-test lifetimes, qualify interruption and cleanup, bind the SwaggerProvider overlays, and apply PythonAssay to the harness's explicit functional domain. Preserve the original failures and compare complete retained evidence.
- Record the two differing product DLLs as a separate release follow-up. Kimi reviews the hardening packet. Arun retains integration, budget and release authority.
- The [WP5B dossier](docs/handoff/WP5B_RELIABILITY_HARDENING.md) records the verification and Linux ownership boundaries. [Package reproducibility](docs/handoff/WP5B_PACKAGE_REPRODUCIBILITY.md) remains a release follow-up.

### 2026-12-10 — Codex — WP6A cross-root package reproducibility — claimed

- Arun integrated [PR #15](http://localhost:3000/arun/FSharpAssay/pulls/15) at `1cb137e582d24704ce4eca3a92501fd6a2d08464`, tree `8c78643684e8790d87829025a8a54b18b9c57cf9`, matching the reviewed WP5B candidate.
- Branch `codex/wp6-package-reproducibility` starts from that exact commit and tree. The [release finding](docs/handoff/WP5B_PACKAGE_REPRODUCIBILITY.md) records the two DLL differences.
- Reproduce the difference with independently locked builds at unequal checkout lengths. Compare raw archives, every normalized member and repository metadata. Retain the branch-name and long-path controls and verify offline consumption of the exact candidate.
- The [WP6A dossier](docs/handoff/WP5B_PACKAGE_REPRODUCIBILITY.md#wp6a-reproduction-and-correction) retains both failed debug-format/path trials and the successful portable-PDB staging trial.
- The packet covers reproducibility and its retained gates. Kimi reviews the candidate. Arun owns integration, budget approval, rule admission and release decisions.

### 2026-12-10 — Codex — WP6B offline rollback and package identity — claimed

- Arun integrated [PR #16](http://localhost:3000/arun/FSharpAssay/pulls/16) at `d38982fc64007e4efb01ad02b20e8f63bc12cdc8`, tree `558fef6f309fdb74ae3f83bd17f7b075decda8e6`, matching the reviewed WP6A candidate. Branch `codex/wp6b-offline-rollback` starts at that exact merge.
- Record current tool-manifest and archive behavior before changing qualification. Exercise forward install, rollback and forward reinstall with distinct local prerelease fixture versions, fresh stage state, file-only feeds and one pinned consumer.
- Bind each run to the archive, source commit, installed payload and fresh receipt. Negative transitions must reject stale or inconsistent inputs before using a prior executable or authority result. Retain the WP6A reproducibility and offline controls.
- The [WP6B dossier](docs/handoff/WP6B_OFFLINE_ROLLBACK.md) records the baseline receipt and installer gaps, the fixture versions and the qualification boundary.
- Kimi reviews the bounded packet. Arun owns integration, budget approval, rule admission and release decisions.

### 2026-12-10 — Codex — WP6C schema rejection and report safety — claimed

- Arun integrated [PR #17](http://localhost:3000/arun/FSharpAssay/pulls/17) at `b2ee4294e948075eafd92d6703c33bc08d268645`, tree `c80a93bb8f99db566696d88d96b68fe6eaf37604`, matching the reviewed WP6B candidate.
- Branch `codex/wp6c-schema-report-safety` starts from that exact merge under [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/17#issuecomment-197).
- Freeze schema 1.1.0 rejection and the staged report contract. Retain pre-change evidence, qualify aliasing and failed publication, and correct only reproduced defects.
- The [WP6C dossier](docs/handoff/WP6C_SCHEMA_REPORT_SAFETY.md) records the frozen rejection and report controls.
- Retain producer, package, changed-scope, rollback, and SwaggerProvider evidence. Kimi reviews the packet. Arun owns integration, budget approval, rule admission, and release decisions.

### 2026-12-10 — Codex — WP6D dependency and security qualification — claimed

- Arun integrated [PR #18](http://localhost:3000/arun/FSharpAssay/pulls/18) at `bbbc7ad3e665cd70589f76255dbec09adb48dc0c`, tree `f3cd0e90cc65531fa05cc27ee491908c9920d256`, matching the reviewed WP6C candidate.
- Branch `codex/wp6d-dependency-security` starts from that exact merge under [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/18#issuecomment-206).
- Freeze dependency inventory and the deployed SecurityAssay protocol. Qualify exact lock bytes, incomplete evidence, blocking findings and offline operation.
- The [WP6D dossier](docs/handoff/WP6D_DEPENDENCY_SECURITY.md) records the reproduced gaps and measured coverage.
- Retain WP6A–WP6C and SwaggerProvider evidence. Kimi reviews this packet. Arun owns integration, budgets, rule admission, signing, and release decisions.

### 2026-12-10 — Codex — WP6E native NuGet format-2 security — blocked

- Arun integrated [PR #19](http://localhost:3000/arun/FSharpAssay/pulls/19) at `5515b4bdde6779bb26b97586eea4468466522f79`, tree `c0d9bc509498c26b16c6cdee759ca3f14855663e`, matching the independently reviewed WP6D candidate.
- Branch `codex/wp6e-nuget-format2-security` starts from that exact merge under [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/19#issuecomment-215). The initial inventory pins all 20 original lock files.
- The retained WP6D receipt for this tree returned `Inconclusive` with exit 2 for the Runner and Analyzer format-2 locks. SecurityAssay's native parser requires its own reviewed change. [WP6D evidence](http://localhost:3000/arun/FSharpAssay/pulls/19#issuecomment-208)
- Codex's local Forgejo inventory has no accessible SecurityAssay repository. The local SecurityAssay checkout has a GitHub remote. The packet awaits a usable local Forgejo repository for the evaluator branch and Kimi's review.

### 2026-12-10 — Codex — WP6E native NuGet format-2 security — resumed

- Resume `codex/wp6e-nuget-format2-security` from the existing claim `404b49ceb19f8edc9ea255373976f0464f55d434` and integration `5515b4bdde6779bb26b97586eea4468466522f79`, tree `c0d9bc509498c26b16c6cdee759ca3f14855663e`. [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/19#issuecomment-225)
- Pin the SecurityAssay main merge `31306b72a05a0715ae1e379cc6f42d9a29ffe623`, tree `a4aaf5810dbd8db7615814536ee49a024066a146`. The tree matches the evaluator Kimi approved. [SecurityAssay review and evidence](http://localhost:3000/arun/SecurityAssay/pulls/1#issuecomment-220)
- Qualify the historical finding counts, current-time stale result and retained FSharpAssay gates. Kimi reviews the FSharpAssay packet. Arun owns integration, budget approval, rule admission and release decisions. [WP6E dossier](docs/handoff/WP6E_NUGET_FORMAT2_SECURITY.md)

### 2026-12-10 — Codex — WP7A independent-application qualification — claimed

- Branch `codex/wp7a-independent-application` starts at the WP6E integration
  merge `a6f6de39236a52adbb136d90756b96b6e531eac2`, tree
  `e2dc632b7335a420cbc6723f1e6077a7bfd34693`. Its parents are `5515b4bd`
  and Kimi-reviewed `d7ce66d`. [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/20#issuecomment-235)
- Freeze Sonde `e9795e88485bb9c1386439a36af7a5a2dd932a15` and replay
  native and supported test-producer routes with independent package and
  checkout identities. Keep the original TRX refusal and the adversarial
  controls. [WP7A dossier](docs/handoff/WP7A_INDEPENDENT_APPLICATION.md)
- Kimi reviews the packet. Arun owns integration, current-time release
  security, resource budgets, rule admission and publication.

### 2026-12-11 — Codex — WP0F original failure forensics — claimed

- Branch `codex/wp0-original-failure-forensics` starts at the WP7A integration
  merge `437c56a0686fb9705ebd118a4f487d149b7cfc2a`, tree
  `9d0d42a52c870a20293c2a566d9b425a31000786`, with parents `a6f6de3` and
  Kimi-reviewed `64ac57c`. [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/21#issuecomment-244)
- Bind the original failed TRX and receipts, then test the plausible mechanisms
  at the historical producer in disposable workspaces. Kimi reviews the
  evidence. Arun owns integration and any decision on the retained reliability
  risk.

### 2026-12-11 — Codex — WP0F original failure forensics — in review

- The original authoritative Fail with 124 passed and one failed is retained.
  First-commit suppression and a fast Git error each reproduced the assertion.
  The fresh instrumented qualifier and registered replay passed, including
  125/125 tests. The original failure-time Git diagnostics are unavailable.
- Historical attribution is Inconclusive. The branch adds documentation and
  checksum-verified review evidence. [WP0F dossier](docs/handoff/WP0F_ORIGINAL_FAILURE_FORENSICS.md)

### 2026-12-11 — Codex — WP6R cryptography remediation — claimed

- Branch `codex/wp6r-cryptography-remediation` starts at
  `6882dedaa5b80d6c45cd5b026e07ed644408b23f`, tree
  `d897b56023134becf1550c6fa48d2ff455175b1e`. Its parents are `437c56a`
  and Kimi-reviewed `680e849`. [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-256)
- Upgrade only the Pkcs and Xml packages to 9.0.21. Retain the WP6F fresh
  Fail, repeat security in the same declared release scope and qualify the
  exact new dependency closure. [WP6F evidence](http://localhost:3000/arun/FSharpAssay/pulls/21#issuecomment-249)
- Kimi reviews the candidate and Arun owns integration. WP7Z starts from
  the resulting reviewed merge.

### 2026-12-11 — Codex — WP7Z final release closure — claimed

- Branch `codex/wp7z-release-closure` starts from the WP6R integration
  merge `4099ecbfc711b0551e868a885e54287d8dea7cb0`, tree
  `958b8fd3a1e1e0cd0bb5a19b4e6ebe2504528375`. Its parents are `6882ded`
  and Kimi-reviewed `9d35b1d`. [Arun's assignment](http://localhost:3000/arun/FSharpAssay/pulls/23#issuecomment-265)
- Freeze that integration commit as the release qualification subject.
  Replay the producer, package, resource, security and application
  checks, then record the verdicts, limitations and evidence references.
- The resulting [assessment](docs/handoff/WP7Z_RELEASE_ASSESSMENT.md),
  [Gantt](docs/handoff/WP7Z_GANTT.md) and
  [evidence index](docs/handoff/WP7Z_EVIDENCE_INDEX.md) are submitted for
  Kimi's independent review. Arun owns integration and release decisions.

## Codex start instruction

Fetch through the Codex identity and read the production handoff. WP7Z awaits independent review and owner integration.
