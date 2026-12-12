# Read a receipt

Read the exit code alongside the receipt from that invocation.
The [authority contract](../contracts/AUTHORITY-CONTRACT-v1.md#outcomes-and-precedence) defines precedence.

| Exit | Meaning | Example |
| --- | --- | --- |
| 0 | `Pass` | All required evidence is complete and successful. |
| 1 | `Fail` | A completed required test failed. |
| 2 | `Inconclusive` | A required test never ran. |
| 3 | `ToolFailure` | The verifier cannot establish trustworthy evidence. |
| 64 | Invalid invocation | Correct the arguments before interpreting a result. |

Help can also exit zero. Look for the receipt before calling a run successful.

## Read these fields together

| Field | Question |
| --- | --- |
| `outcome` | Which result takes precedence? |
| `authoritative` | Does the run have complete evidence for a conclusive result? |
| `reasons` | What failures and missing evidence remain? |
| `tests` | Which registrations ran, failed or skipped? |
| `policy.sha256` | Does the embedded policy match the reviewed policy? |
| `projects` and `sources` | Which inputs did the analyzer observe? |

A failed test with a separate skip produces `Fail` and `authoritative=false`.
The [worked example](../visuals/mixed-result.archify.md) keeps both reasons.

## Know the bounds

The [current policy](../../fsassay-policy.lock.json) admits zero blocking rules.
A passing run can still contain experimental observations.
The [admission record](../contracts/M3-SHAPE-RULE-ADMISSION.md) explains that distinction.

Match the source tree and producer to the intended candidate.
A matching policy hash alone cannot identify the build.
See the [receipt contract](../contracts/AUTHORITY-CONTRACT-v1.md#deterministic-receipt) for identity validation.

[Configuration and reports](../refresh/usage.md) · [All guides](../README.md)
