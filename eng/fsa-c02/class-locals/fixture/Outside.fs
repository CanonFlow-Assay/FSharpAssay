module C02ClassLocal.Outside

let ordinary (value: int option) = Option.get value
let array (value: int option) = [| value.Value |]

type StaticAccess private () =
    static let caseStatic (value: int option) = value.Value
    static member Read value = caseStatic value
