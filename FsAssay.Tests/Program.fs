module FsAssay.Tests.Program

open Expecto
open FSharp.Compiler.CodeAnalysis
open FSharp.Compiler.Symbols
open FSharp.Compiler.Text
open FSharp.Analyzers.SDK
open FsAssay.Analyzers
open FsAssay.Analyzers.Domain
open System.IO
open System
open System.Text.RegularExpressions
open System.Text.Json

let checker = FSharpChecker.Create(keepAssemblyContents = true)

let runFsAssayNamed (filePrefix: string) (source: string) =
    let file = Path.Combine(Path.GetTempPath(), filePrefix + "_" + Guid.NewGuid().ToString() + ".fs")
    File.WriteAllText(file, source)
    try
        match
            FsAssay.Runner.Orchestrator.evaluateSingleFileWithProfile
                file
                Domain.Profile.Core
                []
            |> Async.RunSynchronously
        with
        | FsAssay.Runner.Completed (violations, _, _) -> violations
        | FsAssay.Runner.Skipped reason -> failwithf "FsAssay skipped behavioral specimen: %A" reason
        | FsAssay.Runner.Failed failure -> failwithf "FsAssay failed behavioral specimen: %A" failure
    finally
        if File.Exists(file) then File.Delete(file)

let runFsAssay source =
    runFsAssayNamed "Specimen" source

let runFsAssayMulti (sources: (string * string) list) =
    let tmpDir = Path.Combine(Path.GetTempPath(), "FsAssayTest_" + Guid.NewGuid().ToString())
    Directory.CreateDirectory(tmpDir) |> ignore
    let filePaths = sources |> List.map (fun (name, src) ->
        let file = Path.Combine(tmpDir, name)
        File.WriteAllText(file, src)
        file, src
    )
    
    let allTrees = ResizeArray<string * FSharpImplementationFileContents * ISourceText>()
    
    for (file, src) in filePaths do
        let sourceText = SourceText.ofString src
        let optionsUnresolved, _ = checker.GetProjectOptionsFromScript(file, sourceText) |> Async.RunSynchronously
        let fsCore = typeof<option<int>>.Assembly.Location
        let trustedPlatformReferences =
            match AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") with
            | :? string as assemblies ->
                assemblies.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                |> Array.map (fun assembly -> "-r:" + assembly)
            | _ -> [||]
        let validOriginalOptions =
            optionsUnresolved.OtherOptions
            |> Array.filter (fun option ->
                if option.StartsWith("-r:") then File.Exists(option.Substring(3))
                else true)
        let options = {
            optionsUnresolved with
                OtherOptions =
                    Array.concat [ validOriginalOptions; trustedPlatformReferences; [| "-r:" + fsCore |] ]
                    |> Array.distinct
        }
        let parseResults, checkAnswer = checker.ParseAndCheckFileInProject(file, 0, sourceText, options) |> Async.RunSynchronously
        match checkAnswer with
        | FSharpCheckFileAnswer.Succeeded(checkResults) ->
            if checkResults.ImplementationFile.IsSome then
                allTrees.Add((file, checkResults.ImplementationFile.Value, sourceText))
        | _ -> ()

    let violations = Library.projectAnalyzer (allTrees |> Seq.toList) |> Async.RunSynchronously
    Directory.Delete(tmpDir, true)
    violations

let expectViolation code (messages: Violation list) =
    let hasViolation = messages |> List.exists (fun m -> m.Code = code)
    Expect.isTrue hasViolation (sprintf "Expected %s to be triggered. Actual messages: %A" code (messages |> List.map (fun m -> m.Code)))

let expectNoViolation code (messages: Violation list) =
    let hasViolation = messages |> List.exists (fun m -> m.Code = code)
    Expect.isFalse hasViolation (sprintf "Expected %s to NOT be triggered." code)

