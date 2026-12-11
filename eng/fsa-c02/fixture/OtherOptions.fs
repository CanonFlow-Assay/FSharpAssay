module C02Qualification.OtherOptions

let valueGet (value: int voption) = ValueOption.get value
let valueProperty (value: int voption) = value.Value
let defaultValue value = Option.defaultValue 9 value
let bind value = Option.bind (fun payload -> Some (payload + 1)) value
