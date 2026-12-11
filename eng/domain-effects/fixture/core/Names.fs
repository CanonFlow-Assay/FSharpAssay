module EffectQualification.Names

type HttpClientCache(seed: int) =
    member _.SendAsync() = seed + 1

let lookalike () =
    let cache = HttpClientCache 8
    cache.SendAsync()
