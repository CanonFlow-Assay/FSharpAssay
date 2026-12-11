module C02Qualification.Lookalikes

type Own = { Value: int; IsSome: bool }

module Option =
    let get = function Some value -> value | None -> 7
    let isSome (_: int option) = true

let fakeGet () = Option.get None
let fakePredicate (value: int option) = if Option.isSome value then value.Value else 0
let fakeMember (status: Own) (value: int option) = if status.IsSome then value.Value else 0
let record (value: Own) = value.Value

// Option.get None and (None: int option).Value
let text = "Option.get None, option.Value and Option.isSome"
