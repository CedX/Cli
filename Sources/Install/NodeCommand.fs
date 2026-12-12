namespace Belin.Cli.Install

open Belin.Cli
open System
open System.CommandLine
open System.IO
open System.Net.Http
open System.Net.Http.Json
open System.Text.RegularExpressions

/// Represents a Node.js release.
type NodeRelease = {

  /// The version number.
  Version: string
}

/// Downloads and installs the latest Node.js release.
type NodeCommand(httpClient: HttpClient) as this =
  inherit Command("node", "Install the latest Node.js release.")

  /// The path to the destination directory.
  let destinationArgument =
    DestinationArgument(if OperatingSystem.IsWindows() then @"C:\Program Files\Node.js" else "/usr/local")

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
      let executable = Path.Join(destinationPath, if OperatingSystem.IsWindows() then "node.exe" else "bin/node")

      printn $@"Extracting the archive into the directory ""{destinationPath}""..."
      match archive.Extension with
      | ".zip" -> Compression.ExpandZipArchive(archive.FullName, destinationPath, skip = 1)
      | _ -> Compression.ExpandTarArchive(archive.FullName, destinationPath, skip = 1)

      if not (OperatingSystem.IsWindows()) then
        ["CHANGELOG.md"; "LICENSE"; "README.md"] |> List.iter (fun file -> Path.Join(destinationPath, file) |> File.Delete)
        File.makeExecutable executable

      executable |> Diagnostics.getExecutableVersion |> printn
      0

  /// Downloads the Node.js release corresponding to the specified version.
  /// Returns the path to the downloaded archive.
  member private _.DownloadArchive(version: Version): Async<FileInfo> = async {
    let platform, architecture, extension =
      if OperatingSystem.IsMacOS() then "darwin", "arm64", "tar.gz"
      elif OperatingSystem.IsWindows() then "win", "x64", "zip"
      else "linux", "x64", "tar.gz"

    let file = $"node-v{version}-{platform}-{architecture}.{extension}"
    printn $@"Downloading the file ""{file}""..."

    let! bytes = httpClient.GetByteArrayAsync $"https://nodejs.org/dist/v{version}/{file}" |> Async.Await
    let tempFile = $"{Path.GetTempFileName()}{extension}"
    do! File.WriteAllBytesAsync(tempFile, bytes) |> Async.Await
    return FileInfo tempFile
  }

  /// Fetches the latest version number of Node.js releases.
  member private _.FetchLatestVersion(): Async<Version> = async {
    printn "Fetching the list of Node.js releases..."
    let versionPattern = Regex @"^v\d+(\.\d+){2}$"
    match! httpClient.GetFromJsonAsync<NodeRelease list> "https://nodejs.org/dist/index.json" |> Async.Await with
    | Null -> return failwith "Unable to fetch the list of Node.js releases."
    | NonNull releases ->
      return
        releases
        |> List.find (fun release -> versionPattern.IsMatch release.Version)
        |> fun release -> Version.Parse release.Version[1..]
  }
