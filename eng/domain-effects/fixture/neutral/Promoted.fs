module EffectQualification.Promoted.Storage

open System.IO

let read (path: string) = File.ReadAllText path
