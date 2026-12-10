# <img src="assets/identity/out/readme.svg" alt="" width="32" height="32"> IP Manager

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
- **Settings** - a page rail on the left: General (theme, language, input, interface size, text
  size, scan range), Router (address, login, password) and About. OK keeps the changes of every
  page, Cancel drops them, and moving between pages changes nothing. Stored in
  `%LocalAppData%\internal_IP_manager\settings.json`; the router password only under DPAPI.
- **Appearance** - System, Light or Dark theme, live in every window, with a Windows
  high-contrast theme always winning; Normal, Large and Very large interface sizes; a separate
  text size; a mouse-and-keyboard or touch input profile. Commands carry an icon before their
  caption, fit their content and wrap whole when the window is narrow.
- **About** - what the program is, its running version, licence, privacy statement, its own
  files and **Export diagnostics..**: one local zip of counts, versions and which settings are
  set, with no device list, address, login or password in it, saved where you choose and sent
  nowhere.
- **Help** - F1 or the `?` button in the top-right corner of a window explains it: a numbered
  layer over the window, one entry per element, in English, with no network. The layer shows the
  IP Manager mark and repeats the window's command icons beside their explanations. Close it
  with Esc, F1 or a click outside. `build.ps1 check` checks the windows and command icons against
  their help entries.

## Install

### Windows (WinGet, x64)

```powershell
winget install --id SerZhyAle.InternalIPManager --exact
```

### Portable ZIP (GitHub Releases)

Download `internal_IP_manager-<version>-win-x64.zip` and its matching `.sha256` sidecar from
[GitHub Releases](https://github.com/SerZhyAle/internal_IP_manager/releases/latest), extract
`internal_IP_manager.exe`, `LICENSE` and `THIRD-PARTY-NOTICES.txt`, and run `internal_IP_manager.exe`.
Documentation and privacy policy: <https://serzhyale.github.io/internal_IP_manager/>.

## Requirements

- Windows (x64)
- Building from source only: [.NET 8 SDK](https://dotnet.microsoft.com/download) with the Windows Desktop runtime
  (`net8.0-windows`, WinForms). Public release ZIPs are self-contained and require no pre-installed .NET runtime.

## Build & run

Using the .NET CLI:

```powershell
dotnet build internal_IP_manager.sln
dotnet run --project src/internal_IP_manager.vbproj
```

Or the helper script (thin wrapper over the `dotnet` CLI):

```powershell
.\build.ps1 check                                 # fast static checks (<= 5 s)
.\build.ps1                                       # build (Debug)
.\build.ps1 run                                   # build + run
.\build.ps1 rebuild                               # clean + build
.\build.ps1 package -Tag v26.1125.1500            # pinned win-x64 release ZIP + .sha256 -> tmp/release/
.\build.ps1 publish -Configuration Release        # private drop copy -> C:\GD\tc\SZA\_APP
```

There are no automated unit tests. Fast static checks run via `build.ps1 check`; full build and
run-and-observe validation run during release pre-flight.

## Project structure

```
internal_IP_manager.sln      Solution (references src/internal_IP_manager.vbproj)
build.ps1                    build / run / clean / publish / package / check helper
publishing/                  Public release docs and WinGet manifests (publishing/winget/)
site/                        Static GitHub Pages documentation and privacy policy
scripts/check-help.ps1       help gate, run by `build.ps1 check`
scripts/version-stamp.ps1    PACKAGE-VERSIONING 0.10 validator and self-test
scripts/stamp-winget.ps1     single-pin CRLF stamper for publishing/winget/*.yaml
scripts/check-release-surfaces.ps1  static gate for site/, WinGet manifests, notices and clean ipnew.txt
scripts/build-identity.ps1   generate the product artwork and its manifest (use PowerShell 7 with -Sta)
assets/identity/             SVG master, generated artwork and identity manifest
ipnew.txt                    Header-only CSV template (zero device rows)
README.md  LICENSE  THIRD-PARTY-NOTICES.txt   Project docs, MIT license and third-party notices
src/                         Application source
  Form1.vb                   Main window (UI, CSV I/O, async ping/scan, sorting)
  DeviceListStore.vb         Per-user device-list path resolution (with legacy private-drop fallback)
  Columns.vb                 Column-name and date-format constants (single source of truth)
  AppSettings.vb             JSON settings singleton
  FormSettings.vb            Settings window (rail, pages, Cancel then OK) + shared IP-range validator
  Settings*.vb  AboutPage.vb Settings rail, General and Router pages, About page
  UiTokens.vb  Theme.vb      Size tokens (profile, interface and text size) and the live theme
  Palette.vb  SvgGlyph.vb    Colour roles (light and dark) and the catalog glyph renderer, glyphs/
  Command*.vb                Main command row and its renderer
  DiagnosticReport.vb        About > Export diagnostics (local zip, redacted)
  UiTiming.vb  UiCapture.vb  Page-switch timings; the --capture evidence harness
  Help*.vb  help-map.json    In-app help: resolver, layer, text, glyph, embedded help map
  ApplicationEvents.vb       VB "My" application events
  My Project/                VB application framework files
  internal_IP_manager.vbproj Project file
docs/                        Engineering & process docs (including docs/SECURITY.md and docs/releases/)
tasks/                       Spec tickets (gitignored)
feature.md                   Original feature spec (Russian)
```

## Data file

- **Public / WinGet packages** store the device list at `%LocalAppData%\internal_IP_manager\ipnew.txt`
  beside `settings.json`, so launching from any working directory sees the same list and settings.
- **Legacy private drops** that already have `ipnew.txt` beside `internal_IP_manager.exe` (or in the
  working directory) continue using that file automatically.
- **Migrating a private list to a public package:** if `%LocalAppData%\internal_IP_manager\ipnew.txt`
  does not exist, copy your private `ipnew.txt` to that path before saving in the public build.
  If a list already exists there, keep it and back up both lists before combining them.
- The tracked `ipnew.txt` in the repository is header-only (zero device rows); the loader reconciles
  legacy headers automatically on load.

## License & Notices

[MIT](LICENSE) - see [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) for bundled .NET runtime and Material Icons notices.
