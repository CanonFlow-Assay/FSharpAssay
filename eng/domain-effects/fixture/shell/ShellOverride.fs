module EffectQualification.Promoted.ShellOverride

let announce (text: string) = System.Console.WriteLine text
let probe path = System.IO.Directory.Exists path
