module EffectQualification.InMemory

open System.IO
open System.Text

let transform () =
    use stream = new MemoryStream()
    stream.WriteByte 65uy
    stream.Position <- 0L
    use copied = new MemoryStream()
    (stream :> Stream).CopyTo copied
    copied.ToArray()

let readMemory () =
    use memory = new MemoryStream(Encoding.UTF8.GetBytes "in memory")
    use reader = new StreamReader(memory)
    reader.ReadToEnd()

let pathOnly root = Path.Combine(root, "child")
let text = "System.IO.File.ReadAllText, HttpClient.SendAsync and Console.WriteLine"
// System.IO.File.Delete("unused")
