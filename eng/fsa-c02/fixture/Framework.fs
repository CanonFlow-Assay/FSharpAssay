module C02Qualification.Framework

let nullable (value: System.Nullable<int>) = value.Value
let lazyValue (value: System.Lazy<int>) = value.Value
let keyValue (value: System.Collections.Generic.KeyValuePair<string, int>) = value.Value
