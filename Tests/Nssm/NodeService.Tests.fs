namespace Belin.Cli.Nssm

open Belin.Should
open Microsoft.VisualStudio.TestTools.UnitTesting
open System
open System.IO

/// Tests the features of the `NodeService` class.
[<TestClass>]
type NodeServiceTests() =

  /// The test service.
  let mutable service = Unchecked.defaultof<NodeService>
  [<TestInitialize>] member _.Initialize() = service <- NodeService(Path.Join(AppContext.BaseDirectory, "../Tests/Fixtures/Node"))

  [<TestMethod>]
  member _.EntryPoint() =
    service.EntryPoint |> Should.containString ("/Node/Distributable/Program.js".Replace('/', Path.DirectorySeparatorChar))

  [<TestMethod>]
  member _.Manifest() =
    service.Manifest.Description |> Should.be "My Application - Version 1.0.0"
