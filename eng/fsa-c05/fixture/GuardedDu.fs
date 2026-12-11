module GuardedDu

type Outcome = Accepted of int | Rejected
let classify value =
    match value with
    | Accepted number when number > 0 -> number
    | Rejected when System.String.IsNullOrEmpty("") -> 0
