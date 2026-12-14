namespace Belin.Cli.Nssm

open System
open System.IO

/// Represents a service application.
[<AbstractClass>]
type Service(path: string) =
  let mutable manifest = ApplicationManifest()
  let mutable path = path |> Path.GetFullPath |> Path.TrimEndingDirectorySeparator

  do
    let manifestPath =
      Service.SourceFolders
      |> Seq.collect (fun folder -> ["config"; "json"; "psd1"; "xml"] |> Seq.map (fun ext -> Path.Join(path, $"{folder}/appsettings.{ext}")))
      |> Seq.filter File.Exists
      |> Seq.tryExactlyOne

    let error = "Unable to locate the service manifest."
    match manifestPath with
    | None -> failwith error
    | Some file ->
      manifest <- ApplicationManifest.Read file
      if String.IsNullOrWhiteSpace manifest.Id then failwith error

  /// The list of folders to search for service sources.
  static member SourceFolders = [|
    "Sources/Server/Application"
    "Sources/Server"
    "Sources/Application"
    "Sources"
  |]

  /// The entry point of this service.
  abstract EntryPoint: string with get

  /// The name of the environment variable storing the service environment.
  abstract EnvironmentVariable: string with get

  /// Value indicating whether the service uses a 32-bit process.
  member val Is32Bit: bool = not Environment.Is64BitOperatingSystem with get, set

  /// The service manifest.
  member _.Manifest
    with get() = manifest
    and set(value: ApplicationManifest) = manifest <- value

  /// The NSSM settings associated with this service.
  member this.NssmSettings = dict [
    "AppDirectory", this.Path
    "AppEnvironmentExtra", $"{this.EnvironmentVariable}={this.Manifest.Environment}"
    "AppNoConsole", "1"
    "AppStderr", Path.Join(this.Path, @"Temp\Error.log")
    "AppStdout", Path.Join(this.Path, @"Temp\Output.log")
    "Description", this.Manifest.Description
    "DisplayName", this.Manifest.Name
    "Start", "SERVICE_AUTO_START"
  ]

  /// The path to the service root directory.
  member _.Path
    with get() = path
    and set(value: string) = path <- value |> Path.GetFullPath |> Path.TrimEndingDirectorySeparator

  /// The program used to run this service.
  abstract Program: string with get
