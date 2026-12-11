# WP5 baseline procedure

[baseline.json](baseline.json) freezes the reviewed producer package, source
and toolchain identities, qualified application snapshots, execution order
bounds and failure-replay sample sizes. The source tree of the reference
package equals the tree integrated at `242641af4a8f6e7701de0e9af630ffa3a07d8099`.

## Workloads

- **Architecture.** The reviewed four-project, two-target fixture from
  `eng/architecture-graph` with linked and conditional sources.
- **SwaggerProvider.** The pinned application with its local Paket
  closure and reviewed scan configuration. The retained gates separately
  exercise the original and opt-in xUnit adapters.
- **Synthetic.** Ten SDK-style projects with 101 F# implementation files
  each. `synthetic.py` materializes identical sources and lockfiles from
  the frozen specification and the architecture fixture lock. This is a
  bounded serial scale probe.

Use a new Git checkout and private workspace for each cold scan. Pin the
commit and tree, verify the source and policy digests, restore known
offline dependencies, and build Release before timing. The cold scan
starts in a fresh CLI home with a package cache populated by the restore.
The warm scan repeats from the same workspace, package cache and CLI
home. A new CLI process runs every scan. The OS page cache is ambient.

Each small and medium workload has two one-process roots and two
two-process batches. Each root runs a cold scan followed by a warm scan.
The synthetic workload runs one cold/warm pair. Schedule producer gates
outside timing runs. Keep the SDK, worker bound, profiles, restore inputs
and node-reuse settings fixed.

## Resource and evidence protocol

`benchmark.py` consumes the frozen config, a local job plan and a fresh
output directory. Each batch contains one or two literal command vectors,
an independent workspace and private state paths. The Linux monitor owns
the process group and becomes a child subreaper for the duration of the
invocation. Descendant cleanup checks Linux process identities and records
native signalling and wait errors. An unexpected live descendant makes
the measurement invalid even when the invoked command exited successfully.
The per-invocation RSS watchdog, optional aggregate batch watchdog and
deadline protect the measurement host. Performance budgets require review.

The PythonAssay scope is `eng/wp5/domain`. That directory contains job-plan
validation, ownership selection, watchdog decisions, measurement checks
and the deterministic synthetic source manifest. `benchmark.py` owns
argument decoding, sampling and orchestration. `process_ownership.py`
reads Linux process state and operates signals and waits. `synthetic.py`
reads fixture inputs and writes the generated workspace.
`controls.py` creates and interrupts local fixtures. These four effect
adapters handle operating-system errors at their boundaries. The full
directory replay records the lexical diagnostics on those adapters.

Retain the Linux process samples, command lines and exits. GNU time
records elapsed, user and system CPU and maximum per-process resident
memory. The sampler separately records aggregate live RSS, process and
descriptor counts, workspace ownership and children surviving exit.
Aggregate RSS can count shared pages more than once, and short-lived
children can fall between samples. Measure logical bytes and file counts
for CLI home, temporary space, dependencies and build caches before and
after each command. Storage snapshots exclude the raw evidence output.

Compare complete canonical JSON and SARIF for each equivalent workload.
Keep raw command output, input hashes, policy and package identities.
Run `python eng/wp5/controls.py <fresh-output> --previous-monitor <baseline-benchmark.py>`
to replay native ENOMEM, the deadline and RSS watchdog, an escaped child
and a simulated refusal at the Linux signalling boundary. Preserve any
leftovers or missing evidence. The Linux monitor's subreaper applies to
the benchmark invocation. The product's registered test runner retains
its .NET process-tree cancellation boundary.

## Git reliability replay

Retain the original WP0 failure and its TRX and receipt. Preserve the
separate WP1 process-launch evidence and the known `log.showRoot` control.
Use the unchanged integration tree with explicit, owned invocation
directories. Repeat the registered stable suite in serial and under
parallel independent workloads. Run a bounded focused literal-path
sample under native launch tracing and ordinary contention. Preserve
both attempts that reproduce a failure and attempts that complete.
An absence of recurrence leaves the historical cause unattributed.
