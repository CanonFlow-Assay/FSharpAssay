module NoWarn

#nowarn "25"
type Outcome = Accepted of int | Rejected
let classify value =
    match value with
    | Accepted number -> number
