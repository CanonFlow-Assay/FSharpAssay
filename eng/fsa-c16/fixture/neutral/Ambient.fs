module MutableQualification.Ambient

open System.Collections.Generic

let defaultConstruct () = HashSet<int>().Count // Case AmbientConstructor
let defaultResult (value: HashSet<int>) = value // Case AmbientResult
