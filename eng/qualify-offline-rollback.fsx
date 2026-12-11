#r "../FsAssay.Analyzers/bin/Release/net11.0/FsAssay.Analyzers.dll"
#r "../FsAssay.Runner/bin/Release/net11.0/FsAssay.Runner.dll"

open System
open System.IO
open System.IO.Compression
open System.Net
open System.Security.Cryptography
open System.Text.Json
open System.Text.RegularExpressions
open System.Threading
open System.Xml.Linq
open FsAssay.Runner

type PackagePin = {
    version: string
    sourceCommit: string
    archive: string
    sha256: string
}

type ConsumerPin = { source: string; commit: string; tree: string; dependencies: string }
type Plan = { dotnet: string; older: PackagePin; forward: PackagePin; consumer: ConsumerPin; tamperedArchive: string }
type BoundArchive = { pin: PackagePin; bytes: byte array; members: Map<string, string> }
type Installation = { stage: string; bound: BoundArchive; snapshot: string; store: string; payload: string }
type Rejection = { reason: string; detail: string }

let reject reason detail = Error { reason = reason; detail = detail }
let publicId = "FsAssay.Cli"
let storeId = "fsassay.cli"
let payloadPrefix = "tools/net11.0/any/"
let runnerName = "FsAssay.Runner.dll"
let analyzerName = "FsAssay.Analyzers.dll"
let jsonOptions = JsonSerializerOptions(WriteIndented = true)
let write path value = File.WriteAllBytes(path, JsonSerializer.SerializeToUtf8Bytes(value, jsonOptions))
let hashBytes (bytes: byte array) = SHA256.HashData bytes |> Convert.ToHexStringLower
let hashStream (stream: Stream) = SHA256.HashData stream |> Convert.ToHexStringLower
let identify (path: string) = Assessment.fileHash path
let ensure condition message = if not condition then failwith message

let bindArchive (pin: PackagePin) =
    if not (File.Exists pin.archive) then reject "archive-missing" pin.archive
    else
        let bytes = File.ReadAllBytes pin.archive
        let observed = hashBytes bytes
        if observed <> pin.sha256 then
            reject "archive-sha256-mismatch" $"Expected {pin.sha256}, observed {observed}."
        else
            use stream = new MemoryStream(bytes, false)
            use archive = new ZipArchive(stream, ZipArchiveMode.Read)
            use manifest = archive.GetEntry("FsAssay.Cli.nuspec").Open()
            let root = XDocument.Load(manifest).Root
            let ns = root.Name.Namespace
            let metadata = root.Element(ns + "metadata")
            let id = metadata.Element(ns + "id").Value
            let version = metadata.Element(ns + "version").Value
            let commit = metadata.Element(ns + "repository").Attribute(XName.Get("commit")).Value
            if (id, version, commit) <> (publicId, pin.version, pin.sourceCommit) then
                reject "repository-package-identity-mismatch" $"Observed {id} {version} from {commit}."
            else
                let entries =
                    archive.Entries
                    |> Seq.filter (fun entry ->
                        entry.FullName.StartsWith(payloadPrefix, StringComparison.Ordinal) && entry.Name <> "")
                    |> Seq.map (fun entry ->
                        use payload = entry.Open()
                        entry.FullName.Substring(payloadPrefix.Length), hashStream payload)
                    |> Seq.toList
                let members = Map.ofList entries
                if members.Count <> entries.Length || not (members.ContainsKey runnerName && members.ContainsKey analyzerName) then
                    reject "payload-manifest-incomplete" "The archive needs a unique payload containing both product DLLs."
                else Ok { pin = pin; bytes = bytes; members = members }

let receiptPath stage = Path.Combine(stage, "receipt.json")
let sarifPath stage = Path.Combine(stage, "results.sarif")
let testPath stage = Path.Combine(stage, "test-evidence")

let requireFreshEvidence stage =
    if [ receiptPath stage; sarifPath stage; testPath stage ] |> List.exists Path.Exists then
        reject "stale-stage-evidence" stage
    else Ok ()

