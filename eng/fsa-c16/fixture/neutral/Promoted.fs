module MutableQualification.Promoted.Child

open System.Collections.Generic

let coreConstruct () = HashSet<int>().Count // Case PromotedConstructor
let coreResult (value: HashSet<int>) = value // Case PromotedResult
