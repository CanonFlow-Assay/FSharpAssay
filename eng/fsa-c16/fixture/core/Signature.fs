module MutableQualification.Core.Signature

open System.Collections.Generic

let exported (values: HashSet<int>) = values // Case SignatureExport
let hidden (values: HashSet<int>) = values // Case HiddenBySignature
let asView (values: HashSet<int>) : IReadOnlyCollection<int> = hidden values // Case SignatureView