let tests =
    testList "Elite F# Anti-Pattern Tests" [
        testCase "F# abbreviations retain parent boundaries without requiring qualified names" <| fun _ ->
            let messages = runFsAssay """
module AliasSpecimen
open System.IO
type Address = string
type AddressBook = Map<string, Address>
let write (address: Address) = File.WriteAllText("alias-specimen.txt", address)
"""
            expectViolation "FSA2022" messages

        testCase "FSA-AI10 retains numeric enum conversions and omits named enum constants" <| fun _ ->
            let source = """module NamedEnums
open System.Reflection
type Qualifier = Ready = 17 | Busy = 23
let flags = BindingFlags.Public ||| BindingFlags.Static
let named = Qualifier.Ready
let number = 17
let explicitConversion = enum<Qualifier> 17
"""
            let lines =
                runFsAssay source
                |> List.filter (fun finding -> finding.Code = "FSA-AI10")
                |> List.map (fun finding -> finding.Range.StartLine)
            Expect.sequenceEqual lines [6; 7] "only the source numeric literals produce magic-number observations"

        testCase "Production admission contains exactly the independently exercised rules" <| fun _ ->
            let expected =
                set [
                    "FSA2022"; "FSA2017"; "FSA-AI01"; "FSA-AI12"; "FSA-AI13"
                    "FSA-AI15"; "FSA-AI16"; "FSA-C02"; "FSA-C05"; "FSA-P01"
                    "FSA-P02"; "FSA-P03"; "FSA-P04"; "FSA-P05"; "FSA-SEC08"
                    "FSA-SEC11"; "FSA-SEC12"; "FSA-SEC13"; "FSA-TDD01"
                    "FSA-TDD02"; "FSA-TDD03"
                ]
            Expect.equal Admission.ProductionRuleCodes expected "Production admission drifted from the behavioral suite"
            Expect.equal Admission.ProductionRuleCodes.Count 21 "Production admission count changed"
            Expect.equal Rule.AllRules.Length 93 "Catalog rule count changed"
            Expect.equal (Rule.AllRules |> List.filter (fun rule -> rule.Status = Implemented) |> List.length) 35 "Implemented rule count changed"
            Expect.equal (Rule.AllRules |> List.filter (fun rule -> rule.Status = Dummy) |> List.length) 22 "Dummy rule count changed"
            Expect.equal (Rule.AllRules |> List.filter (fun rule -> rule.Status = Prototype) |> List.length) 36 "Prototype rule count changed"
            Admission.ProductionRuleCodes
            |> Set.iter (fun code ->
                let rule = Rule.AllRules |> List.find (fun rule -> rule.Code = code)
                Expect.equal rule.Status Implemented (sprintf "%s must be implemented before admission" code))

        testCase "Phase 0: FCS and SDK Compatibility" <| fun _ ->
            let fcsAssembly = typeof<FSharpChecker>.Assembly
            Expect.isNotNull fcsAssembly "FSharpChecker should be loaded from FCS"
            
            let sdkAssembly = typeof<Analyzer<_>>.Assembly
            Expect.isNotNull sdkAssembly "Analyzer SDK should be loaded"
            
            let fcsName = fcsAssembly.GetName().Name
            Expect.equal fcsName "FSharp.Compiler.Service" "FCS assembly name mismatch"
            Expect.equal FsAssay.Runner.ProductIdentity.Version "1.0.4" "CLI product identity drifted"

        testCase "FSA-C01: Unchecked.defaultof Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// Unchecked.defaultof should not trigger here
let doSomething () =
    let x = 0
    x
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-C01" results

        testCase "FSA-C02: Partial Access Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// .Value should not trigger here
let doSomething () =
    let x = Some 5
    let y = 0
    y
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-C02" results

        testCase "FSA-C03: Async RunSynchronously Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// Async.RunSynchronously should not trigger here
let doSomething () =
    let a = async { return 1 }
    ()
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-C03" results

        testCase "FSA-C06: Exception in Public API Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// failwith invalidArg raise should not trigger here
let doSomething () =
    Error "Error"
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-C06" results

        testCase "FSA-C08: Seq.length on Infinite Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// Seq.length on infinite should not trigger here
let doSomething () =
    [1..10] |> Seq.length
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-C08" results

        testCase "FSA-S01: Hard-Coded Credentials Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// AKIA1234567890 should not trigger here
let doSomething () =
    let x = "Normal string"
    x
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-S01" results

        testCase "FSA-S02: Path Traversal Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// ../secret.txt should not trigger here
let doSomething () =
    let x = "normal.txt"
    x
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-S02" results

        testCase "FSA-S03: Swallowed Exception Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// try with _ -> () should not trigger here
let doSomething () =
    try
        ()
    with ex -> printfn "%A" ex
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-S03" results

        testCase "FSA-S05: Task Blocking Negative & Comment Invariance" <| fun _ ->
            let sourceCode = """
module BadCode
// .Wait() should not trigger here
open System.Threading.Tasks
let doSomething () =
    let t = Task.Run(fun () -> ())
    ()
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-S05" results

        testCase "FSA-C02: Option.get triggers C02" <| fun _ ->
            let sourceCode = """
module BadCode
type ProfileAttribute(name: string) = inherit System.Attribute()

[<Profile("core")>]
let doSomething () =
    let x = Some 5
    Option.get x
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-C02" results

        testCase "FSA-C02: direct option guards protect the same immutable binding" <| fun _ ->
            let results = runFsAssay """module GuardedOptions
let get (value: int option) = if Option.isSome value then Option.get value else 0
let property (value: int option) = if value.IsNone then 0 else value.Value
"""
            expectNoViolation "FSA-C02" results

        testCase "FSA-C02: reference-option Value retains its own typed occurrence" <| fun _ ->
            let results = runFsAssay """module TypedOptions
let shadow (value: int option) (replacement: int option) =
    if value.IsSome then
        let value = replacement
        value.Value
    else
        0
let framework (value: System.Lazy<int>) = value.Value
let structOption (value: int voption) = value.Value
"""
            let locations =
                results
                |> List.choose (fun finding ->
                    if finding.Code = "FSA-C02" then Some finding.Range.StartLine else None)
            Expect.equal locations [5] "only the unchecked reference option should be reported"

        testCase "FSA-C02: source-backed instance locals retain guards and report interpolation" <| fun _ ->
            let results = runFsAssay """module LocalAccess
type Reader(offset: int) =
    let read (value: int option) = $"value=%A{value.Value + offset}"
    let guarded (value: int option) = if value.IsSome then $"value=%A{value.Value + offset}" else "absent"
    member _.Read value = read value
    member _.Guarded value = guarded value
"""
            let lines = results |> List.choose (fun finding -> if finding.Code = "FSA-C02" then Some finding.Range.StartLine else None)
            Expect.equal lines [3] "the recovered access must retain the direct presence guard boundary"
            expectNoViolation "FSA-P02" results

        testCase "FSA-C02: recovered locals distinguish foreign predicates and preserve the ordinary array boundary" <| fun _ ->
            let results = runFsAssay """module LocalLookalikes
let ordinaryArray (value: int option) = [| value.Value |]
let isSome (_: int option) = true
type Reader(offset: int) =
    let read (value: int option) = if isSome value then [| value.Value + offset |] else [||]
    let framework (value: System.Lazy<int>) = value.Value + offset
    member _.Read value = read value
    member _.Framework value = framework value
"""
            let lines = results |> List.choose (fun finding -> if finding.Code = "FSA-C02" then Some finding.Range.StartLine else None)
            Expect.equal lines [5] "a foreign guard must not protect a reference option"

        testCase "FSA-C05: Incomplete Match triggers C05" <| fun _ ->
            let sourceCode = """
module BadCode
let doSomething (x: int option) =
    match x with
    | Some v -> v
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-C05" results

        testCase "FSA-C05 names the compiler diagnostic for a list pattern" <| fun _ ->
            let results = runFsAssay """module MatchBoundaries
let first (values: int list) =
    match values with
    | head :: _ -> head
"""
            let observations = results |> List.filter (fun finding -> finding.Code = "FSA-C05")
            Expect.hasLength observations 1 "FS0025 applies to the list match in this specimen"
            Expect.equal observations.Head.Message "Incomplete Pattern Match (FS0025)" "the title covers the compiler's pattern forms"

        testCase "FSA2022: System.IO usage triggers FSA2022" <| fun _ ->
            let sourceCode = """
module BadCode
let doSomething () =
    System.IO.File.ReadAllText("test.txt")
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA2022" results

        testCase "FSA2022 hostile: in-memory serialization is not external IO" <| fun _ ->
            let sourceCode = """
module MemoryOnly
let canonicalBytes () =
    let stream = new System.IO.MemoryStream()
    stream.ToArray()
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA2022" results

        testCase "FSA2022 distinguishes path-backed and memory-backed text adapters" <| fun _ ->
            let results = runFsAssay """module TextAdapters
open System.IO
let openPath (path: string) = new StreamReader(path)
let openMemory (stream: MemoryStream) = new StreamReader(stream)
let pathOnly root = Path.Combine(root, "entry")
"""
            let lines = results |> List.choose (fun finding -> if finding.Code = "FSA2022" then Some finding.Range.StartLine else None)
            Expect.equal lines [3] "only the path-backed construction is a known direct sink"

        testCase "Domain effects require the resolved framework identity" <| fun _ ->
            let results = runFsAssay """namespace System.IO
type File private () =
    static member ReadAllText(_path: string, marker: int) = string marker
module Lookalike =
    let fake () = File.ReadAllText("ignored", 7)
    let text = "System.IO.File.ReadAllText"
"""
            expectNoViolation "FSA2022" results
            expectNoViolation "FSA-C15" results

        testCase "FSA-AI16 hostile: retail names are not AI operations" <| fun _ ->
            let sourceCode = """
module RetailPolicy
let retailRulePackDigestText () = "sha256:abc"
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-AI16" results
            expectNoViolation "FSA-AI17" results

        testCase "FSA-AI01: Unvalidated AI output triggers FSA-AI01" <| fun _ ->
            let sourceCode = """
module BadCode
module OpenAI =
    let GenerateText () = "AI Output"
let doSomething () =
    OpenAI.GenerateText()
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-AI01" results
            
        testCase "FSA2017: Circular Dependency triggers FSA2017" <| fun _ ->
            let sources = [
                "A.fs", """
module rec Circular

module ModuleA =
    let doA () = ModuleB.doB ()

module ModuleB =
    let doB () = ModuleA.doA ()
"""
            ]
            let results = runFsAssayMulti sources
            expectViolation "FSA2017" results

        testCase "FSA2017 emits each explicit cyclic vertex once" <| fun _ ->
            let node name references : Graph.ModuleNode =
                { Name = name
                  File = name + ".fs"
                  Layer = Graph.Unknown
                  Opens = []
                  References = references
                  MakesHttpCall = false
                  Location = Range.mkRange (name + ".fs") (Position.mkPos 1 0) (Position.mkPos 1 4) }
            let graph : Graph.ModuleGraph =
                { Nodes =
                    [ node "A" ["B"; "B"]; node "B" ["C"]; node "C" ["A"; "A"]
                      node "Predecessor" ["A"]; node "Self" ["Self"; "Self"]; node "Isolated" [] ]
                    |> List.map (fun vertex -> vertex.Name, vertex)
                    |> Map.ofList }
            let observed = Graph.detectCycles graph |> List.map (fun row -> row.Range.FileName)
            Expect.sequenceEqual observed ["A.fs"; "B.fs"; "C.fs"; "Self.fs"]
                "Repeat edges, incoming paths and disconnected vertices must not duplicate cycle findings"

        testCase "FSA-SEC08: Broken Access Control triggers FSA-SEC08" <| fun _ ->
            let sourceCode = """
module BadCode
type HttpGetAttribute() = inherit System.Attribute()

[<HttpGet>]
let getSensitiveData () = "Sensitive"
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-SEC08" results

        testCase "FSA-SEC11: Unsigned ONDC Message triggers FSA-SEC11" <| fun _ ->
            let sourceCode = """
module BadCode
type ONDCMessage = { Data: string }
let send msg = ()
let doSomething () =
    let msg = { Data = "test" }
    send msg
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-SEC11" results

        testCase "FSA-SEC12: PII in Logs triggers FSA-SEC12" <| fun _ ->
            let sourceCode = """
module BadCode
let Log (msg: string) = ()
let doSomething () =
    Log "User password is test"
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-SEC12" results

        testCase "FSA-SEC13: SSRF triggers FSA-SEC13" <| fun _ ->
            let sources = [
                "Api.fs", """
module Api.Controllers
let doSomething (url: string) =
    let client = System.Net.WebRequest.Create(url)
    client.GetResponse() |> ignore
"""
            ]
            let results = runFsAssayMulti sources
            expectViolation "FSA-SEC13" results

        testCase "FSA-TDD01: Missing test for Domain module triggers FSA-TDD01" <| fun _ ->
            let sources = [
                "Domain.Models.fs", """
module Domain.Models
let doDomainThing () = 1
"""
            ]
            let results = runFsAssayMulti sources
            expectViolation "FSA-TDD01" results

        testCase "FSA-TDD04 requires two ordered Git addition timestamps" <| fun _ ->
            let node name file layer : Graph.ModuleNode =
                { Name = name
                  File = file
                  Layer = layer
                  Opens = []
                  References = []
                  MakesHttpCall = false
                  Location = Range.mkRange file (Position.mkPos 1 0) (Position.mkPos 1 5) }

            let implementation = node "InvoiceDomain" "Invoice.fs" Graph.Domain
            let test = node "InvoiceDomainSpec" "InvoiceSpecs.fs" Graph.Unknown
            let orphan = node "RefundDomain" "Refund.fs" Graph.Domain
            let colocated = node "QuoteDomain" "Quote.fs" Graph.Domain
            let colocatedTest = node "QuoteDomainSpec" "Quote.fs" Graph.Unknown
            let graph : Graph.ModuleGraph =
                { Nodes = [ implementation; test; orphan; colocated; colocatedTest ]
                          |> List.map (fun node -> node.Name, node)
                          |> Map.ofList }
            let candidates = Graph.tddCandidates graph
            Expect.sequenceEqual (Graph.tddHistoryFiles candidates)
                [ implementation.File; test.File ] "only distinct files in a matched pair need history"

            let codes = List.map (fun (finding: Located<Rule>) -> finding.Finding.Code)
            let check additions = Graph.checkTDDWithHistory (Map.ofList additions) candidates |> codes
            Expect.equal (Graph.checkTDD graph |> codes) [ "FSA-TDD01" ] "graph-only analysis still finds missing tests"
            Expect.equal (check [ implementation.File, 10L ]) [ "FSA-TDD01" ] "missing test timestamps cannot imply later tests"
            Expect.equal (check [ implementation.File, 10L; test.File, 10L ]) [ "FSA-TDD01" ] "equal timestamps cannot imply ordering"
            Expect.equal (check [ implementation.File, 10L; test.File, 9L ]) [ "FSA-TDD01" ] "older tests do not trigger the rule"
            let later = Map.ofList [ implementation.File, 10L; test.File, 11L ]
            let findings = Graph.checkTDDWithHistory later candidates
            Expect.equal (codes findings) [ "FSA-TDD04"; "FSA-TDD01" ] "later tests produce the history observation"
            Expect.equal findings.Head.Range.FileName implementation.File "the graph finding locates the implementation"

        testCase "FSA-TDD02: Test file without Property triggers FSA-TDD02" <| fun _ ->
            let sourceCode = """
module MyTests
type FactAttribute() = class inherit System.Attribute() end
[<Fact>]
let myTest () = ()
"""
            let results = runFsAssayNamed "MyTests" sourceCode
            expectViolation "FSA-TDD02" results

        testCase "FSA-TDD03: Multiple assertions trigger FSA-TDD03" <| fun _ ->
            let sourceCode = """
module MyTests
type PropertyAttribute() = class inherit System.Attribute() end
module Expect =
    let equal a b c = ()
[<Property>]
let myTest () =
    Expect.equal 1 1 "first"
    Expect.equal 2 2 "second"
"""
            let results = runFsAssayNamed "MyTests" sourceCode
            expectViolation "FSA-TDD03" results
    ]

