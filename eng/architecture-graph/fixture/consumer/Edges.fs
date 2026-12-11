namespace GraphQualification.Domain

module Dispatch = // Case DomainToTwoStores
    let send amount =
        GraphQualification.Infrastructure.Store.cost amount
        + GraphQualification.Infrastructure.Store.cost amount
        + GraphQualification.Infrastructure.OtherStore.cost amount

module MetadataReader = // Case TargetLookalike
    let read amount = GraphQualification.Metadata.Details.scale amount

module Message = // Case SourceTextDecoy
    let text = "GraphQualification.Infrastructure.Store.cost"
    // GraphQualification.Infrastructure.OtherStore.cost

module Adapter = // Case ShellNamespace
    let copy amount = GraphQualification.Infrastructure.Store.cost amount

namespace GraphQualification.Infrastructure

module Upstream = // Case InfrastructureToApi
    let describe amount = GraphQualification.API.Endpoint.display amount

module DomainClient = // Case InfrastructureToDomain
    let decide amount = GraphQualification.Domain.Rules.decide amount

namespace GraphQualification.Service

module RulesClient = // Case ServiceToDomain
    let decide amount = GraphQualification.Domain.Rules.decide amount

module ApiClient = // Case ServiceToApi
    let describe amount = GraphQualification.API.Endpoint.display amount

namespace GraphQualification.API

module Reader = // Case ApiToInfrastructure
    let copy amount = GraphQualification.Infrastructure.Store.cost amount

module OuterClient = // Case ApiToOndc
    let count amount = GraphQualification.ONDC.Gateway.count amount

namespace GraphQualification.DomainPortrait

module UnknownCaller = // Case SourceLookalike
    let copy amount = GraphQualification.Infrastructure.Store.cost amount
