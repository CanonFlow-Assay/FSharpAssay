namespace C02Qualification.Shell

module CheckedScope =
    let get (value: int option) = Option.get value
    let property (value: int option) = value.Value
