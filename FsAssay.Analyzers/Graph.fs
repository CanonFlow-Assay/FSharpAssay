module FsAssay.Analyzers.Graph

open FSharp.Compiler.Symbols
open FSharp.Compiler.Text
open FsAssay.Analyzers.Domain
open FsAssay.Analyzers.Catalogue
open FsAssay.Analyzers.AstUtils

type Layer = // EXPECT: FSA-AI17 // EXPECT: FSA-AI11
    | Domain
    | Service
    | API
    | Infrastructure
    | ONDC
    | Unknown

let parseLayer (name: string) =
    let n = name.ToLowerInvariant()
    if n.Contains("domain") then Domain
    elif n.Contains("service") then Service
    elif n.Contains("api") || n.Contains("controller") then API
    elif n.Contains("infra") || n.Contains("data") || n.Contains("db") then Infrastructure
    elif n.Contains("ondc") then ONDC
    else Unknown

let layerValue l =
    match l with
    | Domain -> 1
    | Service -> 2
    | API -> 3 // EXPECT: FSA-AI10
    | ONDC -> 4 // EXPECT: FSA-AI10
    | Infrastructure -> 5 // EXPECT: FSA-AI10
    | Unknown -> 10

type ModuleNode = {
    Name: string
    File: string
    Layer: Layer
    Opens: string list
    References: string list
    MakesHttpCall: bool
    Location: Range
}

type ModuleGraph = {
    Nodes: Map<string, ModuleNode>
}

let tryGetFullName (e: FSharpEntity) =
    try Some e.FullName with | _ -> None

