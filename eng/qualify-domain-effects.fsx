#r "../FsAssay.Analyzers/bin/Release/net11.0/FsAssay.Analyzers.dll"
#r "../FsAssay.Runner/bin/Release/net11.0/FsAssay.Runner.dll"

open System
open System.IO
open System.Text.Json
open FsAssay.Runner

type SourceCase = { path: string; expected: JsonElement array }
type Matrix = { targets: string array; scannerRunsPerRoot: int; behaviorControlsPerTarget: int; sources: SourceCase array }
type Package = { path: string; sha256: string; source: string; published: bool }

let require condition message =
    if not condition then failwith message

let read<'value> path =
    File.ReadAllBytes(path: string) |> JsonSerializer.Deserialize<'value>

let qualification, output =
    match fsi.CommandLineArgs |> Array.skip 1 with
    | [| qualification; output |] -> Path.GetFullPath qualification, Path.GetFullPath output
    | _ -> failwith "Usage: dotnet fsi eng/qualify-domain-effects.fsx <package-qualification-dir> <fresh-output>"
require (not (Directory.Exists output || File.Exists output)) "Domain-effect qualification output must be new"
Directory.CreateDirectory output |> ignore

let repository = Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, ".."))
let inputs = Path.Combine(__SOURCE_DIRECTORY__, "domain-effects")
let fixture = Path.Combine(inputs, "fixture")
let solution = "Qualification.slnx"
let frozen = "1abc2cf46ddca7900e268bf837de54eb907e98fc"
let write file data =
    File.WriteAllBytes(Path.Combine(output, file), JsonSerializer.SerializeToUtf8Bytes(data, JsonSerializerOptions(WriteIndented = true)))

