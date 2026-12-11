#r "../FsAssay.Analyzers/bin/Release/net11.0/FsAssay.Analyzers.dll"
#r "../FsAssay.Runner/bin/Release/net11.0/FsAssay.Runner.dll"
open System
open System.IO
open System.Text.Json
open FsAssay.Runner
let args = fsi.CommandLineArgs |> Array.skip 1
if args.Length <> 2 then failwith "usage: dotnet fsi eng/qualify-refresh-security.fsx <request-directory> <fresh-output>"
let requests, output = Path.GetFullPath args.[0], Path.GetFullPath args.[1]
if Directory.Exists output || File.Exists output then failwith "output must be new"

let parseJson (bytes: byte array) =
    use document = JsonDocument.Parse bytes
    document.RootElement.Clone()

let readJson path = File.ReadAllBytes path |> parseJson
let text (value: JsonElement) (name: string) = value.GetProperty(name).GetString()
let evaluatorPath = Path.Combine(__SOURCE_DIRECTORY__, "securityassay-evaluator.lock.json")
let evaluatorHash = Assessment.fileHash evaluatorPath
let evaluator = readJson evaluatorPath
if text evaluator "schema" <> "fsassay-security-evaluator-lock/0.1" then failwith "unsupported evaluator pin"
let source = Processes.run __SOURCE_DIRECTORY__ "git" ["rev-parse"; "HEAD"] 30000
if source.TimedOut || source.ExitCode <> 0 then failwith "cannot bind the FSharpAssay source commit"

Directory.CreateDirectory output |> ignore
let controls = ResizeArray<obj>()
let save complete =
    let report =
        {| schema = "fsharp-security-qualification/0.1"
           complete = complete
           controls = controls
           source = source.Stdout.Trim()
           evaluator = evaluator
           evaluatorLockSha256 = evaluatorHash |}
    File.WriteAllBytes(Path.Combine(output, "qualification.json"), JsonSerializer.SerializeToUtf8Bytes(report, JsonSerializerOptions(WriteIndented = true)))

let requestPath name = Path.Combine(requests, name + ".request.json")
let readRequest name = JsonSerializer.Deserialize<SecurityEvidence.Request>((readJson (requestPath name)).GetRawText())
let receipt name = readJson (Path.Combine(output, name, "receipt.json"))

let checkRequest name historical =
    let request = readRequest name
    let core = Path.Combine(Path.GetDirectoryName(request.engine), "CanonFlow.Evidence.dll")
    if request.engineSha256 <> text evaluator "engineSha256" ||
       Assessment.fileHash core <> text evaluator "evidenceCoreSha256" ||
       Assessment.fileHash request.policy <> text evaluator "policySha256" ||
       Assessment.fileHash request.toolchain <> text evaluator "toolchainSha256" ||
       Assessment.fileHash request.catalog <> text evaluator "catalogSha256" then
        failwithf "%s did not select the pinned evaluator and scanner inputs" name
    if historical && request.asOf <> text evaluator "historicalAsOf" then
        failwithf "%s did not select the pinned historical evaluation instant" name

save false

let run name expected historical =
    checkRequest name historical
    let actual = SecurityEvidence.run (requestPath name) (Path.Combine(output, name))
    controls.Add(box {| name = name; expected = expected; actual = actual; passed = actual = expected |})
    save false
    if actual <> expected then failwithf "%s: expected %d, actual %d" name expected actual
    let native = receipt name
    if text native "evaluatorSha256" <> text evaluator "engineSha256" ||
       text native "evidenceCoreSha256" <> text evaluator "evidenceCoreSha256" then
        failwithf "%s receipt did not bind the selected evaluator binaries" name

for name, expected, historical in
    [ "clean", 0, true
      "secret", 1, true
      "vulnerable", 1, true
      "stale", 2, false
      "missing", 3, true
      "format2-clean", 0, true
      "format2", 1, true
      "format2-stale", 2, false ] do
    run name expected historical

let historical = receipt "format2"
let expectedLocks =
    [| "FsAssay.Analyzers/packages.lock.json"; "FsAssay.Runner/packages.lock.json" |]
    |> Array.map (fun path -> path, Assessment.fileHash (Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, "..", path))))
