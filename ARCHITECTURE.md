# From a project to a verdict

FsAssay answers a question about a specific project and policy. What evidence did this invocation collect, and did it satisfy the policy?

```mermaid
flowchart TD
    P["Project and locked policy"] --> A["Load projects and analyze sources"]
    A --> C["check · record required tests as notRun"]
    A --> V["verify or assess · execute registered tests"]
    V --> T["Validate reports and counters"]
    C --> R["Evaluate evidence, failures and gaps"]
    T --> R
    R --> J["Authority receipt"]
    J --> D["Assessment and readable reports"]
```

## Where each decision belongs

| Question | Source | Boundary |
| --- | --- | --- |
| What entered the scan? | [Workspace coverage](docs/handoff/WP1_WORKSPACE_COVERAGE.md) | An unloaded project leaves a gap. |
| Which observations count? | [Rule admission](docs/contracts/M3-SHAPE-RULE-ADMISSION.md) | Implementation status alone grants no authority. |
| Did the tests actually run? | [Test adapters](docs/handoff/WP3_TEST_ADAPTERS.md) | Each adapter checks its own report and process result. |
| Which outcome wins? | [Authority contract](docs/contracts/AUTHORITY-CONTRACT-v1.md#outcomes-and-precedence) | A known failure survives incomplete evidence. |
| What can a reader claim? | [Receipt guide](docs/reference/receipts.md) | Rendered reports add context. They preserve the original verdict. |

The [Shape contract](docs/contracts/SHAPE-NEW-v1.md) separates domain decisions from effects.
The runner handles files, project loading and processes. The verdict depends on the recorded evidence.
The [approval example](docs/explanations/passing-mutant.md) shows a behavioral gap that survives this entire process.

[Browse the guides](docs/README.md) · [Compare the playgrounds](docs/playground.md)
