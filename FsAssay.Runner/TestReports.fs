namespace FsAssay.Runner

open System
open System.Globalization
open System.IO
open System.Xml
open System.Xml.Linq

/// Decode the report formats produced by the registered test adapters.
module TestReports =
    type Producer = MtpTrx | XunitV3Xml

    [<Literal>]
    let MtpTrxName = "mtp-trx"

    [<Literal>]
    let XunitV3XmlName = "xunit-v3-xml"

    [<Literal>]
    let XunitVersion = "4.0.3"

    let producerName = function
        | MtpTrx -> MtpTrxName
        | XunitV3Xml -> XunitV3XmlName

    let selectProducer = function
        | None | Some MtpTrxName -> Ok MtpTrx
        | Some XunitV3XmlName -> Ok XunitV3Xml
        | Some name -> Error $"unsupported required test producer '{name}'"

    type Binding = {
        AssemblyPath: string
        TargetFrameworkMoniker: string
        Started: DateTimeOffset
        Finished: DateTimeOffset
    }

    type FailureDetail = { testName: string; message: string }

    type Report = {
        Passed: int
        Failed: int
        Skipped: int
        FailureDetails: FailureDetail array
        FailureDetailsTruncated: bool
    }

    [<Literal>]
    let MaxBytes = 16 * 1024 * 1024

    let private one description (elements: seq<XElement>) =
        match Seq.truncate 2 elements |> Seq.toList with
        | [element] -> element
        | _ -> invalidOp ($"expected one {description}")

    let private attr name (element: XElement) =
        match element.Attribute(XName.Get name) with
        | null -> invalidOp ($"missing report attribute '{name}'")
        | value when String.IsNullOrWhiteSpace value.Value -> invalidOp ($"blank report attribute '{name}'")
        | value -> value.Value

    let private count name element =
        match Int32.TryParse(attr name element, NumberStyles.None, CultureInfo.InvariantCulture) with
        | true, value -> value
        | _ -> invalidOp ($"invalid report count '{name}'")

    let private time name element =
        let value = attr name element
        let hasOffset =
            value.EndsWith("Z", StringComparison.Ordinal) ||
            (value.Length >= 6 && (value.[value.Length - 6] = '+' || value.[value.Length - 6] = '-'))
        // TRX output can omit trailing fractional zeros. Each report still needs an explicit offset.
        let format = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"
        match DateTimeOffset.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None) with
        | true, time when hasOffset -> time
        | _ -> invalidOp ($"invalid report time '{name}'")

    let private checkWindow (binding: Binding) started finished =
        if started < binding.Started || finished > binding.Finished || finished < started then
            invalidOp "report times are outside this test execution"

    let private checkAssembly (binding: Binding) observed =
        let comparison = if OperatingSystem.IsWindows() then StringComparison.OrdinalIgnoreCase else StringComparison.Ordinal
        if not (Path.IsPathFullyQualified(observed: string)) || not (String.Equals(Path.GetFullPath observed, binding.AssemblyPath, comparison)) then
            invalidOp "report belongs to a different test assembly"

    let private uniqueIds attributeName (elements: XElement array) =
        let ids = elements |> Array.map (attr attributeName)
        let distinct = Set.ofArray ids
        if distinct.Count <> ids.Length then invalidOp "duplicate individual test identity"
        distinct

    let private observed attributeName pass fail skip (results: XElement array) =
        let byResult = results |> Array.countBy (attr attributeName) |> Map.ofArray
        let ofKind name = Map.tryFind name byResult |> Option.defaultValue 0
        let counts = ofKind pass, ofKind fail, ofKind skip
        let passed, failed, skipped = counts
        if int64 passed + int64 failed + int64 skipped <> int64 results.Length then
            invalidOp "unsupported individual test result"
        counts

    let private makeReport passed failed skipped (details: FailureDetail array) =
        let bound maximum (value: string) =
            if value.Length <= maximum then value
            elif Char.IsHighSurrogate value.[maximum - 1] then value.Substring(0, maximum - 1)
            else value.Substring(0, maximum)
        { Passed = passed
          Failed = failed
          Skipped = skipped
          FailureDetails = details |> Array.truncate 20 |> Array.map (fun detail -> { testName = bound 1024 detail.testName; message = bound 4096 detail.message })
          FailureDetailsTruncated = details.Length > 20 || (details |> Array.exists (fun detail -> detail.testName.Length > 1024 || detail.message.Length > 4096)) }

    let private message elementName (node: XElement) =
        node.Descendants(elementName) |> Seq.tryHead |> Option.map _.Value |> Option.defaultValue ""

    let private decodeTrx binding exitCode (root: XElement) =
        let ns = XNamespace.Get "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"
        if root.Name <> ns + "TestRun" then invalidOp "unsupported TRX root or namespace"
        let summary = root.Elements(ns + "ResultSummary") |> one "TRX result summary"
        let counters = summary.Elements(ns + "Counters") |> one "TRX counter set"
        let total, passed, failed, executed = count "total" counters, count "passed" counters, count "failed" counters, count "executed" counters
        let skipped = total - executed
        if total < 1 || skipped < 0 || int64 executed <> int64 passed + int64 failed then invalidOp "empty or inconsistent TRX counters"
        let results = root.Descendants(ns + "UnitTestResult") |> Seq.toArray
        let ids = uniqueIds "testId" results
        if results.Length <> total || observed "outcome" "Passed" "Failed" "NotExecuted" results <> (passed, failed, skipped) then
            invalidOp "TRX individual results do not reconcile with counters"
        if (failed = 0 && skipped = 0 && exitCode <> 0) || (failed > 0 && exitCode = 0) then invalidOp "test exit and report disagree"
        match binding with
        | Some scope ->
            let times = root.Elements(ns + "Times") |> one "TRX execution window"
            checkWindow scope (time "start" times) (time "finish" times)
            let definitions = root.Elements(ns + "TestDefinitions") |> one "TRX test definitions"
            let tests = definitions.Elements(ns + "UnitTest") |> Seq.toArray
            if uniqueIds "id" tests <> ids then invalidOp "TRX test definitions and results do not reconcile"
            for test in tests do
                let method = test.Elements(ns + "TestMethod") |> one "TRX test method"
                checkAssembly scope (attr "codeBase" method)
        | None -> ()
        let details = results |> Array.choose (fun row ->
            if attr "outcome" row = "Failed" then Some { testName = attr "testName" row; message = message (ns + "Message") row }
            else None)
        makeReport passed failed skipped details

    let private decodeXunit binding exitCode (root: XElement) =
        let name local = XName.Get local
        if root.Name <> name "assemblies" || attr "schema-version" root <> "3" then invalidOp "unsupported xUnit XML schema"
        let assembly = root.Elements(name "assembly") |> one "xUnit test assembly"
        if root.Elements() |> Seq.exists (fun child -> child.Name <> name "assembly") then invalidOp "unsupported xUnit report element"
        checkAssembly binding (attr "name" assembly)
        let framework = attr "test-framework" assembly
        if framework.Split('+').[0] <> "xUnit.net v3 " + XunitVersion || attr "target-framework" assembly <> binding.TargetFrameworkMoniker then
            invalidOp "xUnit report producer or target framework does not match the built assembly"
        let started, finished = time "start-rtf" root, time "finish-rtf" root
        let assemblyStart, assemblyEnd = time "start-rtf" assembly, time "finish-rtf" assembly
        checkWindow binding started finished
        if assemblyStart < started || assemblyEnd > finished || assemblyEnd < assemblyStart then invalidOp "xUnit assembly times do not match the run"
        if count "errors" assembly <> 0 || count "not-run" assembly <> 0 || (assembly.Descendants(name "error") |> Seq.isEmpty |> not) then
            invalidOp "xUnit reports runner errors or unsupported not-run counts"
        let collections = assembly.Elements(name "collection") |> Seq.toArray
        uniqueIds "id" collections |> ignore
        let allResults = collections |> Array.collect (fun collection ->
            if count "not-run" collection <> 0 then invalidOp "xUnit collection reports unsupported not-run counts"
            let results = collection.Elements(name "test") |> Seq.toArray
            let counts = count "passed" collection, count "failed" collection, count "skipped" collection
            if count "total" collection <> results.Length || observed "result" "Pass" "Fail" "Skip" results <> counts then invalidOp "xUnit collection counts do not reconcile"
            results)
        uniqueIds "id" allResults |> ignore
        let passed, failed, skipped = count "passed" assembly, count "failed" assembly, count "skipped" assembly
        if allResults.Length <> count "total" assembly || Seq.length (root.Descendants(name "test")) <> allResults.Length ||
           observed "result" "Pass" "Fail" "Skip" allResults <> (passed, failed, skipped) then invalidOp "xUnit individual results do not reconcile with counts"
        if exitCode <> (if failed > 0 then 1 else 0) then invalidOp "xUnit exit and report disagree"
        let details =
            allResults |> Array.choose (fun row ->
                let testName = attr "name" row
                let failures = row.Elements(name "failure")
                if attr "result" row = "Fail" then
                    let failure = failures |> one "xUnit failure element"
                    Some { testName = testName; message = message (name "message") failure }
                elif Seq.isEmpty failures then None
                else invalidOp "xUnit test result contradicts its failure element")
        makeReport passed failed skipped details

    let parse producer binding exitCode (bytes: byte[]) =
        try
            if bytes.Length > MaxBytes then invalidOp "test report exceeds 16 MiB"
            let settings = XmlReaderSettings(DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = int64 MaxBytes)
            use stream = new MemoryStream(bytes, false)
            use reader = XmlReader.Create(stream, settings)
            let root = (XDocument.Load reader).Root
            match producer, binding with
            | MtpTrx, scope -> Ok (decodeTrx scope exitCode root)
            | XunitV3Xml, Some scope -> Ok (decodeXunit scope exitCode root)
            | XunitV3Xml, None -> Error "xUnit report requires an execution and assembly binding"
        with
        | :? XmlException as error -> Error error.Message
        | :? InvalidOperationException as error -> Error error.Message
        | :? ArgumentException as error -> Error error.Message
