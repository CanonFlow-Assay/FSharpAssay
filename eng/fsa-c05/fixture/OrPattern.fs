module OrPattern

type Choice = A of int | B of int
let classify value =
    match value with
    | A number | B number -> number