let private extractDependenciesWith identify (decl: FSharpImplementationFileDeclaration) =
    let reference entity =
        entity |> Option.bind identify |> Option.map Set.singleton |> Option.defaultValue Set.empty
    let declaringReference (symbol: FSharpMemberOrFunctionOrValue) =
        try reference symbol.DeclaringEntity with _ -> Set.empty
    let typeReference (ty: FSharpType) =
        try reference (Some ty.TypeDefinition) with _ -> Set.empty

    let rec visitExpr (expr: FSharpExpr) =
        let foldExprs exprs =
            exprs |> List.fold (fun (accD, accH) e -> 
                let d, h = visitExpr e
                (Set.union accD d, accH || h)
            ) (Set.empty, false)

        match expr with
        | FSharpExprPatterns.Call(obj, func, _, _, args) ->
            let d1 = declaringReference func
            let declName = try func.DeclaringEntity.Value.FullName with _ -> ""
            let logicalName = try func.LogicalName with _ -> ""
            let h1 =
                declName.StartsWith("System.Net")
                && (logicalName.Contains("Create")
                    || logicalName.Contains("GetResponse")
                    || logicalName.Contains("Send"))
            let oDeps, oHttp = match obj with Some o -> visitExpr o | None -> (Set.empty, false)
            let aDeps, aHttp = foldExprs args
            (Set.unionMany [d1; oDeps; aDeps], h1 || oHttp || aHttp)
            
        | FSharpExprPatterns.Value(v) ->
            let d = declaringReference v
            (d, false)
            
        | FSharpExprPatterns.Let((binding, valExpr, _), body) ->
            let d1, h1 = visitExpr valExpr
            let d2, h2 = visitExpr body
            (Set.union d1 d2, h1 || h2)
            
        | FSharpExprPatterns.Application(func, _, args) ->
            let d1, h1 = visitExpr func
            let aDeps, aHttp = foldExprs args
            (Set.union d1 aDeps, h1 || aHttp)
            
        | FSharpExprPatterns.IfThenElse(cond, ifTrue, ifFalse) ->
            let d1, h1 = visitExpr cond
            let d2, h2 = visitExpr ifTrue
            let d3, h3 = visitExpr ifFalse
            (Set.unionMany [d1; d2; d3], h1 || h2 || h3)
            
        | FSharpExprPatterns.TupleGet(_, _, tupleExpr) ->
            visitExpr tupleExpr
            
        | FSharpExprPatterns.DecisionTree(cond, targets) ->
            let d1, h1 = visitExpr cond
            let tDeps, tHttp = targets |> List.map snd |> foldExprs
            (Set.union d1 tDeps, h1 || tHttp)
            
        | FSharpExprPatterns.DecisionTreeSuccess(_, args) ->
            foldExprs args
            
        | FSharpExprPatterns.Sequential(e1, e2) ->
            let d1, h1 = visitExpr e1
            let d2, h2 = visitExpr e2
            (Set.union d1 d2, h1 || h2)
            
        | FSharpExprPatterns.Lambda(v, body) ->
            visitExpr body
            
        | FSharpExprPatterns.LetRec(bindings, body) ->
            let bDeps, bHttp = bindings |> List.map (fun (_, e, _) -> e) |> foldExprs
            let d, h = visitExpr body
            (Set.union bDeps d, bHttp || h)
            
        | FSharpExprPatterns.NewObject(ci, _, args) ->
            let d1 = declaringReference ci
            let aDeps, aHttp = foldExprs args
            (Set.union d1 aDeps, aHttp)
            
        | FSharpExprPatterns.NewRecord(ty, args) ->
            let d1 = typeReference ty
            let aDeps, aHttp = foldExprs args
            (Set.union d1 aDeps, aHttp)
            
        | FSharpExprPatterns.NewTuple(_, args) ->
            foldExprs args
            
        | FSharpExprPatterns.NewUnionCase(ty, uc, args) ->
            let d1 = typeReference ty
            let aDeps, aHttp = foldExprs args
            (Set.union d1 aDeps, aHttp)
            
        | FSharpExprPatterns.ObjectExpr(ty, baseCall, overrides, interfaceImpls) ->
            let d1 = typeReference ty
            let bd, bh = visitExpr baseCall
            let od, oh = overrides |> List.map (fun m -> m.Body) |> foldExprs
            let id, ih = interfaceImpls |> List.collect (fun (_, impls) -> impls |> List.map (fun m -> m.Body)) |> foldExprs
            (Set.unionMany [d1; bd; od; id], bh || oh || ih)
            
        | FSharpExprPatterns.TryFinally(e1, e2, _, _) ->
            let d1, h1 = visitExpr e1
            let d2, h2 = visitExpr e2
            (Set.union d1 d2, h1 || h2)
            
        | FSharpExprPatterns.TryWith(e1, _, e2, _, e3, _, _) -> 
            let d1, h1 = visitExpr e1
            let d2, h2 = visitExpr e2
            let d3, h3 = visitExpr e3
            (Set.unionMany [d1; d2; d3], h1 || h2 || h3)
            
        | FSharpExprPatterns.WhileLoop(cond, body, _) ->
            let d1, h1 = visitExpr cond
            let d2, h2 = visitExpr body
            (Set.union d1 d2, h1 || h2)

        | FSharpExprPatterns.Coerce(_, expression)
        | FSharpExprPatterns.AddressOf(expression)
        | FSharpExprPatterns.TypeTest(_, expression)
        | FSharpExprPatterns.UnionCaseTest(expression, _, _)
        | FSharpExprPatterns.UnionCaseGet(expression, _, _, _)
        | FSharpExprPatterns.UnionCaseTag(expression, _) ->
            visitExpr expression
            
        | FSharpExprPatterns.FSharpFieldGet(objOpt, ty, _) ->
            let d1 = typeReference ty
            let od, oh = match objOpt with Some o -> visitExpr o | None -> (Set.empty, false)
            (Set.union d1 od, oh)
            
        | FSharpExprPatterns.FSharpFieldSet(objOpt, ty, _, arg) ->
            let d1 = typeReference ty
            let od, oh = match objOpt with Some o -> visitExpr o | None -> (Set.empty, false)
            let ad, ah = visitExpr arg
            (Set.unionMany [d1; od; ad], oh || ah)
            
        | _ -> (Set.empty, false)

    let rec visit (d: FSharpImplementationFileDeclaration) =
        match d with
        | FSharpImplementationFileDeclaration.Entity(e, decls) ->
            decls |> List.fold (fun (accD, accH) child -> 
                let d, h = visit child
                (Set.union accD d, accH || h)
            ) (Set.empty, false)
            
        | FSharpImplementationFileDeclaration.MemberOrFunctionOrValue(v, args, body) ->
            let rec checkHttp (e: FSharpExpr) =
                match e with
                | FSharpExprPatterns.Call(objOpt, func, _, _, exprArgs) ->
                    let decl = try func.DeclaringEntity.Value.FullName with _ -> ""
                    let name = try func.LogicalName with _ -> ""
                    let h1 = decl.StartsWith("System.Net") || name.Contains("HttpClient") || name.Contains("WebRequest")
                    let oh = match objOpt with Some o -> checkHttp o | None -> false
                    let ah = exprArgs |> List.exists checkHttp
                    h1 || oh || ah
                | FSharpExprPatterns.Let((b, vExpr, _), bExpr) ->
                    checkHttp vExpr || checkHttp bExpr
                | FSharpExprPatterns.Sequential(e1, e2) ->
                    checkHttp e1 || checkHttp e2
                | FSharpExprPatterns.Application(f, _, a) ->
                    checkHttp f || a |> List.exists checkHttp
                | FSharpExprPatterns.IfThenElse(c, t, f) ->
                    checkHttp c || checkHttp t || checkHttp f
                | FSharpExprPatterns.NewObject(ci, _, exprArgs) ->
                    let decl = try ci.DeclaringEntity.Value.FullName with _ -> ""
                    let logical = try ci.DeclaringEntity.Value.LogicalName with _ -> ""
                    let h1 = decl.StartsWith("System.Net") || logical.Contains("HttpClient") || logical.Contains("WebRequest")
                    let ah = exprArgs |> List.exists checkHttp
                    h1 || ah
                | FSharpExprPatterns.Coerce(_, expression)
                | FSharpExprPatterns.AddressOf(expression)
                | FSharpExprPatterns.TypeTest(_, expression)
                | FSharpExprPatterns.UnionCaseTest(expression, _, _)
                | FSharpExprPatterns.UnionCaseGet(expression, _, _, _)
                | FSharpExprPatterns.UnionCaseTag(expression, _) ->
                    checkHttp expression
                | _ -> false
                
            let isHttp1 = checkHttp body
            let deps, isHttp2 = visitExpr body
            (deps, isHttp1 || isHttp2)
            
        | FSharpImplementationFileDeclaration.InitAction(expr) ->
            visitExpr expr
            
    visit decl

