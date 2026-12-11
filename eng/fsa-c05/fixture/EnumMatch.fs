module EnumMatch

open System
let classify (value: DayOfWeek) =
    match value with
    | DayOfWeek.Monday -> 1
