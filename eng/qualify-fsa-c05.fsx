#r "../FsAssay.Analyzers/bin/Release/net11.0/FsAssay.Analyzers.dll"
#r "../FsAssay.Runner/bin/Release/net11.0/FsAssay.Runner.dll"

open System
open System.IO
open System.Text.Json
open System.Text.RegularExpressions
open FsAssay.Runner

type FrozenCase = { source: string; category: string; expectedC05PerTarget: int }
type FrozenExpectations = { cases: FrozenCase array; targets: string array; scannerRunsPerRoot: int }
type Review = {
    fixtureTree: string
    frozenExpectationsSha256: string
    policySha256: string
    adjudicatedSource: string
    adjudication: string
}
type Package = { path: string; sha256: string; source: string; published: bool }

let require valid message =
    if not valid then failwith message

let read<'value> path =
    File.ReadAllBytes(path: string) |> JsonSerializer.Deserialize<'value>

let root = Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, ".."))
let inputs = Path.Combine(__SOURCE_DIRECTORY__, "fsa-c05")
let qualification, output =
    match fsi.CommandLineArgs |> Array.skip 1 with
    | [| qualification; output |] -> Path.GetFullPath qualification, Path.GetFullPath output
    | _ -> failwith "Usage: dotnet fsi eng/qualify-fsa-c05.fsx <package-qualification-dir> <fresh-output>"
require (not (Directory.Exists output || File.Exists output)) "C05 qualification output must be new"
Directory.CreateDirectory output |> ignore

let write name value =
    let options = JsonSerializerOptions(WriteIndented = true)
    File.WriteAllBytes(Path.Combine(output, name), JsonSerializer.SerializeToUtf8Bytes(value, options))

let commands = ResizeArray<obj>()
let execute cwd label executable arguments expected =
    let result = Processes.run cwd executable arguments 240000
    File.WriteAllText(Path.Combine(output, label + ".stdout.log"), result.Stdout)
    File.WriteAllText(Path.Combine(output, label + ".stderr.log"), result.Stderr)
    commands.Add(box {| label = label; workingDirectory = cwd; executable = Processes.executablePath executable
                        arguments = arguments; expectedExitCode = expected; exitCode = result.ExitCode; timedOut = result.TimedOut |})
    write "commands.json" commands
    require (not result.TimedOut && result.ExitCode = expected) $"{label} expected exit {expected}, observed {result.ExitCode}"
    result.Stdout

for name in ["GITHUB_SHA"; "GITHUB_EVENT_NAME"; "FSASSAY_APPROVED_HEAD_SHA"; "FSASSAY_SYNTHETIC_MERGE_SHA"; "FSASSAY_PACKAGE_SHA256"] do
    Environment.SetEnvironmentVariable(name, null)
for name, value in ["DOTNET_CLI_USE_MSBUILD_SERVER", "0"; "MSBUILDDISABLENODEREUSE", "1"; "DOTNET_CLI_UI_LANGUAGE", "en-US"] do
    Environment.SetEnvironmentVariable(name, value)

let git cwd label args = (execute cwd label "git" args 0).Trim()
let source = git root "producer-commit" ["rev-parse"; "HEAD"]
let tree = git root "producer-tree" ["rev-parse"; "HEAD^{tree}"]
require (git root "producer-status" ["status"; "--porcelain=v1"] = "") "Run qualification on committed producer sources"
let package = read<Package> (Path.Combine(qualification, "package.json"))
require (package.source = source && not package.published && Assessment.fileHash package.path = package.sha256)
    "The local package does not match the committed producer"
let cli = Path.Combine(qualification, "tool", "fsassay")
require (File.Exists cli) "Install the local package with eng/qualify-refresh.fsx first"
write "producer.json" {| commit = source; tree = tree; package = package; installedTool = cli; installedToolSha256 = Assessment.fileHash cli |}

let review = read<Review> (Path.Combine(inputs, "review.json"))
let frozenPath = Path.Combine(inputs, "frozen-expectations.json")
require (Assessment.fileHash frozenPath = review.frozenExpectationsSha256) "The frozen review expectations changed"
let frozen = read<FrozenExpectations> frozenPath
let sources = frozen.cases |> Array.map _.source |> Set.ofArray
require (frozen.cases.Length = 20 && sources.Count = 20 && frozen.targets = [|"net10.0"; "net11.0"|] && frozen.scannerRunsPerRoot = 3)
    "The reviewed matrix has a different scope"
File.Copy(frozenPath, Path.Combine(output, "frozen-expectations.json"))
File.Copy(Path.Combine(inputs, "review.json"), Path.Combine(output, "review.json"))

let project = "HeldOut.fsproj"
let first = Path.Combine(output, "root-a")
Directory.CreateDirectory first |> ignore
for input in Directory.GetFiles(Path.Combine(inputs, "fixture")) do
    let name = Path.GetFileName input
    let target = if name.EndsWith(".fixture", StringComparison.Ordinal) then Path.GetFileNameWithoutExtension name else name
    File.Copy(input, Path.Combine(first, target))

