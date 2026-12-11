namespace C02ClassLocal.Shell

type Adapter(offset: int) =
    let caseRead (value: int option) = value.Value + offset
    member _.Read value = caseRead value
