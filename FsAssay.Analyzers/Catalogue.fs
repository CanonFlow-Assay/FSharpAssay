namespace FsAssay.Analyzers

module Catalogue =
    open System
    open FSharp.Compiler.Symbols
    open FsAssay.Analyzers.Domain
    // A versioned catalogue to avoid heuristic guesses on unfamiliar libraries.
    // Architectural Rules are defined in Domain.fs
    // Instead of guessing if a method is effectful or mutable, we define known sources and sinks.
    
    let EffectfulMethods = 
        Set.ofList [
            "System.Console.WriteLine"
            "System.Console.Write"
            "System.Console.ReadLine"
            "System.IO.File.WriteAllText"
            "System.IO.File.ReadAllText"
            "System.IO.File.Delete"
            "Microsoft.EntityFrameworkCore.DbContext.SaveChanges"
            "Microsoft.EntityFrameworkCore.DbContext.SaveChangesAsync"
        ]

    let MutableCollections =
        Set.ofList [
            "System.Collections.Generic.Dictionary"
            "System.Collections.Generic.List"
            "System.Collections.Generic.HashSet"
            "System.Collections.Concurrent.ConcurrentDictionary"
        ]

    let isEffectful (fullName: string) =
        EffectfulMethods |> Set.contains fullName

    let private hasFrameworkIdentity (assembly: FSharpAssembly) =
        let token =
            match assembly.SimpleName with
            | "System.Runtime" | "System.IO" | "System.IO.FileSystem" | "System.Console" | "System.Net.Http"
            | "System.Collections" | "System.Collections.Concurrent" ->
                Some "b03f5f7f11d50a3a"
            | "netstandard" -> Some "cc7b13ffcd2ddd51"
            | "mscorlib" -> Some "b77a5c561934e089"
            | "System.Private.CoreLib" -> Some "7cec85d7bea7798e"
            | _ -> None
        token |> Option.exists (fun value ->
            assembly.QualifiedName.EndsWith(", PublicKeyToken=" + value, StringComparison.OrdinalIgnoreCase))

    let internal isTypedEffectful owner memberName (symbol: FSharpMemberOrFunctionOrValue) =
        isEffectful (owner + "." + memberName)
        && (if owner = "Microsoft.EntityFrameworkCore.DbContext" then
                symbol.Assembly.SimpleName = "Microsoft.EntityFrameworkCore"
            else hasFrameworkIdentity symbol.Assembly)

    let rec private typeEntity (ty: FSharpType) =
        if ty.IsAbbreviation then typeEntity ty.AbbreviatedType
        elif ty.HasTypeDefinition then Some ty.TypeDefinition
        else None

    let private isFileStreamReceiver (receiver: FSharpExpr) =
        typeEntity receiver.Type
        |> Option.exists (fun entity -> entity.TryFullName = Some "System.IO.FileStream" && hasFrameworkIdentity entity.Assembly)

    let internal isExternalIoCall owner memberName receiver (symbol: FSharpMemberOrFunctionOrValue) =
        let direct =
            match owner, memberName with
            | ("System.IO.File" | "System.IO.Directory"), _ -> true
            | ("System.IO.FileSystemInfo" | "System.IO.FileInfo" | "System.IO.DirectoryInfo"),
              ("get_Exists" | "Refresh" | "Delete") -> true
            | ("System.IO.FileStream" | "System.IO.Stream"),
              ("Read" | "ReadAsync" | "ReadByte" | "Write" | "WriteAsync" | "WriteByte"
              | "Flush" | "FlushAsync" | "Seek" | "SetLength" | "Lock" | "Unlock") ->
                owner = "System.IO.FileStream" || (receiver |> Option.exists isFileStreamReceiver)
            | "System.Net.Http.HttpClient",
              ("Send" | "SendAsync" | "GetAsync" | "GetStringAsync" | "GetByteArrayAsync" | "GetStreamAsync"
              | "PostAsync" | "PutAsync" | "PatchAsync" | "DeleteAsync") -> true
            | "System.Net.Http.HttpMessageInvoker", ("Send" | "SendAsync") -> true
            | _ -> false
        direct && hasFrameworkIdentity symbol.Assembly

    let internal isExternalIoConstruction owner (symbol: FSharpMemberOrFunctionOrValue) =
        let direct =
            match owner with
            | "System.IO.FileStream" -> true
            | "System.IO.StreamReader" | "System.IO.StreamWriter" ->
                symbol.CurriedParameterGroups
                |> Seq.tryHead
                |> Option.bind Seq.tryHead
                |> Option.bind (fun parameter -> typeEntity parameter.Type)
                |> Option.exists (fun entity -> entity.TryFullName = Some "System.String")
            | _ -> false
        direct && hasFrameworkIdentity symbol.Assembly

    let isMutableCollection (fullName: string) =
        MutableCollections |> Set.contains fullName

    let internal isFrameworkMutableCollection (entity: FSharpEntity) =
        entity.TryFullName
        |> Option.exists (fun name -> isMutableCollection (name.Split('`').[0]) && hasFrameworkIdentity entity.Assembly)

    let internal isMutableCollectionType ty =
        typeEntity ty |> Option.exists isFrameworkMutableCollection