let validateInstallation installed =
    let pinned = installed.bound.pin
    let archived = Path.Combine(installed.store, $"fsassay.cli.{pinned.version}.nupkg")
    if [ installed.snapshot; archived ] |> List.exists (fun path ->
        not (File.Exists path) || identify path <> pinned.sha256) then
        reject "installed-archive-mismatch" pinned.sha256
    else
        let found =
            if not (Directory.Exists installed.payload) then Map.empty
            else
                Directory.EnumerateFiles(installed.payload, "*", SearchOption.AllDirectories)
                |> Seq.map (fun path ->
                    Path.GetRelativePath(installed.payload, path).Replace('\\', '/'), identify path)
                |> Map.ofSeq
        if found <> installed.bound.members then
            let affected =
                Set.union (Map.keys found |> Set.ofSeq) (Map.keys installed.bound.members |> Set.ofSeq)
                |> Set.filter (fun name -> Map.tryFind name found <> Map.tryFind name installed.bound.members)
                |> Set.map (fun name ->
                    let expected = Map.tryFind name installed.bound.members |> Option.defaultValue "absent"
                    let observed = Map.tryFind name found |> Option.defaultValue "absent"
                    $"{name} expected {expected}, observed {observed}")
                |> String.concat ", "
            reject "installed-payload-mismatch" affected
        else Ok found

let writeFeed (path: string) (directory: string) =
    let config = XDocument(XElement(XName.Get("configuration"),
        XElement(XName.Get("packageSources"),
            XElement(XName.Get("clear")),
            XElement(XName.Get("add"), XAttribute(XName.Get("key"), "offline"), XAttribute(XName.Get("value"), directory)))))
    config.Save path

let stageEnvironment (plan: Plan) (stage: string) (sources: string) =
    let cli = Path.Combine(stage, "cli")
    let sdk = Path.GetDirectoryName plan.dotnet
    [
        "DOTNET_ROOT", sdk
        "DOTNET_HOST_PATH", plan.dotnet
        "DOTNET_CLI_HOME", cli
        "DOTNET_CLI_USE_MSBUILD_SERVER", "0"
        "MSBUILDDISABLENODEREUSE", "1"
        "DOTNET_CLI_TELEMETRY_OPTOUT", "1"
        "DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE", "true"
        "DOTNET_CLI_UI_LANGUAGE", "en-US"
        "PATH", sdk + ":/usr/bin:/bin"
        "TMPDIR", Path.Combine(stage, "tmp")
        "NUGET_PACKAGES", Path.Combine(stage, "cache")
        "NUGET_HTTP_CACHE_PATH", Path.Combine(cli, "http-cache")
        "NUGET_PLUGINS_CACHE_PATH", Path.Combine(cli, "plugins")
        "NUGET_CERT_REVOCATION_MODE", "offline"
        "RestoreSources", sources
        "NuGetAudit", "false"
        "GIT_ALLOW_PROTOCOL", "file"
        "GIT_CONFIG_GLOBAL", "/dev/null"
        "GIT_CONFIG_NOSYSTEM", "1"
        "HTTP_PROXY", "http://127.0.0.1:1"
        "HTTPS_PROXY", "http://127.0.0.1:1"
        "http_proxy", "http://127.0.0.1:1"
        "https_proxy", "http://127.0.0.1:1"
        "NO_PROXY", "localhost,127.0.0.1,::1"
        "no_proxy", "localhost,127.0.0.1,::1"
    ]

let execute stage label cwd environment executable arguments =
    let unset =
        [ "GITHUB_SHA"; "GITHUB_EVENT_NAME"; "FSASSAY_SYNTHETIC_MERGE_SHA"
          "FSASSAY_APPROVED_HEAD_SHA"; "FSASSAY_PACKAGE_SHA256" ]
        |> List.collect (fun key -> [ "-u"; key ])
    let argv = unset @ List.map (fun (key, value) -> $"{key}={value}") environment @ [ executable ] @ arguments
    let result = Processes.runControlled cwd "/usr/bin/env" argv 150000 CancellationToken.None
    File.WriteAllText(Path.Combine(stage, label + ".stdout.log"), result.Stdout)
    File.WriteAllText(Path.Combine(stage, label + ".stderr.log"), result.Stderr)
    let status, exitCode =
        match result.Termination with
        | Processes.Exited code -> "exited", Nullable code
        | Processes.TimedOut -> "timedOut", Nullable()
        | Processes.Cancelled -> "cancelled", Nullable()
    write (Path.Combine(stage, label + ".command.json")) {|
        executable = "/usr/bin/env"; arguments = argv; workingDirectory = cwd
        environment = Map.ofList environment; status = status; exitCode = exitCode
        stdoutTruncated = result.StdoutTruncated; stderrTruncated = result.StderrTruncated
    |}
    ensure (result.Termination = Processes.Exited 0) $"{label} failed with {result.Termination}. See the stage logs."
    result.Stdout.Trim()

