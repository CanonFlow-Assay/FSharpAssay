module rec GraphQualification.Topology

module Pair = // Case PrefixCycleA
    let enter remaining =
        if remaining <= 0 then 1 else PairExtra.leave (remaining - 1)

module PairExtra = // Case PrefixCycleB
    let leave remaining =
        if remaining <= 0 then 2 else Pair.enter (remaining - 1)

module Left = // Case BranchingCycleA
    let walk remaining =
        if remaining <= 0 then 3 else Middle.walk (remaining - 1) + Right.walk (remaining - 1)

module Middle = // Case BranchingCycleB
    let walk remaining =
        if remaining <= 0 then 4 else Left.walk (remaining - 1)

module Right = // Case BranchingCycleC
    let walk remaining =
        if remaining <= 0 then 5 else Middle.walk (remaining - 1)

module Antecedent = // Case TailIntoCycle
    let walk remaining = Left.walk remaining

module ScalarRecursion = // Case LocalSelfReference
    let rec count remaining = if remaining <= 0 then 0 else 1 + count (remaining - 1)

module Disconnected = // Case Disconnected
    let answer () = 9

module TargetA = // Case TargetSeparatedA
#if NET10_0
    let point amount = TargetB.point amount + 7
#else
    let point amount = amount + 1
#endif

module TargetB = // Case TargetSeparatedB
#if NET10_0
    let point amount = amount + 1
#else
    let point amount = TargetA.point amount + 8
#endif

module Leaf = // Case AcyclicLeaf
    let value amount = amount + 10

module RouteOne = // Case AcyclicFirstBranch
    let value amount = Leaf.value amount + 1

module RouteTwo = // Case AcyclicSecondBranch
    let value amount = Leaf.value amount + 2

module Fork = // Case AcyclicDiamond
    let value amount = RouteOne.value amount + RouteTwo.value amount