let private stableRepositoryRoot = Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, ".."))

let private stableRunnerAssembly =
    Path.Combine(
        stableRepositoryRoot,
        "FsAssay.Runner",
        "bin",
        "Release",
        "net11.0",
        "FsAssay.Runner.dll")

let private runCliFrom workingDirectory (environment: (string * string) list) (arguments: string list) =
    let pi = new System.Diagnostics.ProcessStartInfo("dotnet")
    // In-process MSBuild in a parallel test can change the ambient directory.
    pi.WorkingDirectory <- workingDirectory
    pi.ArgumentList.Add(stableRunnerAssembly)
    arguments |> List.iter pi.ArgumentList.Add
    pi.RedirectStandardOutput <- true
    pi.RedirectStandardError <- true
    pi.UseShellExecute <- false
    // A fixture owns its candidate identity and SDK selection.
    for name in
        [ "GITHUB_SHA"; "GITHUB_EVENT_NAME"; "FSASSAY_APPROVED_HEAD_SHA"
          "FSASSAY_SYNTHETIC_MERGE_SHA"; "FSASSAY_PACKAGE_SHA256"
          "MSBUILD_EXE_PATH"; "MSBuildExtensionsPath"; "MSBuildSDKsPath"; "DOTNET_MSBUILD_SDK_RESOLVER_CLI_DIR" ] do
        pi.Environment.Remove(name) |> ignore
    for name, value in environment do
        pi.Environment.[name] <- value
    use p = System.Diagnostics.Process.Start(pi)
    let standardOutput = p.StandardOutput.ReadToEndAsync()
    let standardError = p.StandardError.ReadToEndAsync()
    p.WaitForExit()
    p.ExitCode, standardOutput.Result, standardError.Result

