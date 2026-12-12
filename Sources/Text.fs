namespace Belin.Cli

open System
open System.CommandLine
open System.IO
open System.Text
open System.Text.Json

/// Contains operations for working with text files.
module Text =

  /// The path to the resource directory.
  let private resources: string =
    typeof<Architecture>.Assembly.Location |> Path.GetDirectoryName |> fun name -> Path.Join(name, "Resources/Text")

  /// The list of binary file extensions.
  let private binaryExtensions: string array =
    Path.Join(resources, "BinaryExtensions.json") |> File.ReadAllText |> JsonSerializer.Deserialize<string array> |> defaultIfNull [||]

  /// The list of text file extensions.
  let private textExtensions: string array =
    Path.Join(resources, "TextExtensions.json") |> File.ReadAllText |> JsonSerializer.Deserialize<string array> |> defaultIfNull [||]

  /// Returns a value indicating whether the specified file should be excluded from the processing.
  let isExcludedFile (excludedFolders: string array) (file: FileInfo): bool =
    let mutable directory = file.Directory
    let mutable isExcluded = false

    while not isExcluded && not (isNull directory) do
      let folder = nonNull directory
      directory <- folder.Parent
      isExcluded <- excludedFolders |> Array.contains folder.Name

    isExcluded

  /// Reads the contents of the specified text file into a byte array.
  /// Returns `None` if the given file is a binary file.
  let readAllBytes (file: FileInfo): byte array option =
    let extension = file.Extension.ToLowerInvariant()
    if extension.Length > 0 && binaryExtensions |> Array.contains extension then
      None
    elif extension.Length > 0 && textExtensions |> Array.contains extension then
      let bytes = File.ReadAllBytes file.FullName
      if Array.isEmpty bytes then None else Some bytes
    else
      match File.ReadAllBytes file.FullName with
      | [||] -> None
      | bytes when Array.IndexOf(bytes, 0uy, 0, min bytes.Length 8_000) < 0 -> Some bytes
      | _ -> None

/// Converts the encoding of input files.
type TranscodeCommand() as this =
  inherit Command("transcode", "Convert the encoding of input files.")

  /// Specifies the path of the source file or directory.
  let pathArgument =
    Argument<FileSystemInfo>("path", Description = "The path to the source file or directory.")
      .AcceptExistingOnly()

  /// The destination encoding.
  let encodingOption = Option<string>(
    "--encoding", [| "-e" |], Description = "The destination encoding.",
    DefaultValueFactory = (fun _ -> Encoding.UTF8.WebName)).AcceptOnlyFromAmong(Encoding.Latin1.WebName, Encoding.UTF8.WebName)

  /// The list of folders to exclude from the processing.
  let excludeOption = Option<string array>(
    "--exclude", [| "-x" |], HelpName = "folder",
    Description = "The folders to exclude from the processing.",
    DefaultValueFactory = (fun _ -> [| ".git"; "fable_modules"; "node_modules"; "obj"; "ps_modules"; "vendor" |])).AcceptLegalFileNamesOnly()

  /// The pattern used to filter the list of files to be processed.
  let filterOption = Option<string>(
    "--filter", [| "-f" |], HelpName = "pattern",
    Description = "The pattern used to filter the list of files.")

  /// Value indicating whether to process the input path recursively.
  let recurseOption =
    Option<bool>("--recurse", [| "-r" |], Description = "Whether to process the input path recursively.")

  do
    this.Arguments.Add pathArgument
    this.Options.Add encodingOption
    this.Options.Add excludeOption
    this.Options.Add filterOption
    this.Options.Add recurseOption
    this.SetAction this.Invoke

  /// Invokes this command.
  member _.Invoke(parseResult: ParseResult): int =
    let targetEncoding = Encoding.GetEncoding(parseResult.GetRequiredValue encodingOption)
    let sourceEncoding = if targetEncoding = Encoding.Latin1 then Encoding.UTF8 else Encoding.Latin1

    let files =
      match parseResult.GetRequiredValue pathArgument with
      | :? DirectoryInfo as directory ->
        let searchPattern = parseResult.GetValue filterOption |> defaultIfNull "*"
        let searchOption = if parseResult.GetRequiredValue recurseOption then SearchOption.AllDirectories else SearchOption.TopDirectoryOnly
        directory.EnumerateFiles(searchPattern, searchOption)
      | :? FileInfo as file -> seq { file }
      | _ -> Seq.empty

    try
      let excludedFolders = parseResult.GetRequiredValue excludeOption
      for file in files |> Seq.filter (Text.isExcludedFile excludedFolders >> not) do
        match Text.readAllBytes file with
        | None -> ()
        | Some bytes ->
          printn $"Converting: {file}"
          File.WriteAllBytes(file.FullName, Encoding.Convert(sourceEncoding, targetEncoding, bytes))
      0
    with ex ->
      eprintfn "%s" ex.Message
      1
