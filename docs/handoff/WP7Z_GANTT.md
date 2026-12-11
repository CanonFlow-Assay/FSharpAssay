# WP0–WP7 closure Gantt

Dates are local to Forgejo (Asia/Kolkata) in December 2026. Filled cells
show the recorded work interval from PR opening to integration. WP6F and
the owner decisions have evidence or decision dates. WP7Z shows the
qualification and handoff date.

| Work package | 7 | 8 | 9 | 10 | 11 | Actual outcome and closure |
| --- | :-: | :-: | :-: | :-: | :-: | --- |
| WP0 baseline | ■ | ■ | | | | Integrated at `7409ca8` under Arun's bounded exception. Original authoritative Fail retained at 124 passed and one failed. [PR #1](http://localhost:3000/arun/FSharpAssay/pulls/1) |
| WP1 workspace coverage | | ■ | | | | Integrated at `4020592`. SwaggerProvider reached 39/40 analyzed. The signature-file disposition and the separately diagnosed working-directory incident are retained. [PR #4](http://localhost:3000/arun/FSharpAssay/pulls/4) |
| WP2 finding identity | | ■ | | | | Integrated at `436c79c`. Versioned project, target, source and occurrence identities reconcile the 9,660 repeated rows and retain origin coverage. [PR #5](http://localhost:3000/arun/FSharpAssay/pulls/5) |
| WP3 test adapters | | | ■ | | | Integrated at `c991d07`. Expecto/MTP TRX and opt-in xUnit XML are registered. A failed and skipped run retains both reasons and loses authority. [PR #6](http://localhost:3000/arun/FSharpAssay/pulls/6) |
| WP4 rule dossiers | | | ■ | | | C05, C02 and its held-out control, direct effects, C16, and architecture graphs integrated through `242641a`. Qualification is bounded to the reviewed corpora. [Evidence index](WP7Z_EVIDENCE_INDEX.md#wp0-to-wp4-evidence) |
| WP5 scale baseline | | | ■ | ■ | | Integrated at `e08c0b2`. Cold/warm and serial/parallel data cover the retained workloads, including the 1,010-file synthetic workload. [PR #14](http://localhost:3000/arun/FSharpAssay/pulls/14) |
| WP5B reliability | | | | ■ | | Integrated at `1cb137e`. Reduced the overlapping verification peak. Deadline, cancellation, resource, detached-child and cleanup results are retained. [PR #15](http://localhost:3000/arun/FSharpAssay/pulls/15) |
| WP6A reproducible packages | | | | ■ | | Integrated at `d38982f`. Unequal-root assemblies and PDBs match after the retained correction. Normalized archives are compared separately from raw ZIP bytes. [PR #16](http://localhost:3000/arun/FSharpAssay/pulls/16) |
| WP6B offline rollback | | | | ■ | | Integrated at `b2ee4294`. Forward install, rollback and reinstall verify archive and installed identities through fresh directories. [PR #17](http://localhost:3000/arun/FSharpAssay/pulls/17) |
| WP6C schema and reports | | | | ■ | | Integrated at `bbbc7ad`. Invalid schemas and report paths fail closed. Replacement remains atomic per file across nontransactional report sets. [PR #18](http://localhost:3000/arun/FSharpAssay/pulls/18) |
| WP6D dependency/security boundary | | | | ■ | | Integrated at `5515b4b`. Malformed, missing, stale and unsupported input controls preserve incomplete evidence. Explicit-file scanning and wider transaction semantics remain outside this release scope. [PR #19](http://localhost:3000/arun/FSharpAssay/pulls/19) |
| WP6E native NuGet format 2 | | | | ■ | | Integrated at `a6f6de3`. Native parser preserves target, project and role identities. Historical vulnerable Fail and the then-stale current-time Inconclusive are retained. [PR #20](http://localhost:3000/arun/FSharpAssay/pulls/20) |
| WP7A independent application | | | | ■ | ■ | Integrated at `437c56a`. Sonde's original TRX path retains ToolFailure. Supported xUnit fixture passed 17/17 in both roots with adversarial controls. [PR #21](http://localhost:3000/arun/FSharpAssay/pulls/21) |
| WP6F refreshed security baseline | | | | | ■ | Evidence accepted. The fresh baseline returned Fail with 24 High and two Medium findings. Remediation followed in WP6R. [Fresh baseline](http://localhost:3000/arun/FSharpAssay/pulls/21#issuecomment-249) |
| WP0F historical forensics | | | | | ■ | Integrated at `6882ded`. Attribution closed as Inconclusive. Historical Fail remains in the packet. [PR #22](http://localhost:3000/arun/FSharpAssay/pulls/22) |
| Gate C and resource envelope | | | | | ■ | Arun decided zero blocking/advisory admissions. Approved 115 seconds and 11,008 MiB for the registered two-worker workload. [Gate C](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-255) · [Budget](http://localhost:3000/arun/FSharpAssay/pulls/22#issuecomment-256) |
| WP6R cryptography remediation | | | | | ■ | Integrated at `4099ecb`. Pkcs and Xml resolve to 9.0.21. Kimi independently reproduced a fresh offline Pass on the release locks. [PR #23](http://localhost:3000/arun/FSharpAssay/pulls/23) · [Independent replay](http://localhost:3000/arun/FSharpAssay/pulls/23#issuecomment-260) |
| WP7Z final closure | | | | | ■ | Final recorded gates passed in the declared scope. Independent review and owner integration pending. [Assessment](WP7Z_RELEASE_ASSESSMENT.md) |

Signing, provenance and publication are separate owner decisions after
closure. The assessment and this Gantt cover the local candidate.
