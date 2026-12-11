module TestAdapterTests

open System
open System.Diagnostics
open System.IO
open System.Text
open System.Text.Json
open System.Threading
open System.Threading.Tasks
open System.Xml.Linq
open Expecto
open FsAssay.Runner

let private timestamp date = DateTimeOffset.Parse(date: string).ToString("O")
let private started = timestamp "2026-10-23T10:00:01Z"
let private finished = timestamp "2026-10-23T10:00:02Z"
let private assembly = Path.GetFullPath("Fixture.dll", Path.GetTempPath())
let private xmlPath = System.Security.SecurityElement.Escape assembly
let private moniker = ".NETCoreApp,Version=v10.0"
let private binding: TestReports.Binding = {
    AssemblyPath = assembly
    TargetFrameworkMoniker = moniker
    Started = DateTimeOffset.Parse "2026-10-23T10:00:00Z"
    Finished = DateTimeOffset.Parse "2026-10-23T10:00:03Z"
}

let private xunit passed failed skipped =
    let row id result detail = $"<test id='{id}' name='test-{id}' result='{result}'>{detail}</test>"
    let rows = [
        for index in 1..passed -> row index "Pass" ""
        for index in 1..failed -> row (passed + index) "Fail" "<failure><message>assertion text</message></failure>"
        for index in 1..skipped -> row (passed + failed + index) "Skip" "<reason>deliberate skip</reason>"
    ]
    let total = rows.Length
    let counters = $"total='{total}' passed='{passed}' failed='{failed}' skipped='{skipped}' not-run='0'"
    let items = String.concat "" rows
    let times = $"start-rtf='{started}' finish-rtf='{finished}'"
    $"<assemblies schema-version='3' {times}><assembly name='{xmlPath}' target-framework='{moniker}' test-framework='xUnit.net v3 4.0.3+fixture' errors='0' {times} {counters}><collection id='collection' {counters}>{items}</collection></assembly></assemblies>"

let private parseXunit scope exit text =
    TestReports.parse TestReports.XunitV3Xml (Some scope) exit (Encoding.UTF8.GetBytes(text: string))

let private temporary = RefreshTests.temporary
let private requirement = { RefreshTests.requirement with producer = Some TestReports.XunitV3XmlName }

let private writeMinimalProject root =
    File.Copy(Path.Combine(__SOURCE_DIRECTORY__, "..", "global.json"), Path.Combine(root, "global.json"))
    File.WriteAllText(Path.Combine(root, "NuGet.Config"), "<configuration><packageSources><clear /></packageSources></configuration>")
    File.WriteAllText(Path.Combine(root, "Tests.fsproj"), """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework><OutputType>Exe</OutputType>
    <DisableImplicitFSharpCoreReference>true</DisableImplicitFSharpCoreReference>
  </PropertyGroup>
  <ItemGroup><Compile Include="Program.fs" /></ItemGroup>
</Project>""")
    File.WriteAllText(Path.Combine(root, "Program.fs"), "module Program\n[<EntryPoint>]\nlet main _ = 0\n")

