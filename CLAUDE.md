# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A single-window VB.NET WinForms desktop app (.NET 8, Windows-only) for managing a list of internal network devices. It loads/saves a CSV file (`ipnew.txt`), pings devices to track online status, scans an IP range to discover new devices, resolves hostnames/MACs, and syncs DHCP reservations with a TP-Link router. UI strings are English; the spec (`feature.md`, `tasks/`) is Russian.

## Unified Rules (canon)

- **Consumption model: REFERENCE.** The cross-project conventions (repo layout, docs, dev discipline, testing, git, agent usage) live in the SZA Unified Rules canon, installed as the `sza` Claude Code plugin from `github.com/SerZhyAle/sza-unified-rules` - start at its `rules/INVARIANTS.md`, then `rules/NEW_PROJECT_CHECKLIST.md`. Adoption is stamped in `.sza-canon.json`. This file keeps only this repo's **deltas and specifics**; it never re-authors a universal rule. Fix a universal rule in the canon, not here.
- **Overlay: A (Windows desktop) - source shape only; internal, unshipped tool.** DIVERGE from Overlay A distribution: this app is **not** released through GitHub Releases / winget / Microsoft Store. There is **no `publishing/` folder, no version stamp, and no frozen anchors** (nothing correlates an update to an install). Distribution is a local copy to the shared drop folder `C:\GD\tc\SZA\_APP` via `build.ps1 publish` (self-contained single-file `win-x64`). Source in `src/` (flat); no `tests/`.
- **Evidence ladder tops out at run-and-observe.** No automated tests, linter, or CI, so behaviour changes are proven only by running the app (`/verify`); see canon `TESTING_AND_QA.md` for the ladder.

## Build & run

```powershell
dotnet build internal_IP_manager.sln
dotnet run --project src/internal_IP_manager.vbproj
```

There are no tests, linter, or CI. Validation is manual: build, then run and exercise the toolbar. Requires the Windows desktop runtime (`net8.0-windows`, `UseWindowsForms`).

## Architecture

The app is essentially one form plus a few small support types. A single in-memory `DataTable` is the source of truth, bound to `DataGridView1`.

- **[Form1.vb](src/Form1.vb)** - all application logic, organized by the `TASK-N` comment banners that mirror `tasks/`:
  - CSV load/save (`LoadCsvFile`/`SaveCsvFile`), schema migration, dirty-state tracking (`isDataModified`) with save-on-close prompt.
  - Status indicator: `colStatus` is a synthetic grid column (not bound to data the user edits) colored in `CellFormatting` from the `Status` data column.
  - Async network ops: `RefreshOnlineStatusAsync` (ping existing rows) and `ScanNetworkAsync` (ping a parsed range, add new rows). Both throttle concurrency with `SemaphoreSlim(20)` and marshal all `DataTable`/UI mutations back via `BeginInvoke`/`Invoke`.
  - Sorting: text columns use `dataTable.DefaultView.Sort`; IP and MAC use `PhysicallySortRows` (rebuilds rows in sorted order) because they need natural numeric/normalized ordering, not string ordering.
- **[Columns.vb](src/Columns.vb)** (`Col` module) - the single source of truth for column names and the date format (`yyMMdd HH:mm`). **Always reference columns via `Col.*` constants**, never string literals. Several constants differ from their identifier (`Col.RowNum` = `"#"`, `Col.Mac` = `"MAC Address"`, `Col.ModifiedAt` = `"Updated At"`).
- **[AppSettings.vb](src/AppSettings.vb)** - JSON-serialized settings singleton (`AppSettings.Instance`), persisted to `%LocalAppData%\internal_IP_manager\settings.json`. Holds `IpRange` plus the router-sync settings (`RouterHost`, `RouterUser`, and the DPAPI-protected `RouterPasswordProtected`, CurrentUser scope). Note: this is the live settings store; the `My.Settings`/`Settings.settings` mechanism is explicitly removed from the project (see `.vbproj`).
- **[FormSettings.vb](src/FormSettings.vb)** - settings dialog. `ValidateIpRange` is the shared validator for the `A.B.C.S-E` range format (e.g. `192.168.1.1-225`); `Form1.ParseIpRange` expands a validated range into individual IPs.
- **[RouterClient.vb](src/RouterClient.vb)** - TP-Link Archer BE550 web client (login + DHCP lease/reservation read & write). The crypto handshake is verified-live and brittle (RSA PKCS#1 v1.5 / OAEP-SHA1, AES-CBC, HMAC-SHA256 request signing) - read the `CHANGELOG.md` TASK-6 notes before touching it.
- **[RouterSync.vb](src/RouterSync.vb)** - MAC-keyed merge of router DHCP state into the `DataTable` (sets `Col.Dhcp`, fills blank Name/MAC) and `ComputePushSet` (app-wins, never deletes).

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
- `/verify` - **the primary gate here**: run the app and observe PASS/FAIL with evidence.
  There are no automated tests, so behaviour changes (ping, scan, sort, CSV I/O) are only
  "done" after a real run, recorded as `expected | actual`.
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

- One ticket = `tasks/<ID>-<slug>.md`, `<ID>` = `TASK-N` (continue numbering past `TASK-5`).
  `/spec-tech` puts the tactical plan in a sibling folder `tasks/<ID>-<slug>/`.
- First line is `**Status:**`; lifecycle `Draft → Approved → Tactical → In Progress →
  Implemented → Verified` (+ `Partial`/`Broken`/`Block*`). Status comes from the code, never
  the filename. No time/effort estimates in ticket files (feature.md's hour table is legacy).

### Verification tags

- A temporary `Debug.WriteLine("TASK-N: <what this proves>")` may exist in source **iff**
  ticket `TASK-N` is currently in `BlockNeedUserTest`. Insert one at each changed-flow entry
  point when the ticket enters that status; remove every one when it leaves. Permanent logs
  must never embed a ticket id.

### Project facts (for the assistant)

- Source root: `src/` (flat; `.sln` stays at repo root). Build: `dotnet build internal_IP_manager.sln`.
  Run: `dotnet run --project src/internal_IP_manager.vbproj`. No test/lint commands.
- Logging: `Debug.WriteLine` only - never `MessageBox`/`Console` for diagnostics on shipped paths.
- File-size budget ~500 lines. `Form1.vb` is already well over (~650) - extract cohesive
  helpers when you touch it; keep `Form1` thin and push logic into helper/service types.
- Read-only zones: `bin/`, `obj/`, `.vs/`, and every `*.Designer.vb` (VS-generated - edit
  layout through the designer, not by hand).
- "No writes to the repo root" means **no scratch/backup artifacts at root** - they go to
  `tmp/` (git-ignored). Source files legitimately live at the root and may be edited.

### Code quality & validation

- Write clean from the start - anti-slop rules in `docs/CODE_QUALITY.md`.
- Match evidence to the change (`docs/VALIDATION.md`): grep < compile < run-and-observe.

### Persistent memory

- Claude Code's native per-project memory is already active for this repo - use it. Do **not**
  create an in-repo `memory/` (it would fork the store). Discipline: `docs/AGENT_MEMORY.md`.
