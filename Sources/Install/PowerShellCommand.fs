namespace Belin.Cli.Install

open Belin.Cli
open System
open System.CommandLine
open System.IO
open System.Net.Http
open System.Net.Http.Json

/// Represents a PowerShell release.
type PowerShellRelease = {

  /// The Git tag of the current stable release.
  StableReleaseTag: string
}

/// Downloads and installs the latest PowerShell release.
type PowerShellCommand(httpClient: HttpClient) as this =
  inherit Command("pwsh", "Install the latest PowerShell release.")

  /// The path to the destination directory.
  let destinationArgument =
    DestinationArgument(if OperatingSystem.IsWindows() then @"C:\Program Files\PowerShell" else "/opt/powershell")

  do
    this.Arguments.Add destinationArgument
    this.SetAction this.Invoke

  /// Invokes this command.
  member _.Invoke(parseResult: ParseResult): int =
    let destinationPath = (parseResult.GetRequiredValue destinationArgument).FullName
    if not (Security.canWriteTo destinationPath) then
      eprintfn "You must run this command in an elevated prompt."
      1
    else
      let version = this.FetchLatestVersion() |> Async.RunSynchronouslyImmediate
      let archive = this.DownloadArchive version |> Async.RunSynchronouslyImmediate
      let executable = Path.Join(destinationPath, if OperatingSystem.IsWindows() then "pwsh.exe" else "pwsh")

      printn $@"Extracting the archive into the directory ""{destinationPath}""..."
      match archive.Extension with
      | ".zip" -> Compression.ExpandZipArchive(archive.FullName, destinationPath)
      | _ -> Compression.ExpandTarArchive(archive.FullName, destinationPath)

      if not (OperatingSystem.IsWindows()) then File.makeExecutable executable
      executable |> Diagnostics.getExecutableVersion |> printn
      0

  /// Downloads the PowerShell release corresponding to the specified version.
  /// Returns the path to the downloaded archive.
  member private _.DownloadArchive(version: Version): Async<FileInfo> = async {
    let platform, architecture, extension =
      if OperatingSystem.IsMacOS() then "osx", "arm64", "tar.gz"
      elif OperatingSystem.IsWindows() then "win", "x64", "zip"
      else "linux", "x64", "tar.gz"

    let file = $"powershell-{version}-{platform}-{architecture}.{extension}"
    printn $@"Downloading the file ""{file}""..."

    let! bytes = httpClient.GetByteArrayAsync $"https://github.com/PowerShell/PowerShell/releases/download/v{version}/{file}" |> Async.Await
    let tempFile = $"{Path.GetTempFileName()}{extension}"
    do! File.WriteAllBytesAsync(tempFile, bytes) |> Async.Await
    return FileInfo tempFile
  }

  /// Fetches the latest version number of PowerShell releases.
  member private _.FetchLatestVersion(): Async<Version> = async {
    printn "Fetching the list of PowerShell releases..."
    let metadataUrl = "https://raw.githubusercontent.com/PowerShell/PowerShell/master/tools/metadata.json"
    match! httpClient.GetFromJsonAsync<PowerShellRelease> metadataUrl |> Async.Await with
    | Null -> return failwith "Unable to fetch the list of PowerShell releases."
    | NonNull release -> return Version.Parse release.StableReleaseTag[1..]
  }
