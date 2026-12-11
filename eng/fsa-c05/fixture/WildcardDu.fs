module WildcardDu

type Outcome = Accepted of int | Rejected
let classify value =
    match value with
    | Accepted number -> number
    | _ -> 0
