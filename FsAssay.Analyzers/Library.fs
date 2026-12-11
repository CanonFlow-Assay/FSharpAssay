module FsAssay.Analyzers.Library

open FSharp.Analyzers.SDK
open FSharp.Compiler.CodeAnalysis
open FSharp.Compiler.Text
open FSharp.Compiler.Symbols
open System

open FsAssay.Analyzers.Domain
open FsAssay.Analyzers.Suppression
open FsAssay.Analyzers.AstUtils
open FsAssay.Analyzers.Visitor

[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-F04")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C01")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C03")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C06")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C08")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-S03")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C09")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C10")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-S05")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C14")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-1301")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-F04")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C01")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C03")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C06")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C08")>]

[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-S03")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C09")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C10")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-S05")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-C14")>]
[<System.Diagnostics.CodeAnalysis.SuppressMessage("FsAssay", "FSA-1301")>]
let private analyzeWithBoundary isPublicDeclaration (selectors: FsAssay.Analyzers.BoundaryPolicy.Selectors) projectIdentity (ctxParseTree: FSharp.Compiler.Syntax.ParsedInput option) (ctxTypedTree: FSharpImplementationFileContents option) (ctxFileName: string) (ctxSourceText: ISourceText) (ctxDiagnostics: FSharp.Compiler.Diagnostics.FSharpDiagnostic[]) (profile: Profile) =
    async {
        let diagFindings =
            ctxDiagnostics
            |> Seq.filter (fun d -> d.ErrorNumber = 25) // EXPECT: FSA-AI10
            |> Seq.choose (fun d -> mkLocated FSAC05 d.Range)
            |> Seq.toList // EXPECT: FSA-P03

        match ctxTypedTree with
        | Some tree ->
            let topLevelSups = [ "PROFILE:" + profile.ToString().ToLowerInvariant() ]
            
            let compExprRanges = AstContext.getCompExprRanges ctxSourceText ctxFileName

            let isAuthoredClassLocal (location: range) name =
                location.FileName = ctxFileName
                && (ctxParseTree |> Option.exists (AstContext.isClassLocalFunction location name))
            
            let isTestFile = profile = Profile.Test || topLevelSups |> List.contains "PROFILE:test" || ctxFileName.ToLowerInvariant().Contains("test")
            
            let (astFindings, finalHasProperty) =
                try
                    tree.Declarations
                    |> List.fold (fun (accF, accP) d ->
                        let boundary namespaceIdentity =
                            if selectors = FsAssay.Analyzers.BoundaryPolicy.empty then None
                            else
                                match FsAssay.Analyzers.BoundaryPolicy.classify selectors projectIdentity namespaceIdentity with
                                | FsAssay.Analyzers.BoundaryPolicy.Scope.Shell -> Some "shell"
                                | _ -> Some "core"
                        let (f, p) = analyzeDeclWithSource isAuthoredClassLocal isPublicDeclaration boundary d topLevelSups ctxSourceText compExprRanges isTestFile accP
                        (Set.union accF f, p)
                    ) (Set.empty, false)
                with _ when ctxDiagnostics |> Array.exists (fun diagnostic -> diagnostic.ErrorNumber = 25) ->
                    // FCS can expose an error-recovery typed tree for incomplete
                    // matches that throws during expression translation. The
                    // compiler diagnostic remains authoritative evidence.
                    Set.empty, false
            
            let additionalFindings = 
                if isTestFile && not finalHasProperty then
                    mkLocated FSATDD02 FSharp.Compiler.Text.Range.range0 |> Option.toList
                else []
            
            let allFindings = (astFindings |> Set.toList) @ diagFindings @ additionalFindings
            
            let! lintFindings =
                match ctxParseTree with
                | Some pt -> FsAssay.Analyzers.LintDelegation.lintAnalyzer pt ctxFileName ctxSourceText profile
                | None -> async.Return []
                
            return (allFindings @ lintFindings) |> List.choose (toViolation ctxSourceText)
        | None -> return diagFindings |> List.choose (toViolation ctxSourceText)
    }

let coreAnalyzerWithBoundary selectors projectIdentity parseTree typedTree fileName sourceText diagnostics profile =
    analyzeWithBoundary (fun _ -> false) selectors projectIdentity parseTree typedTree fileName sourceText diagnostics profile

let coreAnalyzer parseTree typedTree fileName sourceText diagnostics profile =
    coreAnalyzerWithBoundary FsAssay.Analyzers.BoundaryPolicy.empty "" parseTree typedTree fileName sourceText diagnostics profile

