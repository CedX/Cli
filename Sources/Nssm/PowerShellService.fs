namespace Belin.Cli.Nssm

open Belin.Cli
open System
open System.IO

/// Represents a PowerShell service.
type PowerShellService(path: string) as this =
  inherit Service(path)

  /// The path of the service entry point.
  let mutable entryPoint = ""

  do
    let manifestPath =
      Directory.EnumerateFiles(this.Path, "*.psd1")
      |> Seq.filter (fun file ->
        let name = Path.GetFileNameWithoutExtension file
        name <> "PSModules" && name <> "PSScriptAnalyzerSettings")
      |> Seq.exactlyOne

    match Automation.parsePowerShellDataFile manifestPath with
    | Error error -> failwith error
    | Ok manifest ->
      let rootModule = string manifest["RootModule"]
      if String.IsNullOrWhiteSpace this.Manifest.Description then this.Manifest.Description <- string manifest["Description"]
      if String.IsNullOrWhiteSpace this.Manifest.Name then this.Manifest.Name <- Path.GetFileNameWithoutExtension manifestPath |> defaultIfNull ""
      if not (String.IsNullOrWhiteSpace rootModule) then entryPoint <- Path.GetFullPath(rootModule, this.Path)

  /// The entry point of this service.
  override _.EntryPoint =
    if entryPoint.Length > 0 then $@"-ExecutionPolicy Bypass -File ""{entryPoint}"" -NonInteractive -NoProfile"
    else failwith "Unable to resolve the service entry point."

  /// The name of the environment variable storing the service environment.
  override val EnvironmentVariable = "PODE_ENVIRONMENT"

  /// The program used to run this service.
  override val Program = if OperatingSystem.IsWindows() then "pwsh.exe" else "pwsh"