let commit cwd label message =
    git cwd (label + "-stage") ["-c"; "core.autocrlf=false"; "add"; "."] |> ignore
    let arguments = [
        "-c"; "user.name=FsAssay qualification"
        "-c"; "user.email=qualification@example.invalid"
        "-c"; "commit.gpgsign=false"; "commit"; "--quiet"; "-m"; message
    ]
    git cwd (label + "-commit") arguments |> ignore

git first "fixture-init" ["init"; "--quiet"] |> ignore
commit first "fixture" "Retain the reviewed FSA-C05 corpus"
require (git first "fixture-tree" ["rev-parse"; "HEAD^{tree}"] = review.fixtureTree) "The fixture differs from the reviewed tree"

let clone label =
    let cwd = Path.Combine(output, label)
    git output (label + "-clone") ["clone"; "--local"; "--no-hardlinks"; first; cwd] |> ignore
    cwd

let second = clone "root-b"
let policyHash cwd =
    match Authority.loadPolicy (Path.Combine(cwd, "fsassay-policy.lock.json")) with
    | Authority.PolicyLoaded (_, hash, _) ->
        require (hash = review.policySha256) $"Expected reviewed policy hash {review.policySha256}, observed {hash}"
        hash
    | status -> failwithf "The reviewed fixture policy did not load: %A" status
policyHash first |> ignore

let build cwd label expected =
    execute cwd (label + "-restore") "dotnet" ["restore"; project; "--locked-mode"] 0 |> ignore
    execute cwd (label + "-build") "dotnet" ["build"; project; "--no-restore"; "-c"; "Release"] expected

let diagnostics severity (log: string) =
    let pattern = @"(?m)^[ \t]*(?<path>.+\.fs)\((?<line>\d+),(?<column>\d+)\): " + severity
                + @" FS0025:.*::TargetFramework=(?<target>net[0-9.]+)\]"
    Regex.Matches(log, pattern)
    |> Seq.map (fun matched ->
        let group name = matched.Groups.[name: string].Value
        Path.GetFileName(group "path"), group "target", int (group "line"), int (group "column"))
    |> Set.ofSeq

let warnings = build first "root-a" 0 |> diagnostics "warning"
let otherWarnings = build second "root-b" 0 |> diagnostics "warning"
require (warnings.Count = 24 && otherWarnings = warnings) "The checked builds must produce the same 24 FS0025 source/target diagnostics"

let scan cwd label =
    let commitSha = git cwd (label + "-commit") ["rev-parse"; "HEAD"]
    let treeSha = git cwd (label + "-tree") ["rev-parse"; "HEAD^{tree}"]
    require (git cwd (label + "-status") ["status"; "--porcelain=v1"] = "") "The consumer must be clean"
    Environment.SetEnvironmentVariable("FSASSAY_APPROVED_HEAD_SHA", commitSha)
    let jsonPath = Path.Combine(output, label + ".json")
    let sarifPath = Path.Combine(output, label + ".sarif")
    let toolchain = Path.Combine(output, label + ".toolchain.json")
    let arguments = [
        "check"; "--configuration"; "Release"
        "--out-json"; jsonPath
        "--out-sarif"; sarifPath
        "--out-toolchain"; toolchain
        project
    ]
    execute cwd label cli arguments 2 |> ignore
    let context: Authority.ReceiptValidationContext = {
        expectedPolicySha256 = policyHash cwd
        expectedCommitSha = commitSha
        expectedTreeSha = treeSha
        expectedApprovedHeadSha = Some commitSha
        expectedSyntheticMergeSha = None
        expectedPackageSha256 = None
    }
    let json, sarif = File.ReadAllBytes jsonPath, File.ReadAllBytes sarifPath
    let receipt =
        Authority.deserializeAndValidateReceiptForContext context json
        |> Result.defaultWith (String.concat " | " >> failwith)
    require (Output.canonicalJsonBytes receipt = json && Output.canonicalSarifBytes receipt = sarif)
        $"{label} changed during canonical readback"
    require (receipt.outcome = "Inconclusive" && not receipt.authoritative && not receipt.candidate.dirty
             && Array.isEmpty receipt.policy.snapshot.approvedBlockingRules && Array.isEmpty receipt.policy.snapshot.advisoryRules
             && receipt.tests.Length = 1 && receipt.tests.[0].status = "notRun") $"{label} crossed the analysis authority boundary"
    receipt, json, sarif

let c05 (receipt: Authority.AuthorityReceipt) = receipt.findings |> Array.filter (fun finding -> finding.ruleId = "FSA-C05")
let checkWarnings (receipt: Authority.AuthorityReceipt) =
    require (receipt.counts.eligibleFiles = sources.Count && receipt.counts.analyzedFiles = sources.Count
             && receipt.counts.compilerIncompleteFiles = 0 && receipt.counts.projectsUnsupported = 0)
        "The ordinary consumer scan did not fully analyze the 20-source corpus"
    let findings = c05 receipt
    let locations =
        findings |> Array.map (fun finding ->
            let context = finding.observation |> Option.defaultWith (fun () -> failwith "A C05 finding lacks an evaluation context")
            require (context.project = project && context.origin = "first-party" && finding.symbol = "file-scope"
                     && finding.message = "Incomplete Pattern Match (FS0025)" && finding.authorityClass = "experimental")
                $"Unexpected C05 identity or title in {finding.path}"
            finding.path, context.targetFramework, finding.line, finding.column + 1)
    require (findings.Length = warnings.Count && Set.ofArray locations = warnings)
        "Compiler FS0025 diagnostics and C05 findings must agree by file, target and starting location"