let commands = ResizeArray<obj>()
let execute cwd label executable args expected =
    let result = Processes.run cwd executable args 240000
    File.WriteAllText(Path.Combine(output, label + ".stdout.log"), result.Stdout)
    File.WriteAllText(Path.Combine(output, label + ".stderr.log"), result.Stderr)
    commands.Add(box {| label = label; workingDirectory = cwd; executable = Processes.executablePath executable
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
git repository "frozen-inputs" ["diff"; "--exit-code"; frozen; "HEAD"; "--"; "eng/domain-effects"] |> ignore

let package = read<Package> (Path.Combine(qualification, "package.json"))
require (package.source = source && not package.published && Assessment.fileHash package.path = package.sha256)
    "The local package does not match the committed producer"
let cli = Path.Combine(qualification, "tool", "fsassay")
write "producer.json" {| commit = source; tree = tree; package = package; installedToolSha256 = Assessment.fileHash cli |}

let expectationPath = Path.Combine(inputs, "expectations.json")
let expected = read<Matrix> expectationPath
File.Copy(expectationPath, Path.Combine(output, "expectations.json"))
let sources = expected.sources |> Array.map _.path |> Set.ofArray
let observations =
    [| for entry in expected.sources do
           for target in expected.targets do
               for row in entry.expected do
                   yield entry.path, target, row.[0].GetInt32(), row.[1].GetString() |]
    |> Array.sort

let commit cwd label message =
    git cwd (label + "-stage") ["-c"; "core.autocrlf=false"; "add"; "."] |> ignore
    let args = [
        "-c"; "user.name=FsAssay qualification"; "-c"; "user.email=qualification@example.invalid"
        "-c"; "commit.gpgsign=false"; "commit"; "--quiet"; "-m"; message
    ]
    git cwd (label + "-commit") args |> ignore
let first = Path.Combine(output, "root-a")
Directory.CreateDirectory first |> ignore
for path in Directory.GetFiles(fixture, "*", SearchOption.AllDirectories) do
    let relative = Path.GetRelativePath(fixture, path)
    let outputName = if relative.EndsWith(".fixture", StringComparison.Ordinal) then Path.ChangeExtension(relative, null) else relative
    let target = Path.Combine(first, outputName)
    Directory.CreateDirectory(Path.GetDirectoryName target) |> ignore
    File.Copy(path, target)
git first "init" ["init"; "--quiet"] |> ignore
commit first "matrix-source" "Pin the domain-effect input"
let clone label =
    let target = Path.Combine(output, label)
    git output (label + "-clone") ["clone"; "--local"; "--no-hardlinks"; first; target] |> ignore
    target
let second = clone "root-b"
let shell = clone "shell-profile"
File.WriteAllText(Path.Combine(shell, ".fsassayrc"), """{"profile":"shell","exclude":["bin","obj"]}""" + "\n")
commit shell "shell-configuration" "Select the shell default profile without selectors"

let context cwd label : Authority.ReceiptValidationContext =
    let policyHash =
        match Authority.loadPolicy (Path.Combine(cwd, "fsassay-policy.lock.json")) with
        | Authority.PolicyLoaded (_, hash, _) -> hash
        | other -> failwithf "The fixture policy did not load: %A" other
    let head = git cwd (label + "-head") ["rev-parse"; "HEAD"]
    {
        expectedPolicySha256 = policyHash
        expectedCommitSha = head
        expectedTreeSha = git cwd (label + "-tree") ["rev-parse"; "HEAD^{tree}"]
        expectedApprovedHeadSha = Some head
        expectedSyntheticMergeSha = None
        expectedPackageSha256 = None
    }

let check cwd label (pin: Authority.ReceiptValidationContext) expectedRows =
    Environment.SetEnvironmentVariable("FSASSAY_APPROVED_HEAD_SHA", pin.expectedCommitSha)
    let jsonPath = Path.Combine(output, label + ".json")
    let sarifPath = Path.Combine(output, label + ".sarif")
    let toolchainPath = Path.Combine(output, label + ".toolchain.json")
    execute cwd label cli ["check"; "--configuration"; "Release"; "--out-json"; jsonPath
                           "--out-sarif"; sarifPath; "--out-toolchain"; toolchainPath; solution] 2 |> ignore
    let json, sarif = File.ReadAllBytes jsonPath, File.ReadAllBytes sarifPath
    let receipt =
        Authority.deserializeAndValidateReceiptForContext pin json
        |> Result.defaultWith (String.concat " | " >> failwith)
    require (Output.canonicalJsonBytes receipt = json && Output.canonicalSarifBytes receipt = sarif)
        $"{label} changed during canonical readback"
    let policy = receipt.policy.snapshot
    require (receipt.outcome = "Inconclusive" && not receipt.authoritative && not receipt.candidate.dirty
             && Array.isEmpty policy.approvedBlockingRules && Array.isEmpty policy.advisoryRules
             && Array.contains "FSA2022" policy.experimentalRules && Array.contains "FSA-C15" policy.experimentalRules)
        $"{label} changed the experimental authority boundary"
    let analyzed = receipt.sources |> Array.filter (fun item -> item.disposition = "analyzed") |> Array.map _.path |> Set.ofArray
    require (analyzed = sources && receipt.counts.eligibleFiles = sources.Count && receipt.counts.compilerIncompleteFiles = 0)
        $"{label} lost declared source coverage"
    require (receipt.projects.Length = 3 &&
             Array.forall (fun (project: Authority.ProjectReceipt) -> project.loaded && project.targetFrameworks = expected.targets) receipt.projects)
        $"{label} changed the fixture project or target set"
    let observed =
        receipt.findings
        |> Array.filter (fun finding -> finding.ruleId = "FSA2022" || finding.ruleId = "FSA-C15")
        |> Array.map (fun finding ->
            let identity = finding.observation |> Option.defaultWith (fun () -> failwith "A domain-effect finding lacks occurrence identity")
            require (finding.authorityClass = "experimental" && identity.source = finding.path && identity.origin = "first-party")
                $"Unexpected authority or identity in {finding.path}"
            finding.path, identity.targetFramework, finding.line, finding.ruleId)
        |> Array.sort
    write (label + ".matrix.json") {| expected = expectedRows; observed = observed |}
    require (observed = expectedRows) $"{label} differs from the frozen file, target, line and rule matrix"
    json, sarif

let build cwd label =
    execute cwd ($"restore-{label}") "dotnet" ["restore"; solution; "--locked-mode"] 0 |> ignore
    execute cwd ($"build-{label}") "dotnet" ["build"; solution; "--no-restore"; "-c"; "Release"] 0 |> ignore
    clean cwd ($"clean-{label}")

let scans =
    [| for cwd, label in [first, "a"; second, "b"] do
           build cwd label
           for target in expected.targets do
               let assembly = Path.Combine(cwd, "shell", "bin", "Release", target, "EffectsDriver.dll")
               let result = execute cwd ($"behavior-{label}-{target}") "dotnet" [assembly] 0
               require (result = $"{expected.behaviorControlsPerTarget} compiled domain-effect behavior controls passed.")
                   $"Missing behavior controls in {label} {target}"
           let pin = context cwd label
           for index in 1 .. expected.scannerRunsPerRoot do yield check cwd $"check-{label}{index}" pin observations |]
require (Array.forall ((=) scans.[0]) scans) "JSON or SARIF differs across consumer roots or runs"
build shell "shell"
check shell "check-shell-profile" (context shell "shell") [||] |> ignore
write "summary.json" {| candidate = source; packageSha256 = package.sha256; frozenCommit = frozen
                        expectationsSha256 = Assessment.fileHash expectationPath; sourceCount = sources.Count
                        targets = expected.targets; projects = 3; scans = scans.Length
                        effectRows = observations.Length; shellProfileRows = 0
                        compiledBehaviorControls = 2 * expected.targets.Length * expected.behaviorControlsPerTarget
                        jsonSha256 = Assessment.fileHash (Path.Combine(output, "check-a1.json"))
                        sarifSha256 = Assessment.fileHash (Path.Combine(output, "check-a1.sarif")) |}
printfn "The packaged domain-effect matrix matched the frozen expectations in both roots and the shell-profile control."
