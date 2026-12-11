# WP5B reliability and operational hardening

This packet starts at integration merge
`e08c0b210270dca44aac2a8cc0f17858dbb70edf`, tree
`a065ad3e486d7352a713db251712415154e4d796`. The 17.3 GiB two-worker
verification sample from WP5 remains a local reliability incident.
[Qualification criteria](../../eng/wp5/reliability.md)

## Verification and interruption

The CLI snapshots declared inputs, runs registered tests before loading
the F# compiler workspace, and checks the snapshot again before finalizing
the receipt. FsAssay's own Expecto suite has two named sequencing groups
across both test routes. Each test retains its existing assertions and any
concurrency inside its body. Other registered adapters retain their own
test scheduling.

The command accepts Ctrl+C and, on supported Unix platforms, SIGTERM
through final collection of authority evidence. Compiler awaits and
Git history scheduling observe the token. A completed required test
failure remains available to the authority reducer. An interruption marks
the assessment incomplete. Synchronous workspace operations can defer
cooperative cancellation until they return. Forced external termination
can leave the requested outputs absent. Process-launch and wait errors
retain their native code where the runtime supplies one.

The original intermittent WP0 FSA-TDD04 failure remains unattributed.
The WP1 working-directory failure has its own retained reproduction.
The PR carries the raw profiles, negative controls, pinned receipts and
per-workload budget proposals for Arun's review.

## SwaggerProvider timing inputs

The two standard overlay files are committed in disposable local
workspaces on top of application commit
`caabeaf80f977918b6f623775d79d5e850d8577c`. A separate overlay
adds the reviewed xUnit test project registration. The overlay diffs,
policy and configuration hashes and original application tree are part
of the evidence. The remaining F# signature coverage limit and the
required test status are recorded separately from candidate identity.

## Classification and release follow-up

The retained rule, package and application checks are enumerated in the
PR evidence. Current rule admissions remain zero. Human Gate C,
production-scale qualification and release require separate owner review.
[Cross-root package reproducibility](WP5B_PACKAGE_REPRODUCIBILITY.md)
