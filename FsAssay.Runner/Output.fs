namespace FsAssay.Runner

open System
open System.IO
open System.Text.Json
open FSharp.Analyzers.SDK
open FsAssay.Analyzers.Domain

module Output =
    /// Stage reports after checking their targets against declared inputs and required-test evidence.
    let publishWithTestEvidence (testEvidenceDirectory: string option) (protectedFiles: string list) (reports: (string * byte[]) list) =
        let comparison = if OperatingSystem.IsWindows() then StringComparison.OrdinalIgnoreCase else StringComparison.Ordinal
        let staged = ResizeArray<string * string>()
        let mutable committed: string list = []
        let overlapsTestEvidence path =
            testEvidenceDirectory
            |> Option.exists (fun directory ->
                let relative = Path.GetRelativePath(directory, path)
                relative <> ".." &&
                not (Path.IsPathRooted relative || relative.StartsWith(".." + string Path.DirectorySeparatorChar, StringComparison.Ordinal)))
        let rec rejectLinks path =
            if File.Exists path || Directory.Exists path then
                if File.GetAttributes(path).HasFlag FileAttributes.ReparsePoint then invalidOp ("symlinked report path: " + path)
            match Directory.GetParent path with
            | null -> ()
            | parent -> rejectLinks parent.FullName
        try
            try
                let normalized = reports |> List.map (fun (path, bytes) -> Path.GetFullPath path, bytes)
                for index, (path, _) in normalized |> List.indexed do
                    if normalized |> List.take index |> List.exists (fun (other, _) -> String.Equals(path, other, comparison)) then invalidOp "report targets must be distinct"
                    if protectedFiles |> List.exists (fun source -> String.Equals(Path.GetFullPath source, path, comparison)) then invalidOp "report target would overwrite a declared input"
                    if overlapsTestEvidence path then invalidOp "report target overlaps the required-test evidence directory"
                    rejectLinks path
                for path, bytes in normalized do
                    let directory = Path.GetDirectoryName path
                    Directory.CreateDirectory directory |> ignore
                    let temporary = Path.Combine(directory, "." + Path.GetFileName(path) + ".tmp-" + Guid.NewGuid().ToString("N"))
                    staged.Add(temporary, path)
                    File.WriteAllBytes(temporary, bytes)
                for temporary, path in staged do
                    File.Move(temporary, path, true)
                    committed <- path :: committed
                Ok ()
            with error ->
                for path in committed do
                    try File.Delete path with _ -> ()
                Error error.Message
        finally
            for temporary, _ in staged do
                try if File.Exists temporary then File.Delete temporary with _ -> ()

    let publish protectedFiles reports = publishWithTestEvidence None protectedFiles reports

    let private canonicalOptions () =
        JsonSerializerOptions(WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase)

    let canonicalJsonBytes (receipt: Authority.AuthorityReceipt) =
        match Authority.validateReceipt receipt with
        | error :: rest -> invalidOp (String.concat "; " (error :: rest))
        | [] ->
            let bytes =
                JsonSerializer.Serialize(receipt, canonicalOptions ()) + "\n"
                |> System.Text.Encoding.UTF8.GetBytes
            match Authority.deserializeAndValidateReceipt bytes with
            | Ok _ -> bytes
            | Error errors -> invalidOp (String.concat "; " errors)

    let private atomicWrite outPath (bytes: byte[]) =
        let fullPath = Path.GetFullPath(outPath)
        let directory = Path.GetDirectoryName(fullPath)
        Directory.CreateDirectory(directory) |> ignore
        let temporary = Path.Combine(directory, "." + Path.GetFileName(fullPath) + ".tmp-" + Guid.NewGuid().ToString("N"))
        try
            File.WriteAllBytes(temporary, bytes) // EXPECT: FSA2022 // EXPECT: FSA-C15
            File.Move(temporary, fullPath, true) // EXPECT: FSA2022
        finally
            if File.Exists(temporary) then File.Delete(temporary) // EXPECT: FSA2022

    let writeCanonicalJson (receipt: Authority.AuthorityReceipt) (outPath: string) =
        atomicWrite outPath (canonicalJsonBytes receipt)

    // Minimal SARIF generation using anonymous records
    let canonicalSarifBytes (receipt: Authority.AuthorityReceipt) =
        match Authority.validateReceipt receipt with
        | error :: rest -> invalidOp (String.concat "; " (error :: rest))
        | [] -> ()
        let sarifResults =
            receipt.findings
            |> Array.map (fun finding ->
                let location = finding.observation |> Option.map _.locationSource |> Option.defaultValue finding.path
                {|
                    ruleId = finding.ruleId
                    level = if finding.authorityClass = "blocking" then "error" else "note"
                    message = {| text = finding.message |}
                    partialFingerprints = {|
                        fsAssayFingerprint = finding.fingerprint
                        fsAssayObservation = finding.observation |> Option.map _.id
                    |}
                    properties = {| authorityClass = finding.authorityClass; observation = finding.observation |}
                    locations = [|
                        {|
                            physicalLocation = {|
                                artifactLocation = {| uri = location.Split('/') |> Array.map Uri.EscapeDataString |> String.concat "/" |}
                                region = {|
                                    startLine = max 1 finding.line
                                    startColumn = max 1 (finding.column + 1)
                                    endLine = finding.observation |> Option.map _.endLine
                                    endColumn = finding.observation |> Option.map (fun identity -> identity.endColumn + 1)
                                |}
                            |}
                        |}
                    |]
                |})

        let notifications =
            receipt.reasons
            |> Array.map (fun reason ->
                {|
                    descriptor = {| id = reason.code |}
                    level = if receipt.outcome = "ToolFailure" || receipt.outcome = "Fail" then "error" else "warning"
                    message = {| text = reason.detail |}
                |})

        let sarifObj = {|
            version = "2.1.0"
            ``$schema`` = "https://raw.githubusercontent.com/oasis-tcs/sarif-spec/master/Schemata/sarif-schema-2.1.0.json"
            runs = [|
                {|
                    tool = {|
                        driver = {|
                            name = "FsAssay"
                            informationUri = "https://github.com/CanonFlow-Assay/FSharpAssay"
                            version = ProductIdentity.Version
                        |}
                    |}
                    automationDetails = {| id = receipt.policy.sha256 |}
                    invocations = [|
                        {|
                            executionSuccessful = receipt.outcome <> "ToolFailure"
                            toolExecutionNotifications = notifications
                        |}
                    |]
                    properties = {|
                        evidenceSchemaVersion = receipt.schemaVersion
                        outcome = receipt.outcome
                        authoritative = receipt.authoritative
                        candidateKind = receipt.candidate.kind
                        candidateCommit = receipt.candidate.commitSha
                        candidateTree = receipt.candidate.treeSha
                        policySha256 = receipt.policy.sha256
                        reasons = receipt.reasons
                        counts = receipt.counts
                        findingCount = receipt.findings.Length
                        scopeSummary = receipt.scopeSummary
                    |}
                    results = sarifResults
                |}
            |]
        |}

        let options = canonicalOptions ()
        options.DefaultIgnoreCondition <- System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        JsonSerializer.Serialize(sarifObj, options) + "\n"
        |> System.Text.Encoding.UTF8.GetBytes

    let writeSarif (receipt: Authority.AuthorityReceipt) (outPath: string) =
        atomicWrite outPath (canonicalSarifBytes receipt)

    let writeRequestedEvidence receipt jsonPath sarifPath =
        let targets = [ jsonPath; sarifPath ] |> List.choose id
        try
            let jsonBytes = jsonPath |> Option.map (fun _ -> canonicalJsonBytes receipt)
            let sarifBytes = sarifPath |> Option.map (fun _ -> canonicalSarifBytes receipt)
            match jsonPath, jsonBytes with
            | Some path, Some bytes -> atomicWrite path bytes
            | _ -> ()
            match sarifPath, sarifBytes with
            | Some path, Some bytes -> atomicWrite path bytes
            | _ -> ()
            Ok ()
        with ex ->
            for target in targets do
                try
                    if File.Exists(target) then File.Delete(target) // EXPECT: FSA2022
                with _ -> ()
            Error ex.Message

    let writeToolchainRecord (outPath: string) =
        let record = {| // EXPECT: FSA-AI17
            os = Environment.OSVersion.ToString()
            dotnet = Environment.Version.ToString()
            fsc = typeof<FSharp.Compiler.CodeAnalysis.FSharpChecker>.Assembly.GetName().Version.ToString()
        |}
        let options = JsonSerializerOptions(WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase) // EXPECT: FSA-F04
        File.WriteAllText(outPath, JsonSerializer.Serialize(record, options)) // EXPECT: FSA2022 // EXPECT: FSA-C15

    let writeRateCard (results: (string * Violation list) list) (outPath: string) =
        let totalViolations = results |> List.sumBy (fun (_, msgs) -> msgs.Length)
        let totalFiles = results.Length
        let score = max 0 (100 - (totalViolations * 5)) // EXPECT: FSA-AI10
        let grade =
            if score >= 95 then "S" // EXPECT: FSA-AI10
            elif score >= 85 then "A" // EXPECT: FSA-AI10
            elif score >= 70 then "B" // EXPECT: FSA-AI10
            elif score >= 50 then "C" // EXPECT: FSA-AI10
            else "F"

        let breakdown =
            results
            |> List.map (fun (f, msgs) ->
                let fileHeader = sprintf "### 📄 `%s`\n" f
                let violationsList =
                    msgs
                    |> List.map (fun m -> sprintf "* **[%s]** (Line %d): %s" m.Code m.Range.StartLine m.Message)
                    |> String.concat "\n"
                fileHeader + violationsList)
            |> String.concat "\n\n"

        let md = 
            "# 🏆 FsAssay Functional Code Quality Rate Card\n\n" +
            "## Executive Summary\n" +
            sprintf "* **Score**: %d / 100\n" score +
            sprintf "* **Grade**: **[%s]**\n" grade +
            sprintf "* **Files Scanned**: %d\n" totalFiles +
            sprintf "* **Total Anti-Patterns Detected**: %d\n\n---\n\n" totalViolations +
            "## Violations Breakdown\n" + breakdown

        File.WriteAllText(outPath, md) // EXPECT: FSA2022 // EXPECT: FSA-C15

    let writeMaterialDashboard (results: (string * Violation list) list) (outPath: string) =
        let totalViolations = results |> List.sumBy (fun (_, msgs) -> msgs.Length)
        let totalFiles = results.Length
        let score = max 0 (100 - (totalViolations * 5)) // EXPECT: FSA-AI10
        let grade =
            if score >= 95 then "S" // EXPECT: FSA-AI10
            elif score >= 85 then "A" // EXPECT: FSA-AI10
            elif score >= 70 then "B" // EXPECT: FSA-AI10
            elif score >= 50 then "C" // EXPECT: FSA-AI10
            else "F"

        let fileSections =
            results
            |> List.map (fun (f, msgs) ->
                let vHtml = msgs |> List.map (fun m -> sprintf "<div class=\"violation\"><span class=\"code\">[%s]</span> (Line %d) %s</div>" m.Code m.Range.StartLine m.Message) |> String.concat ""
                
                // MAGIC: Parse CanonflowSource attributes
                let mutable legacyHtml = ""
                try // EXPECT: FSA-F04
                    let codeLines = File.ReadAllLines(f) // EXPECT: FSA2022
                    let regex = System.Text.RegularExpressions.Regex(@"\[<CanonflowSource\(""(.*?)"",\s*""(.*?)""\)>\]")
                    for line in codeLines do
                        let m = regex.Match(line)
                        if m.Success then
                            let sqlFile = m.Groups.[1].Value
                            let targetTable = m.Groups.[2].Value
                            // Resolve the path relative to the scanned project
                            let projDir = Path.GetDirectoryName(f) // EXPECT: FSA2022
                            let absoluteSqlFile = Path.GetFullPath(Path.Combine(projDir, "..", "..", "..", sqlFile)) // EXPECT: FSA2022
                            if File.Exists(absoluteSqlFile) then // EXPECT: FSA2022
                                let sqlLines = File.ReadAllLines(absoluteSqlFile) // EXPECT: FSA2022
                                // Super simple extraction: find CREATE TABLE targetTable and read until ';'
                                let mutable inTable = false
                                let mutable tableSql = []
                                for sLine in sqlLines do // EXPECT: FSA-F04
                                    if sLine.ToLower().Contains("create table " + targetTable) then inTable <- true // EXPECT: FSA-P04 // EXPECT: FSA-F04 // EXPECT: FSA-C10
                                    if inTable then tableSql <- tableSql @ [sLine] // EXPECT: FSA-P01 // EXPECT: FSA-F04 // EXPECT: FSA-C10
                                    if inTable && sLine.Contains(";") then inTable <- false // EXPECT: FSA-C10
                                
                                let formattedSql = String.concat "\n" tableSql
                                legacyHtml <- legacyHtml + sprintf """ // EXPECT: FSA-P04 // EXPECT: FSA-C10
                                    <div class="diff-container">
                                        <div class="diff-pane old-code">
                                            <h4>Legacy DB Noun (SQL)</h4>
                                            <pre><code>%s</code></pre>
                                        </div>
                                        <div class="diff-pane new-code">
                                            <h4>Uplifted Domain Verb (F#)</h4>
                                            <pre><code>%s</code></pre>
                                        </div>
                                    </div>
                                """ formattedSql line
                with e -> legacyHtml <- "<!-- Error parsing sources: " + e.Message + " -->" // EXPECT: FSA-C10

                sprintf "<h3>%s</h3>%s%s" f legacyHtml (if String.IsNullOrEmpty vHtml then "<p style='color: #03dac6;'>✓ Clean (Zero Violations)</p>" else vHtml))
            |> String.concat ""

        let html = 
            "<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"UTF-8\">\n<title>FsAssay Material 5 Dashboard</title>\n<style>\n" +
            "body { font-family: sans-serif; background-color: #121212; color: #e0e0e0; margin: 0; padding: 24px; }\n" +
            ".header { display: flex; justify-content: space-between; align-items: center; background: #1e1e1e; padding: 20px; border-radius: 12px; }\n" +
            ".badge { font-size: 36px; font-weight: bold; padding: 8px 24px; border-radius: 8px; background: #bb86fc; color: #000; }\n" +
            ".card { background: #1e1e1e; margin-top: 20px; padding: 20px; border-radius: 12px; }\n" +
            ".violation { border-left: 4px solid #cf6679; padding-left: 12px; margin: 12px 0; }\n" +
            ".code { font-family: monospace; color: #03dac6; }\n" +
            ".diff-container { display: flex; gap: 20px; margin-top: 20px; }\n" +
            ".diff-pane { flex: 1; background: #2d2d2d; padding: 15px; border-radius: 8px; border: 1px solid #444; }\n" +
            ".diff-pane h4 { margin-top: 0; color: #bb86fc; }\n" +
            ".old-code pre { color: #ff7b72; }\n" +
            ".new-code pre { color: #a5d6ff; }\n" +
            "</style>\n</head>\n<body>\n" +
            "<div class=\"header\">\n<div>\n<h1>FsAssay Quality Dashboard</h1>\n" +
            sprintf "<p>Score: <strong>%d / 100</strong> | Total Anti-Patterns: <strong>%d</strong></p>\n</div>\n" score totalViolations +
            sprintf "<div class=\"badge\">Grade [%s]</div>\n</div>\n" grade +
            "<div class=\"card\">\n" +
            sprintf "<h2>Scanned Files (%d)</h2>\n" totalFiles +
            fileSections + "\n</div>\n</body>\n</html>"

        File.WriteAllText(outPath, html) // EXPECT: FSA2022 // EXPECT: FSA-C15

    let writeSuppressionReport (files: string list) (outPath: string) =
        let suppressions =
            files
            |> List.collect (fun f ->
                let lines = File.ReadAllLines(f) // EXPECT: FSA2022
                lines 
                |> Array.mapi (fun i l -> (i + 1, l))
                |> Array.filter (fun (_, l) -> l.Contains("SuppressMessage") || l.Contains("Profile"))
                |> Array.map (fun (i, l) -> {| file = f; line = i; text = l.Trim() |})
                |> Array.toList
            )
        let options = JsonSerializerOptions(WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase) // EXPECT: FSA-F04
        File.WriteAllText(outPath, JsonSerializer.Serialize(suppressions, options)) // EXPECT: FSA2022 // EXPECT: FSA-C15
