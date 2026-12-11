module MutableQualification.Promoted.Override

open System.Collections.Generic

let shellConstruct () = HashSet<int>().Count // Case ShellProjectConstructor
let shellResult (value: HashSet<int>) = value // Case ShellProjectResult