let runCli arguments = runCliFrom stableRepositoryRoot [] arguments

let runE2EWithArgumentsCapture (projectCode: string) (sourceCode: string) (arguments: string list) =
    let tmpDir = Path.Combine(Path.GetTempPath(), "FsAssayE2E_" + Guid.NewGuid().ToString())
    Directory.CreateDirectory(tmpDir) |> ignore
    try
        File.WriteAllText(Path.Combine(tmpDir, "TestProj.fsproj"), projectCode)
        if not (String.IsNullOrWhiteSpace(sourceCode)) then
            File.WriteAllText(Path.Combine(tmpDir, "Library.fs"), sourceCode)
        runCliFrom tmpDir [] (arguments @ [tmpDir])
    finally
        Directory.Delete(tmpDir, true)

let runE2EWithArguments (projectCode: string) (sourceCode: string) (arguments: string list) =
    let exitCode, _, _ = runE2EWithArgumentsCapture projectCode sourceCode arguments
    exitCode

let runE2E (projectCode: string) (sourceCode: string) =
    runE2EWithArguments projectCode sourceCode []

let runE2EWithPluginPath (pluginPath: string) =
    let tmpDir = Path.Combine(Path.GetTempPath(), "FsAssayPluginE2E_" + Guid.NewGuid().ToString())
    Directory.CreateDirectory(tmpDir) |> ignore
    try
        let sourcePath = Path.Combine(tmpDir, "Library.fs")
        File.WriteAllText(sourcePath, "module PluginLoad\nlet value = 1")
        let exitCode, _, _ = runCliFrom tmpDir [] ["--plugin"; pluginPath; sourcePath]
        exitCode
    finally
        Directory.Delete(tmpDir, true)

