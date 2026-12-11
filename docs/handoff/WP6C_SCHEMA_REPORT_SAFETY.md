# WP6C schema rejection and report safety

The packet starts from the WP6B integration merge
`b2ee4294e948075eafd92d6703c33bc08d268645`, tree
`c80a93bb8f99db566696d88d96b68fe6eaf37604`. The policy and receipt schema
versions are 1.1.0. Their names, fields, and canonical encoding are
preserved.

## Frozen evidence

The pinned Linux SDK built and packed the exact base. A fresh local
install verified the pinned Refresh consumer with 13 required tests and
produced a valid receipt, SARIF, Markdown, and HTML. The reader rejected
the actual historical M2 policy, a receipt carrying the old schema
identities, future-version fields, malformed JSON, wrong types, unknown
members, and contradictory counts, policy, and candidate identities.
Invalid policy input produced a non-authoritative `Inconclusive` receipt
with exit 2.

The same build loaded a policy containing duplicate schema members and
returned authoritative `Pass` when that policy was used by the CLI. The
receipt reader accepted duplicate top-level and embedded members and
required omissions that defaulted to `false` or zero. The pinned
validator accepted the same malformed receipt bytes. Record required
constructor parameters now retain presence checks, with the declared
optional fields exempt. Duplicate JSON members are rejected during typed
deserialization. Current readers use explicit rejection for older versions.

The base also returned `Pass` when an output target overlapped its generated
TRX. The observed file digest differed from the digest recorded by the
test adapter. The report stage now rejects any normalized destination
within the required-test evidence directory before staging files. The
original TRX stays available and the invocation returns `ToolFailure`.

## Report cases

- Exercise distinct JSON, SARIF, Markdown, and HTML targets on `check` and
  `verify`, plus the assessment envelope on `assess`.
- Compare all four reports for repeated equal invocations. In an unequal
  checkout root, compare canonical JSON and SARIF byte for byte. Markdown
  and HTML carry the working directory and invocation arguments.
- Refuse normalized duplicate destinations, aliases of source and policy
  inputs, and output symlinks. Exercise live and dangling targets and
  ancestors. A relative parent segment resolving to a distinct ordinary
  target remains supported.
- Use a parent regular file to make staging fail and an existing
  directory at a report destination to make replacement fail. Staging
  leaves existing files intact. Replacement can remove an already
  replaced file. Reports left behind belong to earlier invocations.
- Keep the earlier published report and adapter TRX when reusing the
  earlier required-test directory is rejected with exit 64.

The paired qualification uses before and after packages, the same consumer
revision, and frozen expectations. It retains raw malformed inputs,
console output, command exits, receipts, test bindings, and before and
after file digests. The review attachments bind the executed results to
the exact PR head.

## Limits

Publication is nontransactional across multiple report files. The
filesystem cases cover Linux with stable directory layouts and explicit
destinations. Concurrent filesystem mutation and untested filesystem
behaviors remain outside this packet. The schema checks establish
structural and semantic consistency under the documented pins.
