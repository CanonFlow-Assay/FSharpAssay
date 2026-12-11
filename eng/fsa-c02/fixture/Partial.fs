module C02Qualification.Partial

type Number = int option

let get (value: int option) = Option.get value
let property (value: int option) = value.Value
let abbreviation (value: Number) = value.Value
let pipe (value: int option) = value |> Option.get
