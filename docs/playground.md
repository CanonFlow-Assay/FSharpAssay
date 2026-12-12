# Which playground should I use?

Start with the smallest example that can answer your question.

| Goal | Start here | What to inspect |
| --- | --- | --- |
| See analysis and verification differ | [Approval tutorial](getting-started/first-verification.md) | Compare the two receipts under one policy. |
| Understand a surviving mutation | [Large approval example](explanations/passing-mutant.md) | Identify an input that distinguishes two implementations. |
| Explore offline advice | [Decision Assist](../playground/decision-assist/README.md) | Compare the original and expanded test selections. |
| Trace a wallet retry or explore enterprise examples | [Standalone Playground](https://github.com/CanonFlow-Assay/FSharpAssay.Playground) | Follow the wallet transaction and its tests. |

## Crossing repositories

The [built-in examples](../playground/README.md) travel with this producer checkout.
The standalone repository selects its own [producer revision](https://github.com/CanonFlow-Assay/FSharpAssay.Playground/blob/main/workflows/assay.json).
Read the pin at the Playground revision you intend to reproduce.
Two packages can share a version label and still contain different builds.

Use a separate engine checkout for the [standalone qualification](https://github.com/CanonFlow-Assay/FSharpAssay.Playground/blob/main/docs/qualification.md).
Keep its evidence separate from the approval exercise.

[Documentation index](README.md)
