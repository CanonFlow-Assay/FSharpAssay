namespace System.Collections.Generic

type List<'item>(item: 'item, origin: string) =
    member _.Item = item
    member _.Origin = origin

namespace MutableQualification.Core

module Counterfeit =
    let fake () = System.Collections.Generic.List<int>(3, "application") // Case Counterfeit
