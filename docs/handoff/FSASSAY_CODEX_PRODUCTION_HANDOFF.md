# FsAssay production-hardening mission for Codex

## Mission

Work autonomously on the local FsAssay repository to turn the experimental analyzer into a credible, production-oriented F# verification CLI. Execute the work in bounded, evidence-backed iterations. Use local Forgejo for branches, reviews, and handoffs. Do not publish to GitHub, NuGet, or any other external service.

This is one mission with an internal execution loop, not permission for one giant unreviewed change. Produce a qualified release candidate and an honest readiness assessment. Do not declare production approval, rule admission, certification, or a public release without the required human decisions.

## Current assessment

- Confidence in the evidence-model idea: 8/10.
- Confidence in current production readiness: 3/10.
- Strongest asset: deterministic, evidence-bounded receipts that distinguish `Pass`, `Fail`, `Inconclusive`, and `ToolFailure`.
- Largest technical gap: incomplete real-world F# compiler/workspace coverage.
- Largest product gap: narrow test-producer support and unqualified rule quality.
- Largest business risk: users may mistake numerous experimental observations for validated analysis authority.

The SwaggerProvider independent reproduction established these baseline facts:

- SwaggerProvider commit: `caabeaf80f977918b6f623775d79d5e850d8577c`.
- SwaggerProvider tree: `830b092f7b1819fbe9436c9ddc127f3dfef7b077`.
- FsAssay source commit: `5f28e0d6c83d68aaeb701c73c7efb1e4057b11f7`.
- FsAssay source tree: `16392eaaa5cf10467b46c30caf7ce075af7b3a85`.
- FsAssay package identity: `FsAssay.Cli` `1.0.4`, built from a local feed.
- Required SDKs: `11.0.100` for FsAssay and `10.0.301` for SwaggerProvider.
- Release build: exit 0, 59 warnings, zero errors.
- Original VSTest run: exit 0, zero tests executed.
- FsAssay `check`: `Inconclusive`, exit 2.
- Four projects loaded; five of 40 eligible files analyzed; 35 files had incomplete compiler/workspace evidence.
- The registered `swagger-unit` test remained `notRun`.
- Findings: 429 experimental plus 2,742 prototype observations, totaling 3,171.
- Paket-linked files accounted for 3,028 observations.
- Eight exact duplicate finding rows occurred, including duplicate FSA2022/fingerprint/location records.
- A separate xUnit.v3 4.0.3 probe produced 603 passes, one skip, and zero failures. That result is independent of FsAssay authority.
- FsAssay `verify` against the original xUnit setup returned `ToolFailure`, exit 3, because the registered TRX report was not emitted.
- Fresh SwaggerProvider JSON and SARIF were byte-identical to the published evidence.

Review evidence is retained under `/home/arun/Developer/temp/reproduction`. Treat that directory as read-only reference evidence, not as the implementation workspace.

## Required reading and authority order

Before editing, read and follow:

1. Applicable repository `AGENTS.md` files.
2. `/home/arun/Developer/CanonFlowFoundation/skills/catalog.json` and the smallest applicable skill set, including `stylish-fsharp`, `application-change-lifecycle`, and `evidence-bounded-verification`.
3. `docs/contracts/AUTHORITY-CONTRACT-v1.md`.
4. `docs/contracts/SHAPE-NEW-v1.md` and `docs/contracts/SHAPE-CONVERGE-v1.md`.
5. `docs/contracts/M3-SHAPE-RULE-ADMISSION.md`.
6. `docs/refresh/usage.md`, `docs/refresh/rule-audit.md`, `docs/refresh/security.md`, and `docs/refresh/retrospective.md`.
7. `docs/PRODUCT-BOUNDARIES.md` and the current stable qualification scripts.

Current repository instructions and executed evidence take precedence over aspirational wording in this handoff. If a requirement conflicts with the authority contract or an existing required behavior, stop that work packet and request a human decision instead of silently changing the contract.

## Non-negotiable rules