let extractDependencies decl = extractDependenciesWith tryGetFullName decl

let buildGraph (files: (string * FSharpImplementationFileContents) list) : ModuleGraph =
    let allInternalModules = 
        files |> List.fold (fun acc (_, tree) ->
            let rec registerEntities decls s =
                decls |> List.fold (fun (accS: Set<string>) d ->
                    match d with
                    | FSharpImplementationFileDeclaration.Entity(e, childDecls) ->
                        let s1 = match tryGetFullName e with Some name -> accS.Add(name) | None -> accS
                        registerEntities childDecls s1
                    | _ -> accS
                ) s
            registerEntities tree.Declarations acc
        ) Set.empty

    let nodes = 
        files |> List.fold (fun accMap (file, tree) ->
            let rec traverseEntities decls map =
                decls |> List.fold (fun accM d ->
                    match d with
                    | FSharpImplementationFileDeclaration.Entity(e, childDecls) ->
                        match tryGetFullName e with
                        | Some name ->
                            let deps, makesHttp = extractDependencies d
                            let internalDeps = 
                                deps 
                                |> Set.filter (fun dep -> allInternalModules.Contains(dep) && not (dep.StartsWith(name)))
                            
                            let node = {
                                Name = name
                                File = file
                                Layer = parseLayer name
                                Opens = []
                                References = Set.toList internalDeps
                                MakesHttpCall = makesHttp
                                Location = e.DeclarationLocation
                            }
                            traverseEntities childDecls (accM |> Map.add name node)
                        | None -> traverseEntities childDecls accM
                    | _ -> accM
                ) map
            traverseEntities tree.Declarations accMap
        ) Map.empty
        
    { Nodes = nodes }

