namespace Belin.Cli.Nssm

open Belin.Should
open Microsoft.VisualStudio.TestTools.UnitTesting
open System
open System.IO

/// Tests the features of the `ServiceFactory` class.
[<TestClass>]
type ServiceFactoryTests() =

  [<TestMethod>]
  member _.NewService() =
    let fixtures = Path.Join(AppContext.BaseDirectory, "../Tests/Fixtures")
    ServiceFactory.newService (Path.Join(fixtures, "DotNet")) |> Should.beOfType<DotNetService>
    ServiceFactory.newService (Path.Join(fixtures, "Node")) |> Should.beOfType<NodeService>
    ServiceFactory.newService (Path.Join(fixtures, "PowerShell")) |> Should.beOfType<PowerShellService>
