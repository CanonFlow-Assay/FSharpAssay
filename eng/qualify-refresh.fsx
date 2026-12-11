#r "../FsAssay.Analyzers/bin/Release/net11.0/FsAssay.Analyzers.dll"
#r "../FsAssay.Runner/bin/Release/net11.0/FsAssay.Runner.dll"

open System
open System.IO
open System.Text.Json
open FsAssay.Runner

let root = Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__,".."))
let arguments = fsi.CommandLineArgs |> Array.skip 1
if arguments.Length <> 1 then failwith "usage: dotnet fsi eng/qualify-refresh.fsx <fresh-output>"
let output = Path.GetFullPath arguments.[0]
if Directory.Exists output || File.Exists output then failwith "qualification output must be new"
Directory.CreateDirectory output |> ignore
let gates = ResizeArray<obj>()
let commands = ResizeArray<obj>()
let write name value = File.WriteAllBytes(Path.Combine(output,name),JsonSerializer.SerializeToUtf8Bytes(value,JsonSerializerOptions(WriteIndented=true)))
let execute directory name executable args expected =
    let result = Processes.run directory executable args 600000
    File.WriteAllText(Path.Combine(output,name+".stdout.log"),result.Stdout)
    File.WriteAllText(Path.Combine(output,name+".stderr.log"),result.Stderr)
    commands.Add(box {|name=name;workingDirectory=directory;executable=executable;arguments=args;exitCode=result.ExitCode;timedOut=result.TimedOut|})
    write "commands.json" commands
    if result.TimedOut || result.ExitCode <> expected then failwithf "%s: expected %d, actual %d; inspect retained logs" name expected result.ExitCode
    result
let dotnet name args = execute root name "dotnet" args 0 |> ignore
let source = (execute root "source" "git" ["rev-parse";"HEAD"] 0).Stdout.Trim()
let dirty = (execute root "status" "git" ["status";"--porcelain";"--untracked-files=normal"] 0).Stdout
if dirty <> "" then failwith "qualification requires a clean committed candidate"
let save complete = write "qualification.json" {|schema="fsassay-refresh-qualification/0.1";source=source;complete=complete;gates=gates;packagePublished=false|}
save false
let passed name = gates.Add(box {|name=name;state="Passed"|}); save false

dotnet "locked-restore" ["restore";"FsAssay.Stable.slnx";"--locked-mode"]
dotnet "build" ["build";"FsAssay.Stable.slnx";"--no-restore";"-c";"Release"]
execute root "stable-tests" "bash" ["eng/run-stable-tests.sh";"ordinary"] 0 |> ignore
execute root "direct-tests" "bash" ["eng/run-stable-tests.sh";"direct"] 0 |> ignore
execute root "zero-tests" "bash" ["eng/assert-zero-test-fails.sh"] 0 |> ignore
execute root "lock-inventory" "bash" ["eng/assert-required-locks.sh"] 0 |> ignore
execute root "missing-lock" "bash" ["eng/assert-missing-lock-fails.sh"] 0 |> ignore
execute root "locked-drift" "bash" ["eng/assert-locked-restore.sh"] 0 |> ignore
passed "stable-tests-and-negative-controls"
let feed = Path.Combine(output,"feed")
let second = Path.Combine(output,"second-pack")
for name,destination in ["pack",feed;"second-pack",second] do
    dotnet name ["pack";"FsAssay.Runner/FsAssay.Runner.fsproj";"--no-build";"--no-restore";"-c";"Release";"-o";destination]
let package directory = Path.Combine(directory,"FsAssay.Cli.1.0.4.nupkg")
let normalized = Path.Combine(output,"normalized")
Directory.CreateDirectory normalized |> ignore
for name,directory in ["first",feed;"second",second] do dotnet ("normalize-"+name) ["fsi";"eng/normalize-nupkg.fsx";package directory;Path.Combine(normalized,name+".nupkg")]
if Assessment.fileHash(Path.Combine(normalized,"first.nupkg")) <> Assessment.fileHash(Path.Combine(normalized,"second.nupkg")) then failwith "package bytes are not reproducible after registered metadata normalization"

