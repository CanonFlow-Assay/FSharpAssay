namespace FsAssay.Runner

open System
open System.ComponentModel
open System.Globalization
open System.IO
open System.Text.Json
open System.Threading

module GitHistory =
    let private writeTrace payload =
        eprintfn "FsAssay Git history: %s" (JsonSerializer.Serialize payload)

    let private executableGitCandidates invocationDirectory (path: string) =
        let executableName = if OperatingSystem.IsWindows() then "git.exe" else "git"
        let hostDirectory = Option.ofObj Environment.ProcessPath |> Option.map Path.GetDirectoryName
        let searchPath =
            Option.ofObj path
            |> Option.map (fun value -> value.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries) |> Array.toList)
            |> Option.defaultValue []
        let tryExecutable (directory: string) =
            try
                let candidate =
                    if Path.IsPathFullyQualified directory then Some (Path.Combine(directory, executableName))
                    else invocationDirectory |> Option.map (fun cwd -> Path.GetFullPath(Path.Combine(directory, executableName), cwd))
                candidate |> Option.filter (fun file ->
                    File.Exists file &&
                    (OperatingSystem.IsWindows() ||
                     (File.GetUnixFileMode file &&& (UnixFileMode.UserExecute ||| UnixFileMode.GroupExecute ||| UnixFileMode.OtherExecute)) <> enum 0))
            with
            | :? IOException
            | :? UnauthorizedAccessException
            | :? ArgumentException -> None
        Option.toList hostDirectory @ Option.toList invocationDirectory @ searchPath
        |> List.choose tryExecutable
        |> List.distinct

    let private traceQueryFailure file directory (error: exn) =
        let nativeErrorCode =
            match error with
            | :? Win32Exception as nativeError -> Nullable nativeError.NativeErrorCode
            | _ when ((error.HResult >>> 16) &&& 0xffff) = 0x8007 -> Nullable (error.HResult &&& 0xffff)
            | _ -> Nullable()
        let invocationDirectory =
            try Some (Directory.GetCurrentDirectory())
            with :? IOException -> None
        let path = Environment.GetEnvironmentVariable("PATH")
        let candidates = executableGitCandidates invocationDirectory path
        // This is a failure-time lookup snapshot. Process.Start can fail before searching PATH.
        writeTrace {|
            file = file
            error = error.Message
            exceptionType = error.GetType().FullName
            nativeErrorCode = nativeErrorCode
            executable = "git"
            resolvedExecutable = candidates |> List.tryHead |> Option.toObj
            workingDirectory = directory
            workingDirectoryExists = Directory.Exists directory
            invocationDirectory = Option.toObj invocationDirectory
            path = path
            executableGitCandidates = List.toArray candidates
        |}

    let private additionTime traceEnabled file =
        let path = Path.GetFullPath(file)
        let directory = Path.GetDirectoryName(path)
        let arguments =
            [ "--no-pager"; "--literal-pathspecs"; "log"; "--no-show-signature"; "--root"
              "--diff-filter=A"; "--format=%at"; "-1"; "--"; Path.GetFileName(path) ]

        let query =
            try Ok (Processes.run directory "git" arguments 5000)
            with
            | :? Win32Exception as error -> Error (error :> exn)
            | :? IOException as error -> Error (error :> exn)

        match query with
        | Ok result ->
            if traceEnabled then writeTrace {| file = path; result = result |}
            if result.ExitCode <> 0 || result.TimedOut then None
            else
                match Int64.TryParse(result.Stdout.Trim(), NumberStyles.None, CultureInfo.InvariantCulture) with
                | true, timestamp when timestamp > 0L -> Some timestamp
                | _ -> None
        | Error error ->
            if traceEnabled then traceQueryFailure path directory error
            None

    let additionTimesWithCancellation (cancellation: CancellationToken) files =
        let traceEnabled = Environment.GetEnvironmentVariable("FSASSAY_TRACE_GIT_HISTORY") = "1"
        files
        |> List.choose (fun file ->
            cancellation.ThrowIfCancellationRequested()
            additionTime traceEnabled file |> Option.map (fun timestamp -> file, timestamp))
        |> Map.ofList

    let additionTimes files = additionTimesWithCancellation CancellationToken.None files
