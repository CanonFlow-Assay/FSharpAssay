namespace C02ClassLocal

type Access(offset: int) =
    let caseRead (value: int option) = value.Value + offset
    let caseGet (value: int option) = Option.get value + offset
    let caseFormat (value: int option) = $"value=%A{value.Value + offset}"
    let caseArray (value: int option) = [| value.Value + offset |]

    let caseGuard (value: int option) =
        if value.IsSome then $"value=%A{value.Value + offset}" else "absent"

    let caseInverse (value: int option) =
        if Option.isNone value then [||] else [| Option.get value + offset |]

    let caseShadow (value: int option) (replacement: int option) =
        if value.IsSome then
            let value = replacement
            value.Value + offset
        else 0

    let caseFramework (value: System.Nullable<int>) = value.Value + offset
    let caseStruct (value: int voption) = value.Value + offset
    let casePattern value =
        match value with
        | Some payload -> payload + offset
        | None -> 0

    member _.Read value = caseRead value
    member _.Get value = caseGet value
    member _.Format value = caseFormat value
    member _.Array value = caseArray value
    member _.Guard value = caseGuard value
    member _.Inverse value = caseInverse value
    member _.Shadow(value, replacement) = caseShadow value replacement
    member _.Framework value = caseFramework value
    member _.Struct value = caseStruct value
    member _.Pattern value = casePattern value
