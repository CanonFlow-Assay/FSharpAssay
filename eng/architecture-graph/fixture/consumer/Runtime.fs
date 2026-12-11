module GraphQualification.ConsumerView

let common amount = GraphQualification.Domain.Common.copy amount
let conditional amount = GraphQualification.Domain.Conditional.useTarget amount
