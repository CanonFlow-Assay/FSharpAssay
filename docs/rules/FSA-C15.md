# FSA-C15

## Metadata
- **Severity:** Minor
- **Message:** Catalogue Violation: Direct use of known effectful sink in core logic
- **Related Rules:** None

## Explanation
In a resolved core scope, FSA-C15 observes compiler-resolved calls to
`Console.Write`, `Console.WriteLine`, `Console.ReadLine`, `File.WriteAllText`,
`File.ReadAllText`, `File.Delete`, `DbContext.SaveChanges` and
`DbContext.SaveChangesAsync`. It matches the declared type and member and
checks the defining assembly identity. The WP4 fixture exercises the .NET
console and file sinks and rejects a same-named EF Core lookalike. Positive
execution with a real EF Core provider remains unqualified.

The rule observes the typed direct call. Effects through injected ports,
indirect calls and custom library functions are outside this scope. The
qualification policy records the rule as experimental. Existing policy
snapshots retain their recorded classes. [Qualification dossier](DOMAIN_EFFECTS_QUALIFICATION.md)
