namespace FsAssay.Runner

open System
open System.Globalization
open System.IO
open System.Security.Cryptography
open System.Text
open System.Text.Json
open FsAssay.Analyzers.Domain

module Observations =
    [<Literal>]
    let SchemaVersion = "fsassay-observation/1.0.0"

    type Origin = FirstParty | PaketLinkedThirdParty | Generated | External | Unattributed

    let originName = function
        | FirstParty -> "first-party"
        | PaketLinkedThirdParty -> "paket-linked-third-party"
        | Generated -> "generated"
        | External -> "external"
        | Unattributed -> "unattributed"

    let isOriginName name =
        [FirstParty; PaketLinkedThirdParty; Generated; External; Unattributed]
        |> List.exists (fun origin -> originName origin = name)

    type Scope = ProjectTarget of project: string * targetFramework: string | Standalone | WorkspaceGraph

    type Context = {
        Scope: Scope
        Source: string
        LocationSource: string
        Origin: Origin
        EndLine: int
        EndColumn: int
    }

    type Identity = {
        schemaVersion: string
        id: string
        scope: string
        project: string
        targetFramework: string
        source: string
        locationSource: string
        origin: string
        endLine: int
        endColumn: int
        emission: int
    }

    type ScopeCount = {
        origin: string
        sources: int
        analyzed: int
        compilerIncomplete: int
        generatedExcluded: int
        policyExcluded: int
        observations: int
    }

    let private digest (value: string) =
        value |> Encoding.UTF8.GetBytes |> SHA256.HashData |> Convert.ToHexStringLower

    let relativePath root (path: string) =
        let fullPath = Path.GetFullPath(path, root)
        Path.GetRelativePath(root, fullPath).Replace('\\', '/')

    let isExternalPath (path: string) =
        Path.IsPathRooted path || path = ".." || path.StartsWith("../", StringComparison.Ordinal)

    let portablePath root path =
        let relative = relativePath root path
        if isExternalPath relative then
            let fullPath = Path.GetFullPath(path, root).Replace('\\', '/')
            $"external/{digest fullPath}/{Path.GetFileName(path)}"
        else relative

    let portableSourcePath root packageRoots path =
        if relativePath root path |> isExternalPath then
            packageRoots
            |> List.tryPick (fun packageRoot ->
                let packagePath = relativePath packageRoot path
                if isExternalPath packagePath then None else Some $"external/nuget/{packagePath}")
            |> Option.defaultWith (fun () -> portablePath root path)
        else portablePath root path

    let digestIdentity rule symbol line column fingerprint (identity: Identity) =
        let coordinate (value: int) = value.ToString(CultureInfo.InvariantCulture)
        [| identity.schemaVersion; identity.scope; identity.project; identity.targetFramework; identity.source
           identity.locationSource; identity.origin; rule; symbol; coordinate line; coordinate column
           coordinate identity.endLine; coordinate identity.endColumn; fingerprint; coordinate identity.emission |]
        |> JsonSerializer.Serialize
        |> digest

    let identity rule symbol line column fingerprint emission (context: Context) =
        let scope, project, targetFramework =
            match context.Scope with
            | ProjectTarget (project, framework) ->
                let target = if String.IsNullOrWhiteSpace framework then "unavailable" else framework
                "project-target", project, target
            | Standalone -> "standalone", "", ""
            | WorkspaceGraph -> "workspace-graph", "", ""
        let entry = {
            schemaVersion = SchemaVersion
            id = ""
            scope = scope
            project = project
            targetFramework = targetFramework
            source = context.Source
            locationSource = context.LocationSource
            origin = originName context.Origin
            endLine = context.EndLine
            endColumn = context.EndColumn
            emission = emission
        }
        { entry with id = digestIdentity rule symbol line column fingerprint entry }

    let summarize (sources: (string * string) seq) (observations: string seq) =
        let byDisposition = sources |> Seq.countBy id |> Map.ofSeq
        let byObservation = observations |> Seq.countBy id |> Map.ofSeq
        let origins = Seq.append (byDisposition.Keys |> Seq.map fst) byObservation.Keys |> Set.ofSeq
        origins |> Seq.map (fun origin ->
            let count disposition = Map.tryFind (origin, disposition) byDisposition |> Option.defaultValue 0
            let analyzed = count "analyzed"
            let incomplete = count "compiler-incomplete"
            let generated = count "generated-excluded"
            let excluded = count "policy-excluded"
            { origin = origin
              sources = analyzed + incomplete + generated + excluded
              analyzed = analyzed
              compilerIncomplete = incomplete
              generatedExcluded = generated
              policyExcluded = excluded
              observations = Map.tryFind origin byObservation |> Option.defaultValue 0 })
        |> Seq.toArray

    // Only a known built-in file evaluation can witness identical emissions as one occurrence.
    // Plugin and graph results can share coordinates without providing the source event identity.
    let retainFileEmissions includesPlugins (findings: Violation list) =
        if includesPlugins then findings else List.distinct findings
