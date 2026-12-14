namespace Belin.Cli

open System.Diagnostics
open System.IO
open System.ServiceProcess

/// Contains operations for working with the NSSM program.
module NssmProgram =

  /// The path to the resource directory.
  let private resources: string =
    typeof<Architecture>.Assembly.Location |> Path.GetDirectoryName |> fun name -> Path.Join(name, "Resources/ServiceProcess")

  /// Returns the absolute path of the `nssm` program according to the specified process architecture.
  let getPath (architecture: Architecture): string =
    Path.GetFullPath($"nssm.{(string architecture).ToLowerInvariant()}.exe", resources)

  /// Runs a NSSM command.
  let run (nssmPath: string) (command: string) (service: string) (arguments: string seq) =
    let startInfo = ProcessStartInfo(nssmPath, Seq.append [command; service] arguments, CreateNoWindow = true, RedirectStandardError = true)
    match Process.Start startInfo with
    | Null -> failwith ($"Command failed: {startInfo.FileName} {startInfo.Arguments}".TrimEnd())
    | NonNull disposable ->
      use startedProcess = disposable
      let stderr = startedProcess.StandardError.ReadToEnd().Trim()
      startedProcess.WaitForExit()
      if startedProcess.ExitCode <> 0 then failwith stderr

/// Contains operations for working with service applications.
module ServiceProcess =

  /// Gets a value indicating whether a service with the specified identifier exists.
  let serviceExists (id: string): bool =
    ServiceController.GetServices() |> Array.exists (fun service -> service.ServiceName = id)

  /// Starts the service managed by the specified controller.
  let startService (serviceController: ServiceController) =
    if serviceController.Status = ServiceControllerStatus.Stopped then
      printn $@"Starting the ""{serviceController.ServiceName}"" service..."
      serviceController.Start()
      serviceController.WaitForStatus ServiceControllerStatus.Running

  /// Stops the service managed by the specified controller.
  let stopService (serviceController: ServiceController) =
    if serviceController.Status = ServiceControllerStatus.Running then
      printn $@"Stopping the ""{serviceController.ServiceName}"" service..."
      serviceController.Stop()
      serviceController.WaitForStatus ServiceControllerStatus.Stopped
