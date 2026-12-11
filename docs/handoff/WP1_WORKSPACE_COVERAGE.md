# WP1 FCS and MSBuild workspace coverage

WP1 evaluates the project graph under the selected build configuration and retains source evidence for each evaluated target framework. The pinned SwaggerProvider case improves from **5 to 39 of 40 eligible paths analyzed**. The same four projects load. The F# signature retains explicit compiler-incomplete evidence.

## Initial WP1 evidence

| Input | Identity |
| --- | --- |
| Integration base | Commit `6e0a24cc6e65145040f87af9d65b5ce0903373ff`, tree `e6441fa43f0b39353ae5986244d49f66ee8d6663` |
| Initial tested producer | Commit `3a7bbf0567cd32547d691dde41c8db6a9d4c9600`, tree `b40491769bdf5c39f8c5ae61657e4286b39ad7f7`, `FsAssay.Cli` `1.0.4` |
| Producer toolchain | .NET SDK `11.0.100`, .NET runtime `11.0.0`, FCS `43.13.404.0`, Ionide.ProjInfo `0.76.0` |
| SwaggerProvider | Commit `caabeaf80f977918b6f623775d79d5e850d8577c`, tree `830b092f7b1819fbe9436c9ddc127f3dfef7b077`, .NET SDK `10.0.301` |
| SwaggerProvider scan inputs | The WP0 policy and `.fsassayrc` bytes. The evidence directory retains hashes for both files and `paket.lock`. |

The SwaggerProvider checkout kept its tracked files at the pinned commit. The provisioned policy and scan configuration remained untracked, so the case also retains the candidate worktree evidence limit. The producer policy still admits zero blocking and advisory rules.

## Diagnosis of all 35 incomplete paths

| Paths | Evidence | Result |
| --- | --- | --- |
| 27 test and server paths, including the test SDK entry point | The default workspace pointed at missing Debug reference assemblies. FCS reported FS0078 and FS0084. Evaluating Release against the existing Release outputs recovered all 27. | Analyzed |
| Six paths in the design-time project, including the two Paket-linked FSharp.Data sources | The design-time project omits an explicit `FSharp.Core` dependency. The SDK compiler compiled the unchanged project using its implicit assembly. The workspace options omitted that assembly and FCS reported missing built-in types. The adapter now binds the evaluated compiler's adjacent `FSharp.Core.dll`. | Analyzed |
| `paket-files/fsprojects/FSharp.TypeProviders.SDK/src/ProvidedTypes.fsi` | The signature participates in F# compilation. The analyzer's implementation-tree rules have an explicit unsupported shape for signature files. | Compiler-incomplete |
| `src/SwaggerProvider.DesignTime/OperationCompiler.fs` | The pinned SDK builds the source. The explicit-source FCS file check reported FS0001 and FS0193 on typed string interpolation on both design-time targets. Explicit F# 10 language selection retained the errors. The pinned FCS background builder returned a complete implementation tree on both targets. A smaller fixture reproduced the explicit-source discrepancy and passed with the background checker. | Analyzed |

The path-by-path comparison is in `path-diagnosis/swagger-incomplete-by-path.json`. The baseline and controlled workspace traces include the actual compiler arguments, project references, source membership and original diagnostics.

## Implementation and regression

- `--configuration Release` passes the build configuration to workspace evaluation. The default CLI path retains MSBuild's selection. Registered test execution keeps its existing Release command.
- The loader evaluates missing inner targets from MSBuild's declared frameworks. An in-memory project reference must match a path selected by the project's compiler arguments. A reference the compiler omitted stays outside the FCS reference list.
- Each workspace scan creates a fresh FCS project checker and uses its background builder for on-disk project files. The scan checks that the source used for analyzer context did not change during type checking.
- A successful result in one target cannot cover a failure for the same path in another. The receipt names the failing projects, target frameworks and FCS errors. Declared targets that fail workspace evaluation also leave explicit missing evidence.
- The regression uses an imported Paket-style linked source with typed interpolation, SDK-generated assembly files, a Release-only file, two framework-specific source sets and a signature. The SDK first builds the healthy fixture. The same linked file then passes on one target and fails on another. The receipt retains the failure. The fixture failed with the base CLI and with the earlier explicit-source implementation. It passed with the project checker.

