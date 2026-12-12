# FSharpAssay packaged application verification

Start with [the guided comparison](../../docs/getting-started/first-verification.md).
It covers prerequisites, output paths and expected results for this revision.
Keep the [high-amount counterexample](../../docs/explanations/passing-mutant.md) beside the passing receipt.

This independent .NET 11 consumer checks approval limits, replay behavior and cancellation.
Thirteen tests exercise domain decisions, SQLite transactions and a loopback HTTP exchange.

## Reproduce the comparison

From a clean repository root, run `bash eng/qualify-refresh.sh <fresh-output>` with a new output path.
The qualifier installs the local CLI package and copies this sample into a separate Git repository.
The consumer has no analyzer project reference.
A compatibility case retargets the consumer to .NET 10 while retaining the .NET 11 runner.
Install both runtimes.

The qualifier retains the threshold regression, missing execution, wire change and their repairs.
It also keeps an invalid mutation and a surviving high-amount mutation.
[Decision Assist](../decision-assist/README.md) provides separate failed-baseline and expanded-selection controls.

## Limits

The fixture serves one loopback request and tests local persistence.
It cannot establish distributed concurrency safety, production authentication or operational readiness.

SQLite transaction behavior follows the [Microsoft.Data.Sqlite transaction API](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions). HTTP uses the [HttpListener API](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-net-httplistener).

The initial dependency scan rejected SQLitePCLRaw.lib.e_sqlite3 2.1.11 for [GHSA-2m69-gcr7-jv3q](https://github.com/advisories/GHSA-2m69-gcr7-jv3q). The sample now pins Microsoft.Data.Sqlite 10.0.15 and SQLitePCLRaw.bundle_e_sqlite3 2.1.14. Its persistence test queries the actually loaded SQLite engine and requires at least 3.50.2, the advisory remediation boundary. The failed scan remains retained separately from fresh scans of the revised lock bytes.
