namespace FsAssay.Runner

open System
open System.Diagnostics
open System.IO
open System.Text
open System.Threading
open System.Threading.Tasks

/// Explicit effects with structured arguments, bounded execution and process-tree cleanup.
module Processes =
    type Result = { ExitCode: int; TimedOut: bool; Stdout: string; Stderr: string }
    let executablePath executable =
        if executable = "dotnet" && not (String.IsNullOrWhiteSpace Environment.ProcessPath) && Path.GetFileNameWithoutExtension(Environment.ProcessPath) = "dotnet" then Environment.ProcessPath
        else executable

    let private startInfo workingDirectory executable (arguments: string list) =
        let executable = executablePath executable
        let start = ProcessStartInfo(executable)
        start.WorkingDirectory <- workingDirectory
        start.UseShellExecute <- false
        start.RedirectStandardOutput <- true
        start.RedirectStandardError <- true
        arguments |> List.iter start.ArgumentList.Add
        // Ionide initializes in-process MSBuild variables. Let child CLI commands resolve
        // their own SDK from global.json instead of inheriting that loader state.
        for name in ["MSBUILD_EXE_PATH"; "MSBuildExtensionsPath"; "MSBuildSDKsPath"; "DOTNET_MSBUILD_SDK_RESOLVER_CLI_DIR"] do
            start.Environment.Remove name |> ignore
        if System.IO.Path.IsPathFullyQualified executable && System.IO.Path.GetFileNameWithoutExtension executable = "dotnet" then
            start.Environment.["DOTNET_HOST_PATH"] <- executable
            start.Environment.["DOTNET_ROOT"] <- System.IO.Path.GetDirectoryName executable
        start.Environment.["DOTNET_CLI_TELEMETRY_OPTOUT"] <- "1"
        start

    let run workingDirectory executable arguments (timeoutMilliseconds: int) =
        use child = Process.Start(startInfo workingDirectory executable arguments)
        let stdout = child.StandardOutput.ReadToEndAsync()
        let stderr = child.StandardError.ReadToEndAsync()
        let completed = child.WaitForExit timeoutMilliseconds
        if not completed then
            try child.Kill(true) with _ -> ()
            child.WaitForExit()
        Task.WaitAll [|stdout :> Task; stderr :> Task|]
        {ExitCode = child.ExitCode; TimedOut = not completed; Stdout = stdout.Result; Stderr = stderr.Result}


    type Termination = Exited of int | TimedOut | Cancelled

    type ControlledResult = {
        Termination: Termination
        Stdout: string
        Stderr: string
        StdoutTruncated: bool
        StderrTruncated: bool
    }

    let private capture (reader: StreamReader) (cancellation: CancellationToken) = task {
        let limit = 256 * 1024
        let buffer = Array.zeroCreate<char> 4096
        let text = StringBuilder()
        let mutable truncated = false
        let mutable reading = true
        try
            while reading do
                let! received = reader.ReadAsync(buffer.AsMemory(), cancellation)
                reading <- received > 0
                let retained = min received (limit - text.Length)
                if retained > 0 then text.Append(buffer, 0, retained) |> ignore
                truncated <- truncated || retained < received
        with :? OperationCanceledException when cancellation.IsCancellationRequested -> ()
        if truncated && text.Length > 0 && Char.IsHighSurrogate(text.[text.Length - 1]) then
            text.Length <- text.Length - 1
        return text.ToString(), truncated
    }

    let runControlled workingDirectory executable arguments (timeoutMilliseconds: int) (cancellation: CancellationToken) =
        if cancellation.IsCancellationRequested then
            { Termination = Cancelled; Stdout = ""; Stderr = ""; StdoutTruncated = false; StderrTruncated = false }
        else
            use deadline = CancellationTokenSource.CreateLinkedTokenSource cancellation
            deadline.CancelAfter timeoutMilliseconds
            use child = Process.Start(startInfo workingDirectory executable arguments)
            let stdout = capture child.StandardOutput deadline.Token
            let stderr = capture child.StandardError deadline.Token
            let streams = Task.WhenAll [|stdout; stderr|]
            let waitForExit () = child.WaitForExitAsync(deadline.Token).GetAwaiter().GetResult()
            try
                waitForExit ()
                streams.WaitAsync(deadline.Token).GetAwaiter().GetResult() |> ignore
            with :? OperationCanceledException when deadline.IsCancellationRequested ->
                if not child.HasExited then
                    try child.Kill(true)
                    with :? InvalidOperationException when child.HasExited -> ()
                if not (child.WaitForExit 5000) then invalidOp "test process did not stop after termination"
            let output = streams.WaitAsync(TimeSpan.FromSeconds 5.0).GetAwaiter().GetResult()
            let termination =
                if cancellation.IsCancellationRequested then Cancelled
                elif deadline.IsCancellationRequested then TimedOut
                else Exited child.ExitCode
            { Termination = termination
              Stdout = fst output.[0]
              Stderr = fst output.[1]
              StdoutTruncated = snd output.[0]
              StderrTruncated = snd output.[1] }