1. Preserve `Pass`, `Fail`, `Inconclusive`, and `ToolFailure` semantics and their documented precedence.
2. Missing, incomplete, unsupported, skipped, unexpectedly zero, or unexecuted required evidence must never become `Pass`.
3. Keep compilation, static analysis, executed tests, security scans, and human approval as separate evidence classes.
4. Do not describe hashes as signatures, attestations, authenticity, or proof of truth.
5. Do not promote `Implemented`, `Experimental`, or `Prototype` status into blocking or advisory authority.
6. Do not weaken, delete, skip, rewrite, or hide an inconvenient test to obtain green evidence.
7. Do not suppress findings, exclude scope, lower policy, relax schemas, or change expected counts merely to obtain a preferred verdict.
8. Do not use blanket baselines, broad suppressions, wildcard exceptions, or unbounded framework exemptions.
9. Do not automatically rewrite application source in response to experimental observations.
10. Do not treat finding-count reduction as evidence of correctness or modernization.
11. Do not silently upgrade the SDK, compiler, dependencies, target frameworks, or test frameworks.
12. Do not add a server, dashboard, RBAC system, telemetry system, plugin migration, or GUI as part of this CLI-hardening mission.
13. Do not execute untrusted scripts merely to inspect them. Test execution is limited to reviewed, trusted local projects.
14. Do not access or print credentials. Do not create credentials or change Forgejo users or permissions.
15. Do not use destructive Git commands, reset another person's work, or modify the existing dirty source checkout.
16. Do not push to GitHub or publish a package. Local Forgejo branches and pull requests are the only permitted remote collaboration surface.
17. Keep generated output, packages, caches, logs, and receipts out of source commits unless an existing repository contract explicitly requires a tracked evidence file.
18. Stop rather than fabricate unavailable evidence. Record `Inconclusive` or `ToolFailure` accurately.

## Workspace and source control bootstrap

1. Inspect the existing repository without changing it. The current checkout has unrelated modifications and must not be reused.
2. Identify the local Forgejo target repository and authenticated remote through existing authorized configuration. If no target or authorization exists, continue locally and report the exact Forgejo step that remains blocked; do not invent a remote or bypass authentication.
3. Create a new clean local clone or worktree at the reviewed base. Record the base commit, tree, SDK, runtime, FCS, policy SHA, and configuration SHA.
4. Use branch `codex/fsassay-production-integration` for local integration.
5. Use one focused branch per work packet, prefixed `codex/`.
6. Never merge directly into `main`. Integrate reviewed work packets only into the mission integration branch.
7. Open or update a local Forgejo pull request for each completed work packet when the repository is available. Link the raw evidence and remaining limitations.
8. Do not rewrite commits already pushed to Forgejo. Do not squash away retained failure evidence.

## Production acceptance gates

A work packet is complete only when its new behavior and all retained behavior are exercised. The final candidate remains unqualified until every applicable gate below has evidence.

### Correctness and authority

- All existing stable tests execute with their required count, with zero unexpected skips or failures.
- Every supported qualification project has complete compiler/workspace evidence. Unsupported shapes remain explicitly diagnosed and non-authoritative.
- A zero-test required suite cannot pass.
- Failed required tests remain `Fail` even when unrelated evidence is incomplete.
- Missing or malformed reports cannot become success.
- Invalid identities, contradictory counts, and stale or reused output are rejected.
- Targeted authority mutations are killed by unchanged validators. Any surviving verdict-forgery mutation blocks qualification.

### Determinism and identity

- Three repeated scans in each of two independent checkout roots produce byte-identical canonical JSON and SARIF for equivalent evidence.
- Source, tree, policy, configuration, tool, dependency, project, target-framework, and test-producer identities are explicit.
- No exact duplicate finding exists within the same project/target/analysis identity.
- If observations from separate targets are intentionally retained, project and target-framework context disambiguates them without changing historical fingerprints silently.

### Rule quality

- Every candidate rule has normative scope, non-claims, remediation risks, and framework boundaries.
- Positive, negative, hostile, boundary, and packaged-consumer specimens execute successfully.
- Curated negative fixtures produce zero false positives for an admitted rule; curated positive fixtures produce every expected finding. This proves only the curated corpus, not universal precision or recall.
- Held-out examples and independent review are recorded before blocking admission.
- Dummy rules remain non-authoritative until real implementations and evidence exist.
- Human Gate C separately approves every blocking admission. Codex cannot grant it.

### Test-producer support