## Evidence entry points

Use a clean checkout of the reviewed head and a new evidence directory. Set
`DOTNET_ROOT` to the local host containing SDK `11.0.100` and SDK `10.0.301`
for the package consumer and SwaggerProvider. Set `DOTNET_CLI_HOME`,
`NUGET_PACKAGES` and `RestoreSources` to the provisioned local CLI home, package
cache and offline feed. The command ledger records the machine-specific paths.
Use separate package restore sources for SwaggerProvider as recorded in its
ledger. Set `NuGetAudit=false` for this offline replay.

```sh
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
export DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true DOTNET_CLI_TELEMETRY_OPTOUT=1
export GIT_ALLOW_PROTOCOL=file GIT_TERMINAL_PROMPT=0
unset DOTNET_HOST_PATH DOTNET_ROLL_FORWARD MSBUILD_EXE_PATH MSBuildExtensionsPath
unset MSBuildSDKsPath DOTNET_MSBUILD_SDK_RESOLVER_CLI_DIR GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE
unset GITHUB_SHA GITHUB_EVENT_NAME FSASSAY_APPROVED_HEAD_SHA
unset FSASSAY_SYNTHETIC_MERGE_SHA FSASSAY_PACKAGE_SHA256
```

Use local Git for fixture operations. The offline runner also directs network
proxy variables to a closed loopback port and permits only loopback bypasses.
The `GIT_ALLOW_PROTOCOL` setting applies to verification processes. Forgejo
collaboration uses its own participant credential and transport settings.

Restore and build the clean producer with its locked dependency graph. Run both
stable entry points and the package qualifier. The qualifier installs a local
archive and records its consumer and rejection controls. In the commands below,
`WP1_EVIDENCE` is the new evidence directory outside the checkout.

```sh
bash eng/assert-required-locks.sh
dotnet restore FsAssay.slnx --locked-mode
dotnet build FsAssay.slnx --no-restore --configuration Release
bash eng/run-stable-tests.sh ordinary
bash eng/run-stable-tests.sh direct
dotnet fsi --warnaserror+ --exec eng/qualify-refresh.fsx "$WP1_EVIDENCE/qualification"
FSASSAY_APPROVED_HEAD_SHA="$(git rev-parse HEAD)" FSASSAY_TRACE_GIT_HISTORY=1 \
  "$WP1_EVIDENCE/qualification/tool/fsassay" verify --configuration Release \
  --out-json "$WP1_EVIDENCE/stable-verify.json" --out-sarif "$WP1_EVIDENCE/stable-verify.sarif" \
  --out-toolchain "$WP1_EVIDENCE/stable-toolchain.json" \
  --test-artifacts "$WP1_EVIDENCE/stable-test-evidence" FsAssay.Stable.slnx
```

The literal-path and workspace fixtures launch the CLI from an explicit
working directory that the fixture owns. In-process MSBuild changes the ambient
directory while a parallel authority test evaluates its own project. The
failure trace shows a workspace child inheriting that directory, the authority
test deleting it, and the child receiving `ENOENT` from `getcwd`. A separate
control injects `ENOENT` at workspace initialization after argument parsing. Its
receipt has zero workspace-loaded projects and omits `paket-files/Linked.fs`.
The same fixture with an existing directory analyzes the linked source.

Enable `FSASSAY_TRACE_GIT_HISTORY=1` to retain Git query diagnostics on stderr.
On launch failure the trace includes the native error code when available, the
requested working directory and its existence, the invocation directory, PATH,
and executable Git candidates. `resolvedExecutable` records the first candidate
observed during that lookup. A failed process can terminate before searching
PATH. The Linux controls distinguish missing Git, a missing requested working
directory, and a deleted invocation directory that reproduces the original
`FileNotFoundException` message.

