namespace GraphQualification.Domain

module Rules =
    let decide amount = amount + 1

namespace GraphQualification.Infrastructure

module Store =
    let cost amount = amount * 2

module OtherStore =
    let cost amount = amount * 3

namespace GraphQualification.API

module Endpoint =
    let display amount = amount + 4

namespace GraphQualification.Metadata

module Details =
    let scale amount = amount + 5

namespace GraphQualification.ONDC

module Gateway =
    let count amount = amount + 6
