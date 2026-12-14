namespace Belin.Cli.Nssm

open Belin.Cli
open Belin.Which
open System
open System.CommandLine
open System.IO
open System.Net
open System.ServiceProcess

/// Registers a Windows service based on [NSSM](https://nssm.cc).
type InstallCommand() as this =
  inherit Command("install", "Register a Windows service based on NSSM.")

  /// The absolute path to the NSSM executable.
  let nssmPath = which("nssm").First |> Option.defaultValue (NssmProgram.getPath Architecture.Current)

  /// The path to the root directory of the service to install.
  let pathArgument = Argument<DirectoryInfo>(
    "path", Description = "The path to the root directory.",
    DefaultValueFactory = (fun _ -> DirectoryInfo Environment.CurrentDirectory)).AcceptExistingOnly()

  /// The name of the account used by the service as the logon account.
  let userOption =
    Option<string>("--user", [| "-u" |], Description = "The name of the service account.")

  /// The password of the account used by the service as the logon account.
  let passwordOption =
    Option<string>("--password", [| "-p" |], Description = "The password of the service account.")

  /// Value indicating whether to start the service after its registration.
  let startOption =
    Option<bool>("--start", Description = "Whether to start the service after its registration.")

  do
    this.Arguments.Add pathArgument
    this.Options.Add userOption
    this.Options.Add passwordOption
    this.Options.Add startOption
    this.SetAction this.Invoke

  /// Invokes this command.
  member _.Invoke(parseResult: ParseResult): int =
    if not (OperatingSystem.IsWindows()) then
      eprintfn "This command only supports the Windows platform."; 1
    elif not Environment.IsPrivilegedProcess then
      eprintfn "You must run this command in an elevated prompt."; 2
    else
      let service = ServiceFactory.newService (parseResult.GetRequiredValue(pathArgument).FullName)
      if ServiceProcess.serviceExists service.Manifest.Id then
        eprintfn $@"The service ""{service.Manifest.Id}"" already exists."; 3
      else
        let credential = NetworkCredential(parseResult.GetValue userOption, parseResult.GetValue passwordOption)
        let start = parseResult.GetRequiredValue startOption
        match this.InstallService(service, credential, start) with
        | Error message -> eprintfn "%s" message; 4
        | Ok _ ->
          let created = if start then "started" else "created"
          printn $@"The service ""{service.Manifest.Id}"" has been successfully {created}."; 0

  /// Installs the specified NSSM service.
  member private _.InstallService(service: Service, ?credential: NetworkCredential, ?start: bool): Result<unit, string> =
    try
      match which(service.Program).First with
      | None -> Error $@"The program ""{service.Program}"" cannot be found."
      | Some path ->
        let mutable programPath = path
        if OperatingSystem.IsWindows() && Environment.Is64BitOperatingSystem && service.Is32Bit then
          programPath <- programPath.Replace(@"\Program Files\", @"\Program Files (x86)\")

        if String.IsNullOrWhiteSpace service.Manifest.Environment then service.Manifest.Environment <- "Production"
        NssmProgram.run nssmPath "install" service.Manifest.Id [programPath; service.EntryPoint]
        for entry in service.NssmSettings do NssmProgram.run nssmPath "set" service.Manifest.Id [entry.Key; entry.Value]

        let credential = defaultArg credential (NetworkCredential())
        if not (String.IsNullOrWhiteSpace credential.UserName) then
          let userName = if credential.Domain.Length > 0 then $"{credential.Domain}\\{credential.UserName}" else credential.UserName
          NssmProgram.run nssmPath "set" service.Manifest.Id ["ObjectName"; userName; credential.Password]

        if defaultArg start false then
          use serviceController = new ServiceController(service.Manifest.Id)
          ServiceProcess.startService serviceController

        Ok ()
    with
      ex -> Error ex.Message