let e2eTests =
    testList "Phase 5 Hardening E2E Fault Injection" [
        testCase "unevaluable solution returns an Inconclusive receipt" <| fun _ ->
            RefreshTests.temporary (fun root ->
                let target = Path.Combine(root, "Broken.slnx")
                let receipt = Path.Combine(root, "verify.json")
                File.WriteAllText(target, "<Solution><Project")
                let exit, output, error = runCliFrom root [] ["verify"; "--out-json"; receipt; target]
                Expect.equal exit 2 (output + error)
                use document = JsonDocument.Parse(File.ReadAllBytes(receipt))
                let raw = document.RootElement
                Expect.equal (raw.GetProperty("outcome").GetString()) "Inconclusive" "missing project evidence"
                Expect.isFalse (raw.GetProperty("authoritative").GetBoolean()) "incomplete receipt"
                Expect.isTrue
                    (raw.GetProperty("reasons").EnumerateArray()
                     |> Seq.exists (fun reason -> reason.GetProperty("detail").GetString() = "Could not read the requested project or solution."))
                    "discovery failure retained")

        testCase "FSA-TDD04 CLI reads file additions using literal Git paths" <| fun _ ->
            RefreshTests.temporary (fun root ->
                let git arguments =
                    let result = FsAssay.Runner.Processes.run root "git" arguments 5000
                    Expect.isFalse result.TimedOut "Git fixture command completed"
                    Expect.equal result.ExitCode 0 result.Stderr

                let commit filename (source: string) authorDate =
                    File.WriteAllText(Path.Combine(root, filename), source)
                    git [ "--literal-pathspecs"; "add"; "--"; filename ]
                    git [ "-c"; "user.name=FsAssay test"; "-c"; "user.email=test@localhost.invalid"
                          "-c"; "commit.gpgsign=false"; "-c"; "core.hooksPath=" + Path.Combine(root, "unused-hooks")
                          "commit"; "--quiet"; "--date=" + authorDate; "-m"; "Add " + filename ]

                git [ "init"; "--quiet" ]
                git [ "config"; "--local"; "log.showRoot"; "false" ]
                let implementation = "Invoice [current].fs"
                let test = "Invoice tests.fs"
                commit implementation "module InvoiceDomain\nlet value = 1\n" "2001-02-03T04:05:06Z"
                commit test "module InvoiceDomainSpec\nlet value = 1\n" "2001-02-04T04:05:06Z"
                commit "Invoice c.fs" "module Distractor\nlet value = 1\n" "2001-02-05T04:05:06Z"

                let files = [ implementation; test ] |> List.map (fun file -> Path.Combine(root, file)) |> String.concat ","
                let receipt = Path.Combine(root, "receipt.json")
                let exitCode, standardOutput, standardError =
                    runCliFrom root
                        [ "FSASSAY_TRACE_GIT_HISTORY", "1" ]
                        [ "check"; "--files"; files; "--out-json"; receipt; root ]
                let diagnostic = $"nested CLI exit {exitCode}\nstdout:\n{standardOutput}\nstderr:\n{standardError}"
                Expect.equal exitCode 2 $"standalone fixture has no authority policy. {diagnostic}"
                use document = JsonDocument.Parse(File.ReadAllBytes(receipt))
                let observations =
                    document.RootElement.GetProperty("findings").EnumerateArray()
                    |> Seq.filter (fun finding -> finding.GetProperty("ruleId").GetString() = "FSA-TDD04")
                    |> Seq.map (fun finding -> finding.GetProperty("path").GetString())
                    |> Seq.toList
                Expect.equal observations [ "Architecture" ] $"history for the literal file produces one project-level finding. {diagnostic}"

                let prefix = "FsAssay Git history: "
                let queries =
                    standardError.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    |> Array.choose (fun line ->
                        if line.StartsWith(prefix, StringComparison.Ordinal) then
                            use entry = JsonDocument.Parse(line.Substring(prefix.Length))
                            let file = entry.RootElement.GetProperty("file").GetString() |> Path.GetFileName
                            let result = entry.RootElement.GetProperty("result")
                            Some (file, result.GetProperty("ExitCode").GetInt32(), result.GetProperty("TimedOut").GetBoolean(),
                                  result.GetProperty("Stdout").GetString().Trim(), result.GetProperty("Stderr").GetString())
                        else None)
                    |> Array.toList
                let expectedQueries =
                    [ implementation, 0, false, "981173106", ""
                      test, 0, false, "981259506", "" ]
                Expect.equal queries expectedQueries $"retain both literal Git query results. {diagnostic}")

        testCase "workspace preserves Release and per-target compiler evidence" <| fun _ ->
            RefreshTests.temporary (fun root ->
                let write name (contents: string) = File.WriteAllText(Path.Combine(root, name), contents)
                let linked = Path.Combine("paket-files", "Linked.fs")
                Directory.CreateDirectory(Path.Combine(root, "paket-files")) |> ignore
                File.Copy(Path.Combine(__SOURCE_DIRECTORY__, "..", "global.json"), Path.Combine(root, "global.json"))
                write "NuGet.Config" "<configuration><packageSources><clear /></packageSources></configuration>"
                write ".fsassayrc" """{"exclude":["**/obj/**","**/bin/**","**/AssemblyAttributes.fs","Excluded.fs"]}"""
                write "LinkedInputs.targets" """<Project>
  <ItemGroup>
    <Compile Include="$(MSBuildThisFileDirectory)paket-files/Linked.fs" Link="Linked.fs" Paket="True" />
  </ItemGroup>
</Project>"""
                write "Workspace.fsproj" """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net11.0;net11.0-windows</TargetFrameworks>
    <DisableImplicitFSharpCoreReference>true</DisableImplicitFSharpCoreReference>
    <EnableWindowsTargeting>true</EnableWindowsTargeting>
    <DisableTransitiveFrameworkReferenceDownloads>true</DisableTransitiveFrameworkReferenceDownloads>
  </PropertyGroup>
  <Import Project="LinkedInputs.targets" />
  <ItemGroup>
    <Compile Include="Signature.fsi" />
    <Compile Include="Signature.fs" />
    <Compile Include="Excluded.fs" />
    <Compile Include="WindowsOnly.fs" Condition="'$(TargetFramework)' == 'net11.0-windows'" />
    <Compile Include="ReleaseOnly.fs" Condition="'$(TargetFramework)' == 'net11.0' And '$(Configuration)' == 'Release'" />
  </ItemGroup>
</Project>"""
                write linked "module Linked\nlet value = [1]\nlet render (name: string) (location: System.Nullable<int>) : string = $\"%s{name}In%A{location}\"\n"
                write "Signature.fsi" "module Signature\nval value: int list\n"
                write "Signature.fs" "module Signature\nlet value = Linked.value\n"
                write "Excluded.fs" "module Excluded\nlet value = 1\n"
                write "WindowsOnly.fs" "module WindowsOnly\nlet value = Signature.value\n"
                write "ReleaseOnly.fs" "module ReleaseOnly\nlet value = Signature.value\n"

                let dotnet arguments =
                    let result = FsAssay.Runner.Processes.run root "dotnet" arguments 30000
                    Expect.isFalse result.TimedOut "fixture compiler command completed"
                    Expect.equal result.ExitCode 0 (result.Stdout + result.Stderr)

                dotnet [ "restore"; "Workspace.fsproj"; "--configfile"; "NuGet.Config" ]
                dotnet [ "build"; "Workspace.fsproj"; "--no-restore"; "-c"; "Release" ]
                let scan name =
                    let receipt = Path.Combine(root, name + ".json")
                    let project = Path.Combine(root, "Workspace.fsproj")
                    let sarif = Path.Combine(root, name + ".sarif")
                    let exit, stdout, stderr = runCliFrom root [] [ "check"; "--configuration"; "Release"; "--out-json"; receipt; "--out-sarif"; sarif; project ]
                    let diagnostic = $"nested CLI exit {exit}\nstdout:\n{stdout}\nstderr:\n{stderr}"
                    Expect.equal exit 2 diagnostic
                    use document = JsonDocument.Parse(File.ReadAllBytes receipt)
                    let raw = document.RootElement
                    let sources =
                        raw.GetProperty("sources").EnumerateArray()
                        |> Seq.map (fun entry ->
                            entry.GetProperty("path").GetString(),
                            (entry.GetProperty("disposition").GetString(), entry.GetProperty("reason").GetString()))
                        |> Map.ofSeq
                    let projects = raw.GetProperty("projects").GetRawText()
                    let reasons = raw.GetProperty("reasons").GetRawText()
                    let model =
                        FsAssay.Runner.Authority.deserializeAndValidateReceipt (File.ReadAllBytes receipt)
                        |> Result.defaultWith (String.concat " | " >> failwith)
                    use sarifDocument = JsonDocument.Parse(File.ReadAllBytes sarif)
                    let run = sarifDocument.RootElement.GetProperty("runs").[0]
                    Expect.equal (run.GetProperty("results").GetArrayLength()) model.findings.Length "SARIF and receipt count the same observations"
                    Expect.stringContains stdout $"Observations: {model.findings.Length}\n" "console uses the receipt count"
                    sources, model, $"{diagnostic}\nprojects: {projects}\nreasons: {reasons}"

                let scopes, receipt, diagnostic = scan "healthy"
                for path in [ "paket-files/Linked.fs"; "Signature.fs"; "WindowsOnly.fs"; "ReleaseOnly.fs" ] do
                    Expect.equal (Map.tryFind path scopes) (Some ("analyzed", "")) $"evaluated source {path}. {diagnostic}"
                let signatureStatus, signatureReason = scopes.["Signature.fsi"]
                Expect.equal signatureStatus "compiler-incomplete" "signature coverage must remain explicit"
                Expect.stringContains signatureReason "implementation-tree analysis is unsupported" "signature limitation"
                for framework in [ "net11.0"; "net11.0-windows" ] do
                    let generated = $"obj/Release/{framework}/Workspace.AssemblyInfo.fs"
                    Expect.equal (scopes.[generated] |> fst) "policy-excluded" "retain the evaluated generated source entry"

                let origins = receipt.sources |> Array.map (fun source -> source.path, source.origin) |> Map.ofArray
                Expect.equal origins.["paket-files/Linked.fs"] (Some "paket-linked-third-party") "classification uses the evaluated imported Compile metadata"
                Expect.equal origins.["Excluded.fs"] (Some "first-party") "exclusion does not replace provenance"
                Expect.equal scopes.["Excluded.fs"] ("policy-excluded", "source matched the locked scan configuration") "excluded source remains visible"
                Expect.equal origins.["obj/Release/net11.0/Workspace.AssemblyInfo.fs"] (Some "generated") "exclusion does not hide generated provenance"
                let linkedObservations =
                    receipt.findings
                    |> Array.filter (fun finding -> finding.path = "paket-files/Linked.fs" && finding.ruleId = "FSA-TDD02")
                    |> Array.choose _.observation
                Expect.sequenceEqual (linkedObservations |> Array.map _.targetFramework) [|"net11.0"; "net11.0-windows"|] "the same legacy row belongs to both evaluated targets"
                Expect.hasLength (linkedObservations |> Array.distinctBy _.id) 2 "each target retains its own observation identity"

                write linked "module Linked\n#if WINDOWS\nlet value: int list = \"invalid\"\n#else\nlet value = [1]\n#endif\n"
                let partial, _, diagnostic = scan "one-target-failed"
                Expect.isTrue (Map.containsKey "paket-files/Linked.fs" partial) $"linked source remains in the receipt. {diagnostic}"
                let status, reason = partial.["paket-files/Linked.fs"]
                Expect.equal status "compiler-incomplete" "one successful target cannot cover another target's failure"
                Expect.stringContains reason "(net11.0-windows)" "the failing target is named")

        testCase "CLI consumer contract is stable across the complete M3 catalogue" <| fun _ ->
            let results = [ "help"; "--help"; "-h" ] |> List.map (fun argument -> runCli [ argument ])
            let expectedExit, expectedOutput, expectedError = results.Head
            Expect.equal expectedExit 0 "help must succeed"
            Expect.equal expectedError "" "help must not write an error"
            Expect.equal (Regex.Matches(expectedOutput, "USAGE: fsassay").Count) 1 "help must render exactly once"
            results.Tail
            |> List.iter (fun (exitCode, standardOutput, standardError) ->
                Expect.equal exitCode expectedExit "all help forms use the same exit code"
                Expect.equal standardOutput expectedOutput "all help forms render the same output"
                Expect.equal standardError expectedError "all help forms use the same streams")

            let doctorExit, doctorOutput, doctorError = runCli [ "doctor" ]
            Expect.equal doctorExit 0 "doctor must succeed for the qualification toolchain"
            Expect.equal doctorError "" "healthy doctor must not write an error"
            for expected in [ "ToolVersion: 1.0.4"; "RuntimeVersion:"; "SdkVersion: 11.0.100"; "FSharpCompilerServiceVersion:"; "AnalysisNetworkDefault: offline"; "SourceUpload: none"; "FsAssayTelemetry: none"; "Status: healthy" ] do
                Expect.stringContains doctorOutput expected $"doctor must report {expected}"

            let explainExit, explainOutput, explainError = runCli [ "explain"; "FSA-C02" ]
            Expect.equal explainExit 0 "known rule explanation must succeed"
            Expect.equal explainError "" "known rule explanation must not write an error"
            Expect.stringContains explainOutput "Rule: FSA-C02" "the canonical code is reported"
            Expect.stringContains explainOutput "ImplementationStatus: implemented" "catalogue implementation status is reported"
            Expect.stringContains explainOutput "M3AdmissionClass: experimental" "M3 admission class is reported"
            Expect.stringContains explainOutput "Authority: non-authoritative" "explanation cannot be mistaken for authority"

            let classificationPath =
                Path.Combine(__SOURCE_DIRECTORY__, "..", "docs", "contracts", "fsassay-rule-classification-v1.json")
            use classification = JsonDocument.Parse(File.ReadAllBytes(classificationPath))
            let categoryByRule =
                [ "blocking"; "advisory"; "experimental"; "prototype"; "dummy"; "deprecated"; "removed" ]
                |> List.collect (fun category ->
                    classification.RootElement.GetProperty(category).EnumerateArray()
                    |> Seq.map (fun element -> element.GetString(), category)
                    |> Seq.toList)
                |> Map.ofList
            Expect.equal categoryByRule.Count 93 "the exact M3 partition must cover all catalogue rules"
            for rule in Rule.AllRules do
                let ruleExit, ruleOutput, ruleError = runCli [ "explain"; rule.Code ]
                Expect.equal ruleExit 0 $"explain must succeed for {rule.Code}"
                Expect.equal ruleError "" $"explain must not write an error for {rule.Code}"
                Expect.stringContains ruleOutput $"M3AdmissionClass: {categoryByRule.[rule.Code]}" $"M3 class drifted for {rule.Code}"
                Expect.stringContains ruleOutput "Authority: non-authoritative" $"authority disclaimer missing for {rule.Code}"

            let unknownExit, unknownOutput, unknownError = runCli [ "explain"; "UNKNOWN0000" ]
            Expect.equal unknownExit 64 "unknown rules are invalid invocations"
            Expect.equal unknownOutput "" "unknown rule output stays off stdout"
            Expect.stringContains unknownError "unknown rule 'UNKNOWN0000'" "unknown rule is named"

            for arguments, expected in [ [ "--definitely-unknown" ], "unknown option '--definitely-unknown'"; [ "--out-json" ], "must be followed by <path>"; [ "explain" ], "usage: fsassay explain <RULE>" ] do
                let invalidExit, invalidOutput, invalidError = runCli arguments
                Expect.equal invalidExit 64 "invalid invocations use EX_USAGE"
                Expect.equal invalidOutput "" "invalid invocation output stays off stdout"
                Expect.stringContains invalidError expected "invalid invocation is actionable"

        testCase "Fault Injection 1: Corrupted .fsproj" <| fun _ ->
            let proj = "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup<TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>"
            let code = "module Corrupt\nlet x = 1"
            let exitCode = runE2E proj code
            Expect.equal exitCode 2 "Expected Inconclusive (2) for a diagnosed project-load failure"

        testCase "Fault Injection 2: Missing source files" <| fun _ ->
            let proj = "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><Compile Include=\"NonExistent.fs\" /></ItemGroup></Project>"
            let exitCode = runE2E proj ""
            Expect.isTrue (exitCode <> 0) (sprintf "Expected failure on missing evidence, got %d" exitCode)

        testCase "Fault Injection 3: Unparseable F# file" <| fun _ ->
            let proj = "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><Compile Include=\"Library.fs\" /></ItemGroup></Project>"
            let code = "module SyntaxErr\nlet x = "
            let exitCode = runE2E proj code
            Expect.equal exitCode 2 "Expected RequiredEvidenceMissing (2) on unparseable F# file"

        testCase "Fault Injection 4: Missing plugin is ToolFailure" <| fun _ ->
            let missing =
                Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing-plugin.dll")
            let exitCode = runE2EWithPluginPath missing
            Expect.equal exitCode 3 "Expected ToolFailure (3) when the admitted plugin cannot load"

        testCase "Adjudication mode cannot override missing authority policy" <| fun _ ->
            let project = "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><Compile Include=\"Library.fs\" /></ItemGroup></Project>"
            let code = "module AdjudicateBoundary\n// EXPECT: FSA2022\n// EXPECT: FSA-C15\nlet value = System.IO.File.ReadAllText(\"input.txt\")"
            let exitCode, standardOutput, standardError = runE2EWithArgumentsCapture project code [ "--adjudicate" ]
            Expect.equal exitCode 2 $"adjudication success must not bypass an Inconclusive receipt. stdout={standardOutput}; stderr={standardError}"
    ]

