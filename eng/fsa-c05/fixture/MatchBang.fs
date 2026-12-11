module MatchBang

type Outcome = Accepted of int | Rejected
let classify value = async {
    match! value with
    | Accepted number -> return number
}
