namespace Belin.Cli.Nssm

open Belin.Cli
open System.Collections
open System.IO
open System.Text.Json
open System.Xml
open System.Xml.Serialization

/// Provides information about a web application.
[<XmlRoot "Configuration">]
type ApplicationManifest() =

  /// Creates a new application manifest from the specified dictionary.
  static let ofDictionary (dictionary: IDictionary) = ApplicationManifest(
    Description = (match dictionary["Description"] with :? string as value -> value | _ -> ""),
    Environment = (match dictionary["Environment"] with :? string as value -> value | _ -> ""),
    Id = (match dictionary["Id"] with :? string as value -> value | _ -> ""),
    Name = (match dictionary["Name"] with :? string as value -> value | _ -> "")
  )

  /// The application description.
  member val Description = "" with get, set

  /// The application environment.
  member val Environment = "" with get, set

  /// The application identifier.
  member val Id = "" with get, set

  /// The application name.
  member val Name = "" with get, set

  /// Reads the application manifest located at the specified path.
  static member Read(path: string): ApplicationManifest =
    let manifest =
      match (Path.GetExtension path |> defaultIfNull "").ToLowerInvariant() with
      | ".config" | ".xml" ->
        use xmlReader = XmlReader.Create path
        XmlSerializer(typeof<ApplicationManifest>).Deserialize xmlReader :?> ApplicationManifest|null
      | ".json" -> JsonSerializer.Deserialize<ApplicationManifest>(File.ReadAllText path, JsonSerializerOptions.Web)
      | ".psd1" -> path |> Automation.parsePowerShellDataFile |> Result.defaultValue (Hashtable()) |> ofDictionary
      | _ -> null

    manifest |> defaultIfNull (ApplicationManifest())
