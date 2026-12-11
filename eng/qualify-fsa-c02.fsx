#r "../FsAssay.Analyzers/bin/Release/net11.0/FsAssay.Analyzers.dll"
#r "../FsAssay.Runner/bin/Release/net11.0/FsAssay.Runner.dll"

open System
open System.IO
open System.Text.Json
open FsAssay.Runner

type Case = { source: string; category: string; findingLines: int array }
type Expectations = { targets: string array; scannerRunsPerRoot: int; behaviorControlsPerTarget: int; cases: Case array }
type Package = { path: string; sha256: string; source: string; published: bool }

let require condition message =
    if not condition then failwith message

let read<'value> path =
    File.ReadAllBytes(path: string) |> JsonSerializer.Deserialize<'value>

let qualification, output, classLocals =
    match fsi.CommandLineArgs |> Array.skip 1 with
    | [| qualification; output |] -> Path.GetFullPath qualification, Path.GetFullPath output, false
    | [| qualification; output; "--class-locals" |] -> Path.GetFullPath qualification, Path.GetFullPath output, true
    | _ -> failwith "Usage: dotnet fsi eng/qualify-fsa-c02.fsx <package-qualification-dir> <fresh-output> [--class-locals]"
require (not (Directory.Exists output || File.Exists output)) "C02 qualification output must be new"
Directory.CreateDirectory output |> ignore

let repository = Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, ".."))
let priorInputs = Path.Combine(__SOURCE_DIRECTORY__, "fsa-c02")
let inputs = if classLocals then Path.Combine(priorInputs, "class-locals") else priorInputs
let fixture = Path.Combine(inputs, "fixture")
let project = "Qualification.fsproj"
let frozen = "385b166d06b9ccc0f7ac9917f0243b6c1e723026"
let classLocalsFrozen = "4e0875cb92476d23c73beae15f16b261f72fd306"
let write file data =
    let bytes = JsonSerializer.SerializeToUtf8Bytes(data, JsonSerializerOptions(WriteIndented = true))
    File.WriteAllBytes(Path.Combine(output, file), bytes)

let commands = ResizeArray<obj>()
let execute directory label executable args expected =
    let result = Processes.run directory executable args 240000
    File.WriteAllText(Path.Combine(output, label + ".stdout.log"), result.Stdout)
    File.WriteAllText(Path.Combine(output, label + ".stderr.log"), result.Stderr)
    commands.Add(box {| label = label; workingDirectory = directory; executable = Processes.executablePath executable
                        arguments = args; expectedExitCode = expected; exitCode = result.ExitCode; timedOut = result.TimedOut |})
    write "commands.json" commands
    require (not result.TimedOut && result.ExitCode = expected) $"{label} expected exit {expected}, observed {result.ExitCode}"
    result.Stdout.Trim()

for name in ["GITHUB_SHA"; "GITHUB_EVENT_NAME"; "FSASSAY_APPROVED_HEAD_SHA"; "FSASSAY_SYNTHETIC_MERGE_SHA"; "FSASSAY_PACKAGE_SHA256"] do
    Environment.SetEnvironmentVariable(name, null)
for name, value in ["DOTNET_CLI_USE_MSBUILD_SERVER", "0"; "MSBUILDDISABLENODEREUSE", "1"; "DOTNET_CLI_UI_LANGUAGE", "en-US"] do
    Environment.SetEnvironmentVariable(name, value)

let git cwd label args = execute cwd label "git" args 0
let clean cwd label =
    require (git cwd label ["status"; "--porcelain=v1"] = "") $"{label} requires a clean worktree"
let source = git repository "source" ["rev-parse"; "HEAD"]
let tree = git repository "tree" ["rev-parse"; "HEAD^{tree}"]
clean repository "producer-status"
git repository "frozen-manifests" ["diff"; "--exit-code"; frozen; "HEAD"; "--"; "eng/fsa-c02/expectations.json"; "eng/fsa-c02/held-out.json"] |> ignore
if classLocals then
    git repository "frozen-class-locals" ["diff"; "--exit-code"; classLocalsFrozen; "HEAD"; "--"; "eng/fsa-c02/class-locals/expectations.json"] |> ignore

let package = read<Package> (Path.Combine(qualification, "package.json"))
require (package.source = source && not package.published && Assessment.fileHash package.path = package.sha256)
    "The local package does not match the committed producer"
let cli = Path.Combine(qualification, "tool", "fsassay")
write "producer.json" {| commit = source; tree = tree; package = package; installedToolSha256 = Assessment.fileHash cli |}

let expectationPath = Path.Combine(inputs, "expectations.json")
let expected = read<Expectations> expectationPath
File.Copy(expectationPath, Path.Combine(output, "expectations.json"))
let sources = expected.cases |> Array.map _.source |> Set.ofArray
let expectedFindings =
    [| for entry in expected.cases do
           for target in expected.targets do
               for line in entry.findingLines do yield entry.source, target, line |]
    |> Array.sort

let first, second = Path.Combine(output, "root-a"), Path.Combine(output, "root-b")
Directory.CreateDirectory first |> ignore
let sharedInputs =
    if classLocals then
        [".gitignore"; "fsassay-policy.lock.json"; "global.json"; "packages.lock.json.fixture"]
        |> List.map (fun name -> Path.Combine(priorInputs, "fixture", name))
    else []
for path in Array.toList (Directory.GetFiles fixture) @ sharedInputs do
    let name = Path.GetFileName path
    let outputName = if name.EndsWith(".fixture", StringComparison.Ordinal) then Path.GetFileNameWithoutExtension name else name
    File.Copy(path, Path.Combine(first, outputName))
