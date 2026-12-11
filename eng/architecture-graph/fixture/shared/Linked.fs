namespace GraphQualification.Domain

module Common = // Case SharedAllScopes
    let copy amount = GraphQualification.Infrastructure.Store.cost amount

module Conditional = // Case SharedConditionalScopes
#if (GRAPH_FIRST && NET10_0) || (GRAPH_SECOND && NET11_0)
    let useTarget amount = GraphQualification.Infrastructure.OtherStore.cost amount
#else
    let useTarget amount = GraphQualification.Domain.Rules.decide amount
#endif
