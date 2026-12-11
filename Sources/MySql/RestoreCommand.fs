namespace Belin.Cli.MySql

open System
open System.CommandLine
open System.Diagnostics
open System.IO
open System.Web

/// Restores a set of MariaDB/MySQL tables.
type RestoreCommand() as this =
  inherit Command("restore", "Restore a set of MariaDB/MySQL tables.")

  /// The connection URI.
  let uriArgument = UriArgument()

  /// Specifies the path of the source file or directory.
  let pathArgument = Argument<FileSystemInfo>(
    "path",
    Description = "The path to the source file or directory.",
    DefaultValueFactory = (fun _ -> DirectoryInfo Environment.CurrentDirectory)).AcceptExistingOnly()

  /// The pattern used to filter the list of files to be processed.
  let filterOption = Option<string>(
    "--filter", [| "-f" |],
    Description = "The pattern used to filter the list of files.",
    DefaultValueFactory = (fun _ -> "*.sql"))

  /// Value indicating whether to process the input path recursively.
  let recurseOption = Option<bool>(
    "--recurse", [| "-r" |],
    Description = "Whether to process the input path recursively.")

  do
    this.Arguments.Add uriArgument
    this.Arguments.Add pathArgument
    this.Options.Add filterOption
    this.Options.Add recurseOption
    this.SetAction this.Invoke

  /// Invokes this command.
  member this.Invoke(parseResult: ParseResult): int =
    let connectionUri = Uri(parseResult.GetRequiredValue uriArgument)
    let files =
      match parseResult.GetRequiredValue pathArgument with
      | :? DirectoryInfo as directory ->
        let searchPattern = parseResult.GetRequiredValue filterOption
        let searchOption = if parseResult.GetRequiredValue recurseOption then SearchOption.AllDirectories else SearchOption.TopDirectoryOnly
        directory.EnumerateFiles(searchPattern, searchOption)
      | :? FileInfo as file -> seq { file }
      | _ -> Seq.empty

    try
      for file in files do this.ImportSqlDump(file, connectionUri)
      0
    with ex ->
      eprintfn "%s" ex.Message
      1

  /// Imports the specified SQL dump into the database.
  member private _.ImportSqlDump(file: FileInfo, connectionUri: Uri) =
    let object = nonNull (Path.GetFileNameWithoutExtension file.Name)
    printn $"Importing: {object}"

    let query = HttpUtility.ParseQueryString connectionUri.Query
    let userId, password =
      match connectionUri.UserInfo.Split(':', 2) |> Array.map Uri.UnescapeDataString with
      | [||] -> "root", ""
      | [| userId |] -> userId, ""
      | parts -> parts[0], parts[1]

    let arguments = ResizeArray<string> [
      $"""--default-character-set={query["charset"] |> defaultIfNull "utf8mb4"}"""
      $"""--execute=USE {object.Split '.' |> Seq.head}; SOURCE {file.FullName.Replace("\\", "/")};"""
      $"--host={connectionUri.Host}"
      $"--password={password}"
      $"--port={if connectionUri.IsDefaultPort then 3306 else connectionUri.Port}"
      $"--user={userId}"
    ]

    if not (LocalHosts |> Array.contains connectionUri.Host) then arguments.Add "--compress"

    let startInfo = ProcessStartInfo("mysql", arguments, CreateNoWindow = true, RedirectStandardError = true)
    match Process.Start startInfo with
    | Null -> failwith ($"Command failed: {startInfo.FileName} {startInfo.Arguments}".TrimEnd())
    | NonNull disposable ->
      use startedProcess = disposable
      let stderr = startedProcess.StandardError.ReadToEnd().Trim()
      startedProcess.WaitForExit()
      if startedProcess.ExitCode <> 0 then failwith stderr
