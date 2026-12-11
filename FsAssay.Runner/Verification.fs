namespace FsAssay.Runner

open System
open System.IO
open System.Reflection
open System.Security.Cryptography
open System.Text.Json
open System.Threading

module Verification =
    type FailureDetail = TestReports.FailureDetail

    type TestRun = {
        evidence: Authority.TestEvidence
        failureDetails: FailureDetail array
        failureDetailsTruncated: bool
        missingEvidence: string list
        toolErrors: string list
        reportSha256: string
    }

    let private empty (requirement: Authority.RequiredTestPolicy) project = {
        evidence = { Id = requirement.id; Project = project; Status = Authority.TestStatus.NotRun; Passed = 0; Failed = 0; Skipped = 0 }
        failureDetails = [||]
        failureDetailsTruncated = false
        missingEvidence = []
        toolErrors = []
        reportSha256 = "unavailable"
    }

    let private digest (bytes: byte[]) = SHA256.HashData bytes |> Convert.ToHexStringLower

    let private fileHash path =
        use stream = File.OpenRead path
        SHA256.HashData stream |> Convert.ToHexStringLower

    let private decode producer scope requirement project exitCode bytes =
        let initial = empty requirement project
        match TestReports.parse producer scope exitCode bytes with
        | Error error -> { initial with toolErrors = ["Invalid required test evidence: " + error] }
        | Ok report ->
            let status =
                if report.Failed > 0 then Authority.TestStatus.Failed
                elif report.Skipped > 0 then Authority.TestStatus.Skipped
                elif report.Passed > 0 then Authority.TestStatus.Passed
                else Authority.TestStatus.NotRun
            { initial with
                evidence = { initial.evidence with Status = status; Passed = report.Passed; Failed = report.Failed; Skipped = report.Skipped }
                failureDetails = report.FailureDetails
                failureDetailsTruncated = report.FailureDetailsTruncated
                reportSha256 = digest bytes }

    let parseTrx requirement project exitCode bytes =
        decode TestReports.MtpTrx None requirement project exitCode bytes

    let private rejectLinkedDirectories path =
        let rec check (directory: DirectoryInfo) =
            if not (isNull directory.LinkTarget) then invalidOp "test evidence and project directories must not use symbolic links"
            if not (isNull directory.Parent) then check directory.Parent
        check (DirectoryInfo(path))

    let createEvidenceDirectory directory =
        rejectLinkedDirectories directory
        if Directory.Exists directory || File.Exists directory || not (isNull (FileInfo(directory).LinkTarget)) then
            invalidOp "required-test evidence directory must be new"
        Directory.CreateDirectory directory |> ignore
        // Atomically claim a new directory if two invocations race to create it.
        use claim = new FileStream(Path.Combine(directory, ".fsassay-test-run"), FileMode.CreateNew, FileAccess.Write, FileShare.None)
        claim.Flush()

    let private writeJson directory name value =
        let bytes = JsonSerializer.SerializeToUtf8Bytes(value, JsonSerializerOptions(WriteIndented = true))
        File.WriteAllBytes(Path.Combine(directory, name), bytes)

    type private Stage = {
        Result: Processes.ControlledResult
        Started: DateTimeOffset
        Finished: DateTimeOffset
    }

    let private runStage cwd directory name timeout arguments cancellation =
        let commandFile = if name = "tests" then "command.json" else name + ".command.json"
        let executable = Processes.executablePath "dotnet"
        writeJson directory commandFile {| workingDirectory = cwd; executable = executable; arguments = arguments; timeoutMilliseconds = timeout |}
        let started = DateTimeOffset.UtcNow
        let result =
            try Processes.runControlled cwd executable arguments timeout cancellation
            with error ->
                let nativeErrorCode =
                    match error with
                    | :? System.ComponentModel.Win32Exception as nativeError -> Nullable nativeError.NativeErrorCode
                    | _ -> Nullable()
                writeJson directory (name + ".process.json") {|
                    status = "processError"
                    started = started
                    finished = DateTimeOffset.UtcNow
                    nativeErrorCode = nativeErrorCode
                    errorType = error.GetType().FullName
                    message = error.Message
                |}
                reraise ()
        let finished = DateTimeOffset.UtcNow
        File.WriteAllText(Path.Combine(directory, name + ".stdout.log"), result.Stdout)
        File.WriteAllText(Path.Combine(directory, name + ".stderr.log"), result.Stderr)
        let status, exitCode =
            match result.Termination with
            | Processes.Exited exitCode -> "exited", Nullable exitCode
            | Processes.TimedOut -> "timedOut", Nullable()
            | Processes.Cancelled -> "cancelled", Nullable()
        writeJson directory (name + ".process.json") {|
            status = status
            exitCode = exitCode
            started = started
            finished = finished
            stdoutTruncated = result.StdoutTruncated
            stderrTruncated = result.StderrTruncated
        |}
        { Result = result; Started = started; Finished = finished }

    let private completedExit phase stage =
        match stage.Result.Termination with
        | Processes.Cancelled -> invalidOp ($"required test {phase} was cancelled")
        | Processes.TimedOut -> invalidOp ($"required test {phase} timed out")
        | Processes.Exited exitCode -> exitCode

    type private TestProject = { Framework: string; Moniker: string; Assembly: string }

    let private discoverProject run project =
        let evaluate name properties =
            let fields = "-getProperty:TargetFramework,TargetFrameworks,TargetFrameworkMoniker,TargetPath,OutputType"
            let evidence = run name 30000 ([ "msbuild"; project; "-nologo"; "-property:Configuration=Release"; fields ] @ properties)
            if completedExit "project discovery" evidence <> 0 || evidence.Result.StdoutTruncated then
                invalidOp "required test project discovery failed"
            use document = JsonDocument.Parse(evidence.Result.Stdout)
            document.RootElement.GetProperty("Properties").Clone()
        let property name (properties: JsonElement) = properties.GetProperty(name: string).GetString()
        let outer = evaluate "discovery" []
        let frameworks =
            match property "TargetFrameworks" outer with
            | value when String.IsNullOrWhiteSpace value -> [ property "TargetFramework" outer ]
            | value -> value.Split(';', StringSplitOptions.TrimEntries ||| StringSplitOptions.RemoveEmptyEntries) |> Array.distinct |> Array.toList
        let validFramework (framework: string) =
            not (String.IsNullOrWhiteSpace framework) &&
            (framework |> Seq.forall (fun c -> Char.IsAsciiLetterOrDigit c || c = '.' || c = '-' || c = '_'))
        match frameworks with
        | [framework] when validFramework framework ->
            let evaluated =
                if property "TargetFramework" outer = framework then outer
                else evaluate "discovery-target" ["-property:TargetFramework=" + framework]
            let assembly = property "TargetPath" evaluated
            let moniker = property "TargetFrameworkMoniker" evaluated
            if property "OutputType" evaluated <> "Exe" || String.IsNullOrWhiteSpace moniker ||
               not (Path.IsPathFullyQualified(assembly: string)) || Path.GetExtension assembly <> ".dll" then
                Error "registered test producer requires an evaluated executable .NET assembly"
            else Ok { Framework = framework; Moniker = moniker; Assembly = Path.GetFullPath assembly }
        | _ -> Error "registered test producer requires a single evaluated target framework"

    let private findXunitRunner assembly manifest =
        let runner = Path.Combine(Path.GetDirectoryName(assembly: string), "xunit.v3.runner.inproc.console.dll")
        use document = JsonDocument.Parse(File.ReadAllBytes(manifest: string))
        let packages = document.RootElement.GetProperty("libraries")
        let packageName = "xunit.v3.runner.inproc.console/" + TestReports.XunitVersion
        match packages.TryGetProperty packageName with
        | true, package when package.GetProperty("type").GetString() = "package" && File.Exists runner ->
            let identity = AssemblyName.GetAssemblyName runner
            if identity.Name = "xunit.v3.runner.inproc.console" && identity.Version = Version(TestReports.XunitVersion + ".0") then
                Ok runner
            else Error "xunit-v3-xml requires the matching 4.0.3 in-process runner assembly"
        | _ -> Error "xunit-v3-xml requires the resolved xUnit.v3 4.0.3 in-process console package"

    let private readReport (report: string) =
        rejectLinkedDirectories (Path.GetDirectoryName report)
        let file = FileInfo(report)
        if not (isNull file.LinkTarget) then invalidOp "required test report must not be a symbolic link"
        if file.Length < 1L || file.Length > int64 TestReports.MaxBytes then invalidOp "required test report is empty or exceeds 16 MiB"
        use stream = file.OpenRead()
        if stream.Length < 1L || stream.Length > int64 TestReports.MaxBytes then invalidOp "required test report is empty or exceeds 16 MiB"
        let bytes = Array.zeroCreate<byte> (int stream.Length)
        stream.ReadExactly bytes
        if stream.ReadByte() <> -1 then invalidOp "required test report changed while being read"
        bytes

    let private verificationArguments producer (testProject: TestProject) project directory =
        match producer with
        | TestReports.MtpTrx ->
            Path.Combine(directory, "results.trx"),
            ["run"; "--project"; project; "--framework"; testProject.Framework; "--no-build"; "--no-restore"; "-c"; "Release";
             "--"; "--report-trx"; "--report-trx-filename"; "results.trx"; "--results-directory"; directory]
        | TestReports.XunitV3Xml ->
            let report = Path.Combine(directory, "results.xml")
            report, [testProject.Assembly; "-result-xml"; report]

    let executeWithCancellation repositoryRoot evidenceDirectory (requirement: Authority.RequiredTestPolicy) cancellation =
        let root = Path.GetFullPath repositoryRoot
        let directory = Path.GetFullPath evidenceDirectory
        let project = Path.GetFullPath(requirement.project, root)
        let initial = empty requirement project
        let unsupported message = { initial with missingEvidence = [$"required test '{requirement.id}' producer unavailable: {message}"] }
        try
            let relative = Path.GetRelativePath(root, project)
            if Path.IsPathRooted relative || relative = ".." || relative.StartsWith(".." + string Path.DirectorySeparatorChar) || not (File.Exists project) then
                invalidOp "required test project must exist inside the policy root"
            rejectLinkedDirectories (Path.GetDirectoryName project)
            if not (isNull (FileInfo(project).LinkTarget)) then invalidOp "required test project must not be a symbolic link"
            createEvidenceDirectory directory
            let run name timeout arguments = runStage root directory name timeout arguments cancellation
            let projectHash = fileHash project
            match TestReports.selectProducer requirement.producer with
            | Error message -> unsupported message
            | Ok producer ->
                writeJson directory "registration.json" {| schema = "fsassay-test-adapter/1.0.0"; id = requirement.id; project = requirement.project; producer = TestReports.producerName producer |}
                match discoverProject run project with
                | Error message -> unsupported message
                | Ok testProject ->
                    let build = run "build" 300000 ["build"; project; "--no-restore"; "-c"; "Release"]
                    if completedExit "build" build <> 0 then invalidOp "required test build failed"
                    let assembly = testProject.Assembly
                    let manifest = Path.ChangeExtension(assembly, ".deps.json")
                    let runtimeConfig = Path.ChangeExtension(assembly, ".runtimeconfig.json")
                    if not (File.Exists assembly && File.Exists manifest && File.Exists runtimeConfig) then
                        invalidOp "required test build did not produce the evaluated assembly and runtime inputs"
                    let runtime =
                        match producer with
                        | TestReports.MtpTrx -> Ok []
                        | TestReports.XunitV3Xml -> findXunitRunner assembly manifest |> Result.map List.singleton
                    match runtime with
                    | Error message -> unsupported message
                    | Ok producerFiles ->
                        let boundFiles = (assembly :: manifest :: runtimeConfig :: producerFiles) |> List.map (fun file -> file, fileHash file)
                        writeJson directory "binding.json" {|
                            schema = "fsassay-test-execution/1.0.0"
                            project = project
                            projectSha256 = projectHash
                            targetFramework = testProject.Framework
                            targetFrameworkMoniker = testProject.Moniker
                            assembly = assembly
                            producer = TestReports.producerName producer
                            files = boundFiles |> List.map (fun (file, hash) -> {| path = file; sha256 = hash |})
                        |}
                        let report, arguments = verificationArguments producer testProject project directory
                        if File.Exists report || Directory.Exists report || not (isNull (FileInfo(report).LinkTarget)) then
                            invalidOp "required test report already existed before execution"
                        let tested = run "tests" 300000 arguments
                        let exitCode = completedExit "execution" tested
                        if fileHash project <> projectHash || (boundFiles |> List.exists (fun (file, hash) -> fileHash file <> hash)) then
                            invalidOp "required test project or executable inputs changed during verification"
                        if not (File.Exists report) then
                            let format = if producer = TestReports.MtpTrx then "TRX" else "xUnit XML"
                            invalidOp ($"required test producer did not emit the registered {format} report")
                        let bytes = readReport report
                        writeJson directory "report.json" {| path = report; sha256 = digest bytes |}
                        let binding: TestReports.Binding = { AssemblyPath = assembly; TargetFrameworkMoniker = testProject.Moniker; Started = tested.Started; Finished = tested.Finished }
                        if cancellation.IsCancellationRequested then invalidOp "required test execution was cancelled"
                        decode producer (Some binding) requirement project exitCode bytes
        with error -> { initial with toolErrors = [error.Message] }

    let execute repositoryRoot evidenceDirectory requirement =
        executeWithCancellation repositoryRoot evidenceDirectory requirement CancellationToken.None
