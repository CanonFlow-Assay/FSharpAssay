module CompleteDu

type Outcome = Accepted of int | Rejected
let classify value =
    match value with
    | Accepted number -> number
    | Rejected -> 0
