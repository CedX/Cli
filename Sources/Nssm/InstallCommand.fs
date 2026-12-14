namespace Belin.Cli.Nssm

open Belin.Cli
open Belin.Which
open System
open System.CommandLine
open System.IO
open System.Management.Automation
open System.ServiceProcess

/// Registers a Windows service based on [NSSM](https://nssm.cc).
type InstallCommand() as this =
  inherit Command("install", "Register a Windows service based on NSSM.")

  /// The path to the root directory of the service to install.
  let pathArgument =
    Argument<DirectoryInfo>("path", Description = "The path to the root directory.",
      DefaultValueFactory = (fun _ -> DirectoryInfo Environment.CurrentDirectory)).AcceptExistingOnly()

  /// Value indicating whether to start the service after its registration.
  let startOption =
    Option<bool>("--start", [| "-s" |], Description = "Whether to start the service after its registration.")

  /// Gets application information for the specified command.
  let getApplicationInfo (command: string): ApplicationInfo option =
    ScriptBlock.Create("Get-Command $args[0]").Invoke [| command |]
    |> Seq.map (fun psObject -> psObject.BaseObject :?> ApplicationInfo)
    |> Seq.tryHead

  do
    this.Arguments.Add pathArgument
    this.SetAction this.Invoke

  /// The account used by the service as the logon account.
  // [<Parameter; Credential>]
  // member val Credential: PSCredential|null = null with get, set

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
      if ServiceProcess.serviceExists service.Manifest.Id then
        eprintfn $@"The service ""{service.Manifest.Id}"" already exists."
        3
      else
        let properties = dict [
          "AppDirectory", service.Path
          "AppEnvironmentExtra", $"{service.EnvironmentVariable}={service.Manifest.Environment}"
          "AppNoConsole", "1"
          "AppStderr", Path.Join(service.Path, @"Temp\Error.log")
          "AppStdout", Path.Join(service.Path, @"Temp\Output.log")
          "Description", service.Manifest.Description
          "DisplayName", service.Manifest.Name
          "Start", "SERVICE_AUTO_START"
        ]

        match which(service.Program).First with
        | None ->
          // let ex = FileNotFoundException $@"The program ""{service.Program}"" cannot be found."
          // ErrorRecord(ex, "FileNotFound", ErrorCategory.ObjectNotFound, service.Program) |> this.WriteError
          ()
        | Some applicationInfo ->
          let mutable programPath = applicationInfo
          if OperatingSystem.IsWindows() && Environment.Is64BitOperatingSystem && service.Is32Bit then
            programPath <- programPath.Replace(@"\Program Files\", @"\Program Files (x86)\")

          let nssmPath = which("nssm").First |> Option.defaultValue (NssmProgram.getPath Architecture.Current)
          NssmProgram.run nssmPath "install" service.Manifest.Id [programPath; service.EntryPoint]
          for entry in properties do NssmProgram.run nssmPath "set" service.Manifest.Id [entry.Key; entry.Value]

          // if this.Start.IsPresent then
          //   use serviceController = new ServiceController(service.Manifest.Id)
          //   ServiceProcess.startService serviceController

          // match this.Credential with
          // | Null -> ()
          // | NonNull credential ->
          //   let password = if credential.Password.Length > 0 then credential.GetNetworkCredential().Password else ""
          //   NssmProgram.run nssmPath "set" service.Manifest.Id ["ObjectName"; credential.UserName; password]

          // let created = if this.Start.IsPresent then "started" else "created"
          // printn $@"The service ""{service.Manifest.Id}"" has been successfully {created}."
          ()
        0