let traced stage label cwd env traceOptions executable args =
    let path = Path.Combine(stage, label + ".trace")
    execute stage label cwd env "/usr/bin/strace"
        ([ "-ff"; "-qq"; "-s"; "512"; "-e"; "trace=" + traceOptions; "-o"; path; executable ] @ args)
    |> ignore
    Directory.EnumerateFiles(stage, label + ".trace.*")
    |> Seq.sort
    |> Seq.collect File.ReadLines
    |> Seq.toList

let ipPeers trace =
    let destination = Regex(@"inet_addr\(""([^""]+)""\)|inet_pton\(AF_INET6?, ""([^""]+)""")
    trace
    |> List.collect (fun (line: string) ->
        if Regex.IsMatch(line, @"^(connect|sendto|sendmsg|sendmmsg)\(") && line.Contains("AF_INET") then
            let matches = destination.Matches(line)
            ensure (matches.Count > 0) "An outbound socket address could not be decoded."
            matches
            |> Seq.map (fun m ->
                let text = if m.Groups.[1].Success then m.Groups.[1].Value else m.Groups.[2].Value
                let address = IPAddress.Parse text
                if address.IsIPv4MappedToIPv6 then address.MapToIPv4() else address)
            |> Seq.toList
        else [])
    |> List.distinct
    |> List.sortBy string

let install plan stage pin =
    match requireFreshEvidence stage with
    | Error failure -> Error failure
    | Ok () when Path.Exists stage -> reject "stage-already-exists" stage
    | Ok () ->
        bindArchive pin
        |> Result.map (fun bound ->
            Directory.CreateDirectory(stage) |> ignore
            use reservation = new FileStream(Path.Combine(stage, "reservation"), FileMode.CreateNew)
            let feed = Path.Combine(stage, "feed")
            for name in [ "feed"; "cli"; "cache"; "tmp" ] do
                Directory.CreateDirectory(Path.Combine(stage, name)) |> ignore
            let snapshot = Path.Combine(feed, $"{publicId}.{pin.version}.nupkg")
            File.WriteAllBytes(snapshot, bound.bytes)
            write (Path.Combine(stage, "archive-binding.json"))
                {| package = pin; snapshot = snapshot; expectedPayload = bound.members |}
            let config = Path.Combine(stage, "NuGet.Config")
            writeFeed config feed
            let tools = Path.Combine(stage, "tools")
            let trace = traced stage "install" stage (stageEnvironment plan stage feed) "%network,execve" plan.dotnet
                            [ "tool"; "install"; publicId; "--version"; pin.version; "--tool-path"; tools
                              "--configfile"; config; "--no-cache" ]
            ensure (ipPeers trace |> List.isEmpty) "The file-only install attempted IP communication."
            let store = Path.Combine(tools, ".store", storeId, pin.version, storeId, pin.version)
            let payload = Path.Combine(store, "tools", "net11.0", "any")
            { stage = stage; bound = bound; snapshot = snapshot; store = store; payload = payload })

