# Investigate a verification result

Keep the exit code, original receipt, command and test artifacts together.
The [first exercise](../getting-started/first-verification.md) produces the directories below.

## Start with the failing case

Open `red-threshold/assessment.json`. Find the failed equality case in the failure details.
Compare its name with the [limit examples](../../playground/refresh/requirements.json).
Then read the [approval decision](../../playground/refresh/Refresh.Domain/Approval.fs). Equality should succeed.
The qualifier deliberately changes that boundary in a separate consumer copy.

Compare `red-threshold/receipt.json` and `green-threshold/receipt.json`.
Retain both runs. The second receipt describes the repair.

## Choose the next action

| Evidence directory | Observation | Next action |
| --- | --- | --- |
| `analysis-not-run` | Required tests never ran. | Run verification in a trusted checkout. |
| `missing-test` | One test skipped. | Restore the required case and check the new counts. |
| `mixed-mtp` | A failure and a skip coexist. | Fix the failure and recover missing coverage. |
| `red-wire-contract` | A response field changed. | Compare the serialized response with the registered field names. |
| `invalid-mutation` | The candidate cannot compile. | Repair the candidate before judging the assertion. |

## Apply this to your project

Follow [verification and repair](../refresh/usage.md) for the command and configuration.
Use a fresh test output directory. Compare the candidate, policy and producer identities before comparing outcomes.
Record the remaining gap if the adapter cannot run a required suite.

[Receipt fields](../reference/receipts.md) · [All guides](../README.md)
