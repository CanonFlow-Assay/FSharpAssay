# Working on FsAssay

Start with the [task index](docs/README.md). Read the nearest instructions for a nested sample.

- For a verdict, read [outcomes and precedence](docs/contracts/AUTHORITY-CONTRACT-v1.md#outcomes-and-precedence). Preserve every reason, including gaps beside a failure.
- For test execution, check the [registered adapters](docs/handoff/WP3_TEST_ADAPTERS.md). Use fresh output paths. Keep native test reports and command exits.
- For rule changes, compare [admission decisions](docs/contracts/M3-SHAPE-RULE-ADMISSION.md) with the [policy lock](fsassay-policy.lock.json). A catalogue entry alone cannot block a verdict.
- For F# changes, read [Shape New](docs/contracts/SHAPE-NEW-v1.md) or [Shape Converge](docs/contracts/SHAPE-CONVERGE-v1.md). Keep decisions separate from effects. Use the pinned SDK and [stable build and tests](README.md#build-and-verify).
- For a packaging question, start with the [refresh consumer](playground/refresh/README.md). For the separate sample repository, follow [its producer pin](docs/playground.md).

Record the revision, policy, tool identity, command, exit and original receipt. Keep build and behavioral results separate. Leave undocumented coverage unknown.
