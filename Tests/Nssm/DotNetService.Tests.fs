namespace Belin.Cli.Nssm

open Belin.Should
open Microsoft.VisualStudio.TestTools.UnitTesting
open System
open System.IO

/// Tests the features of the `DotNetService` class.
[<TestClass>]
type DotNetServiceTests() =

  /// The test service.
  let mutable service = Unchecked.defaultof<DotNetService>
  [<TestInitialize>] member _.Initialize() = service <- DotNetService(Path.Join(AppContext.BaseDirectory, "../Tests/Fixtures/DotNet"))

  [<TestMethod>]
  member _.EntryPoint() =
    service.EntryPoint |> Should.endWith ("/Binaries/Belin.Cli.Tests.MyApp.dll".Replace('/', Path.DirectorySeparatorChar))

  [<TestMethod>]
  member _.Manifest() =
    service.Manifest.Description |> Should.be "My Application - Version 1.0.0"
