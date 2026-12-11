module FunctionDu

type Outcome = Accepted of int | Rejected
let classify = function
    | Accepted number -> number
