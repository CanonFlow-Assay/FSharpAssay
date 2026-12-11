namespace FsAssay.Runner

open System
open System.Collections.Generic
open System.IO
open System.Text.RegularExpressions
open System.Xml.Linq
open Ionide.ProjInfo
open FSharp.Compiler.CodeAnalysis

module ProjectSystem =

    let private legacySolutionProjectPaths (path: string) =
        let baseDirectory = Path.GetDirectoryName(Path.GetFullPath(path))
        let projectPattern = Regex("^\\s*Project\\(\"[^\"]+\"\\)\\s*=\\s*\"[^\"]+\",\\s*\"([^\"]+\\.fsproj)\"", RegexOptions.Compiled ||| RegexOptions.IgnoreCase)
        File.ReadLines(path)
        |> Seq.choose (fun line ->
            let matchResult = projectPattern.Match(line)
            if matchResult.Success then
                let projectPath = matchResult.Groups.[1].Value.Replace('\\', Path.DirectorySeparatorChar)
                let fullPath = Path.GetFullPath(Path.Combine(baseDirectory, projectPath))
                if File.Exists(fullPath) then Some fullPath else None
            else None)
        |> Seq.distinct
        |> Seq.sort
        |> Seq.toList

    let discoverProjectPaths (path: string) =
        if path.EndsWith(".fsproj") then
            [ Path.GetFullPath(path) ]
        elif path.EndsWith(".sln") && File.Exists(path) then
            legacySolutionProjectPaths path
        elif path.EndsWith(".slnx") && File.Exists(path) then
            let baseDirectory = Path.GetDirectoryName(Path.GetFullPath(path))
            XDocument.Load(path).Descendants(XName.Get("Project"))
            |> Seq.choose (fun element ->
                match element.Attribute(XName.Get("Path")) with
                | null -> None
                | attribute when attribute.Value.EndsWith(".fsproj") -> Some(Path.GetFullPath(Path.Combine(baseDirectory, attribute.Value)))
                | _ -> None)
            |> Seq.distinct
            |> Seq.sort
            |> Seq.toList
        elif Directory.Exists(path) then
            Directory.GetFiles(path, "*.fsproj", SearchOption.AllDirectories) // EXPECT: FSA2022
            |> Array.filter (fun project -> not (project.Contains("/obj/") || project.Contains("\\obj\\")))
            |> Array.map Path.GetFullPath
            |> Array.distinct
            |> Array.sort
            |> Array.toList
        else []

    let projectTargetFrameworks (projectPath: string) =
        try
            let document = XDocument.Load(projectPath)
            document.Descendants()
            |> Seq.filter (fun element -> element.Name.LocalName = "TargetFramework" || element.Name.LocalName = "TargetFrameworks")
            |> Seq.collect (fun element -> element.Value.Split(';'))
            |> Seq.map _.Trim()
            |> Seq.filter (System.String.IsNullOrWhiteSpace >> not)
            |> Seq.distinct
            |> Seq.sort
            |> Seq.toArray
        with _ -> [||]

    let projectClass (projectPath: string) =
        let name = Path.GetFileNameWithoutExtension(projectPath).ToLowerInvariant()
        if name.Contains("test") then "test"
        elif name.Contains("analyzer") then "analyzer"
        elif name.Contains("plugin") then "plugin"
        elif name.Contains("runner") then "cli"
        else "other"

    type LoadedProject = {
        Options: FSharpProjectOptions
        TargetFramework: string
        TargetFrameworks: string list
        PaketLinkedSources: Set<string>
        GeneratedSources: Set<string>
        NuGetPackageRoot: string option
    }

    let private frameworks (project: Types.ProjectOptions) =
        project.TargetFramework :: project.ProjectSdkInfo.TargetFrameworks
        |> List.filter (String.IsNullOrWhiteSpace >> not)
        |> List.distinct
        |> List.sort

    let private projectKey (project: Types.ProjectOptions) =
        Path.GetFullPath(project.ProjectFileName), project.TargetFramework

    let private referencePath (argument: string) =
        [ "-r:"; "--reference:" ]
        |> List.tryPick (fun prefix ->
            if argument.StartsWith(prefix, StringComparison.Ordinal) then
                Some (argument.Substring(prefix.Length).Trim('"'))
            else None)

    let private includeSdkCore (project: Types.ProjectOptions) =
        let property name =
            project.CustomProperties
            |> List.tryPick (fun property -> if property.Name = name then Some property.Value else None)
        let disablesImplicitPackage =
            property "DisableImplicitFSharpCoreReference"
            |> Option.exists (fun value -> String.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
        let referencesCore =
            project.OtherOptions
            |> List.choose referencePath
            |> List.exists (fun path -> Path.GetFileName(path).Equals("FSharp.Core.dll", StringComparison.OrdinalIgnoreCase))

        // The SDK's fsc uses its own FSharp.Core when the project omits a package reference.
        // FCS runs inside the verifier and needs that compiler's assembly path explicitly.
        match property "DotnetFscCompilerPath" with
        | Some compiler when disablesImplicitPackage && not referencesCore && not (List.contains "--compiling-fslib" project.OtherOptions) ->
            let compilerPath = compiler.Trim('"')
            if Path.IsPathFullyQualified compilerPath && Path.GetFileName(compilerPath) = "fsc.dll" && File.Exists compilerPath then
                let core = Path.Combine(Path.GetDirectoryName compilerPath, "FSharp.Core.dll")
                if File.Exists core then { project with OtherOptions = project.OtherOptions @ ["-r:" + core] }
                else project
            else project
        | _ -> project

    let private withFrameworks projects =
        let projects = projects |> List.map includeSdkCore
        let byPath = projects |> List.groupBy (projectKey >> fst) |> Map.ofList
        let mapped = Dictionary<string * string, FSharpProjectOptions>()

        let rec mapProject visiting project =
            let key = projectKey project
            match mapped.TryGetValue key with
            | true, options -> options
            | _ ->
                let options = FCS.mapToFSharpProjectOptions project []
                let directory = Path.GetDirectoryName options.ProjectFileName
                let references =
                    options.OtherOptions
                    |> Array.choose referencePath
                    |> Array.map (fun path -> Path.GetFullPath(path, directory))
                    |> Set.ofArray
                let next = Set.add key visiting
                let referencedProjects =
                    project.ReferencedProjects
                    |> List.choose (fun reference ->
                        let referencedPath = Path.GetFullPath(reference.ProjectFileName, directory)
                        let matches =
                            byPath |> Map.tryFind referencedPath |> Option.defaultValue []
                            |> List.choose (fun candidate ->
                                let outputs = candidate.TargetRefPath |> Option.toList
                                let outputs = outputs @ [candidate.TargetPath]
                                outputs
                                |> List.filter (String.IsNullOrWhiteSpace >> not)
                                |> List.map (fun path -> Path.GetFullPath(path, Path.GetDirectoryName referencedPath))
                                |> List.tryFind references.Contains
                                |> Option.map (fun output -> candidate, output))
                        let matchingTarget =
                            match matches with
                            | [single] -> Some single
                            | many -> many |> List.tryFind (fun (candidate, _) -> candidate.TargetFramework = reference.TargetFramework)
                        match matchingTarget with
                        | Some (candidate, output) when not (Set.contains (projectKey candidate) next) ->
                            Some (FSharpReferencedProject.FSharpReference(output, mapProject next candidate))
                        | _ -> None)
                    |> List.toArray
                let result = { options with ReferencedProjects = referencedProjects }
                mapped.Add(key, result)
                result

        projects |> List.map (fun project ->
            let directory = Path.GetDirectoryName(project.ProjectFileName)
            let compileMetadata =
                project.Items
                |> List.choose (function
                    | Types.ProjectItem.Compile (_, fullPath, Some metadata) ->
                        Some (Path.GetFullPath(fullPath, directory), metadata)
                    | Types.ProjectItem.Compile (_, _, None) -> None)
            let isTrue name metadata =
                Map.tryFind name metadata
                |> Option.exists (fun value -> String.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
            let pathsWhere predicate =
                compileMetadata |> List.choose (fun (path, metadata) -> if predicate metadata then Some path else None) |> Set.ofList
            let paketLinked =
                pathsWhere (fun metadata ->
                    isTrue "Paket" metadata &&
                    (Map.tryFind "Link" metadata |> Option.exists (String.IsNullOrWhiteSpace >> not)))
            let packageRoot =
                project.CustomProperties
                |> List.tryPick (fun property ->
                    if property.Name = "NuGetPackageRoot" && Path.IsPathFullyQualified(property.Value) then
                        Some (Path.GetFullPath property.Value)
                    else None)
            { Options = mapProject Set.empty project
              TargetFramework = project.TargetFramework
              TargetFrameworks = frameworks project
              PaketLinkedSources = paketLinked
              GeneratedSources = pathsWhere (isTrue "AutoGen")
              NuGetPackageRoot = packageRoot })

    let private loadWorkspace configuration load =
        let toolsPath = None |> Init.init (Directory.GetCurrentDirectory() |> DirectoryInfo) // EXPECT: FSA2022
        let properties = configuration |> Option.map (fun value -> "Configuration", value) |> Option.toList
        let compilerProperties = [ "DotnetFscCompilerPath"; "DisableImplicitFSharpCoreReference"; "NuGetPackageRoot" ]
        let initial = load (WorkspaceLoader.Create(toolsPath, properties)) compilerProperties |> Seq.toList
        let requested =
            initial
            |> List.collect (fun project -> frameworks project |> List.map (fun framework -> fst (projectKey project), framework))
            |> List.distinct
        let evaluated = initial |> List.map projectKey |> Set.ofList
        let additional =
            requested
            |> List.filter (evaluated.Contains >> not)
            |> List.groupBy snd
            |> List.collect (fun (framework, targets) ->
                let loader = WorkspaceLoader.Create(toolsPath, properties @ ["TargetFramework", framework])
                let expected = Set.ofList targets
                loader.LoadProjects(List.map fst targets, compilerProperties, BinaryLogGeneration.Off)
                |> Seq.filter (projectKey >> expected.Contains)
                |> Seq.toList)
        initial @ additional
        |> List.distinctBy projectKey
        |> List.sortBy projectKey
        |> withFrameworks

    let private loadProjectsWithFrameworks configuration paths =
        loadWorkspace configuration (fun (loader: IWorkspaceLoader) properties -> loader.LoadProjects(paths, properties, BinaryLogGeneration.Off))

    let loadProjects paths =
        loadProjectsWithFrameworks None paths |> List.map _.Options

    let private loadSolutionWithFrameworks configuration path =
        loadWorkspace configuration (fun (loader: IWorkspaceLoader) properties -> loader.LoadSln(path, properties, BinaryLogGeneration.Off))

    let loadSolution path =
        loadSolutionWithFrameworks None path |> List.map _.Options

    let getTargetProjectsForConfiguration configuration (path: string) =
        match path with
        | _ when path.EndsWith(".sln") -> discoverProjectPaths path |> loadProjectsWithFrameworks configuration
        | _ when path.EndsWith(".slnx") -> loadSolutionWithFrameworks configuration path
        | _ when path.EndsWith(".fsproj") -> loadProjectsWithFrameworks configuration [path]
        | _ when File.Exists(path) -> [] // EXPECT: FSA2022
        | _ -> 
            let projs = Directory.GetFiles(path, "*.fsproj", SearchOption.AllDirectories) // EXPECT: FSA2022
            if projs.Length = 0 then []
            else projs |> Array.toList |> loadProjectsWithFrameworks configuration

    let getTargetProjectsWithFrameworks path = getTargetProjectsForConfiguration None path

    let getTargetProjects path =
        getTargetProjectsWithFrameworks path |> List.map _.Options
