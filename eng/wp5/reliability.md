# WP5B qualification criteria

The starting source is merge `e08c0b210270dca44aac2a8cc0f17858dbb70edf`,
tree `a065ad3e486d7352a713db251712415154e4d796`. The earlier two-worker
sample of 17.3 GiB aggregate resident memory is a reliability incident.
Compare the same workload and configuration before and after changes.
Keep the safety watchdog distinct from proposed workload budgets.

- Measure analyzer and test overlap, elapsed and CPU time, sampled live
  RSS, owned workers, state growth, and disposal. An implementation must
  reduce or bound the peak without loosening the measurement guard.
- Preserve a completed required test failure when other evidence is
  incomplete. Unfinished verification, including signal interruption,
  must never produce an authoritative pass. Retain native process exits,
  launch and cleanup errors, incomplete receipts and absent outputs.
- Exercise resource pressure, deadlines, cancellation during analysis,
  detached descendants and unsuccessful cleanup. Bound each control and
  identify which operating system and process ownership it covers.
- Bind the exact SwaggerProvider policy, configuration and test adapter
  overlay to the timing workspaces. Report signature-file coverage,
  required test execution and evidence identity independently.
- Check the original benchmark sources and the refactored Python domain
  under the same PythonAssay rules. Identify effect adapters explicitly.
- Replay the existing producer, package, retained rules, scale and
  SwaggerProvider gates. Compare canonical JSON and SARIF bytes across
  equivalent inputs and independent roots.

Cross-root package reproducibility is tracked separately for release
review. Independently packed archives from identical source were reported
to differ in both product DLLs. Keep the original report and record
independent package member digests and any local diagnosis.
