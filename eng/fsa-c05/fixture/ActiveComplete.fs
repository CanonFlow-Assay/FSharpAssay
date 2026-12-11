module ActiveComplete

let (|Even|Odd|) value = if value % 2 = 0 then Even else Odd
let classify value =
    match value with
    | Even -> 0
    | Odd -> 1