- Expecto/Microsoft Testing Platform/TRX behavior remains intact.
- xUnit.v3 has an explicit adapter or an explicit unsupported diagnosis; it must not silently disappear.
- Any xUnit adapter validates process identity, exit status, report schema, counts, freshness, and source/test-project identity.
- Unexpected zero execution and skipped required tests remain non-passing evidence.
- Timeouts, cancellation, build failure, malformed output, and process cleanup have executable acceptance cases.
- The independent SwaggerProvider 603-pass/one-skip case is reproduced through any newly claimed supported route before support is announced.

### Scale and reliability

- Benchmark the unchanged baseline before optimization; retain machine, SDK, input, concurrency, elapsed-time, memory, and result identities.
- Include small, medium, multi-project, multi-target, Paket-linked, generated-source, and large synthetic or public F# workloads. Include at least one workload exceeding 1,000 source files without treating that size as proof of unlimited scalability.
- Establish explicit owner-reviewed time and memory budgets from measured workloads before making a production-scale claim.
- Parallelism is bounded; cancellation and resource disposal are tested.
- Repeated execution does not leak child processes, file handles, temporary directories, or unbounded caches.
- Performance improvements retain byte-equivalent findings and verdicts for equivalent inputs.

### Security and operational readiness

- Analysis remains offline by default; restore, provisioning, and serving are separately identified operations.
- Process arguments are structured, not shell-concatenated. Timeouts and output bounds are enforced.
- Output traversal, symlink, aliasing, stale-output, and hostile-path controls remain covered.
- Dependency and lockfile support is explicit; unsupported formats remain non-authoritative.
- New high/critical security findings block the release candidate. Missing security evidence is not a pass.
- Local package installation, offline consumption, uninstall/rollback, and payload/source identity are exercised from a fresh local archive.
- Versioned schema migration or explicit rejection is documented and tested.
- Documentation states supported platforms, resource limits, failure recovery, security boundaries, and known limitations.

## Ordered work packets

Complete these in order unless a dependency investigation establishes a different order. Do not begin rule admission before coverage, determinism, and test integration are reliable.

### WP0 — Freeze the baseline and reproduce the evidence

- Create the clean workspace and record source/toolchain identities.
- Run locked restore, Release build, stable ordinary tests, stable direct tests, packaged consumer checks, and the current self-audit.
- Reproduce the SwaggerProvider build, zero-test VSTest result, FsAssay check, and separate xUnit probe.
- Store raw commands, exit codes, logs, JSON, SARIF, TRX/XML, and checksums under ignored artifacts.
- Retain failures as failures. Establish whether any current failure predates the candidate.

Exit gate: a third party can reproduce the same baseline from the recorded instructions without using the original dirty checkout.

#### WP0F — Original intermittent-failure forensics

- Preserve the 124-pass/one-failure registered run and its passing controls.
  Compare failure-time evidence with controlled Git history, process-launch
  and contention experiments on the original producer.
- Require a demonstrated historical cause before a product correction. A
  correction needs a focused failing-before/passing-after regression.
  [Forensics dossier](WP0F_ORIGINAL_FAILURE_FORENSICS.md)

### WP1 — Repair FCS/MSBuild workspace coverage

- Diagnose every incomplete SwaggerProvider source by root cause: project evaluation, references, FCS options, generated files, multi-targeting, conditional compilation, Paket linking, or unsupported syntax.
- Fix the smallest producer-side causes without changing SwaggerProvider to suit the analyzer.
- Add representative regression fixtures for Paket, linked files, multi-target projects, generated sources, and conditional properties.
- Preserve explicit unsupported outcomes for shapes that remain unsupported.

Exit gate: every supported SwaggerProvider eligible file has complete evidence, or each remaining file has a precise supported-scope exclusion that keeps the result non-authoritative. No blanket exclusion is acceptable.

### WP2 — Normalize finding identity and actionable scope

- Reproduce the eight duplicate rows and identify whether they arise from multi-targeting, repeated graph traversal, or rule execution.
- Introduce a versioned internal observation identity containing the minimum project/target/source/rule/location/fingerprint context needed to explain multiplicity.
- Deduplicate only observations proved to represent the same analysis occurrence.
- Distinguish first-party, linked third-party, generated, excluded, and policy-selected sources without erasing their coverage evidence.
- Correct misleading wording such as calling unadmitted observations “violations.”
- Repair demonstrably false heuristic behavior, including magic-number observations caused solely by named enum constants where applicable.

