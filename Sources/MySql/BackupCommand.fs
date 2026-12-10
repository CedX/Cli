namespace Belin.Cli.MySql

open MySqlConnector
open System
open System.CommandLine
open System.Diagnostics
open System.IO
open System.Web

/// Backups a set of MariaDB/MySQL tables.
type BackupCommand() as this =
  inherit Command("backup", "Backup a set of MariaDB/MySQL tables.")

  /// The connection URI.
  let uriArgument = UriArgument()

  /// The path to the destination directory.
  let destinationArgument =
    let argument = Argument<DirectoryInfo> "destination"
    argument.DefaultValueFactory <- fun _ -> DirectoryInfo Environment.CurrentDirectory
    argument.Description <- "The path to the destination directory."
    argument.AcceptLegalFilePathsOnly()

  /// The schema name.
  let schemaOption = SchemaOption()

  /// The table name.
  let tableOption = TableOption()

  do
    this.Arguments.Add uriArgument
    this.Arguments.Add destinationArgument
    this.Options.Add schemaOption
    this.Options.Add tableOption
    this.SetAction this.Invoke

  /// Invokes this command.
  member _.Invoke(parseResult: ParseResult): int =
    let schemaNames = parseResult.GetValue schemaOption |> defaultIfNull [||]
    let tableNames = parseResult.GetValue tableOption |> defaultIfNull [||]

    let connectionUri = Uri(parseResult.GetRequiredValue uriArgument)
    let schemas =
      if not (Array.isEmpty schemaNames) then
        schemaNames |> Seq.map (fun schema -> { Schema.Default with Name = schema })
      else
        use connection = MySqlConnection.OfUri connectionUri
        let schemas = connection.GetSchemas()
        connection.Close()
        schemas

    try
      let directory = Directory.CreateDirectory (parseResult.GetRequiredValue destinationArgument).FullName
      for schema in schemas do
        let tables = tableNames |> Array.map (fun table -> { Table.Default with Name = table; Schema = schema.Name })
        let object = if tables.Length = 1 then tables[0].QualifiedName else schema.Name
        printn $"Exporting: {object}"
        this.ExportSqlDump(directory, connectionUri, schema, tables)
      0
    with ex ->
      eprintfn "%s" ex.Message
      1

  /// Exports the specified schema to a SQL dump into the specified directory.
  member private _.ExportSqlDump(directory: DirectoryInfo, connectionUri: Uri, schema: Schema, tables: Table array) =
    let object = if tables.Length = 1 then tables[0].QualifiedName else schema.Name
    let query = HttpUtility.ParseQueryString connectionUri.Query
    let userId, password =
      match connectionUri.UserInfo.Split(':', 2) |> Array.map Uri.UnescapeDataString with
      | [||] -> "root", ""
      | [| userId |] -> userId, ""
      | parts -> parts[0], parts[1]

    let arguments = ResizeArray<string> [
      $"""--default-character-set={query["charset"] |> defaultIfNull "utf8mb4"}"""
      $"--host={connectionUri.Host}"
      $"--password={password}"
      $"--port={if connectionUri.IsDefaultPort then 3306 else connectionUri.Port}"
      $"--result-file={Path.Join(directory.FullName, object)}.sql"
      $"--user={userId}"
    ]

    if not (LocalHosts |> Array.contains connectionUri.Host) then arguments.Add "--compress"
    arguments.Add schema.Name
    arguments.AddRange (tables |> Array.map _.Name)

    let startInfo = ProcessStartInfo("mysqldump", arguments, CreateNoWindow = true, RedirectStandardError = true)
    match Process.Start startInfo with
    | Null -> failwith ($"Command failed: {startInfo.FileName} {startInfo.Arguments}".TrimEnd())
    | NonNull disposable ->
      use startedProcess = disposable
      let stderr = startedProcess.StandardError.ReadToEnd().Trim()
      startedProcess.WaitForExit()
      if startedProcess.ExitCode <> 0 then failwith stderr
