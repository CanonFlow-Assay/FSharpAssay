namespace MutableQualification.Core

module Decoys =
    type List<'item>(item: 'item) =
        member _.Item = item

    let localLookalike () = List<int>(7).Item // Case LocalLookalike
    let fakeResult () = List<int>(1) // Case LookalikeResult
    let text = "System.Collections.Generic.List<int>()" // Case String
    // System.Collections.Concurrent.ConcurrentDictionary<string, int>()
    let afterComment = 1 // Case Comment
