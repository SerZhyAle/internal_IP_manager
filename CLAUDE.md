# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A single-window VB.NET WinForms desktop app (.NET 8, Windows-only) for managing a list of internal network devices. It loads/saves a CSV file (`ipnew.txt`), pings devices to track online status, scans an IP range to discover new devices, resolves hostnames/MACs, and syncs DHCP reservations with a TP-Link router. UI strings are English; the spec (`feature.md`, `tasks/`) is Russian.

## Unified Rules (canon)

- **Consumption model: REFERENCE.** The cross-project conventions (repo layout, docs, dev discipline, testing, git, agent usage) live in the SZA Unified Rules canon, installed as the `sza` Claude Code plugin from `github.com/SerZhyAle/sza-unified-rules` - start at its `rules/INVARIANTS.md`, then `rules/NEW_PROJECT_CHECKLIST.md`. Adoption is stamped in `.sza-canon.json`. This file keeps only this repo's **deltas and specifics**; it never re-authors a universal rule. Fix a universal rule in the canon, not here.
- **Shared contracts catalog:** lives outside repositories at `P:\Contracts` (canon `CONTRACTS.md` §2). Local pointers live in `docs/contracts/`, indexed by `docs/contracts/README.md`.
- **Overlay: A (Windows desktop) - portable ZIP (`github` + `winget`) plus private drop.** Public releases ship a self-contained single-file `win-x64` portable ZIP (`internal_IP_manager-<version>-win-x64.zip` + `.sha256`) on GitHub Releases (`SerZhyAle/internal_IP_manager`) and WinGet (`SerZhyAle.InternalIPManager`, manifests in `publishing/winget/`), pinned to one `PACKAGE-VERSIONING` 0.10 dotted release tag (`vYY.MMDD.HHmm`) via `build.ps1 package -Tag <v...>`. Dedicated static docs and privacy pages live in `site/` (deployed by `.github/workflows/pages.yml` to `https://serzhyale.github.io/internal_IP_manager/`). The legacy private copy to `C:\GD\tc\SZA\_APP` via `build.ps1 publish` stays supported. Microsoft Store / MSIX is out of scope. Source in `src/` (flat); no `tests/`.
- **Evidence ladder stops at 5 seconds between releases.** Per canon `TESTING_AND_QA.md` §2, between releases no full build and no check above 5 seconds runs. Fast checks (grep, reading the diff, `.\build.ps1 check`) prove changes between releases; slow rungs (full build, `/verify` run-and-observe) belong to the release pre-flight and are skipped with a `RELEASE` audit outcome naming the command the release will run ("not built, not tested until the release").

## Build & run

### Between releases (fast tier only, <= 5 s)

```powershell
pwsh -File .\build.ps1 check   # fast static checks (probes, Col.*, Palette, help map, version-stamp self-test, release surfaces)
```

Between releases only fast checks run (canon `TESTING_AND_QA.md` §2). No full build, no app run.

### Release pre-flight & shipping (release tier, > 5 s)

```powershell
pwsh -File .\build.ps1 rebuild                          # clean + full build
/verify --build                                         # run-and-observe smoke with scenarios of released tickets
pwsh -File .\build.ps1 package -Tag vYY.MMDD.HHmm       # pinned self-contained win-x64 ZIP + SHA-256 -> tmp/release/
pwsh -File .\scripts\stamp-winget.ps1 -Tag vYY.MMDD.HHmm -Sha256 <SHA256>  # stamp publishing/winget/*.yaml (CRLF)
pwsh -File .\build.ps1 publish -Configuration Release   # legacy private drop copy to C:\GD\tc\SZA\_APP
```

Successful `build`, `rebuild`, `publish`, `package`, and `run` invocations record the last build in `docs/releases/` (`RELEASE-LEDGER`, warn-only on failure); authorized public releases record channel events via `release-ledger publish`.

There are no automated tests, linter, or CI. Validation is manual: fast checks between releases, full build and run-and-observe during release pre-flight. Requires the Windows desktop runtime (`net8.0-windows`, `UseWindowsForms`).

## Architecture

The app is essentially one form plus a few small support types. A single in-memory `DataTable` is the source of truth, bound to `DataGridView1`.

- **[Form1.vb](src/Form1.vb)** - all application logic, organized by the `TASK-N` comment banners that mirror `tasks/`:
  - CSV load/save (`LoadCsvFile`/`SaveCsvFile`), schema migration, dirty-state tracking (`isDataModified`) with save-on-close prompt.
  - Status indicator: `colStatus` is a synthetic grid column (not bound to data the user edits) colored in `CellFormatting` from the `Status` data column.
  - Async network ops: `RefreshOnlineStatusAsync` (ping existing rows) and `ScanNetworkAsync` (ping a parsed range, add new rows). Both throttle concurrency with `SemaphoreSlim(20)` and marshal all `DataTable`/UI mutations back via `BeginInvoke`/`Invoke`.
  - Sorting: text columns use `dataTable.DefaultView.Sort`; IP and MAC use `PhysicallySortRows` (rebuilds rows in sorted order) because they need natural numeric/normalized ordering, not string ordering.
