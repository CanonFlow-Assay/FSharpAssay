# WP5 scale and reliability baseline

This first bounded WP5 packet binds to PR #13 integration commit
`242641af4a8f6e7701de0e9af630ffa3a07d8099`, tree `cea7cdaa1110efefc31097436d1dcb52faba7896`.
The reference package was built from the reviewed source at
`f0b9167f73861f8b12194eff4986409b04612157` with the same tree.
SHA-256 `9f9b64a43e935e0c442995eacc88bd8e3291ca674f371e1fa0aa4c6f43fc89c9`.

The [reproduction procedure and frozen inputs](../../eng/wp5/README.md)
describe the source, toolchain and resource measurement. FsAssay behavior,
analyzer and verification policy stay at the integrated implementation.

## Executed workloads

The architecture fixture analyzed 8/8 files across four projects and two
targets. SwaggerProvider analyzed 39/40, retaining its signature coverage
gap. The synthetic workload analyzed 1,010/1,010 implementation files
across ten projects. Each workload produced byte-identical complete JSON
and SARIF across its runs. The first two workloads also matched the
previous reviewed projection byte for byte. These are static scans and
each returned `Inconclusive` at exit 2.

Wall and CPU columns show the median and observed range in seconds.
Memory is the highest sampled aggregate RSS for one invocation, in MiB.

| Workload | Mode | Scans | Wall | User + system CPU | Peak RSS |
| --- | --- | ---: | ---: | ---: | ---: |
| architecture | serial cold | 2 | 6.81 (6.59–7.03) | 7.99 (7.91–8.07) | 344.6 |
| architecture | serial warm | 2 | 6.71 (6.52–6.91) | 8.09 (7.74–8.44) | 337.2 |
| architecture | parallel cold | 4 | 7.11 (7.01–7.54) | 8.28 (8.00–8.97) | 336.2 |
| architecture | parallel warm | 4 | 6.95 (6.63–7.26) | 8.27 (7.99–8.60) | 337.0 |
| swagger | serial cold | 2 | 42.37 (39.84–44.89) | 58.17 (54.67–61.66) | 1976.6 |
| swagger | serial warm | 2 | 40.61 (39.66–41.56) | 55.79 (53.74–57.84) | 1846.2 |
| swagger | parallel cold | 4 | 42.67 (42.28–45.09) | 58.52 (57.92–62.67) | 1986.1 |
| swagger | parallel warm | 4 | 46.41 (45.82–47.18) | 64.09 (62.93–64.70) | 2058.5 |
| synthetic | serial cold | 1 | 15.89 (15.89–15.89) | 21.35 (21.35–21.35) | 428.4 |
| synthetic | serial warm | 1 | 15.60 (15.60–15.60) | 21.27 (21.27–21.27) | 429.5 |

The peak simultaneous batch process counts were five for architecture,
five for SwaggerProvider and two for the serial synthetic probe.
Each parallel batch overlapped in the process samples. The largest
sampled descriptor totals per invocation were 219, 451 and 211,
respectively. Measured directory snapshots kept the same logical byte
and file counts through all 26 scans.

No sampled descendant remained live at the end of the 26 scans. The
separate cancelled SwaggerProvider check returned
`-15` after the harness sent termination to its process
group. It had no live descendants at exit or complete analysis receipt.
The benchmark retained its isolated workspaces and outputs for review.

Each invocation has a new FCS checker and CLI process. Warm runs can
reuse disk and OS state. They do not measure retained in-process
FCS caches or long-running editor workloads. Time and sampled RSS are
observations of the local machine and schedule. The sampler cannot
detect every short-lived process or identify compiler hotspots by
symbol. Logical file and byte counts cover the declared state directories.

## Budget proposals for owner review

Each proposed wall budget adds 25% headroom to the largest observed wall
time and rounds up to a second. Each proposed batch memory budget adds
25% to the peak sampled aggregate RSS and rounds up to a 64 MiB boundary.
These are starting points for reproduction on the same machine and
workload, with the measured worker count. The synthetic figures have
only one cold/warm pair and no parallel evidence.

| Workload | Workers | Max observed wall per scan, s | Peak batch RSS, MiB | Proposed wall, s | Proposed batch RSS, MiB |
| --- | ---: | ---: | ---: | ---: | ---: |
| architecture | 2 | 7.54 | 673.3 | 10 | 896 |
| swagger | 2 | 47.18 | 3766.7 | 59 | 4736 |
| synthetic | 1 | 15.89 | 429.5 | 20 | 576 |

The 240-second watchdog and 6 GiB per-invocation RSS guard were the
collection limits. The proposed budgets were derived after measurement
and remain unreviewed.

## WP0 reliability remains open

The original WP0 registered verification is retained with **124 passed
and one failed**, the raw TRX, the failing receipt and its command
environment. Its FSA-TDD04 failure did not include native launch data.
The separate WP0 `log.showRoot=false` control reproduced an empty
first-commit query. The later WP1 run failed at 125 passed and one
failed and captured two Git launch failures. Its separately reproduced
ambient working-directory race is retained with its syscall trace.
Those controls do not attribute the original WP0 failure.

The original 6 GiB harness guard interrupted all four registered runs
before the suite could supply a completed TRX. Three aborted runs had a
live descendant at the first post-exit sample. Each recorded cleanup
finished with zero live descendants. A separate reliability pass used a
10 GiB per-invocation guard with two workers and fresh temporary and CLI
homes. Its largest registered batch reached 17,697.5
MiB sampled aggregate RSS. The check workload measurements retain their
original guard.

At the recorded peak of the first completed serial verification,
sampled RSS grouped by command was FsAssay.Tests 5,073.8 MiB, dotnet 2,081.5 MiB, fsassay 2,009.4 MiB. That snapshot
identifies overlapping analyzer and test-runner memory in this workload.
The values are resident-page sums.

The unchanged integration tree completed 4 registered runs
with 150/150 tests each and 5 focused literal-path runs, one
under native launch tracing. The registered JSON and SARIF were
byte-identical across the four runs. The original failure did not recur
in this bounded sample. Current missing-Git, missing-working-directory
and deleted-invocation-directory controls each returned native `ENOENT`
with distinguishable directory and executable evidence. Product
behavior and cache policy remain unchanged.

## Qualification and review

The PR carries fresh producer, package, retained-rule and SwaggerProvider
receipts for the submitted candidate. The replay includes the stable
cancellation and timeout controls, and recomparisons against the measured
application and synthetic outputs.

The Python harness compiled with Python 3.14.7 and executed the resource
matrix. PythonAssay reported lexical `Fail` on the two shell
scripts for named I/O and exceptions (`PYA-F001` 12 and
`PYA-F002` 4). The receipt is retained alongside separate
runtime behavior evidence. The harness owns processes, files and error
handling at the shell boundary.

The packet leaves WP4 open and carries zero blocking or advisory
admissions. Production-scale conclusions require independent reproduction
and approved budgets. Existing editor and SwaggerProvider limits remain
explicit.
