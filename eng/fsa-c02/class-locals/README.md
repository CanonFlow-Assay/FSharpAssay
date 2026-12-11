# FSA-C02 class-local qualification

The supplemental matrix qualifies compiler-generated instance functions in F#
classes when a parsed class-local `let` declares the same identifier at the
typed declaration location and shows explicit arguments. The typed declaration
must identify a class member with a function body. The new path evaluates C02
through explicit typed expression forms, including arrays used to lower
interpolation. Other rules keep their existing traversal.

The matrix exercises unchecked access, matching and shadowed guards,
interpolation, arrays, framework and custom properties, an untrusted predicate,
option payload extraction and configured shell scope. Static class-local
functions and arrays in ordinary module bindings retain their previous behavior.
The assembly executes the cases on both pinned runtimes.

This packet retains the existing C02 manifest and SwaggerProvider's frozen
positions. The pre-change result must miss exactly the two line 413 positions.
The candidate must recover those positions with identical existing observation
records and coverage. An additional C02 observation must have attributable
source-backed scope and equivalent package replay. An unrelated diagnostic
delta rejects the candidate.
