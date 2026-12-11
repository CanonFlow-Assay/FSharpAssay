module TupleComplete

let classify value =
    match value with
    | true, true -> 3
    | true, false -> 1
    | false, true -> 2
    | false, false -> 4
