namespace Belin.Cli.Nssm

open Belin.Cli
open Belin.Which
open System
open System.CommandLine
open System.IO
open System.ServiceProcess

/// Unregisters a Windows service based on [NSSM](https://nssm.cc).
type RemoveCommand() as this =
  inherit Command("remove", "Unregister a Windows service based on NSSM.")

  /// The absolute path to the NSSM executable.
  let nssmPath = which("nssm").First |> Option.defaultValue (NssmProgram.getPath Architecture.Current)

  /// The path to the root directory of the service to remove.
  let pathArgument = Argument<DirectoryInfo>(
    "path", Description = "The path to the root directory.",
    DefaultValueFactory = (fun _ -> DirectoryInfo Environment.CurrentDirectory)).AcceptExistingOnly()

  do
    this.Arguments.Add pathArgument
    this.SetAction this.Invoke

  /// Invokes this command.
  member _.Invoke(parseResult: ParseResult): int =
    if not (OperatingSystem.IsWindows()) then
      eprintfn "This command only supports the Windows platform."; 1
    elif not Environment.IsPrivilegedProcess then
      eprintfn "You must run this command in an elevated prompt."; 2
    else
      let serviceId = ServiceFactory.newService (parseResult.GetRequiredValue(pathArgument).FullName) |> _.Manifest.Id
      if not (ServiceProcess.serviceExists serviceId) then
        eprintfn $@"The service ""{serviceId}"" does not exist."; 3
      else
        match this.RemoveService serviceId with
        | Error message -> eprintfn "%s" message; 4
        | Ok _ -> printn $@"The service ""{serviceId}"" has been successfully removed."; 0

  /// Removes the NSSM service with the specified identifier.
  member private _.RemoveService(id: string): Result<unit, string> =
    try
      use serviceController = new ServiceController(id)
      ServiceProcess.stopService serviceController
      NssmProgram.run nssmPath "remove" id ["confirm"]
      Ok ()
    with
      ex -> Error ex.Message
