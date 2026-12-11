module NestedDu

type Outcome = Accepted of int | Rejected
let classify value =
    match value with
    | Some (Accepted number) -> number
    | None -> 0