let verify plan installed =
    let stage = installed.stage
    requireFreshEvidence stage
    |> Result.bind (fun () -> validateInstallation installed)
    |> Result.map (fun before ->
        let consumer = plan.consumer
        let pin = installed.bound.pin
        let app = Path.Combine(stage, "consumer")
        let baseEnv = stageEnvironment plan stage consumer.dependencies
        let runHere name args = execute stage name app baseEnv plan.dotnet args |> ignore
        execute stage "clone-consumer" stage baseEnv "/usr/bin/git"
            [ "clone"; "--local"; "--no-hardlinks"; "--quiet"; consumer.source; app ] |> ignore
        let git name args = execute stage name app baseEnv "/usr/bin/git" args
        let commit = git "consumer-commit" [ "rev-parse"; "HEAD" ]
        let tree = git "consumer-tree" [ "rev-parse"; "HEAD^{tree}" ]
        ensure ((commit, tree) = (consumer.commit, consumer.tree)) "The consumer revision does not match its pin."
        ensure (git "consumer-before" [ "status"; "--porcelain" ] = "") "The consumer checkout is dirty."
        let config = Path.Combine(stage, "Consumer.NuGet.Config")
        writeFeed config consumer.dependencies
        let restore = traced stage "consumer-restore" app baseEnv "%network,execve" plan.dotnet
                         [ "restore"; "Refresh.slnx"; "--locked-mode"; "--configfile"; config ]
        ensure (ipPeers restore |> List.isEmpty) "The file-only consumer restore attempted IP communication."
        runHere "consumer-build" [ "build"; "Refresh.slnx"; "--no-restore"; "-c"; "Release" ]
        let policy =
            match Authority.loadPolicy (Path.Combine(app, "fsassay-policy.lock.json")) with
            | Authority.PolicyLoaded (_, hash, _) -> hash
            | response -> failwithf "Expected the locked consumer policy, got %A." response
        let runner = Path.Combine(installed.payload, runnerName)
        let analyzer = Path.Combine(installed.payload, analyzerName)
        let env = ("FSASSAY_APPROVED_HEAD_SHA", commit) :: ("FSASSAY_PACKAGE_SHA256", pin.sha256) :: baseEnv
        let trace = traced stage "verify" app env "%network,execve,openat" plan.dotnet
                        [ "exec"; runner; "verify"; "--configuration"; "Release"; "--out-json"; receiptPath stage
                          "--out-sarif"; sarifPath stage; "--test-artifacts"; testPath stage; "Refresh.slnx" ]
        let opened (path: string) =
            let literal = JsonSerializer.Serialize(path)
            trace |> List.exists (fun line ->
                line.StartsWith("openat(", StringComparison.Ordinal) && line.Contains(literal) &&
                Regex.IsMatch(line, @"\)\s+=\s+\d+\s*$"))
        ensure (opened runner && opened analyzer) "The process trace did not open both identified product DLLs."
        let peers = ipPeers trace
        ensure (not peers.IsEmpty && List.forall IPAddress.IsLoopback peers) "Verification did not limit IP connections to loopback."
        ensure (validateInstallation installed = Ok before) "The installed archive or payload changed during verification."
        ensure (git "consumer-after" [ "status"; "--porcelain" ] = "") "Verification changed the consumer inputs."
        let context: Authority.ReceiptValidationContext = {
            expectedPolicySha256 = policy; expectedCommitSha = commit; expectedTreeSha = tree
            expectedApprovedHeadSha = Some commit; expectedSyntheticMergeSha = None
            expectedPackageSha256 = Some pin.sha256
        }
        let bytes = File.ReadAllBytes(receiptPath stage)
        let receipt =
            Authority.deserializeAndValidateReceiptForContext context bytes
            |> Result.defaultWith (String.concat " | " >> failwith)
        ensure (receipt.authoritative && receipt.outcome = "Pass" && receipt.candidate.kind = "package")
            "The independently pinned application verification did not return authoritative Pass."
        ensure (match receipt.tests with
                | [| test |] -> test.id = "refresh-application" && test.passed = 13 && test.failed = 0 && test.skipped = 0
                | _ -> false)
            "The rollback fixture did not run its 13 required tests."
        let sarif = File.ReadAllBytes(sarifPath stage)
        ensure (bytes = Output.canonicalJsonBytes receipt && sarif = Output.canonicalSarifBytes receipt)
            "Canonical receipt or SARIF readback differs."
        {| stage = Path.GetFileName stage; version = pin.version; archive = installed.snapshot
           archiveSha256 = pin.sha256; producerCommit = pin.sourceCommit; installedMembers = before
           executionDlls = [ runner; analyzer ]; consumerCommit = commit; consumerTree = tree
           policySha256 = policy; receiptPath = receiptPath stage; receiptSha256 = hashBytes bytes
           sarifSha256 = hashBytes sarif; outcome = receipt.outcome; authoritative = receipt.authoritative
           tests = receipt.tests; observedIpPeers = peers |> List.map string |})

let requiredTransition =
    function
    | Ok result -> result
    | Error failure -> failwith $"{failure.reason}: {failure.detail}"

