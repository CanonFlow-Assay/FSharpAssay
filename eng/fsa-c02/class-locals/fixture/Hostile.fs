namespace C02ClassLocal

type OwnValue = { Value: int }

module Pretender =
    let get value = defaultArg value 11
    let isSome (_: int option) = true

type Lookalike(offset: int) =
    let caseOtherGet value = Pretender.get value + offset
    let caseOtherValue (value: OwnValue) = value.Value + offset
    let caseOtherGuard (value: int option) =
        if Pretender.isSome value then value.Value + offset else 0

    // A comment and a literal cannot establish either an access or a guard.
    let caseText () = $"Option.get None and option.Value {offset}"

    member _.OtherGet value = caseOtherGet value
    member _.OtherValue value = caseOtherValue value
    member _.OtherGuard value = caseOtherGuard value
    member _.Text() = caseText ()
