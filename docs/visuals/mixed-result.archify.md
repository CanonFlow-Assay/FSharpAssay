# Why did verification fail with incomplete evidence?

A failed assertion establishes a defect in the tested behavior. A skipped test leaves another question unanswered.
The receipt preserves both facts.

## What did the run observe?

The refresh qualifier calls this case `mixed-mtp`. One required case fails and another skips.

| Result | Count | Interpretation |
| --- | --- | --- |
| Passed | 11 | These cases completed successfully. |
| Failed | 1 | Investigate the regression. |
| Skipped | 1 | Restore the missing coverage. |

## Which decision follows?

| Question | Answer | Receipt |
| --- | --- | --- |
| Did a required test fail? | Yes | `outcome = Fail` |
| Is the evidence complete? | No | `authoritative = false` |
| Which reasons remain? | Both | `required-test-failed` and `required-test-skipped` |

## What would change the answer?

Fix only the failed case and the skip still leaves the run inconclusive.
Recover only the skipped case and the known failure still stands.
A fresh verification needs both repairs before it can pass.
