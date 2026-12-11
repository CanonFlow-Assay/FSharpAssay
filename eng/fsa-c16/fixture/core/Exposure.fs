module MutableQualification.Core.Exposure

open System.Collections.Concurrent
open System.Collections.Generic

type Items = ResizeArray<int>

let exposeArgument (value: Items) = value // Case ReturnedArgument
let receivingOnly (value: Items) = value.Count // Case ReceivingOnly
let private storage = ResizeArray<int>() // Case PrivateConstruction
let private privateAlias = storage // Case PrivateAlias
let internal internalAlias = privateAlias // Case InternalAlias
let exposedValue = privateAlias // Case PublicValue

let newItems () : Items = ResizeArray<int>() // Case ReturnAndConstruct

type Container(items: Items) =
    member _.Items = items // Case Property
    member _.Borrow() = items // Case Method
    member internal _.InternalItems = items // Case InternalMember
    member private _.PrivateItems = items // Case PrivateMember
    member _.Count = items.Count // Case ScalarProperty
    static member Pass(values: ConcurrentDictionary<string, int>) = values // Case StaticMethod

type internal InternalContainer(items: Items) =
    member _.Items = items // Case InternalContainer

module internal Hidden =
    let exposed (items: Items) = items // Case InternalModule

module private Private =
    let exposed (items: Items) = items // Case PrivateModule

let readOnly (items: Items) : IReadOnlyList<int> = items :> IReadOnlyList<int> // Case ReadOnly
let erased (items: Items) : obj = items :> obj // Case Erased
let tuple (items: Items) = items, 1 // Case Tuple
let nested (items: Items) = Some items // Case Nested
let deferred (items: Items) () = items // Case Curried
let callback (items: Items) =
    let borrow () = items
    borrow // Case Closure

type View = { Items: Items } // Case RecordField
let record (items: Items) = { Items = items } // Case Record
let asInterface (items: Items) : IList<int> = items :> IList<int> // Case MutableInterface