let checkSSRF (graph: ModuleGraph) : Located<Rule> list =
    graph.Nodes 
    |> Map.toList 
    |> List.choose (fun (_, node) -> 
        if node.Layer = API && node.MakesHttpCall then mkLocated FSASEC13 node.Location else None
    )

type TddCandidate =
    { Implementation: ModuleNode
      Test: ModuleNode option }

let tddCandidates (graph: ModuleGraph) =
    graph.Nodes 
    |> Map.toList 
    |> List.choose (fun (_, node) ->
        if node.Layer <> Domain then None
        else
            let test =
                graph.Nodes
                |> Map.tryPick (fun name candidate ->
                    if name.Contains(node.Name) && (name.Contains("Test") || name.Contains("Spec")) then Some candidate
                    else None)
            Some { Implementation = node; Test = test })

let tddHistoryFiles candidates =
    candidates
    |> List.collect (fun candidate ->
        match candidate.Test with
        | Some test when test.File <> candidate.Implementation.File -> [ candidate.Implementation.File; test.File ]
        | _ -> [])
    |> List.distinct

let checkTDDWithHistory (additions: Map<string, int64>) candidates : Located<Rule> list =
    candidates
    |> List.choose (fun candidate ->
        let implementation = candidate.Implementation
        match candidate.Test with
        | None -> mkLocated FSATDD01 implementation.Location
        | Some test ->
            match Map.tryFind implementation.File additions, Map.tryFind test.File additions with
            | Some implementedAt, Some testedAt when implementedAt > 0L && implementedAt < testedAt ->
                mkLocated FSATDD04 implementation.Location
            | _ -> None)

let checkTDD graph = checkTDDWithHistory Map.empty (tddCandidates graph)

let private cyclicNodes (edges: Map<'node, Set<'node>>) =
    let successors node =
        edges |> Map.tryFind node |> Option.map Set.toList |> Option.defaultValue []
    let returnsTo start =
        let rec search visited pending =
            match pending with
            | [] -> false
            | node :: _ when node = start -> true
            | node :: rest when Set.contains node visited -> search visited rest
            | node :: rest -> search (Set.add node visited) (successors node @ rest)
        search Set.empty (successors start)
    edges.Keys |> Seq.filter returnsTo

let detectCycles (graph: ModuleGraph) =
    graph.Nodes
    |> Map.map (fun _ node -> Set.ofList node.References)
    |> cyclicNodes
    |> Seq.choose (fun name -> mkLocated FSA2017 graph.Nodes.[name].Location)
    |> Seq.toList

let calculateDepth (graph: ModuleGraph) =
    [] // Implementation for depth check FSA2016

let checkLayerViolations (graph: ModuleGraph) =
    graph.Nodes.Values 
    |> Seq.fold (fun acc node ->
        let findingsForNode = 
            node.References |> List.choose (fun depName ->
                match graph.Nodes.TryFind(depName) with
                | Some depNode ->
                    let sourceLayer = layerValue node.Layer
                    let targetLayer = layerValue depNode.Layer
                    
                    let f1 = if node.Layer = Domain && depNode.Layer = Infrastructure then mkLocated FSAARCH01 node.Location else None
                    let f2 = if sourceLayer < targetLayer && sourceLayer < 10 && targetLayer < 10 then mkLocated FSAARCH02 node.Location else None
                    
                    match f1, f2 with
                    | Some v1, Some v2 -> Some [v1; v2]
                    | Some v1, None -> Some [v1]
                    | None, Some v2 -> Some [v2]
                    | None, None -> None
                | None -> None
            ) |> List.concat
        acc @ findingsForNode
    ) []