Exit gate: SwaggerProvider findings reconcile across JSON, SARIF, summaries, and console output; no unexplained exact duplicates remain; first-party and third-party counts are separately visible.

### WP3 — Add explicit test-adapter boundaries

- Define a small adapter contract for discovery, build, execution, report parsing, identity, timeout, cancellation, and cleanup.
- Keep unsupported producers explicit and non-authoritative.
- Implement xUnit.v3 support only if its actual executable/report contract can be validated robustly.
- Add zero-test, skipped, failed, malformed, stale, contradictory, timeout, cancellation, and wrong-report controls.
- Prove the original SwaggerProvider suite through the claimed adapter without treating a separate run as ambient authority.

Exit gate: supported producers produce validated nonzero evidence; unsupported or malformed producers cannot pass; no test adapter executes through a shell command string.

### WP4 — Build a rule-qualification pipeline

- Inventory all 93 rules by executable implementation, evidence availability, current class, known false positives, and missing dossier sections.
- Start with a small set of high-value candidates rather than trying to admit all 93.
- Add per-rule positive, negative, hostile, boundary, framework, and consumer-package matrices.
- Run held-out and independent adjudication. Preserve survivors, false positives, and unsupported cases.
- Prepare admission pull requests, but leave every rule non-admitted until Human Gate C approval.

Exit gate: each proposed admission has a complete dossier and independent review; the default remains zero blocking/advisory admissions without that approval.

### WP5 — Qualify scale, concurrency, and resource ownership

- Create deterministic benchmark inputs and record baseline costs.
- Profile before changing concurrency or caching.
- Bound worker counts and cache growth; propagate cancellation; dispose workspaces and processes.
- Use content-bound cache keys that include every semantic input.
- Run determinism checks after optimization and compare complete evidence, not only finding totals.

Exit gate: measured workloads meet reviewed budgets with no semantic drift, resource leak, or unbounded fan-out. Otherwise retain the limitation and do not claim production scale.

### WP6 — Harden package, security, and operational qualification

- WP6A qualifies cross-root package bytes and offline consumption of the
  exact archive. Keep raw zip identity, normalized package identity,
  decoded repository metadata and portable debug evidence in the review
  packet. [Reproducibility dossier](WP5B_PACKAGE_REPRODUCIBILITY.md)
- WP6B qualifies a forward install, rollback and forward reinstall
  from pinned local archives. Retain the selected archive, executed
  payload and fresh consumer receipt for each transition.
  [Offline rollback dossier](WP6B_OFFLINE_ROLLBACK.md)
- WP6C qualifies explicit schema rejection and staged report safety.
  [Schema and report dossier](WP6C_SCHEMA_REPORT_SAFETY.md)
- WP6D qualifies dependency lock handling and the independent security
  gate. [Dependency and security dossier](WP6D_DEPENDENCY_SECURITY.md)
- WP6E binds the reviewed SecurityAssay evaluator and qualifies native NuGet
  format-2 locks at the approved historical instant. The current-time
  freshness gate stays open. [NuGet format-2 dossier](WP6E_NUGET_FORMAT2_SECURITY.md)
- WP6R addresses the two cryptography dependencies identified by the fresh
  WP6F scan. Repeat the security gate on the exact new locks using the
  approved offline database. [Cryptography remediation](WP6R_CRYPTOGRAPHY_REMEDIATION.md)
- Exercise independent local package production and consumption.
- Retain offline-default and network-separation evidence.
- Run dependency/security checks with their actual supported lock formats.
- Validate rollback, schema rejection/migration, report staging, symlink refusal, and stale-output refusal.
- Prepare signing/provenance release procedures if infrastructure exists, but do not sign or publish using credentials.

Exit gate: a clean consumer can install and run the exact candidate offline, verify its source/package identity, and roll back; all known security and operational limits are disclosed.

### WP7 — Final adversarial qualification and handoff

- WP7A runs independent-application qualification against the local Sonde
  checkout while current-time release security remains open. Preserve the
  native producer's result alongside supported-producer and adversarial
  controls. [Independent-application dossier](WP7A_INDEPENDENT_APPLICATION.md)
