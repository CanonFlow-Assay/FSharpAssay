module C02Qualification.OtherPaths

let someElse (value: int option) =
    if Option.isSome value then 0 else Option.get value

let noneThen (value: int option) =
    if value.IsNone then value.Value else 0

let different (checkedValue: int option) (value: int option) =
    if checkedValue.IsSome then value.Value else 0

let shadow (value: int option) (fallback: int option) =
    if Option.isSome value then
        let value = fallback
        value.Value
    else
        0

let mutableValue initial replacement =
    let mutable value = initial
    if Option.isSome value then
        value <- replacement
        Option.get value
    else
        0

let distinctAlias (value: int option) =
    let alias = value
    if Option.isSome alias then value.Value else 0

let repeatedCall (read: unit -> int option) =
    if Option.isSome (read ()) then (read ()).Value else 0

type Source = { Read: unit -> int option }

let repeatedMember (source: Source) =
    if Option.isSome (source.Read ()) then Option.get (source.Read ()) else 0

let compound enabled (value: int option) =
    if Option.isSome value && enabled then value.Value else 0

let pipe (value: int option) =
    if Option.isSome value then value |> Option.get else 0

let pattern (value: int option) =
    match value with
    | Some _ -> value.Value
    | None -> 0

let fromKnownSome () =
    let value = Some 7
    value.Value
