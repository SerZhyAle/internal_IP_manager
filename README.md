# internal_IP_manager

A single-window VB.NET WinForms desktop app (.NET 8, Windows-only) for managing a list of
internal network devices. It loads/saves a CSV file (`ipnew.txt`), pings devices to track
online status, scans an IP range to discover new devices, and resolves hostnames/MAC
addresses.

## Features

- **Device list** - a `DataGridView` backed by an in-memory `DataTable` (the source of truth),
  persisted to `ipnew.txt` (CSV). The schema is self-healing: legacy headers are migrated and
  missing columns are added on load.
- **Online status** - a colored status indicator column; "Refresh Online" pings every device
  asynchronously and updates its state.
- **Network scan** - "Add by IP" expands a configured range (`A.B.C.S-E`, e.g.
  `192.168.1.1-225`) and adds newly discovered devices.
- **Sorting** - text columns sort via the data view; IP and MAC use natural numeric/normalized
  ordering.
- **Settings** - an IP range stored in `%LocalAppData%\internal_IP_manager\settings.json`.

## Requirements

- Windows
- [.NET 8 SDK](https://dotnet.microsoft.com/download) with the Windows Desktop runtime
  (`net8.0-windows`, WinForms)

## Build & run

Using the .NET CLI:

```powershell
dotnet build internal_IP_manager.sln
dotnet run --project src/internal_IP_manager.vbproj
```

Or the helper script (thin wrapper over the `dotnet` CLI):

```powershell
.\build.ps1            # build (Debug)
.\build.ps1 run        # build + run
.\build.ps1 rebuild    # clean + build
.\build.ps1 publish -Configuration Release   # self-contained win-x64 single file → tmp/publish
```

There are no automated tests or CI. Validation is manual: build, then run and exercise the
toolbar (ping, scan, sort, CSV load/save).

## Project structure

```
internal_IP_manager.sln      Solution (references src/internal_IP_manager.vbproj)
build.ps1                    build / run / clean / publish helper
ipnew.txt                    CSV data file loaded at runtime (created if missing)
README.md  LICENSE           Project docs and license
src/                         Application source
  Form1.vb                   All application logic (UI, CSV I/O, async ping/scan, sorting)
  Columns.vb                 Column-name and date-format constants (single source of truth)
  AppSettings.vb             JSON settings singleton
  FormSettings.vb            Settings dialog + shared IP-range validator
  ApplicationEvents.vb       VB "My" application events
  My Project/                VB application framework files
  internal_IP_manager.vbproj Project file
docs/                        Engineering & process docs
tasks/                       Spec tickets (TASK-N)
feature.md                   Original feature spec (Russian)
```

## Data file

`ipnew.txt` is a quoted CSV read from / written to the working directory at runtime. The app
creates it if it is missing, so the file checked into the repo is sample/seed data - the
loader reconciles its header with the current schema, so it may legitimately differ from the
in-code schema.

## License

[MIT](LICENSE)
