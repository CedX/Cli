namespace Belin.Cli.Nssm

open Belin.Cli
open Belin.Which
open System
open System.CommandLine
open System.IO
open System.Management.Automation
open System.ServiceProcess

/// Unregisters a Windows service based on [NSSM](https://nssm.cc).
type RemoveCommand() as this =
  inherit Command("remove", "Unregister a Windows service based on NSSM.")

  /// The path to the root directory of the service to remove.
  let pathArgument =
    Argument<DirectoryInfo>("path", Description = "The path to the root directory.",
      DefaultValueFactory = (fun _ -> DirectoryInfo Environment.CurrentDirectory)).AcceptExistingOnly()

  /// Gets application information for the specified command.
  let getApplicationInfo (command: string): ApplicationInfo option =
    ScriptBlock.Create("Get-Command $args[0]").Invoke [| command |]
    |> Seq.map (fun psObject -> psObject.BaseObject :?> ApplicationInfo)
    |> Seq.tryHead

  /// The absolute path to the NSSM executable.
  let nssmPath =
    getApplicationInfo "nssm"
    |> Option.map (fun applicationInfo -> applicationInfo.Path)
    |> Option.defaultValue (NssmProgram.getPath Architecture.Current)

  do
    this.Arguments.Add pathArgument
    this.SetAction this.Invoke

  /// Invokes this command.
  member _.Invoke(parseResult: ParseResult): int =
    if not (OperatingSystem.IsWindows()) then
      eprintfn "This command only supports the Windows platform."
      1
    elif not Environment.IsPrivilegedProcess then
      eprintfn "You must run this command in an elevated prompt."
      2
    else
      let service = ServiceFactory.newService (parseResult.GetRequiredValue(pathArgument).FullName)
      if not (ServiceProcess.serviceExists service.Manifest.Id) then
        eprintfn $@"The service ""{service.Manifest.Id}"" does not exist."
        3
      else
        use serviceController = new ServiceController(service.Manifest.Id)
        ServiceProcess.stopService serviceController
        NssmProgram.run nssmPath "remove" service.Manifest.Id ["confirm"]
        printn $@"The service ""{service.Manifest.Id}"" has been successfully removed."
        0
