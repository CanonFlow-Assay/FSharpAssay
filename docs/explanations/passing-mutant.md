# How a passing suite missed a large approval

The [approval function](../../playground/refresh/Refresh.Domain/Approval.fs) rejects amounts above the limit.
The [qualifier](../../eng/qualify-refresh.fsx) changes that rule inside a disposable copy.
The changed rule rejects an excessive amount only while it stays below one million.

Take a valid reference and a limit of 100. Predict the decision before reading the last column.

| Amount | Original decision | Changed decision |
| --- | --- | --- |
| 100 | Approve | Approve |
| 101 | Reject | Reject |
| 1,000,000 | Reject | Approve |

These are predictions from the two conditions. The last row explains a gap in the registered tests.

## Why both receipts can pass

The [registered examples](../../playground/refresh/Refresh.Tests/Program.fs) test equality and an amount above the limit.
Those examples cannot distinguish the original rule from this change.
The altered implementation passes the same suite. Test engineers call this a surviving mutation.

Compare the baseline and survivor from [the exercise](../getting-started/first-verification.md).
A failing assertion would establish a detected difference.
A compiler error would only prevent the comparison.
A passing suite leaves the difference open for review.

## What would settle it?

A reviewer can propose a case at one million with a limit of 100.
Expect rejection. The existing function and the changed copy should disagree.
Keep the original receipts when adding a stronger test. They describe the earlier selection.

[Try a wallet mutation](../playground.md) · [All guides](../README.md)