type ProjectTarget = {
    Project: string
    TargetFramework: string
}

type EvaluatedSource = {
    Target: ProjectTarget option
    ReferenceTargets: Map<string, ProjectTarget>
    File: string
    Contents: FSharpImplementationFileContents
    SourceText: ISourceText
}

type private EvaluatedModule = {
    Source: EvaluatedSource
    Location: Range
    Layer: Layer
    References: Set<ProjectTarget * string>
}

let private architectureLayer (name: string) =
    name.Split([| '.'; '+' |])
    |> Array.tryPick (fun segment ->
        match segment.ToLowerInvariant() with
        | "domain" -> Some Domain
        | "service" -> Some Service
        | "infra" | "infrastructure" | "data" | "db" -> Some Infrastructure
        | "api" | "controller" -> Some API
        | "ondc" -> Some ONDC
        | _ -> None)
    |> Option.defaultValue Unknown

let private architectureRank = function
    | Domain -> 1
    | Service -> 2
    | Infrastructure -> 3
    | API -> 4
    | ONDC -> 5
    | Unknown -> 0

let private evaluatedModules (source: EvaluatedSource) target =
    let rec declarations decl =
        seq {
            match decl with
            | FSharpImplementationFileDeclaration.Entity(entity, children) ->
                if entity.IsFSharpModule then
                    match tryGetFullName entity with
                    | Some name ->
                        let localAssembly = entity.Assembly.SimpleName
                        let identify (referenced: FSharpEntity) =
                            if referenced.IsFSharpModule then
                                let referencedTarget =
                                    match referenced.Assembly.FileName with
                                    | Some output -> Map.tryFind output source.ReferenceTargets
                                    | None when referenced.Assembly.SimpleName = localAssembly -> Some target
                                    | None -> None
                                Option.map2 (fun scope identity -> scope, identity) referencedTarget (tryGetFullName referenced)
                            else None
                        let key = target, name
                        let references =
                            children
                            |> Seq.collect (function
                                | FSharpImplementationFileDeclaration.Entity _ -> Set.empty
                                | child -> extractDependenciesWith identify child |> fst)
                            |> Set.ofSeq
                            |> Set.remove key
                        yield key, {
                            Source = source
                            Location = entity.DeclarationLocation
                            Layer = architectureLayer name
                            References = references
                        }
                    | None -> ()
                yield! children |> Seq.collect declarations
            | _ -> ()
        }
    source.Contents.Declarations |> Seq.collect declarations

let analyzeArchitecture sources =
    let modules =
        sources
        |> Seq.distinctBy (fun source -> source.Target, source.File)
        |> Seq.collect (fun source -> source.Target |> Option.toList |> Seq.collect (evaluatedModules source))
        |> Map.ofSeq
    let edges = modules |> Map.map (fun _ node -> node.References |> Set.filter modules.ContainsKey)
    let cyclic = edges |> cyclicNodes |> Set.ofSeq
    [
        for KeyValue((target, _) as key, node) in modules do
            let rules = [
                if cyclic.Contains key then yield FSA2017
                for dependency in edges.[key] do
                    let destination = modules.[dependency].Layer
                    if node.Layer = Domain && destination = Infrastructure then yield FSAARCH01
                    if node.Layer <> Unknown && destination <> Unknown
                       && architectureRank node.Layer < architectureRank destination then
                        yield FSAARCH02
            ]
            for rule in rules do
                match mkLocated rule node.Location |> Option.bind (toViolation node.Source.SourceText) with
                | Some violation -> yield target, node.Source.File, violation
                | None -> ()
    ]
