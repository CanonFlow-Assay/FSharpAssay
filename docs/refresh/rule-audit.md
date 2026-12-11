# FSharpAssay rule audit

The refresh retains the complete M3 partition: 35 experimental, 36 prototype and 22 dummy entries. None becomes a blocking or advisory admission. The machine inventory in `rule-audit.json` maps all 93 identities to their implementation class, existing rule page and review disposition.

## Findings that affect interpretation

`FSA-SEC09` is not a vulnerability scanner. `ProjectParser.fs` compares package names against three placeholder strings, then attempts a zero-range diagnostic that `mkLocated` discards. It neither reads resolved transitive lock identities nor consults a vulnerability database. Its catalogue `Implemented` label describes inherited source, not usable vulnerability evidence. SecurityAssay supplies a separate declared-input dependency assessment with pinned scanners and database freshness.

`FSA-SEC08` checks selected endpoint attributes; `FSA-SEC11` searches bounded ONDC-related text/types and signing names; `FSA-SEC12` searches selected logging expressions for sensitive-looking words; graph `FSA-SEC13` observes a selected HTTP/layer pattern. None establishes complete authorization, message-signature validation, privacy protection or SSRF prevention. Future admission needs actual trust-boundary specimens and application tests.

`FSA-C05` projects compiler diagnostic FS0025 across the supported pattern forms. The compiler owns pattern-match completeness. Review wildcard behavior and exception-handler coverage separately. The dossier records incomplete evidence when the compiler promotes FS0025 to an error. [FSA-C05 dossier](../rules/FSA-C05.md)

`FSA-C02` recognizes typed reference-option partial accesses and direct presence guards on the same immutable binding. Caller invariants and unrelated `.Value` members are outside that scope. The dossier distinguishes the runtime exceptions and gives behavior-preserving repair guidance. [FSA-C02 dossier](../rules/FSA-C02.md)

Profile attributes and `SuppressMessage` currently affect experimental observations. Their presence never establishes an authority exemption. Explicit configured boundaries now override source profile attributes within the selected declaration context; strict policy exceptions and baseline records retain their separate meanings. Namespace matching uses compiler symbol identity, project matching uses only declared evaluated identities, and exclusions match path segments/globs instead of arbitrary substrings.

Test-file names, property attributes, assertion counts and commit order are style observations. A useful test can contain several related assertions. Classes, objects, interop and measured local mutation are legitimate F# tools. Broad catalogue prohibitions remain unadmitted and should not trigger automatic rewrites.

## Candidate admission dossiers

| Candidate | Evidence retained or added | Evidence still required for admission |
| --- | --- | --- |
| Compiler match completeness | Reviewed two-target FS0025 projection, frozen exception-handler adjudication, dual-root replay and warning-as-error coverage control | Live editor-host parity and Human Gate C decision |
| Partial option access | Frozen guard, symbol, framework and profile cases, dual-target compiled behavior, packaged replay and held-out anchors | Independent dossier review, editor-host parity and Human Gate C decision |
| Domain effect boundaries | Typed direct-sink matrix, dual-target compiled controls, project and namespace selectors, and a SwaggerProvider held-out corpus | Independent review, real EF Core provider coverage and editor integration. Transitive effects are outside the qualified scope. |
| [FSA-C16 mutable collection construction and public results](../rules/FSA-C16.md) | Frozen constructor and result cases, compiler signature control, dual-target compiled behavior and the SwaggerProvider held-out corpus | Independent review, live editor evidence and Human Gate C decision |
| [FSA2017, FSA-ARCH01 and FSA-ARCH02](../rules/ARCHITECTURE_GRAPH_QUALIFICATION.md) | Evaluated four-project, two-target module graph, compiled controls, profile boundaries and independently authored SwaggerProvider edges | Independent review, live editor evidence and Human Gate C decision. FSA2016 remains dummy. |
| Security observations | Independent SecurityAssay adapter and declared-input controls | Language-specific security packs remain outside M0; a scanner Pass cannot admit these rules |

Admission requires a separately reviewed Gate C decision. Executed local tests qualify only their stated specimens and do not substitute for independent human adjudication.
