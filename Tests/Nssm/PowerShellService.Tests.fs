namespace Belin.Cli.Nssm

open Belin.Should
open Microsoft.VisualStudio.TestTools.UnitTesting
open System
open System.IO

/// Tests the features of the `PowerShellService` class.
[<TestClass>]
type PowerShellServiceTests() =

  /// The test service.
  let mutable service = Unchecked.defaultof<PowerShellService>
  [<TestInitialize>] member _.Initialize() = service <- PowerShellService(Path.Join(AppContext.BaseDirectory, "../Tests/Fixtures/PowerShell"))

  [<TestMethod>]
  member _.EntryPoint() =
    service.EntryPoint |> Should.containString ("/PowerShell/Sources/Program.ps1".Replace('/', Path.DirectorySeparatorChar))

  [<TestMethod>]
  member _.Manifest() =
    service.Manifest.Description |> Should.be "My Application - Version 1.0.0"
