namespace Belin.Cli.Nssm

open System.IO

/// Contains operations for creating service applications.
module ServiceFactory =

  /// Attempts to create a service based on the extension of the specified source file.
  let private tryCreateService (serviceDirectory: string) (sourceFile: string): Service option =
    match (Path.GetExtension sourceFile |> defaultIfNull "").ToLowerInvariant() with
    | ".cs" | ".csproj" | ".fs" | ".fsi" | ".fsproj" -> Some (DotNetService serviceDirectory)
    | ".cjs" | ".cts" | ".js" | ".mjs" | ".mts" | ".ts" -> Some (NodeService serviceDirectory)
    | ".psm1" | ".ps1" -> Some (PowerShellService serviceDirectory)
    | _ -> None

  /// Creates a new service from the specified application directory.
  let newService (path: string): Service =
    let service =
      Service.SourceFolders
      |> Seq.map (fun folder -> Path.Join(path, folder))
      |> Seq.filter Directory.Exists
      |> Seq.collect Directory.EnumerateFiles
      |> Seq.tryPick (tryCreateService path)

    match service with
    | Some object -> object
    | None -> failwith "The service type could not be determined."