let packFromCheckout name directoryName attachBranch =
    let checkout = Path.Combine(output, directoryName)
    execute root (name + "-clone") "git" ["clone";"--local";"--no-hardlinks";"--no-checkout";"--quiet";root;checkout] 0 |> ignore
    let checkoutArgs =
        if attachBranch then ["checkout";"--quiet";"-b";"package-check-" + Guid.NewGuid().ToString("N");source]
        else ["checkout";"--quiet";"--detach";source]
    execute checkout (name + "-checkout") "git" checkoutArgs 0 |> ignore
    let project = "FsAssay.Runner/FsAssay.Runner.fsproj"
    execute checkout (name + "-locked-restore") "dotnet" ["restore";project;"--locked-mode"] 0 |> ignore
    execute checkout (name + "-release-build") "dotnet" ["build";project;"--no-restore";"-c";"Release"] 0 |> ignore
    let destination = Path.Combine(output, name + "-pack")
    execute checkout (name + "-pack") "dotnet" ["pack";project;"--no-build";"--no-restore";"-c";"Release";"-o";destination] 0 |> ignore
    let status = execute checkout (name + "-status") "git" ["status";"--porcelain"] 0
    if status.Stdout <> "" then failwith $"Independent package checkout {name} changed during build or pack."
    let archive = package destination
    let canonical = Path.Combine(normalized, name + ".nupkg")
    dotnet (name + "-normalize") ["fsi";"eng/normalize-nupkg.fsx";archive;canonical]
    {| checkout = checkout; archive = archive; rawSha256 = Assessment.fileHash archive; normalizedSha256 = Assessment.fileHash canonical |}

let detachedPack = packFromCheckout "independent-detached" "pack-source" false
let namedPack = packFromCheckout "independent-named" ("pack-source-" + String.replicate 8 "long-checkout-") true
write "cross-root-package.json" {| source = source; detached = detachedPack; named = namedPack |}
if detachedPack.normalizedSha256 <> namedPack.normalizedSha256 then
    failwith "Independent package checkouts produced different normalized archives."
passed "repeat-package-reproducibility"
let config = Path.Combine(output,"NuGet.config")
File.WriteAllText(config,"<configuration><packageSources><clear/><add key=\"candidate\" value=\""+System.Security.SecurityElement.Escape(feed)+"\"/></packageSources></configuration>")
let tools = Path.Combine(output,"tool")
dotnet "fresh-tool-install" ["tool";"install";"FsAssay.Cli";"--version";"1.0.4";"--tool-path";tools;"--configfile";config;"--no-cache"]
let cli = Path.Combine(tools,"fsassay")
let app = Path.Combine(output,"consumer")
let rec copy directory target =
    Directory.CreateDirectory target |> ignore
    for path in Directory.GetFiles directory do File.Copy(path,Path.Combine(target,Path.GetFileName path))
    for child in Directory.GetDirectories directory do
        if not (Set.contains (Path.GetFileName child) (set ["bin";"obj";"artifacts";".git"])) then copy child (Path.Combine(target,Path.GetFileName child))
