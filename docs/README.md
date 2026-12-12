# FsAssay documentation

**New to FsAssay?** [Compare analysis with verification](getting-started/first-verification.md).
You will follow one approval request through two receipts.

## Choose a task

| Your question | Read this |
| --- | --- |
| How do I reproduce the example? | [Packaged refresh application](../playground/refresh/README.md) |
| Which playground has the database exercise? | [Playground guide](playground.md) |
| Why did verification stop? | [Investigate a result](how-to/investigate.md) |
| How do I configure my own solution? | [Verification and repair](refresh/usage.md) |
| Which test reports can I use? | [Registered adapters](handoff/WP3_TEST_ADAPTERS.md) |
| What do the exits and receipt fields mean? | [Receipt reference](reference/receipts.md) |
| Can a passing sample contain a defect? | [The high-amount counterexample](explanations/passing-mutant.md) |

## Review a decision

- [Architecture](../ARCHITECTURE.md) connects workspace loading, test execution and the receipt.
- [Authority](contracts/AUTHORITY-CONTRACT-v1.md) defines precedence and identity checks. [Trace a mixed result](visuals/mixed-result.archify.md) for a worked example.
- [Rule admission](contracts/M3-SHAPE-RULE-ADMISSION.md) explains why historical rules carry different weight.
- [Shape New](contracts/SHAPE-NEW-v1.md) covers new work. [Shape Converge](contracts/SHAPE-CONVERGE-v1.md) covers migration.
- [Product boundaries](PRODUCT-BOUNDARIES.md) separate the qualified surface from experimental tools.

Use documents from the same revision as the producer when investigating historical evidence.
[Return to FsAssay](../README.md)
