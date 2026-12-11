open System
open Microsoft.FSharp.Core
let raises<'error when 'error :> exn> action =
    try action (); false with :? 'error -> true
let require condition message = if not condition then failwith message
require (raises<MatchFailureException> (fun () -> IncompleteDu.classify IncompleteDu.Rejected |> ignore)) "IncompleteDu"
require (IncompleteDu.classify (IncompleteDu.Accepted 7) = 7) "IncompleteDu handled"
require (CompleteDu.classify CompleteDu.Rejected = 0) "CompleteDu"
require (WildcardDu.classify WildcardDu.Rejected = 0) "WildcardDu"
require (raises<MatchFailureException> (fun () -> GuardedDu.classify (GuardedDu.Accepted -1) |> ignore)) "GuardedDu"
require (raises<MatchFailureException> (fun () -> FunctionDu.classify FunctionDu.Rejected |> ignore)) "FunctionDu"
require (raises<MatchFailureException> (fun () -> NestedDu.classify (Some NestedDu.Rejected) |> ignore)) "NestedDu"
require (raises<MatchFailureException> (fun () -> ListMatch.first [] |> ignore)) "ListMatch"
require (raises<MatchFailureException> (fun () -> BoolMatch.classify false |> ignore)) "BoolMatch"
require (raises<MatchFailureException> (fun () -> IntMatch.classify 1 |> ignore)) "IntMatch"
require (raises<MatchFailureException> (fun () -> EnumMatch.classify DayOfWeek.Tuesday |> ignore)) "EnumMatch"
require (raises<OverflowException> (fun () -> TryWith.parse "999999999999999999" |> ignore)) "TryWith"
require (raises<MatchFailureException> (fun () -> MatchBang.classify (async.Return MatchBang.Rejected) |> Async.RunSynchronously |> ignore)) "MatchBang"
require (raises<MatchFailureException> (fun () -> NoWarn.classify NoWarn.Rejected |> ignore)) "NoWarn"
require (raises<MatchFailureException> (fun () -> WildcardGuard.classify -1 |> ignore)) "WildcardGuard"
require (OrPattern.classify (OrPattern.B 7) = 7) "OrPattern"
require (TupleComplete.classify (false, false) = 4) "TupleComplete"
require (raises<MatchFailureException> (fun () -> NullMatch.classify (NullMatch.Api()) |> ignore)) "NullMatch"
require (ActiveComplete.classify 3 = 1) "ActiveComplete"
require (raises<MatchFailureException> (fun () -> PartialActive.classify -1 |> ignore)) "PartialActive"
printfn "20 held-out behavior controls passed."