copy (Path.Combine(root,"playground/refresh")) app
// The parent config intentionally admits only the candidate tool archive. The
// application has ordinary locked NuGet dependencies and must not inherit that
// tool-only feed or depend on packages already present in a developer cache.
File.WriteAllText(Path.Combine(app,"NuGet.Config"),"<configuration><packageSources><clear/><add key=\"nuget.org\" value=\"https://api.nuget.org/v3/index.json\"/></packageSources></configuration>")
let git name args = execute app name "git" args 0 |> ignore
git "consumer-init" ["init";"--quiet"]
git "consumer-user" ["config";"user.name";"FsAssay qualification"]
git "consumer-email" ["config";"user.email";"qualification@localhost.invalid"]
File.WriteAllText(Path.Combine(app,".gitignore"),"**/bin/\n**/obj/\nartifacts/\n")
let commit name = git (name+"-add") ["add";"."]; git (name+"-commit") ["commit";"--quiet";"-m";name]
commit "baseline"
execute app "consumer-restore" "dotnet" ["restore";"Refresh.slnx";"--locked-mode"] 0 |> ignore
let runIn consumer target name mode expected =
    let directory = Path.Combine(output,name)
    Directory.CreateDirectory directory |> ignore
    let path = Path.Combine(consumer,target)
    let args = [mode;"--out-json";Path.Combine(directory,"receipt.json");"--out-sarif";Path.Combine(directory,"results.sarif");"--assessment-json";Path.Combine(directory,"assessment.json");"--ratecard-md";Path.Combine(directory,"report.md");"--material-html";Path.Combine(directory,"report.html");"--test-artifacts";Path.Combine(directory,"test-evidence");path]
    let args =
        if mode <> "check" then args
        else ["check";"--out-json";Path.Combine(directory,"receipt.json");path]
    // This is an independently committed local consumer repository. The outer
    // workflow SHA/PR identity belongs to the producer checkout, not this repo.
    let identityNames = ["GITHUB_SHA";"GITHUB_EVENT_NAME";"FSASSAY_APPROVED_HEAD_SHA";"FSASSAY_SYNTHETIC_MERGE_SHA";"FSASSAY_PACKAGE_SHA256"]
    let outerIdentity = identityNames |> List.map (fun key -> key,Environment.GetEnvironmentVariable key)
    try
        for key in identityNames do Environment.SetEnvironmentVariable(key,null)
        execute consumer name cli args expected |> ignore
    finally
        for key,value in outerIdentity do Environment.SetEnvironmentVariable(key,value)
    let bytes = File.ReadAllBytes(Path.Combine(directory,"receipt.json"))
    let receipt = Authority.deserializeAndValidateReceipt bytes |> Result.defaultWith (String.concat "; " >> failwith)
    receipt
let run = runIn app "Refresh.slnx"
let checkedReceipt = run "analysis-not-run" "check" 2
if checkedReceipt.authoritative || checkedReceipt.outcome <> "Inconclusive" then failwith "analysis manufactured authority"
let baseline = run "baseline" "verify" 0
if not baseline.authoritative || baseline.tests.[0].passed <> 13 then failwith "baseline did not execute all required tests"
let repeat = run "repeat" "verify" 0
for file in ["receipt.json";"results.sarif"] do
    if Assessment.fileHash(Path.Combine(output,"baseline",file)) <> Assessment.fileHash(Path.Combine(output,"repeat",file)) then failwith ("canonical evidence depends on destination: "+file)
passed "installed-consumer-and-deterministic-authority"

// Production projects stay on .NET 11. Exercise .NET 10 application support in
// an independent consumer with its own project files, locks, policy and Git HEAD.
let net10Consumer = Path.Combine(output,"consumer-net10")
copy app net10Consumer
let targets = Directory.GetFiles(net10Consumer,"*.fsproj",SearchOption.AllDirectories)
for path in Array.append targets [|Path.Combine(net10Consumer,"fsassay-policy.lock.json")|] do
    File.WriteAllText(path,File.ReadAllText(path).Replace("net11.0","net10.0"))
execute net10Consumer "net10-lock-bootstrap" "dotnet" ["restore";"Refresh.slnx";"--force-evaluate"] 0 |> ignore
execute net10Consumer "net10-locked-restore" "dotnet" ["restore";"Refresh.slnx";"--locked-mode"] 0 |> ignore
let compatGit name args = execute net10Consumer name "git" args 0 |> ignore
compatGit "net10-init" ["init";"--quiet"]
compatGit "net10-add" ["add";"."]
compatGit "net10-commit" ["-c";"user.name=FsAssay qualification";"-c";"user.email=qualification@localhost.invalid";"commit";"--quiet";"-m";"net10 compatibility consumer"]
let compat = runIn net10Consumer "Refresh.slnx" "net10-verify" "verify" 0
if not compat.authoritative || compat.projects.Length <> targets.Length || compat.tests.[0].passed <> 13
   || not (compat.toolchain.runtimeVersion.StartsWith("11.",StringComparison.Ordinal))
   || not (compat.projects |> Array.forall (fun project -> project.loaded && project.targetFrameworks = [|"net10.0"|])) then
    failwith "the .NET 11 tool did not verify the .NET 10 application and its 13 tests"
