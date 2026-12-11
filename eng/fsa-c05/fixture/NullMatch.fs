module NullMatch

[<AllowNullLiteral>]
type Api() = member _.Value = 1
let classify (value: Api) =
    match value with
    | null -> 0
