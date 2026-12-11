open GraphQualification

let verify name valid =
    if not valid then failwith name
    printfn "PASS %s" name
    1

[<EntryPoint>]
let main _ =
    let targetCases =
#if NET10_0
        [ verify "NET10 A calls B" (Topology.TargetA.point 4 = 12)
          verify "NET10 B ends the path" (Topology.TargetB.point 4 = 5)
          verify "NET10 first linked target is infrastructure" (ConsumerView.conditional 4 = 12)
          verify "NET10 second linked target is domain" (LinkedView.conditional 4 = 5) ]
#else
        [ verify "NET11 A ends the path" (Topology.TargetA.point 4 = 5)
          verify "NET11 B calls A" (Topology.TargetB.point 4 = 13)
          verify "NET11 first linked target is domain" (ConsumerView.conditional 4 = 5)
          verify "NET11 second linked target is infrastructure" (LinkedView.conditional 4 = 12) ]
#endif
    let cases =
        [ verify "same declaring target used twice" (Domain.Dispatch.send 4 = 28)
          verify "target lookalike has its own behavior" (Domain.MetadataReader.read 4 = 9)
          verify "typed observation excludes string" (Domain.Message.text.EndsWith(".cost"))
          verify "shell namespace adapter executes" (Domain.Adapter.copy 4 = 8)
          verify "infrastructure directly calls API" (Infrastructure.Upstream.describe 4 = 8)
          verify "infrastructure directly calls domain" (Infrastructure.DomainClient.decide 4 = 5)
          verify "service directly calls domain" (Service.RulesClient.decide 4 = 5)
          verify "service directly calls API" (Service.ApiClient.describe 4 = 8)
          verify "API directly calls infrastructure" (API.Reader.copy 4 = 8)
          verify "API directly calls ONDC" (API.OuterClient.count 4 = 10)
          verify "source lookalike executes" (DomainPortrait.UnknownCaller.copy 4 = 8)
          verify "two modules can recurse using a decreasing argument" (Topology.Pair.enter 1 = 2)
          verify "prefix-named target can call its neighbor" (Topology.PairExtra.leave 1 = 1)
          verify "branching cycle remains executable with base case" (Topology.Left.walk 1 = 9)
          verify "acyclic caller into a cycle" (Topology.Antecedent.walk 0 = 3)
          verify "local recursion terminates" (Topology.ScalarRecursion.count 4 = 4)
          verify "disconnected module can be called independently" (Topology.Disconnected.answer () = 9)
          verify "acyclic diamond reuses the same leaf" (Topology.Fork.value 2 = 27)
          verify "first linked evaluation" (ConsumerView.common 4 = 8)
          verify "second linked evaluation" (LinkedView.common 4 = 8)
          verify "shell project overrides configured core namespace for local rules" (Domain.Force.copy 4 = 12) ]
    printfn "%d compiled graph behavior controls passed." (List.sum (cases @ targetCases))
    0