- **[Columns.vb](src/Columns.vb)** (`Col` module) - the single source of truth for column names and the date format (`yyMMdd HH:mm`). **Always reference columns via `Col.*` constants**, never string literals. Several constants differ from their identifier (`Col.RowNum` = `"#"`, `Col.Mac` = `"MAC Address"`, `Col.ModifiedAt` = `"Updated At"`).
- **[DeviceListStore.vb](src/DeviceListStore.vb)** - public and WinGet packages use `%LocalAppData%\internal_IP_manager\ipnew.txt`. Legacy private drops can keep a list beside the resolved executable or in the working directory.
- **[AppSettings.vb](src/AppSettings.vb)** - JSON-serialized settings singleton (`AppSettings.Instance`), persisted to `%LocalAppData%\internal_IP_manager\settings.json`. Holds `IpRange` plus the router-sync settings (`RouterHost`, `RouterUser`, and the DPAPI-protected `RouterPasswordProtected`, CurrentUser scope). Note: this is the live settings store; the `My.Settings`/`Settings.settings` mechanism is explicitly removed from the project (see `.vbproj`).
- **[FormSettings.vb](src/FormSettings.vb)** - settings window (rail, pages, Cancel then OK; `LoadFrom`/`CommitTo` are its only bridge to `AppSettings`). `ValidateIpRange` is the shared validator for the `A.B.C.S-E` range format (e.g. `192.168.1.1-225`); `Form1.ParseIpRange` expands a validated range into individual IPs.
- **[RouterClient.vb](src/RouterClient.vb)** - TP-Link Archer BE550 web client (login + DHCP lease/reservation read & write). The crypto handshake is verified-live and brittle (RSA PKCS#1 v1.5 / OAEP-SHA1, AES-CBC, HMAC-SHA256 request signing) - read the `CHANGELOG.md` TASK-6 notes before touching it.
- **[RouterSync.vb](src/RouterSync.vb)** - MAC-keyed merge of router DHCP state into the `DataTable` (sets `Col.Dhcp`, fills blank Name/MAC) and `ComputePushSet` (app-wins, never deletes).
- **[UserMessages.vb](src/UserMessages.vb)** - the one factory for failure dialogs (`UserMessages.ShowError`): headline = what happened + one next step, the exception text only as secondary "Details". Never put `ex.Message` in a headline.
- **[Palette.vb](src/Palette.vb)** - every colour role as a light and dark pair, resolved through the current theme (system colours in high contrast). **Always reference colours via `Palette.*`**, never hex literals; `build.ps1 check` fails on a colour literal elsewhere.
- **UI foundation** (TASK-9, `docs/UI_DESIGN.md`): **[UiTokens.vb](src/UiTokens.vb)** is the one size resolver (input profile, interface size, text size, DPI) - no component carries its own size number; **[Theme.vb](src/Theme.vb)** applies System/Light/Dark live to every attached window; **[CommandRow.vb](src/CommandRow.vb)** + `CommandRenderer.vb` style the main command row; the settings window is **[FormSettings.vb](src/FormSettings.vb)** + `SettingsRail.vb` + `SettingsPages.vb` + `AboutPage.vb`; `DiagnosticReport.vb` is the About export; `UiTiming.vb` keeps page-switch samples; `UiCapture.vb` is the `--capture <folder>` evidence harness (release tier).
- **In-app help** (`CONTEXT-HELP`, layer form, English only): **[help-map.json](src/help-map.json)** is the help map (one row per window class, embedded in the exe), **[HelpContent.vb](src/HelpContent.vb)** holds the help text, **[HelpAsk.vb](src/HelpAsk.vb)** is the one resolver (F1 at the window, the `?` button), **[HelpLayer.vb](src/HelpLayer.vb)** draws the layer, `HelpMap.vb` reads the map, `SvgGlyph.vb` draws the shared catalog glyphs, `app.help` among them. A new window needs a map row and `HelpContent` entries; `scripts/check-help.ps1` (run by `build.ps1 check`) fails without them. Windows carry only the one-line hook from `HelpAsk`.
- **[docs/SECURITY.md](docs/SECURITY.md)** - the permission and network inventories and the untrusted-input result; update it in the same change that adds a network call, a child process or a file location.

## Conventions & gotchas

- **CSV/schema is self-healing.** On load, `MigrateColumnName` renames legacy headers (e.g. `IP`→`IP4`, `MAC`→`MAC Address`) and `InitDefaultSchema` adds any missing columns. So the on-disk `ipnew.txt` header may legitimately differ from / be a subset of the current schema - don't "fix" the file to match; the code reconciles it. All fields are written quoted and typed as `String`.
- **UI thread discipline.** Any code touching `dataTable` or controls from inside an async/`Task` lambda must go through `Me.Invoke`/`Me.BeginInvoke` - follow the existing pattern when adding network work.
- **`PhysicallySortRows` preserves `isDataModified`** deliberately (sorting shouldn't mark data dirty even though it rebuilds rows). Preserve that behavior if you touch it.
- Designer files (`*.Designer.vb`) are generated by Visual Studio; edit control layout there only if you understand the WinForms designer round-trip, otherwise edit via the `.vb` code-behind.
- `tasks/TASK-*.md` and `feature.md` are the original spec (Russian). They describe intended behavior and task dependencies - consult them when extending a feature, but the code is ahead of / authoritative over the spec.

## AI assistant working method

The universal operating contract (autonomy, evidence-over-confidence, cost/parallelism,
communication, memory discipline) lives in the canon: `Unified_Rules/AI_USAGE.md`. Only the
repo-specific deltas are below. In-repo supporting docs (`docs/`) are the local process detail.

### Skill routing (`.claude/commands/`)

- `/quick` - trivial edit (one string/constant/label). No spec, no build gate.
- `/fix` - narrow, well-understood bug. Local validation only.
- `/verify` - **release-tier gate** (pre-flight before `build.ps1 publish`, or on explicit owner request): run the app and observe PASS/FAIL with evidence. Between releases, skipped with a `RELEASE` audit outcome naming the command the release will run ("not built, not tested until the release").
- `/review` - correctness + anti-slop pass on the current diff.
- `/git` - branching, staging, commit grouping.

Spec pipeline (imported from the Universal Agent Kit):

- `/research` - investigate before any non-trivial change; ticket-bound runs persist
  findings under `tasks/<ID>-<slug>/research/`.
- `/spec` - strategic *what/why* for a feature (no class names, no paths).
- `/spec-tech` - break an approved spec into phased, statically verifiable steps.
- `/spec-dev` - execute the plan one step at a time, a check per step.
- `/spec-check` - audit implementation vs spec; set `Status:` from reality.
- `/spec-fix` - apply the audit's mechanical action items, then re-audit.
- `/ui-clarify` - resolve user-facing (WinForms) ambiguity before building.
- `/park` - capture an out-of-scope finding as a stub and return to the active task.

### Tickets (extends the existing `tasks/` convention)

- One ticket = `tasks/<ID>_<slug>.md`, `<ID>` = `INTIPM-####` (legacy closed tickets keep `TASK-####`).
  `/spec-tech` puts the tactical plan in a sibling folder `tasks/<ID>-<slug>/`.
- First line is `**Status:**`; lifecycle `Draft → Approved → Tactical → In Progress →
  Implemented → Verified` (+ `Partial`/`Broken`/`Block*`). Status comes from the code, never
  the filename. No time/effort estimates in ticket files (feature.md's hour table is legacy).

### Verification tags

- A temporary `Debug.WriteLine("INTIPM-####: <what this proves>")` may exist in source **iff**
  ticket `INTIPM-####` is currently in `BlockNeedUserTest`. Insert one at each changed-flow entry
  point when the ticket enters that status; remove every one when it leaves. Permanent logs
  must never embed a ticket id.

### Project facts (for the assistant)

- Source root: `src/` (flat; `.sln` stays at repo root). Fast check: `pwsh -File .\build.ps1 check` (under 1 s). Release build: `dotnet build internal_IP_manager.sln` / `.\build.ps1 rebuild`. Release run: `dotnet run --project src/internal_IP_manager.vbproj`. No test/lint commands.
- Logging: `Debug.WriteLine` only - never `MessageBox`/`Console` for diagnostics on shipped paths.
- File-size budget ~500 lines. `Form1.vb` is already well over (~650) - extract cohesive
  helpers when you touch it; keep `Form1` thin and push logic into helper/service types.
- Read-only zones: `bin/`, `obj/`, `.vs/`, and every `*.Designer.vb` (VS-generated - edit
  layout through the designer, not by hand).
- "No writes to the repo root" means **no scratch/backup artifacts at root** - they go to
  `tmp/` (git-ignored). Source files legitimately live at the root and may be edited.

### Code quality & validation

- Write clean from the start - anti-slop rules in `docs/CODE_QUALITY.md`.
- Match evidence to the change (`docs/VALIDATION.md`): between releases, ladder stops at 5 s (grep, reading diff, `.\build.ps1 check`). Full build and run-and-observe are release-tier.
- Measured checks:
  | Check | Tier | Time | Date | How measured |
  | --- | --- | --- | --- | --- |
  | `pwsh -File .\build.ps1 check` | Fast | 0.44 s | 2026-11-12 | Direct call (`Stopwatch`), includes `scripts/check-help.ps1` |
  | Diff inspection & grep | Fast | < 0.1 s | 2026-11-11 | Direct grep / inspection |
  | `dotnet build internal_IP_manager.sln` | Release | > 5 s | 2026-10-29 | Dotnet CLI compile (release pre-flight only) |
  | `/verify` (run-and-observe) | Release | > 5 s | 2026-10-29 | Interactive GUI execution (release pre-flight only) |
  | `.\build.ps1 rebuild` | Release | > 5 s | 2026-10-29 | Clean + build (release pre-flight only) |
  | `.\build.ps1 publish` | Release | > 5 s | 2026-10-29 | Publish single-file + deploy (release shipping only) |

### Persistent memory

- Claude Code's native per-project memory is already active for this repo - use it. Do **not**
  create an in-repo `memory/` (it would fork the store). Discipline: `docs/AGENT_MEMORY.md`.