let perfAndCompTests =
    testList "Phase 5: Performance and Composition Tests" [
        testCase "FSA-P01: List append inside a loop triggers P01" <| fun _ ->
            let sourceCode = """
module P01
let doLoop () =
    let mutable res = []
    for i in 1..10 do
        res <- res @ [i]
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-P01" results

        testCase "FSA-P02: Boxing triggers P02" <| fun _ ->
            let sourceCode = """
module P02
let x = box 5
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-P02" results

        testCase "FSA-P02 hostile: compiler-generated box is not explicit boxing" <| fun _ ->
            Expect.isFalse
                (FsAssay.Analyzers.Visitor.isExplicitBoxCall "box" true)
                "Compiler-generated resource-management boxing must not trigger P02"
            Expect.isTrue
                (FsAssay.Analyzers.Visitor.isExplicitBoxCall "box" false)
                "An explicit box call must remain detectable"
            Expect.isFalse
                (FsAssay.Analyzers.Visitor.isExplicitObjectCoercion "document")
                "A compiler-generated resource coercion has no explicit source coercion"
            Expect.isTrue
                (FsAssay.Analyzers.Visitor.isExplicitObjectCoercion "value :> obj")
                "An explicit object upcast must remain detectable"

        testCase "FSA-P03: redundant sequence-list-sequence roundtrip triggers P03" <| fun _ ->
            let sourceCode = """
module P03
let bounce xs = List.toSeq (Seq.toList xs)
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-P03" results

        testCase "FSA-P03 hostile: necessary Seq.toList materialization is allowed" <| fun _ ->
            let sourceCode = """
module P03Necessary
let listify xs = Seq.toList xs
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-P03" results

        testCase "FSA-P04: String append in loop triggers P04" <| fun _ ->
            let sourceCode = """
module P04
let doLoop () =
    let mutable s = ""
    for i in 1..10 do
        s <- s + "a"
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-P04" results

        testCase "FSA-P05: Large struct triggers P05" <| fun _ ->
            let sourceCode = """
module P05
[<Struct>]
type LargeStruct = { A: int; B: int; C: int; D: int; E: int }
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-P05" results
    ]

