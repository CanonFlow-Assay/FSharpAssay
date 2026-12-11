module TryWith

let parse value =
    try System.Int32.Parse(value)
    with :? System.FormatException -> 0
