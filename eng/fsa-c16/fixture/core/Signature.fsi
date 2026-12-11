module MutableQualification.Core.Signature

open System.Collections.Generic

val exported: values: HashSet<int> -> HashSet<int>
val asView: values: HashSet<int> -> IReadOnlyCollection<int>
