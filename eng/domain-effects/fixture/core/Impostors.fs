namespace System.IO

type File private () =
    static member ReadAllText(_path: string, marker: int) = string marker

module DomainEffectImpostor =
    let fakeFile () = File.ReadAllText("ignored", 7)

namespace Microsoft.EntityFrameworkCore

type DbContext() =
    member _.SaveChanges() = 11

module DomainEffectImpostor =
    let fakeContext () = DbContext().SaveChanges()
