open System
open System.Collections.Concurrent
open System.Collections.Generic
open MutableQualification.Core

let verify description valid =
    if not valid then failwith description
    description

[<EntryPoint>]
let main _ =
    let values = ResizeArray<int>()
    let container = Exposure.Container(values)
    let view = Exposure.readOnly values
    let reference = ConcurrentDictionary<string, int>()
    let alias = Exposure.exposeArgument values
    alias.Add(4)
    let set = HashSet<int>()
    (Signature.exported set).Add(9) |> ignore
    let independent = Exposure.newItems ()
    independent.Add(7)
    let controls =
        [ verify "dictionary local empty input" (Construction.localDictionary [] = 0)
          verify "dictionary local duplicate key" (Construction.localDictionary ["a", 1; "a", 2; "b", 3] = 2)
          verify "distinct local duplicate values" (Construction.localDistinct [1; 2; 2] = 2)
          verify "distinct local empty input" (Construction.localDistinct [] = 0)
          verify "snapshot is fresh on each call" (Construction.localSnapshot 4 = [| 4 |] && Construction.localSnapshot 3 = [| 3 |])
          verify "concurrent dictionary local insert" (Construction.localConcurrent "key" = 1)
          verify "immutable list construction" (Construction.immutable () = [1; 2])
          verify "array expression" (Construction.array () = [| 1; 2 |])
          verify "unsupported collection" (Construction.sorted () = 0)
          verify "caller observes alias mutation" (Object.ReferenceEquals(values, alias) && values.[0] = 4)
          verify "receiving only reads count" (Exposure.receivingOnly values = 1)
          verify "public property returns original collection" (Object.ReferenceEquals(values, container.Items))
          verify "public method returns original collection" (Object.ReferenceEquals(values, container.Borrow()))
          verify "static method returns original collection" (Object.ReferenceEquals(reference, Exposure.Container.Pass reference))
          verify "public value has stable reference" (Object.ReferenceEquals(Exposure.exposedValue, Exposure.exposedValue))
          verify "fresh result owns separate collection" (values.Count = 1 && independent.[0] = 7)
          verify "read-only view observes underlying mutation" (view.[0] = 4 && Object.ReferenceEquals(values, view))
          verify "boxed view still aliases the collection" (Object.ReferenceEquals(values, Exposure.erased values))
          verify "wrapped collection aliases original" (Exposure.nested values |> Option.exists (fun item -> Object.ReferenceEquals(values, item)))
          verify "closure returns original collection" (Object.ReferenceEquals(values, Exposure.callback values ()))
          verify "different API result wraps original" (Object.ReferenceEquals(values, (Exposure.record values).Items))
          verify "interface result still aliases original" (Object.ReferenceEquals(values, Exposure.asInterface values))
          verify "signature export aliases original" (set.Contains(9) && Object.ReferenceEquals(set, Signature.exported set))
          verify "read-only signature view observes mutation" ((Signature.asView set).Count = 1)
          verify "local lookalike" (Decoys.localLookalike () = 7)
          verify "labelled counterfeit identity" ((Counterfeit.fake ()).Origin = "application")
          verify "shell namespace executes" (MutableQualification.Adapter.Child.shellConstruct () = 0)
          verify "shell project executes" (MutableQualification.Promoted.Override.shellConstruct () = 0)
          verify "core namespace executes" (MutableQualification.Promoted.Child.coreConstruct () = 0) ]
    controls |> List.iter (printfn "PASS %s")
    printfn "%d compiled mutable-collection behavior controls passed." controls.Length
    0