passed "installed-net10-consumer-on-net11-tool"

let domain = Path.Combine(app,"Refresh.Domain/Approval.fs")
let original = File.ReadAllText domain
let regressed = original.Replace("amount > limit","amount >= limit")
File.WriteAllText(domain,regressed)
commit "threshold-regression"
let red = run "red-threshold" "verify" 1
if red.tests.[0].failed <> 2 then failwith "threshold equality and normalized-reference failures were not retained"
let thresholdDetails = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output,"red-threshold/assessment.json")))
let names = thresholdDetails.RootElement.GetProperty("tests").[0].GetProperty("failureDetails").EnumerateArray() |> Seq.map (fun detail -> detail.GetProperty("testName").GetString()) |> Seq.toList
if not (names |> List.exists (fun name -> name.EndsWith("limit equality is accepted",StringComparison.Ordinal))) then failwith "threshold failure identity was lost"
File.WriteAllText(domain,original)
commit "threshold-repair"
run "green-threshold" "verify" 0 |> ignore
let testFile = Path.Combine(app,"Refresh.Tests/Program.fs")
let originalTests = File.ReadAllText testFile
File.WriteAllText(testFile,originalTests.Replace("testCase \"limit equality", "ptestCase \"limit equality"))
commit "missing-required-execution"
let missing = run "missing-test" "verify" 2
if missing.tests.[0].skipped <> 1 || missing.tests.[0].passed <> 12 then failwith "mixed skip counts were not preserved"
let assertMixedResult expectedPassed (receipt: Authority.AuthorityReceipt) =
    let test = receipt.tests.[0]
    let reasons = receipt.reasons |> Array.map _.code
    if receipt.outcome <> "Fail" || receipt.authoritative || test.status <> "failed" ||
       (test.passed, test.failed, test.skipped) <> (expectedPassed, 1, 1) ||
       reasons <> [|"required-test-failed"; "required-test-skipped"|] then
        failwith "mixed required results must retain failure, skipped evidence and non-authoritative status"

File.WriteAllText(domain,regressed)
commit "failed-with-skipped-test"
run "mixed-mtp" "verify" 1 |> assertMixedResult 11
File.WriteAllText(domain,original)
File.WriteAllText(testFile,originalTests)
commit "restore-required-execution"
run "green-missing-test" "verify" 0 |> ignore

