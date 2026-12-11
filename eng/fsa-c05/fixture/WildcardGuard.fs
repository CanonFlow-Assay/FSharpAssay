module WildcardGuard

let classify value =
    match value with
    | _ when value > 0 -> value
