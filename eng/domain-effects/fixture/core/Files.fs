module EffectQualification.Files

open System
open System.IO

let write (path: string) (content: string) = File.WriteAllText(path, content)
let read (path: string) = File.ReadAllText path
let exists path = File.Exists path
let delete path = File.Delete path
let makeDirectory path =
    let directory = Directory.CreateDirectory path
    directory.Exists
let directoryExists path = Directory.Exists path

let firstByte (path: string) =
    use stream = new FileStream(path, FileMode.Open, FileAccess.Read)
    stream.ReadByte()

let writer (path: string) =
    use writer = new StreamWriter(path)
    writer.Write("written")

let reader (path: string) =
    use reader = new StreamReader(path)
    reader.ReadToEnd()

let announce text = Console.WriteLine(text: string)

let invoke (readFromPort: string -> string) path = readFromPort path
let indirect path = invoke read path
