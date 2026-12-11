module C02Qualification.Recognized

let moduleSome (value: int option) =
    if Option.isSome value then Option.get value else 0

let moduleNone (value: int option) =
    if Option.isNone value then 0 else value.Value

let propertySome (value: int option) =
    if value.IsSome then value.Value else 0

let propertyNone (value: int option) =
    if value.IsNone then 0 else Option.get value

let local capture enabled =
    let value = capture ()
    if Option.isSome value then
        if enabled then (fun () -> Option.get value) else (fun () -> 0)
    else
        fun () -> 0

let shortCircuit (value: int option) =
    Option.isSome value && value.Value > 0

let patternPayload value =
    match value with
    | Some payload -> payload
    | None -> 0