let aiEcosystemTests =
    testList "Phase 6: AI and Ecosystem Tests" [
        testCase "FSA-AI12: Hardcoded API Key triggers AI12" <| fun _ ->
            let sourceCode = """
module AI12
let key = "sk-ant-12345"
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-AI12" results

        testCase "FSA-AI13: Missing max_tokens triggers AI13" <| fun _ ->
            let sourceCode = """
module AI13
module OpenAI =
    let complete prompt = ()
let callAI () = OpenAI.complete "Hello"
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-AI13" results

        testCase "FSA-AI15: String concat for prompt triggers AI15" <| fun _ ->
            let sourceCode = """
module AI15
let buildPrompt user =
    "system prompt" + user
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-AI15" results

        testCase "FSA-AI16: Returning raw string from AI function triggers AI16" <| fun _ ->
            let sourceCode = """
module AI16
let generateText () : string = "result"
"""
            let results = runFsAssay sourceCode
            expectViolation "FSA-AI16" results
    ]

let negativeTests =
    testList "Phase 7: Negative and False Positive Tests" [
        testCase "FSA-P01: List.append outside loop does not trigger P01" <| fun _ ->
            let sourceCode = """
module P01Negative
let a = [1; 2]
let b = [3; 4]
let c = a @ b
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-P01" results

        testCase "FSA-P04: String concat outside loop does not trigger P04" <| fun _ ->
            let sourceCode = """
module P04Negative
let a = "hello"
let b = "world"
let c = a + b
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-P04" results

        testCase "FSA-AI15: String concat without prompt keywords does not trigger AI15" <| fun _ ->
            let sourceCode = """
module AI15Negative
let buildName first last =
    first + " " + last
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-AI15" results

        testCase "FSA-C01: Suppressed null does not trigger C01" <| fun _ ->
            let sourceCode = """
module C01Negative
type ProfileAttribute(name: string) = inherit System.Attribute()

[<Profile("interop")>]
let getNull () =
    let a: string = null
    a
"""
            let results = runFsAssay sourceCode
            expectNoViolation "FSA-C01" results
    ]

[<Tests>]
let allTests =
    // Keep one compiler-heavy specimen and one integration fixture active at
    // a time across both Expecto entry points. Test bodies retain their own concurrency.
    let compiler = testSequencedGroup "compiler specimens"
    let integration = testSequencedGroup "integration fixtures"
    testList "All Tests" [
        integration RefreshTests.tests
        integration TestAdapterTests.tests
        compiler tests
        compiler ObligationPluginTests.tests
        integration AuthorityTests.tests
        compiler e2eTests
        compiler perfAndCompTests
        compiler aiEcosystemTests
        compiler negativeTests
    ]