// Keep the xUnit dependency and its lock in an independent consumer.
let xunit = Path.Combine(output,"consumer-xunit")
Directory.CreateDirectory xunit |> ignore
File.Copy(Path.Combine(root,"global.json"),Path.Combine(xunit,"global.json"))
File.Copy(Path.Combine(app,"NuGet.Config"),Path.Combine(xunit,"NuGet.Config"))
File.WriteAllLines(Path.Combine(xunit,".gitignore"),["bin/";"obj/"])
File.WriteAllText(Path.Combine(xunit,".fsassayrc"),"""{"exclude":["obj","bin"]}""")
let xunitProject = "Mixed.Tests.fsproj"
File.WriteAllText(Path.Combine(xunit,xunitProject),"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="MixedTests.fs" />
    <PackageReference Include="xunit.v3" Version="[4.0.3]" />
  </ItemGroup>
</Project>
""")
File.WriteAllText(Path.Combine(xunit,"MixedTests.fs"),"""module MixedTests
open Xunit

[<Fact>]
let passes () = Assert.Equal(1, 1)

[<Fact>]
let fails () = Assert.Equal(1, 2)

[<Fact(Skip = "deliberate qualification skip")>]
let skips () = Assert.True false
""")
let xunitPolicy =
    { baseline.policy.snapshot with
        requiredProjectClasses = [|"test"|]
        requiredTests = [|{ id = "mixed-xunit"; project = xunitProject; minimumPassed = 1; producer = Some "xunit-v3-xml" }|] }
File.WriteAllText(Path.Combine(xunit,"fsassay-policy.lock.json"),JsonSerializer.Serialize xunitPolicy)
execute xunit "xunit-lock-bootstrap" "dotnet" ["restore";xunitProject;"--use-lock-file"] 0 |> ignore
execute xunit "xunit-locked-restore" "dotnet" ["restore";xunitProject;"--locked-mode"] 0 |> ignore
execute xunit "xunit-build" "dotnet" ["build";xunitProject;"--no-restore";"-c";"Release"] 0 |> ignore
let xunitGit name args = execute xunit name "git" args 0 |> ignore
xunitGit "xunit-init" ["init";"--quiet"]
xunitGit "xunit-add" ["add";"."]
xunitGit "xunit-commit" ["-c";"user.name=FsAssay qualification";"-c";"user.email=qualification@localhost.invalid";"commit";"--quiet";"-m";"Mixed xUnit evidence"]
runIn xunit xunitProject "mixed-xunit" "verify" 1 |> assertMixedResult 1
passed "retained-failures-and-fresh-repairs"
let shell = Path.Combine(app,"Refresh.Shell/Adapters.fs")
let shellOriginal = File.ReadAllText shell
File.WriteAllText(shell,shellOriginal.Replace("JsonSerializer.Serialize response","(JsonSerializer.Serialize response).Replace(\"reference\",\"id\")"))
commit "wire-regression"
let contract = run "red-wire-contract" "verify" 1
if contract.tests.[0].failed < 1 then failwith "wire regression did not fail the declared contract"
File.WriteAllText(shell,shellOriginal)
commit "wire-repair"
run "green-wire-contract" "verify" 0 |> ignore
passed "actual-wire-contract-regression"
File.WriteAllText(domain,original.Replace("amount > limit", "amount > limit && amount < 1000000m"))
commit "uncovered-high-amount-mutation"
run "surviving-mutation" "verify" 0 |> ignore
// Passing configured tests does not establish equivalence; retain this unresolved survivor.
File.WriteAllText(domain,original)
commit "restore-surviving-mutation"
File.WriteAllText(domain,original + "\nlet = invalid mutation\n")
commit "invalid-mutation"
run "invalid-mutation" "verify" 3 |> ignore
File.WriteAllText(domain,original)
commit "restore-invalid-mutation"
run "final-consumer" "verify" 0 |> ignore
passed "survivor-and-invalid-mutation-retention"
let observations = [
    {|name="contract-regression";observation=sprintf "%A" (Investigation.contract ["reference";"status";"reason"] ["id";"status";"reason"])|}
    {|name="unmeasured-risk";observation=sprintf "%A" (Investigation.risk true None 1)|}
]
write "investigations.json" observations
execute root "application-preview-contract" "dotnet" ["fsi";"--warnaserror+";"--exec";"playground/application-assessment/Contract.Tests.fsx"] 0 |> ignore
execute root "decision-assist-corpus" "dotnet" ["fsi";"--warnaserror+";"--exec";"playground/decision-assist/Run.fsx";"--output";Path.Combine(output,"decision-assist")] 0 |> ignore
passed "native-application-contract-compatibility"
let after = (execute root "final-status" "git" ["status";"--porcelain";"--untracked-files=normal"] 0).Stdout
if after <> "" then failwith "qualification changed producer source"
write "package.json" {|path=package feed;sha256=Assessment.fileHash(package feed);source=source;published=false|}
save true
printfn "Refresh qualification completed: %d gates; source %s" gates.Count source
