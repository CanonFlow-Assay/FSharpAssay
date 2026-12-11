module EffectQualification.Adapter.Storage

open System.IO

let read (path: string) = File.ReadAllText path
let remove path = File.Delete path