let observedLocks =
    historical.GetProperty("inputs").EnumerateArray()
    |> Seq.map (fun input -> text input "path", text input "sha256")
    |> Seq.toArray
let findings = historical.GetProperty("findings").EnumerateArray() |> Seq.toArray
let expectedSeverities = Map.ofList [ "High", 24; "Medium", 2 ]
let severityCounts = findings |> Array.countBy (fun finding -> text finding "severity") |> Map.ofArray
let findingPaths = findings |> Array.map (fun finding -> text finding "path") |> Set.ofArray
if observedLocks <> expectedLocks || text historical "verdict" <> "Fail" ||
   severityCounts <> expectedSeverities || findingPaths <> (expectedLocks |> Array.map fst |> Set.ofArray) then
    failwith "the original format-2 lock bytes or historical finding counts differ from the reviewed case"

let requireStale name =
    let native = receipt name
    let gaps = native.GetProperty("missingEvidence").EnumerateArray()
    if text native "verdict" <> "Inconclusive" || native.GetProperty("tools").GetArrayLength() <> 0 ||
       not (gaps |> Seq.exists (fun gap -> gap.GetString() = "Vulnerability database is future-dated or stale relative to the declared evaluation time.")) then
        failwithf "%s did not retain the stale database gap" name
    native

requireStale "stale" |> ignore
let stale = requireStale "format2-stale"
if text stale "inputSha256" <> text historical "inputSha256" then failwith "format-2 stale replay changed the declared lock bytes"
controls.Add(box {| name = "format2-identical-inputs-and-stale-gate"; passed = true; historicalSeverities = severityCounts |})

for name, expected in [ "clean", 0; "format2", 1 ] do
    let repeated = Path.Combine(output, name + "-repeat")
    if SecurityEvidence.run (requestPath name) repeated <> expected then failwithf "%s repeat changed outcome" name
    for file in ["receipt.json";"findings.sarif";"sbom.cdx.json";"vulnerability-input.cdx.json"] do
        if Assessment.fileHash(Path.Combine(output, name, file)) <> Assessment.fileHash(Path.Combine(repeated, file)) then
            failwithf "%s repeat changed %s" name file
    controls.Add(box {| name = name + "-deterministic-repeat"; passed = true |})

let request = readRequest "clean"
let tampered = Path.Combine(output,"tampered")
Directory.CreateDirectory tampered |> ignore
for file in ["receipt.json";"receipt.sha256";"sbom.cdx.json";"findings.sarif";"vulnerability-input.cdx.json"] do File.Copy(Path.Combine(output,"clean",file),Path.Combine(tampered,file))
File.AppendAllText(Path.Combine(tampered,"sbom.cdx.json")," ")
let inspection = Processes.run request.sourceRoot request.dotnet [request.engine;"advise";Path.Combine(tampered,"receipt.json");request.sourceRoot;request.manifest;request.policy;request.toolchain;request.catalog;request.asOf;"0"] 120000
File.WriteAllText(Path.Combine(output,"tampered-inspection.json"),inspection.Stdout)
if inspection.TimedOut || inspection.ExitCode <> 0 then failwith "tampered SBOM inspection did not execute"
let inspected = Text.Encoding.UTF8.GetBytes inspection.Stdout |> parseJson
if inspected.GetProperty("contextGaps").GetArrayLength() = 0 then failwith "tampered SBOM was accepted"
controls.Add(box {|name="changed-artifact-refused";passed=true|})
let changedRequest = {request with engineSha256=String.replicate 64 "0"}
let changedPath = Path.Combine(output,"changed-engine.request.json")
File.WriteAllBytes(changedPath,JsonSerializer.SerializeToUtf8Bytes changedRequest)
if SecurityEvidence.run changedPath (Path.Combine(output,"changed-engine")) <> 3 then failwith "wrong engine bytes were accepted"
controls.Add(box {|name="changed-producer-refused";passed=true|})
if Assessment.fileHash evaluatorPath <> evaluatorHash then failwith "evaluator pin changed during qualification"
save true
printfn "F# security integration: %d controls passed" controls.Count