let scans =
    [|
        for cwd, prefix in [first, "a"; second, "b"] do
            for index in 1 .. frozen.scannerRunsPerRoot do
                let receipt, json, sarif = scan cwd $"check-{prefix}{index}"
                checkWarnings receipt
                receipt, json, sarif
    |]
let ordinary, firstJson, firstSarif = scans.[0]
require (scans |> Array.forall (fun (_, json, sarif) -> json = firstJson && sarif = firstSarif))
    "Two-root JSON or SARIF differed"

let observedCounts =
    warnings |> Seq.countBy (fun (path, target, _, _) -> path, target) |> Map.ofSeq
let results =
    [|
        for entry in frozen.cases do
            for target in frozen.targets do
                let observed = observedCounts |> Map.tryFind (entry.source, target) |> Option.defaultValue 0
                yield {| source = entry.source; category = entry.category; targetFramework = target
                         expected = entry.expectedC05PerTarget; observed = observed |}
    |]
let differences = results |> Array.filter (fun entry -> entry.expected <> entry.observed)
write "frozen-matrix.json" {| cases = results; matches = results.Length - differences.Length; differences = differences |}
let differenceKeys =
    differences |> Array.map (fun entry -> entry.source, entry.targetFramework, entry.expected, entry.observed) |> Set.ofArray
let adjudicatedKeys = frozen.targets |> Array.map (fun target -> review.adjudicatedSource, target, 1, 0) |> Set.ofArray
require (differenceKeys = adjudicatedKeys) "Unexpected discrepancy against the frozen reviewer expectations"

for cwd, label in [first, "a"; second, "b"] do
    for target in frozen.targets do
        let reference = Path.Combine(cwd, "bin", "Release", target, "HeldOut.dll")
        let script = Path.Combine(inputs, "behavior.fsx")
        let log = execute cwd $"behavior-{label}-{target}" "dotnet" ["fsi"; "--warnaserror+"; "--reference:" + reference; "--exec"; script] 0
        require (log.Contains "20 held-out behavior controls passed.") $"Behavior controls were incomplete for {label} {target}"

let strict = clone "warning-as-error"
let strictProject = Path.Combine(strict, project)
let projectText = File.ReadAllText strictProject
File.WriteAllText(strictProject, projectText.Replace("</PropertyGroup>", "  <WarningsAsErrors>25</WarningsAsErrors>\n  </PropertyGroup>"))
commit strict "warning-as-error" "Promote FS0025 in the warning configuration control"
let errors = build strict "warning-as-error" 1 |> diagnostics "error"
require (errors = warnings) "The promoted compiler errors changed the FS0025 locations"
let strictReceipt, _, _ = scan strict "check-warning-as-error"
let affected = errors |> Seq.map (fun (path, _, _, _) -> path) |> Set.ofSeq
let incomplete =
    strictReceipt.sources |> Array.filter (fun source -> source.disposition = "compiler-incomplete") |> Array.map _.path |> Set.ofArray
let strictRule = strictReceipt.rules |> Array.find (fun rule -> rule.ruleId = "FSA-C05")
require (incomplete = affected && strictReceipt.counts.analyzedFiles = sources.Count - affected.Count
         && Array.isEmpty (c05 strictReceipt) && strictRule.status = "incomplete" && not strictRule.evidenceAvailable)
    "Promoted diagnostics must leave explicit incomplete source and rule evidence"

for cwd, label in [first, "a"; second, "b"; strict, "warning-as-error"] do
    require (git cwd ("final-status-" + label) ["status"; "--porcelain=v1"] = "") $"Consumer changed during qualification {label}"

write "summary.json" {| candidate = source; fixtureTree = review.fixtureTree; toolchain = ordinary.toolchain
                        scannerRuns = scans.Length; behaviorControls = 80; sources = sources.Count
                        warningCases = warnings.Count; frozenMatches = results.Length - differences.Length
                        frozenTargetCases = results.Length; frozenAdjudication = review.adjudication
                        warningAsError = {| buildExitCode = 1; compilerErrors = errors.Count; outcome = strictReceipt.outcome
                                            analyzedFiles = strictReceipt.counts.analyzedFiles; incompleteFiles = incomplete.Count |}
                        packageSha256 = package.sha256; jsonSha256 = Assessment.fileHash (Path.Combine(output, "check-a1.json"))
                        sarifSha256 = Assessment.fileHash (Path.Combine(output, "check-a1.sarif")) |}
printfn "C05 qualification completed. FS0025 parity 24/24, frozen expectations 38/40, behavior controls 80."