let tests = testList "registered test adapters" [
    testCase "xUnit parses positive, empty, skipped, and failed executions" <| fun _ ->
        for passed, failed, skipped, exit in [2,0,0,0; 0,0,0,0; 0,0,1,0; 1,1,1,1] do
            let report = parseXunit binding exit (xunit passed failed skipped) |> Result.defaultWith failtest
            Expect.equal (report.Passed, report.Failed, report.Skipped) (passed, failed, skipped) "XML counts represent the observed execution"
            if failed > 0 then Expect.equal report.FailureDetails.[0].message "assertion text" "bounded structured failure message"

    testCase "xUnit rejects wrong reports and contradictory counts or exits" <| fun _ ->
        let positive = xunit 2 0 0
        let controls = [
            positive.Replace("schema-version='3'", "schema-version='2'"), 0
            positive.Replace("id='2'", "id='1'"), 0
            positive.Replace("result='Pass'", "result='Unknown'"), 0
            positive.Replace("total='2'", "total='3'"), 0
            positive.Replace("errors='0'", "errors='1'"), 0
            positive.Replace("</assembly>", "<errors><error/></errors></assembly>"), 0
            positive.Replace("result='Pass'></test>", "result='Pass'><failure/></test>"), 0
            positive.Replace("not-run='0'", "not-run='1'"), 0
            positive.Replace("4.0.3+fixture", "4.0.2+fixture"), 0
            positive.Replace(moniker, ".NETCoreApp,Version=v11.0"), 0
            positive, 2
            xunit 1 1 0, 0
            xunit 1 1 0, 2
            "<assemblies", 0
            "<!DOCTYPE assemblies><assemblies schema-version='3'/>", 0
        ]
        for raw, exit in controls do Expect.isError (parseXunit binding exit raw) "untrusted result cannot establish execution"

    testCase "xUnit binds its report to this assembly and fresh execution" <| fun _ ->
        let raw = xunit 2 0 0
        let other = { binding with AssemblyPath = Path.Combine(Path.GetTempPath(), "Other.dll") }
        Expect.isError (parseXunit other 0 raw) "a plausible report for another assembly is rejected"
        let stale = { binding with Started = binding.Started.AddHours 1.0; Finished = binding.Finished.AddHours 1.0 }
        Expect.isError (parseXunit stale 0 raw) "a copied result from an earlier run is rejected"
        Expect.isError (parseXunit binding 0 (raw.Replace(finished, timestamp "2026-10-23T10:00:04Z"))) "report cannot finish after the process"

    testCase "MTP TRX still reconciles execution times and assembly definitions" <| fun _ ->
        let document = XDocument.Parse(Encoding.UTF8.GetString(RefreshTests.trx 2 0 0))
        let ns = document.Root.Name.Namespace
        let definitions = XElement(ns + "TestDefinitions")
        for id in ["1"; "2"] do
            definitions.Add(XElement(ns + "UnitTest", XAttribute(XName.Get "id", id), XElement(ns + "TestMethod", XAttribute(XName.Get "codeBase", assembly))))
        let reportStart = "2026-12-08T18:19:53.5390876Z"
        let reportFinish = "2026-12-08T18:19:53.806716Z"
        let times = XElement(ns + "Times", XAttribute(XName.Get "start", reportStart), XAttribute(XName.Get "finish", reportFinish))
        document.Root.Add times
        document.Root.Add definitions
        let window =
            { binding with
                Started = DateTimeOffset.Parse "2026-12-08T18:19:53.0607198Z"
                Finished = DateTimeOffset.Parse "2026-12-08T18:19:53.8497407Z" }
        let decode scope = TestReports.parse TestReports.MtpTrx (Some scope) 0 (Encoding.UTF8.GetBytes(document.ToString()))
        Expect.isOk (decode window) "the TRX writer can omit trailing fractional zeros"
        Expect.isError (decode {window with AssemblyPath = Path.Combine(Path.GetTempPath(), "Other.dll")}) "mismatched test definitions fail closed"
        Expect.isError (decode {window with Started = window.Started.AddDays 1.0}) "old TRX is rejected"
        times.SetAttributeValue(XName.Get "finish", reportFinish.TrimEnd 'Z')
        Expect.isError (decode window) "a report timestamp needs an explicit offset"

    testCase "policy locks the explicit producer and refuses null, duplicate, and unknown selectors" <| fun _ -> temporary (fun root ->
        let path = Path.Combine(root, "fsassay-policy.lock.json")
        let original = File.ReadAllText(Path.Combine(__SOURCE_DIRECTORY__, "..", "fsassay-policy.lock.json"))
        let key = "\"minimumPassed\": 120"
        Expect.stringContains original key "fixture reflects the registered stable minimum"
        let load addition =
            File.WriteAllText(path, original.Replace(key, key + addition))
            Authority.loadPolicy path
        let hash = function
            | Authority.PolicyLoaded (_, digest, _) -> digest
            | status -> failtestf "expected a valid registration, got %A" status
        let legacy = load "" |> hash
        let explicit = load ",\"producer\":\"xunit-v3-xml\"" |> hash
        Expect.notEqual explicit legacy "producer belongs to the canonical policy identity"
        for selection in [",\"producer\":null"; ",\"producer\":\"unregistered\""; ",\"producer\":\"mtp-trx\",\"producer\":\"mtp-trx\""] do
            match load selection with
            | Authority.PolicyInvalid _ -> ()
            | status -> failtestf "untrusted registration was accepted: %A" status)

    testCase "unsupported xUnit executable retains explicit missing evidence" <| fun _ -> temporary (fun root ->
        writeMinimalProject root
        let restore = Processes.run root "dotnet" ["restore"; "Tests.fsproj"; "--configfile"; "NuGet.Config"] 30000
        Expect.equal restore.ExitCode 0 (restore.Stdout + restore.Stderr)
        let evidence = Path.Combine(root, "fresh")
        let run = Verification.execute root evidence requirement
        Expect.equal run.evidence.Status Authority.TestStatus.NotRun "an unsupported runner is not executed"
        Expect.isEmpty run.toolErrors "known producer absence is incomplete evidence"
        Expect.isNonEmpty run.missingEvidence "diagnosis is retained"
        Expect.isFalse (File.Exists(Path.Combine(evidence, "command.json"))) "no test command ran")

    testCase "a failed build never executes a registered test" <| fun _ -> temporary (fun root ->
        writeMinimalProject root
        let restore = Processes.run root "dotnet" ["restore"; "Tests.fsproj"; "--configfile"; "NuGet.Config"] 30000
        Expect.equal restore.ExitCode 0 (restore.Stdout + restore.Stderr)
        File.WriteAllText(Path.Combine(root, "Program.fs"), "module Program\nlet = invalid\n")
        let evidence = Path.Combine(root, "fresh")
        let run = Verification.execute root evidence requirement
        Expect.contains run.toolErrors "required test build failed" "observed compiler failure is explicit"
        Expect.equal run.evidence.Status Authority.TestStatus.NotRun "broken program provides zero test evidence"
        Expect.isTrue (File.Exists(Path.Combine(evidence, "build.process.json"))) "failed build exit and command are retained"
        Expect.isFalse (File.Exists(Path.Combine(evidence, "command.json"))) "failed builds stop before execution")

    testCase "symlinked test evidence directories are refused" <| fun _ -> temporary (fun root ->
        let real = Directory.CreateDirectory(Path.Combine(root, "actual"))
        let link = Path.Combine(root, "link")
        Directory.CreateSymbolicLink(link, real.FullName) |> ignore
        Expect.throws (fun () -> Verification.createEvidenceDirectory (Path.Combine(link, "fresh"))) "no report can be redirected through a link"
        Expect.isFalse (Directory.Exists(Path.Combine(real.FullName, "fresh"))) "destination remains untouched")

    testCase "bounded process output drains both streams" <| fun _ -> temporary (fun root ->
        let script = Path.Combine(root, "Output.fsx")
        File.WriteAllText(script, "System.Console.Out.Write(System.String('x', 300000))\nSystem.Console.Error.Write(System.String('y', 300000))\n")
        let run = Processes.runControlled root "dotnet" ["fsi"; "--exec"; script] 15000 CancellationToken.None
        Expect.equal run.Termination (Processes.Exited 0) run.Stderr
        Expect.isTrue run.StdoutTruncated "stdout retention is bounded"
        Expect.isTrue run.StderrTruncated "stderr retention is bounded"
        Expect.equal run.Stdout.Length (256 * 1024) "stdout retained cap"
        Expect.equal run.Stderr.Length (256 * 1024) "stderr retained cap")

    testCase "controlled process deadline returns a timeout" <| fun _ -> temporary (fun root ->
        let script = Path.Combine(root, "Delay.fsx")
        File.WriteAllText(script, "System.Threading.Thread.Sleep(System.Threading.Timeout.Infinite)\n")
        let elapsed = Stopwatch.StartNew()
        let run = Processes.runControlled root "dotnet" ["fsi"; "--exec"; script] 1000 CancellationToken.None
        Expect.equal run.Termination Processes.TimedOut "expired process reports a timeout"
        Expect.isTrue (elapsed.Elapsed < TimeSpan.FromSeconds 12.0) "deadline and cleanup are bounded")

    testCase "cancellation stops a launched process and its child" <| fun _ -> temporary (fun root ->
        let script = Path.Combine(root, "Parent.fsx")
        let child = Path.Combine(root, "Child.fsx")
        let marker = Path.Combine(root, "child.pid")
        File.WriteAllText(child, "System.Threading.Thread.Sleep(System.Threading.Timeout.Infinite)\n")
        let parentScript = String.concat "\n" [
            "open System.Diagnostics"
            "open System.IO"
            "open System.Threading"
            "let start = ProcessStartInfo(\"dotnet\", UseShellExecute = false)"
            "start.ArgumentList.Add(\"fsi\")"
            "start.ArgumentList.Add(\"--exec\")"
            "start.ArgumentList.Add(fsi.CommandLineArgs.[1])"
            "let child = Process.Start(start)"
            "File.WriteAllText(fsi.CommandLineArgs.[2] + \".tmp\", string child.Id)"
            "File.Move(fsi.CommandLineArgs.[2] + \".tmp\", fsi.CommandLineArgs.[2])"
            "Thread.Sleep(Timeout.Infinite)"
        ]
        File.WriteAllText(script, parentScript)
        use cancel = new CancellationTokenSource()
        let running = Task.Run(fun () -> Processes.runControlled root "dotnet" ["fsi"; "--exec"; script; child; marker] 20000 cancel.Token)
        let childStarted = SpinWait.SpinUntil((fun () -> File.Exists marker), TimeSpan.FromSeconds 10.0)
        cancel.Cancel()
        let result = running.WaitAsync(TimeSpan.FromSeconds 10.0).GetAwaiter().GetResult()
        Expect.isTrue childStarted result.Stderr
        Expect.equal result.Termination Processes.Cancelled "cancellation stays distinct from timeout and exit"
        let pid = File.ReadAllText marker |> Int32.Parse
        let isStopped () =
            try
                use childProcess = Process.GetProcessById pid
                if childProcess.HasExited then true
                elif OperatingSystem.IsLinux() then
                    let native = File.ReadAllText($"/proc/{pid}/stat")
                    native.[native.LastIndexOf(')') + 2] = 'Z'
                else false
            with
            | :? ArgumentException
            | :? FileNotFoundException -> true
        Expect.isTrue (SpinWait.SpinUntil(isStopped, TimeSpan.FromSeconds 5.0)) "child no longer executes after cancellation"
        let preCancelled = Processes.runControlled root "does-not-exist" [] 1000 cancel.Token
        Expect.equal preCancelled.Termination Processes.Cancelled "a cancelled request never starts a process")
]