- Run every retained stable and new acceptance suite through ordinary and direct entry points where supported.
- Repeat JSON/SARIF determinism checks in independent roots.
- Re-run SwaggerProvider and at least one additional independent F# application not used during implementation.
- Include deliberate failing, zero-test, skipped, invalid-source, stale-report, unsupported-producer, and tampered-receipt controls.
- Record unresolved findings, unsupported shapes, performance limits, security limits, and human decisions still required.
- Produce a release-candidate assessment, not an automatic production approval.
- WP7Z records the qualification of the exact WP6R integration source, its
  final evidence and its known limits. Keep the documentation review head
  and qualified package identity explicit. Arun owns integration and the
  separate signing, provenance, publication and production decisions.
  [Final assessment](WP7Z_RELEASE_ASSESSMENT.md) · [Closure Gantt](WP7Z_GANTT.md)
  · [Evidence index](WP7Z_EVIDENCE_INDEX.md)

Exit gate: all mandatory gates pass or the candidate is explicitly labeled unqualified. No unresolved authority forgery, silent zero-test success, known high/critical vulnerability, or unexplained scope loss may remain in a qualified candidate.

## Autonomous execution loop

Use this loop for every work packet:

1. **Select:** choose the oldest incomplete work packet whose dependencies are satisfied.
2. **Bind:** record base commit/tree, relevant files, configuration, toolchain, and acceptance criteria.
3. **Reproduce:** run the existing behavior and retain the raw result. Add a real acceptance case and demonstrate its pre-change failure when practical.
4. **Implement:** make the smallest coherent F# change. Keep domain decisions pure and isolate FCS, MSBuild, Git, filesystem, network, and process effects in adapters.
5. **Verify:** run formatting where configured, locked restore/build, retained tests, new acceptance tests, and FsAssay against the actual changed F# scope. Keep raw receipts and exact exit codes.
6. **Challenge:** run relevant rejection, cancellation, timeout, stale-input, and mutation controls. Restore all mutation specimens immediately.
7. **Review:** inspect the diff, public contracts, comments, documentation, generated files, dependency changes, and evidence completeness. Do not replay unrelated passed scopes without a relevant change.
8. **Commit locally:** commit only the focused source change with a precise message. Never include caches, packages, build output, secrets, or unrelated edits.
9. **Exchange:** push the focused branch to local Forgejo and open/update its pull request. Include evidence and unresolved limits. Merge locally into the mission integration branch only after its required gates are green.
10. **Advance or stop:** mark the packet complete only when its exit gate is satisfied. Otherwise record it blocked and select independent work that does not depend on the blocked result.

### Loop guards

- Diagnose before retrying. Never repeat an unchanged failing command as a substitute for diagnosis.
- After three unsuccessful implementations of the same root cause, stop that packet and request human review.
- Stop immediately for credential requests, external publication, destructive history changes, ambiguous authority changes, or a requirement to suppress evidence.
- A ToolFailure never counts as a completed check.
- A failing retained test blocks integration; do not move it to an unrelated expected-failure list.
- Do not run infinite watch, server, polling, or retry loops. Bound every process and clean up child processes.
- Keep each Forgejo update tied to a completed candidate; do not create noisy automated comment or commit floods.

## Required per-packet handoff record

Record this in the Forgejo pull request or, if Forgejo is unavailable, in the local handoff summary:

- Work packet and intended behavior.
- Base commit/tree and candidate commit/tree.
- Actual changed scope.
- Commands, working directories, exit codes, and raw artifact paths.
- Compiler/build result and executed test counts.
- FsAssay producer, source, configuration, policy, verdict, authority flag, reasons, and receipt hash.
- Security and package evidence when applicable.
- Retained failures and pre-existing failures.
- New limitations and remaining unsupported behavior.
- Reviewer decision required, if any.

## Final response required from Codex

Return a concise release-candidate report containing:

1. What changed, grouped by work packet.
2. What behavior was retained.
3. What was independently executed, including exact counts and verdicts.
4. Before/after SwaggerProvider coverage, finding, duplicate, and test-producer evidence.
5. Determinism, scale, security, package-consumer, and adversarial results.
6. Every unresolved defect, unsupported case, and missing human decision.
7. Local Forgejo integration branch and pull-request links, or the exact blocked exchange step.
8. A clear final label: `Qualified release candidate`, `Inconclusive`, or `Not qualified`.
9. No claim of production approval, universal rule precision, complete security, or public release unless separately authorized and evidenced.

Begin with WP0 now. Continue autonomously through independent work packets, but stop at the stated safety and human-approval boundaries.
