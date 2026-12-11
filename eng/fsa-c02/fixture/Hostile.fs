namespace Microsoft.FSharp.Core

module Option =
    let get = function Some value -> value | None -> 8
    let isSome (_: int option) = true

    let getLookalike () = get None

    let falseGuard (value: int option) =
        if isSome value then value.Value else 0