let run plan output =
    let stage name = Path.Combine(output, name)
    let active = stage "active-installation.json"
    let promote name pin =
        let previous = if File.Exists active then identify active else "none"
        let installed = install plan (stage name) pin |> requiredTransition
        let evidence = verify plan installed |> requiredTransition
        write (Path.Combine(installed.stage, "verified-installation.json")) evidence
        let staged = stage "next-active-installation.json"
        write staged evidence
        File.Move(staged, active, true)
        write (Path.Combine(installed.stage, "activation.json"))
            {| previousActiveSha256 = previous; activeSha256 = identify active; verifiedReceiptSha256 = evidence.receiptSha256 |}
        installed, evidence

    let initial, forward = promote "forward-install" plan.forward
    let activeSha = identify active
    let rejection label expected (result: Result<'a, Rejection>) =
        match result with
        | Error failure when failure.reason = expected ->
            ensure (identify active = activeSha) "A rejected stage changed the active installation."
            ensure (not (Path.Exists(Path.Combine(stage label, "verify.command.json"))))
                "A rejected stage attempted to execute a verifier."
            ensure (not (Path.Exists(Path.Combine(stage label, "verified-installation.json"))))
                "A rejected stage published an installation receipt."
            let priorReceiptPresent = label = "stale-receipt"
            ensure (File.Exists(receiptPath (stage label)) = priorReceiptPresent &&
                    not (Path.Exists(sarifPath (stage label))) && not (Path.Exists(testPath (stage label))))
                "A rejected stage created new verification evidence."
            {| stage = label; reason = failure.reason; detail = failure.detail; activeSha256 = activeSha
               verifierLaunched = false; retainedPriorReceipt = priorReceiptPresent |}
        | Error failure -> failwith $"Expected rejection {expected}, observed {failure.reason}."
        | Ok _ -> failwith $"Negative control {label} unexpectedly succeeded."

    let malformed label expected pin =
        install plan (stage label) pin |> rejection label expected

    let altered = malformed "tampered-archive" "archive-sha256-mismatch" { plan.forward with archive = plan.tamperedArchive }
    let wrongVersion = malformed "wrong-package-version" "repository-package-identity-mismatch"
                            { plan.forward with version = plan.older.version }
    let wrongSource = malformed "wrong-package-source" "repository-package-identity-mismatch"
                           { plan.forward with sourceCommit = plan.older.sourceCommit }
    let missing = malformed "missing-rollback" "archive-missing" { plan.older with archive = stage "absent-rollback.nupkg" }

    let partial = install plan (stage "partial-installation") plan.older |> requiredTransition
    File.Delete(Path.Combine(partial.payload, "FsAssay.Runner.pdb"))
    let missingFile = verify plan partial |> rejection "partial-installation" "installed-payload-mismatch"
    let stale = install plan (stage "stale-installed-payload") plan.older |> requiredTransition
    File.Copy(Path.Combine(initial.payload, runnerName), Path.Combine(stale.payload, runnerName), true)
    let wrongDll = verify plan stale |> rejection "stale-installed-payload" "installed-payload-mismatch"
    let priorReceipt = stage "stale-receipt"
    Directory.CreateDirectory priorReceipt |> ignore
    File.Copy(forward.receiptPath, receiptPath priorReceipt)
    let oldEvidence = malformed "stale-receipt" "stale-stage-evidence" plan.forward
    ensure (identify (receiptPath priorReceipt) = forward.receiptSha256) "The prior receipt was modified."
    let controls = [ altered; wrongVersion; wrongSource; missing; missingFile; wrongDll; oldEvidence ]
    write (stage "negative-controls.json") controls

    let _, rollback = promote "rollback" plan.older
    let _, reinstall = promote "forward-reinstall" plan.forward
    ensure (forward.archiveSha256 = reinstall.archiveSha256 && forward.installedMembers = reinstall.installedMembers &&
            forward.receiptSha256 = reinstall.receiptSha256 && forward.sarifSha256 = reinstall.sarifSha256)
        "The forward reinstall does not reproduce the original package evidence."
    ensure (forward.installedMembers.[runnerName] <> rollback.installedMembers.[runnerName])
        "The rollback and forward runner binaries are indistinguishable."
    write (stage "summary.json") {| stages = [ forward; rollback; reinstall ]; controls = controls |}

match fsi.CommandLineArgs |> Array.skip 1 with
| [| manifest; directory |] ->
    ensure (OperatingSystem.IsLinux()) "This qualifier requires the Linux strace evidence adapter."
    let plan = JsonSerializer.Deserialize<Plan>(File.ReadAllBytes manifest)
    ensure (plan.older.version = "1.0.4-wp6b.1" && plan.forward.version = "1.0.4-wp6b.2" &&
            plan.older.sourceCommit <> plan.forward.sourceCommit)
        "Pin distinct older and forward source commits and the two rollback fixture versions."
    ensure (Path.IsPathFullyQualified plan.dotnet && File.Exists plan.dotnet &&
            Path.IsPathFullyQualified plan.consumer.dependencies && Directory.Exists plan.consumer.dependencies)
        "Supply the pinned dotnet executable and the local dependency feed."
    let output = Path.GetFullPath directory
    ensure (not (Path.Exists output)) "Rollback qualification requires a new output directory."
    Directory.CreateDirectory output |> ignore
    use reservation = new FileStream(Path.Combine(output, "reservation"), FileMode.CreateNew)
    write (Path.Combine(output, "plan.json")) plan
    run plan output
| _ -> failwith "Usage: dotnet fsi --exec eng/qualify-offline-rollback.fsx <fixture-plan.json> <new-output>"
