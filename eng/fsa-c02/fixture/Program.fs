module C02Qualification.Behavior

open System
open System.Collections.Generic

let equal name expected actual =
    if expected <> actual then
        failwithf "%s expected %A but observed %A" name expected actual

let raises<'error when 'error :> exn> name execute =
    try
        execute () |> ignore
        failwithf "%s returned without %s" name typeof<'error>.Name
    with :? 'error -> ()

[<EntryPoint>]
let main _ =
    let some = Some 7
    for name, access in [
        "Option.isSome", Recognized.moduleSome
        "Option.isNone", Recognized.moduleNone
        "option.IsSome", Recognized.propertySome
        "option.IsNone", Recognized.propertyNone
        "pattern payload", Recognized.patternPayload
    ] do
        equal (name + " Some") 7 (access some)
        equal (name + " None") 0 (access None)

    equal "captured Some" 7 ((Recognized.local (fun () -> some) true) ())
    equal "captured None" 0 ((Recognized.local (fun () -> None) true) ())
    equal "short circuit Some" true (Recognized.shortCircuit some)
    equal "short circuit None" false (Recognized.shortCircuit None)
    equal "direct get Some" 7 (Partial.get some)
    equal "direct property Some" 7 (Partial.property some)
    raises<ArgumentException> "direct get None" (fun () -> Partial.get None)
    raises<NullReferenceException> "direct property None" (fun () -> Partial.property None)
    raises<ArgumentException> "wrong get branch" (fun () -> OtherPaths.someElse None)
    raises<NullReferenceException> "wrong property branch" (fun () -> OtherPaths.noneThen None)
    raises<NullReferenceException> "different operand" (fun () -> OtherPaths.different some None)
    raises<NullReferenceException> "shadowed operand" (fun () -> OtherPaths.shadow some None)
    raises<ArgumentException> "reassigned operand" (fun () -> OtherPaths.mutableValue some None)
    let reader () =
        let mutable count = 0
        fun () ->
            count <- count + 1
            if count = 1 then some else None
    raises<NullReferenceException> "repeated computation" (fun () -> OtherPaths.repeatedCall (reader ()))
    raises<ArgumentException> "repeated function-valued member" (fun () -> OtherPaths.repeatedMember { Read = reader () })
    equal "known initializer boundary" 7 (OtherPaths.fromKnownSome ())
    equal "alias boundary" 7 (OtherPaths.distinctAlias some)
    equal "pattern guard boundary" 7 (OtherPaths.pattern some)
    equal "compound guard boundary" 7 (OtherPaths.compound true some)
    equal "pipeline boundary" 7 (OtherPaths.pipe some)
    equal "lookalike get" 7 (Lookalikes.fakeGet ())
    raises<NullReferenceException> "lookalike predicate" (fun () -> Lookalikes.fakePredicate None)
    equal "qualified lookalike get" 8 (Microsoft.FSharp.Core.Option.getLookalike ())
    raises<NullReferenceException> "qualified lookalike predicate" (fun () -> Microsoft.FSharp.Core.Option.falseGuard None)
    equal "Nullable.Value" 7 (Framework.nullable (Nullable 7))
    equal "Lazy.Value" 7 (Framework.lazyValue (lazy 7))
    equal "KeyValuePair.Value" 7 (Framework.keyValue (KeyValuePair("key", 7)))
    equal "ValueOption.get" 7 (OtherOptions.valueGet (ValueSome 7))
    equal "ValueOption.Value" 7 (OtherOptions.valueProperty (ValueSome 7))
    equal "Option.defaultValue" 9 (OtherOptions.defaultValue None)
    equal "Option.bind" (Some 8) (OtherOptions.bind some)
    raises<ArgumentException> "mapped shell still throws" (fun () -> Shell.CheckedScope.get None)
    printfn "42 compiled FSA-C02 behavior controls passed."
    0
