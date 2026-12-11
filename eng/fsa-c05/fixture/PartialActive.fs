module PartialActive

let (|Positive|_|) value = if value > 0 then Some value else None
let classify value =
    match value with
    | Positive number -> number