Run the SwaggerProvider replay from the pinned checkout root. Provision the WP0 local Paket closure and restore the original solution. The replay used the following producer commands after the Release build.

```sh
fsassay check --configuration Release --out-json artifacts/wp1-check.json \
  --out-sarif artifacts/wp1-check.sarif SwaggerProvider.sln
fsassay verify --configuration Release --out-json artifacts/wp1-verify.json \
  --out-sarif artifacts/wp1-verify.sarif --test-artifacts artifacts/wp1-fresh-tests SwaggerProvider.sln
```

Use the raw command ledgers, receipt hashes and package identity in the Forgejo attachments for exact replay. WP2 owns finding identity and repeated observations. WP3 owns the original xUnit test-evidence path. WP5 carries the unresolved historical WP0 intermittent failure.

## Case comparison

| Measurement | WP0 baseline | WP1 candidate |
| --- | --- | --- |
| Workspace-loaded projects | 4 | 4 |
| Eligible paths analyzed | 5 of 40 | 39 of 40 |
| Compiler-incomplete paths | 35 | 1 |
| Findings | 3,171 | 13,860 |
| Findings on Paket-linked sources | 3,028 | 12,070 |
| Exact repeated rows beyond the first occurrence | 8 | 9,660 |

The candidate scan evaluated both targets of the design-time and runtime projects. The current receipt projects those observations onto the existing finding row format. The higher count includes repeated rows and remains experimental and prototype evidence. The self-audit retained both `Inconclusive` runs at exit 2 with 39 of 39 eligible paths analyzed, two unsupported frozen projects and the registered suite `notRun`.

## Candidate verification

| Command or scope | Observed result |
| --- | --- |
| Producer required locks, locked restore and Release build | Exit 0. The full build reported zero warnings and errors. |
| Ordinary and direct stable tests | Exit 0 on both routes. Each passed 126 with zero failed or skipped. |
| Local package qualification | Exit 0. All eight gates completed for `FsAssay.Cli` `1.0.4`, package SHA-256 `1ad3d6d5e05258209474b34a84000bd3f51c3da29686ec46907516fdf04dd353`. |
| Registered stable verification | Authoritative `Fail`, exit 1. 125 passed and one FSA-TDD04 test failed. All 36 eligible stable sources were analyzed. |
| Instrumented isolated registered replay | Authoritative `Pass`, exit 0. 126 passed and all 36 eligible stable sources were analyzed. |
| Fresh SwaggerProvider Release build and original VSTest | Build exit 0 with 59 warnings and zero errors. VSTest exited 0 and its TRX records zero executed tests. |
| Packaged SwaggerProvider `check --configuration Release` | `Inconclusive`, exit 2, in two independent checkout roots. JSON and SARIF byte comparisons exited 0. |
| Packaged SwaggerProvider `verify --configuration Release` | `ToolFailure`, exit 3, because the registered producer emitted no required TRX. `swagger-unit` is `notRun`. |

The failed registered run captured two Git process-start errors in the nested literal-path fixture. The nested CLI type-checked both files. On the isolated replay, the same fixture passed and the child had an executable Git on its search path. The original run lacks a native process trace. The remediation evidence retains a newly reproduced working-directory race and a control with the same exception message. Both original receipts and raw TRXs remain review evidence.

## Forgejo evidence archives

- Per-path diagnosis, diagnostic compiler traces and the fresh SwaggerProvider build. [Diagnosis](http://localhost:3000/attachments/a057db71-4d99-498b-b4c9-cd9c29edb771)
- Lock, compiler, package, stable tests, self-audit and the initial registered failure. [Producer verification](http://localhost:3000/attachments/8fc6fdda-d811-4af1-8f9b-a24bf51c92a7)
- Packaged SwaggerProvider check, required-test failure, original TRX and cross-root comparison. [SwaggerProvider receipts](http://localhost:3000/attachments/2369f4df-5f06-4ce7-a984-48bc2e1726b5)
- Isolated registered replay and process observations. [Registered replay](http://localhost:3000/attachments/69a94c60-d180-4201-9478-cd1945b70c81)
