namespace Belin.Cli.Nssm

open Belin.Should
open Microsoft.VisualStudio.TestTools.UnitTesting
open System
open System.IO

/// Tests the features of the `ApplicationManifest` class.
[<TestClass>]
type ApplicationManifestTests() =

  [<TestMethod>]
  member _.Read() =
    let fixtures = Path.Join(AppContext.BaseDirectory, "../Tests/Fixtures")
    for file in Directory.EnumerateFiles(fixtures, "appsettings.*", SearchOption.AllDirectories) do
      let manifest = ApplicationManifest.Read file
      Should.beEmpty manifest.Description
      Should.beEmpty manifest.Environment
      manifest.Id |> Should.be "MyApp"
      manifest.Name |> Should.be "My Application 1.0"