let coreAnalyzerWithCheckResults selectors projectIdentity parseTree typedTree fileName sourceText (checkResults: FSharpCheckFileResults option) profile =
    // Implementation symbols can report public accessibility for names hidden by an .fsi.
    let rec publicMembers (entity: FSharpEntity) =
        seq {
            if entity.Accessibility.IsPublic then
                yield! entity.MembersFunctionsAndValues |> Seq.filter (fun value -> value.Accessibility.IsPublic)
                yield! entity.NestedEntities |> Seq.collect publicMembers
        }

    let signatureMembers =
        lazy
            (checkResults
             |> Option.filter (fun results -> results.HasFullTypeCheckInfo)
             |> Option.toList
             |> Seq.collect (fun results -> results.PartialAssemblySignature.Entities)
             |> Seq.collect publicMembers
             |> Seq.toArray)

    let isPublicDeclaration (value: FSharpMemberOrFunctionOrValue) =
        signatureMembers.Value |> Array.exists (fun memberSymbol -> memberSymbol.IsEffectivelySameAs value)

    let diagnostics = checkResults |> Option.map (fun results -> results.Diagnostics) |> Option.defaultValue [||]
    analyzeWithBoundary isPublicDeclaration selectors projectIdentity parseTree typedTree fileName sourceText diagnostics profile

let private analyzeProjectWithHistory includeArchitecture readAdditions (files: (string * FSharpImplementationFileContents * ISourceText) list) =
    async {
        let trees = files |> List.map (fun (f, tree, _) -> (f, tree))
        let graph = FsAssay.Analyzers.Graph.buildGraph trees
        
        let architectureFindings =
            if includeArchitecture then
                FsAssay.Analyzers.Graph.detectCycles graph @ FsAssay.Analyzers.Graph.checkLayerViolations graph
            else []
        let ssrfFindings = FsAssay.Analyzers.Graph.checkSSRF graph
        let tddCandidates = FsAssay.Analyzers.Graph.tddCandidates graph
        let additions = readAdditions (FsAssay.Analyzers.Graph.tddHistoryFiles tddCandidates)
        let tddFindings = FsAssay.Analyzers.Graph.checkTDDWithHistory additions tddCandidates
        
        let fsprojFile = files |> List.tryPick (fun (f, _, _) -> // fsharp-assay-ignore FSA2022
            let dir = System.IO.Path.GetDirectoryName(f) // EXPECT: FSA2022
            let fsprojs = System.IO.Directory.GetFiles(dir, "*.fsproj") // EXPECT: FSA2022
            if fsprojs.Length > 0 then Some fsprojs.[0] else None
        )
        let nugetFindings = match fsprojFile with Some proj -> FsAssay.Analyzers.ProjectParser.parseProjectFile proj | None -> []
        
        let allFindings = architectureFindings @ ssrfFindings @ tddFindings
        
        // Since architectural violations don't have a specific file snippet easily, we just use a dummy source text or the first file's text
        let dummyText = match files with | (_, _, t) :: _ -> t | [] -> FSharp.Compiler.Text.SourceText.ofString ""
        return (allFindings |> List.choose (toViolation dummyText)) @ nugetFindings
    }

let projectAnalyzerWithHistory readAdditions files = analyzeProjectWithHistory true readAdditions files
let projectAuxiliaryAnalyzerWithHistory readAdditions files = analyzeProjectWithHistory false readAdditions files

let projectAnalyzer files = projectAnalyzerWithHistory (fun _ -> Map.empty) files

let toSDKMessage (v: Violation) : Message =
    {
        Type = v.Code
        Message = v.Message
        Code = v.Code
        Severity = 
            match v.Severity with
            | Critical | Major -> FSharp.Analyzers.SDK.Severity.Error
            | Minor -> FSharp.Analyzers.SDK.Severity.Warning
        Range = v.Range
        Fixes = v.Fixes
    }

[<CliAnalyzer "FSA_All">]
let antiPatternAnalyzer : Analyzer<CliContext> =
    fun ctx -> 
        async {
            let parseTree = Some ctx.ParseFileResults.ParseTree
            let! violations = coreAnalyzerWithCheckResults FsAssay.Analyzers.BoundaryPolicy.empty "" parseTree ctx.TypedTree ctx.FileName ctx.SourceText (Some ctx.CheckFileResults) Core
            return violations |> List.map toSDKMessage
        }

[<EditorAnalyzer "FSA_All_Editor">]
let antiPatternEditorAnalyzer : Analyzer<EditorContext> =
    fun ctx -> 
        async {
            let parseTree = Some ctx.ParseFileResults.ParseTree 
            let! violations = coreAnalyzerWithCheckResults FsAssay.Analyzers.BoundaryPolicy.empty "" parseTree ctx.TypedTree ctx.FileName ctx.SourceText ctx.CheckFileResults Core
            return violations |> List.map toSDKMessage
        }
