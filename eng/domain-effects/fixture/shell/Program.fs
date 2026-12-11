module EffectQualification.Behavior

open System
open System.IO
open System.Net
open System.Net.Http
open System.Threading.Tasks

type LocalTransport() =
    inherit HttpMessageHandler()

    override _.SendAsync(request, cancellation) =
        cancellation.ThrowIfCancellationRequested()
        let response = new HttpResponseMessage(HttpStatusCode.OK)
        response.Content <- new StringContent(request.Method.Method)
        Task.FromResult response

let equal name expected actual =
    if expected <> actual then
        failwithf "%s expected %A but observed %A" name expected actual

let await (work: Task<'value>) = work.GetAwaiter().GetResult()

[<EntryPoint>]
let main _ =
    let directory = Directory.CreateTempSubdirectory("fsassay-domain-")
    try
        let path = Path.Combine(directory.FullName, "data.txt")
        equal "file absent" false (Files.exists path)
        Files.write path "Alpha"
        equal "file exists" true (Files.exists path)
        equal "file read" "Alpha" (Files.read path)
        equal "file-stream read" 65 (Files.firstByte path)
        equal "shell namespace read" "Alpha" (Adapter.Storage.read path)
        equal "configured default read" "Alpha" (Ambient.read path)
        equal "core namespace read" "Alpha" (Promoted.Storage.read path)
        equal "explicit port, no graph inference" "Alpha" (Files.indirect path)
        equal "shell project directory check" true (Promoted.ShellOverride.probe directory.FullName)
        equal "directory create" true (Files.makeDirectory (Path.Combine(directory.FullName, "child")))
        equal "directory exists" true (Files.directoryExists (Path.Combine(directory.FullName, "child")))
        Files.writer path
        equal "path-backed text I/O" "written" (Files.reader path)
        Files.delete path
        equal "file removed" false (Files.exists path)

        equal "memory upcast" [|65uy|] (InMemory.transform ())
        equal "memory-backed text reader" "in memory" (InMemory.readMemory ())
        equal "path calculation" (Path.Combine(directory.FullName, "child")) (InMemory.pathOnly directory.FullName)
        equal "HttpClient name lookalike" 9 (Names.lookalike ())
        equal "framework File name lookalike" "7" (System.IO.DomainEffectImpostor.fakeFile ())
        equal "framework DbContext name lookalike" 11 (Microsoft.EntityFrameworkCore.DomainEffectImpostor.fakeContext ())

        let saved = Console.Out
        use capture = new StringWriter()
        try
            Console.SetOut capture
            Files.announce "core"
            Promoted.ShellOverride.announce "shell"
        finally Console.SetOut saved
        equal "console at both boundaries" ("core" + Environment.NewLine + "shell" + Environment.NewLine) (capture.ToString())

        use transport = new LocalTransport()
        use client = new HttpClient(transport, false)
        use invoker = new HttpMessageInvoker(transport, false)
        let uri = Uri "http://fixture.invalid/"
        use request = Http.makeRequest uri
        equal "header configuration" true (Http.withHeader request)
        use response = Http.send client request |> await
        equal "transport adapter" true (Http.status response)
        equal "typed HttpClient get" "GET" (Http.fetch client uri |> await)
        use posted = new StringContent("fixture")
        use postResponse = Http.post client uri posted |> await
        equal "typed HttpClient post" "POST" (postResponse.Content.ReadAsStringAsync() |> await)
        use otherRequest = Http.makeRequest uri
        use otherResponse = Http.invoke invoker otherRequest |> await
        equal "typed HttpMessageInvoker" "GET" (otherResponse.Content.ReadAsStringAsync() |> await)
        equal "client timeout accessor" client.Timeout (Http.timeout client)
        printfn "26 compiled domain-effect behavior controls passed."
        0
    finally
        Directory.Delete(directory.FullName, true)
