module MutableQualification.Adapter.Child

open System.Collections.Generic

let shellConstruct () = HashSet<int>().Count // Case ShellNamespaceConstructor
let shellResult (value: HashSet<int>) = value // Case ShellNamespaceResult
