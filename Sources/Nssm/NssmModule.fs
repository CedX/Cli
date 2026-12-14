namespace Belin.Cli.Nssm

open System.CommandLine

/// Registers a Web application as a Windows service.
type NssmModule(
  install: InstallCommand,
  remove: RemoveCommand) as this =

  inherit Command("nssm", "Register a Web application as a Windows service.")
  do
    this.Subcommands.Add install
    this.Subcommands.Add remove
