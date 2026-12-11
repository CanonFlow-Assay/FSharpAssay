module C02ClassLocal.Behavior

open System

let equal name expected actual =
    if expected <> actual then
        failwithf "%s expected %A but observed %A" name expected actual

let raises<'error, 'value when 'error :> exn> name (execute: unit -> 'value) =
    try
        execute () |> ignore
        failwithf "%s returned without %s" name typeof<'error>.Name
    with :? 'error -> ()

[<EntryPoint>]
let main _ =
    let access = Access 2
    let some = Some 5
    equal "property Some" 7 (access.Read some)
    raises<NullReferenceException, _> "property None" (fun () -> access.Read None)
    equal "get Some" 7 (access.Get some)
    raises<ArgumentException, _> "get None" (fun () -> access.Get None)
    equal "interpolation Some" "value=7" (access.Format some)
    raises<NullReferenceException, _> "interpolation None" (fun () -> access.Format None)
    equal "array Some" [|7|] (access.Array some)
    raises<NullReferenceException, _> "array None" (fun () -> access.Array None)
    equal "property guard true" "value=7" (access.Guard some)
    equal "property guard false" "absent" (access.Guard None)
    equal "module guard false" [|7|] (access.Inverse some)
    equal "module guard true" [||] (access.Inverse None)
    equal "shadowed access" 8 (access.Shadow(some, Some 6))
    equal "shadowed branch skipped" 0 (access.Shadow(None, None))
    raises<NullReferenceException, _> "shadowed None" (fun () -> access.Shadow(some, None))
    equal "framework property" 7 (access.Framework(Nullable 5))
    equal "value option" 7 (access.Struct(ValueSome 5))
    equal "pattern Some" 7 (access.Pattern some)
    equal "pattern None" 0 (access.Pattern None)

    let lookalike = Lookalike 2
    equal "lookalike get" 13 (lookalike.OtherGet None)
    equal "lookalike property" 7 (lookalike.OtherValue { Value = 5 })
    raises<NullReferenceException, _> "lookalike isSome" (fun () -> lookalike.OtherGuard None)
    equal "source text" "Option.get None and option.Value 2" (lookalike.Text())

    equal "ordinary Option.get" 5 (Outside.ordinary some)
    raises<NullReferenceException, _> "ordinary array gap" (fun () -> Outside.array None)
    raises<NullReferenceException, _> "static local gap" (fun () -> Outside.StaticAccess.Read None)
    raises<NullReferenceException, _> "configured shell still throws" (fun () -> Shell.Adapter(2).Read None)
    printfn "27 compiled FSA-C02 behavior controls passed."
    0
