namespace Belin.Cli

open Belin.Should
open Microsoft.VisualStudio.TestTools.UnitTesting
open System.IO

/// Tests the features of the `NssmProgram` module.
[<TestClass>]
type NssmProgramTests() =

  [<TestMethod>]
  [<DataRow(Architecture.X64, "nssm.x64.exe")>]
  [<DataRow(Architecture.X86, "nssm.x86.exe")>]
  member _.GetPath(architecture: Architecture, executable: string) =
    let path = NssmProgram.getPath architecture
    path |> Should.endWith ($"/Resources/ServiceProcess/{executable}".Replace('/', Path.DirectorySeparatorChar))
    path |> File.Exists |> Should.beTrue
