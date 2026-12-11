module MutableQualification.Core.Construction

open System.Collections.Concurrent
open System.Collections.Generic

let localDictionary (values: (string * int) list) =
    let counts = Dictionary<string, int>() // Case Dictionary
    values |> List.iter (fun (key, value) -> counts.[key] <- value)
    counts.Count

let localDistinct (values: int list) =
    let seen = HashSet<int>() // Case HashSet
    values |> List.iter (seen.Add >> ignore)
    seen.Count

let localSnapshot value =
    let items = ResizeArray<int>() // Case ResizeArray
    items.Add(value)
    items.ToArray()

let localConcurrent key =
    let items = ConcurrentDictionary<string, int>() // Case ConcurrentDictionary
    items.TryAdd(key, 1) |> ignore
    items.Count

let immutable () = [1; 2] // Case FSharpList
let array () = [| 1; 2 |] // Case Array
let sorted () = SortedSet<int>().Count // Case OutsideCatalogue
