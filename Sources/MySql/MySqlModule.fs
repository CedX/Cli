namespace Belin.Cli.MySql

open System.CommandLine

/// Manages the MariaDB/MySQL databases.
type MySqlModule(
  backup: BackupCommand,
  optimize: OptimizeCommand,
  restore: RestoreCommand,
  setCharset: SetCharsetCommand,
  setEngine: SetEngineCommand) as this =

  inherit Command("mysql", "Manage the MariaDB/MySQL databases.")
  do
    this.Subcommands.Add backup
    this.Subcommands.Add optimize
    this.Subcommands.Add restore
    this.Subcommands.Add setCharset
    this.Subcommands.Add setEngine