git first "init" ["init"; "--quiet"] |> ignore
git first "stage" ["-c"; "core.autocrlf=false"; "add"; "."] |> ignore
git first "commit" ["-c"; "user.name=FsAssay qualification"; "-c"; "user.email=qualification@example.invalid"
                    "-c"; "commit.gpgsign=false"; "commit"; "--quiet"; "-m"; "Pin the FSA-C02 qualification input"] |> ignore
git output "clone" ["clone"; "--local"; "--no-hardlinks"; first; second] |> ignore
let fixtureCommit = git first "fixture-commit" ["rev-parse"; "HEAD"]
let fixtureTree = git first "fixture-tree" ["rev-parse"; "HEAD^{tree}"]
let policyHash =
    match Authority.loadPolicy (Path.Combine(first, "fsassay-policy.lock.json")) with
    | Authority.PolicyLoaded (_, hash, _) -> hash
    | other -> failwithf "The fixture policy did not load: %A" other
let context: Authority.ReceiptValidationContext = {
    expectedPolicySha256 = policyHash
    expectedCommitSha = fixtureCommit
    expectedTreeSha = fixtureTree
    expectedApprovedHeadSha = Some fixtureCommit
    expectedSyntheticMergeSha = None
    expectedPackageSha256 = None
}
Environment.SetEnvironmentVariable("FSASSAY_APPROVED_HEAD_SHA", fixtureCommit)

let check cwd label =
    let jsonPath = Path.Combine(output, label + ".json")
    let sarifPath = Path.Combine(output, label + ".sarif")
    let toolchainPath = Path.Combine(output, label + ".toolchain.json")
    execute cwd label cli ["check"; "--configuration"; "Release"; "--out-json"; jsonPath
                           "--out-sarif"; sarifPath; "--out-toolchain"; toolchainPath; project] 2 |> ignore
    let json, sarif = File.ReadAllBytes jsonPath, File.ReadAllBytes sarifPath
    let receipt =
        Authority.deserializeAndValidateReceiptForContext context json
        |> Result.defaultWith (String.concat " | " >> failwith)
    require (Output.canonicalJsonBytes receipt = json && Output.canonicalSarifBytes receipt = sarif)
        $"{label} changed during canonical readback"
    require (receipt.outcome = "Inconclusive" && not receipt.authoritative && not receipt.candidate.dirty
             && Array.isEmpty receipt.policy.snapshot.approvedBlockingRules && Array.isEmpty receipt.policy.snapshot.advisoryRules)
        $"{label} crossed the analysis authority boundary"
    let analyzed = receipt.sources |> Array.filter (fun source -> source.disposition = "analyzed") |> Array.map _.path |> Set.ofArray
    require (analyzed = sources && receipt.counts.eligibleFiles = sources.Count && receipt.counts.compilerIncompleteFiles = 0)
        $"{label} lost declared source coverage"
    require (receipt.projects.Length = 1 && Set.ofArray receipt.projects.[0].targetFrameworks = Set.ofArray expected.targets)
        $"{label} changed the fixture target set"
    let observed =
        receipt.findings
        |> Array.filter (fun finding -> finding.ruleId = "FSA-C02")
        |> Array.map (fun finding ->
            let identity = finding.observation |> Option.defaultWith (fun () -> failwith "FSA-C02 lacks occurrence identity")
            require (finding.authorityClass = "experimental" && finding.message = "Option.get / .Value Without Guard"
                     && identity.project = project && identity.source = finding.path && identity.origin = "first-party")
                $"Unexpected FSA-C02 observation in {finding.path}"
            finding.path, identity.targetFramework, finding.line)
        |> Array.sort
    write (label + ".matrix.json") {| expected = expectedFindings; observed = observed |}
    require (observed = expectedFindings) $"{label} differs from the frozen file/target/line matrix"
    json, sarif

let scans =
    [| for cwd, label in [first, "a"; second, "b"] do
           execute cwd $"restore-{label}" "dotnet" ["restore"; project; "--locked-mode"] 0 |> ignore
           execute cwd $"build-{label}" "dotnet" ["build"; project; "--no-restore"; "-c"; "Release"] 0 |> ignore
           for target in expected.targets do
               let assembly = Path.Combine(cwd, "bin", "Release", target, "Qualification.dll")
               let log = execute cwd $"behavior-{label}-{target}" "dotnet" [assembly] 0
               require (log = $"{expected.behaviorControlsPerTarget} compiled FSA-C02 behavior controls passed.")
                   $"Missing behavior controls in {label} {target}"
           clean cwd $"clean-{label}"
           for index in 1 .. expected.scannerRunsPerRoot do yield check cwd $"check-{label}{index}" |]
require (Array.forall ((=) scans.[0]) scans) "JSON or SARIF differs across consumer roots or runs"
write "summary.json" {| candidate = source; packageSha256 = package.sha256
                        frozenCommit = if classLocals then classLocalsFrozen else frozen
                        fixtureCommit = fixtureCommit; fixtureTree = fixtureTree; policySha256 = policyHash
                        expectationsSha256 = Assessment.fileHash expectationPath; sourceCount = sources.Count
                        targets = expected.targets; scans = scans.Length; c02PerScan = expectedFindings.Length
                        compiledBehaviorControls = 2 * expected.targets.Length * expected.behaviorControlsPerTarget
                        jsonSha256 = Assessment.fileHash (Path.Combine(output, "check-a1.json"))
                        sarifSha256 = Assessment.fileHash (Path.Combine(output, "check-a1.sarif")) |}
printfn "FSA-C02 packaged consumer matched the frozen expectations in both roots."
