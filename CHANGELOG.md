# Changelog

## [Unreleased]

## [26.1210.1019] - 26-12-10 10:19

First public release of IP Manager: a portable Windows x64 ZIP on GitHub Releases and the WinGet package
`SerZhyAle.InternalIPManager`.

- Keep a list of your local network devices (IP, MAC address, name, group, description) in one CSV file.
- Check which devices are online with one click; a blank host name or MAC address of an online device is filled in.
- Scan an IPv4 range to add new devices, and sort IP and MAC columns in natural order.
- Sync DHCP leases and reservations with a TP-Link router: the app list wins and nothing is deleted.
- System, light and dark themes, interface and text sizes, built-in help (F1) and a diagnostics export in About.
- Self-contained: no .NET install needed. The device list and settings live under `%LocalAppData%\internal_IP_manager`.

### INTIPM-0023 - Prepare IP Manager for public installation

- The portable ZIP and WinGet package use the same device list from every launch folder. The private-list migration preserves an existing public list.

### INTIPM-0018 - Fix document registry validation

- The canon validator accepts the private documentation registry. Each document keeps its existing update triggers.

### INTIPM-0017 - Unify IP Manager artwork

- IP Manager uses the same mark in Explorer, the main title bar, About, built-in help and the README. Help shows the same command icons as the windows it explains.

### TASK-14 - Adopt the release ledger (RELEASE-LEDGER 0.2)
- `docs/releases/channels.json`, `docs/releases/RELEASES.md` - initialize release ledger (`app` package, `channels: []` per `.sza-canon.json` and no git remote).
- `build.ps1` - hook `build`, `rebuild`, `publish`, and `run` to invoke `release-ledger build` on success (warns on failure/missing plugin, never fails the build).
- `docs/contracts/RELEASE-LEDGER.md`, `docs/contracts/README.md`, `docs/DOCUMENT_REGISTRY.jsonl` - add `RELEASE-LEDGER` contract pointer and registry records; add `internal-ip` `RELEASE-LEDGER` row (`partial 0.2`) in the shared contracts catalog (`_meta/REGISTRY.md`).

### TASK-9 - Unified UI contracts (BUTTONS, UI-SIZING, SETTINGS-NAVIGATION, WINDOWS-UI, APP-SETTINGS)
- `src/UiTokens.vb`, `src/Palette.vb`, `src/Theme.vb`, `src/SvgGlyph.vb`, `src/glyphs/` - one token resolver (input profile, interface size, text size, DPI), light and dark colour roles, the live System/Light/Dark theme with high contrast winning, and the catalog glyph renderer; `HelpGlyph.vb` removed.
- `src/CommandRow.vb`, `src/CommandRenderer.vb`, `src/Form1.vb` - the main command row: glyph before caption, content-fit widths with the busy caption reserved, whole-command wrapping, equal row height, Ctrl+S through the Save command; per-monitor DPI.
- `src/FormSettings.vb`, `src/SettingsRail.vb`, `src/SettingsPages.vb`, `src/AboutPage.vb` - the settings window becomes a start-side rail (General, Router, About last) with one content pane, the help button at the end of its first row and the answers Cancel then OK; the window rectangle stays fixed across pages; the last page reopens.
- `src/DiagnosticReport.vb` - About > Export diagnostics: one local zip (`environment.txt`, `report.txt`) of counts and settings state, redacted by content, at a user-chosen path.
- `src/UiTiming.vb`, `src/UiCapture.vb`, `src/ApplicationEvents.vb` - page-switch samples for the report; the `--capture <folder>` harness (PNG captures, geometry and contrast report, exit 1 on a failed line).
- `build.ps1` - `check` fails on a colour literal outside `Palette.vb`.
- `docs/UI_DESIGN.md`, `docs/SECURITY.md`, `docs/contracts/` - permanent variants and inventories; the export, the registry read of the system theme and the title-bar call in the security inventory.

### TASK-0 - Toolbar and responsive layout
- `src/Form1.Designer.vb` - add `toolStripMain` (docked Top), relocate Save button from separate `Button` into `tsbSave` (`ToolStripButton`), anchor `DataGridView1` to all four borders (`Top Or Bottom Or Left Or Right`) and position directly below the toolbar.
- `src/Form1.vb` - update save event handler from `btnSave.Click` to `tsbSave.Click`.
- `tasks/TASK-0000_toolbar-and-layout.md` - record spec metadata, owner inputs, acceptance evidence, and static audit block.

### TASK-1 - Status column and online indicator
- `src/Columns.vb` - add `Col.Status` constant.
- `src/Form1.vb` - ensure `Col.Status` in CSV loading and default schema; place `colStatus` first in `ConfigureDataGridView`; add `GetStatusColor()` helper, `DataGridView1_CellFormatting` indicator painting, and `SetDeviceStatus()` helper.
- `tasks/TASK-0001_status-column.md` - record spec metadata, owner inputs, acceptance evidence, and static audit block.

### TASK-2 - Refresh online status
- `src/Form1.vb` - `tsbRefreshOnline_Click` initiates async ping sweep with `SemaphoreSlim(20)`; `RefreshOnlineStatusAsync` validates IP4/IP6 addresses, pings hosts with 1000ms timeout, reports live progress, and resolves ARP MAC (`GetMacFromArpAsync`) and DNS hostname (`ResolveHostnameAsync`) for online hosts; `SetDeviceStatus` updates status, modified timestamp, and fills blank name/MAC without overwriting user edits.
- `tasks/TASK-0002_refresh-online.md` - record spec metadata, owner inputs, acceptance evidence, and static audit block.

### TASK-5 - Sort by
- `src/Form1.vb` - `ScanNetworkAsync` re-applies the active sort after "Add by IP" adds rows, so devices found while sorted by IP or MAC land in their sorted position instead of at the end (those two sorts rebuild the rows once and keep no view sort).
- `tasks/TASK-0005_sort-by.md` - reconcile the original spec with the code as built (English UI, `Col.*` tags, numeric IP and normalized MAC sort), record complexity, owner inputs, assumed decisions and the static audit block.

### TASK-10 - Synchronize accepted contract proposals of 2026-10-17
- `docs/contracts/` - create 14 contract pointers (`REPO-STAMP.md`, `REPO-LAYOUT.md`, `RULE-DELIVERY.md`, `HARNESS-PROFILE.md`, `DOC-INTERNAL-QUALITY.md`, `DOC-EXTERNAL-QUALITY.md`, `CONTEXT-HELP.md`, `UI-SIZING.md`, `BUTTONS.md`, `BOOLEAN-OPTION.md`, `COLLAPSIBLE-GROUP.md`, `SETTINGS-NAVIGATION.md`, `ICON-RENDER.md`, `ICON-SET.md`) and pointer index `docs/contracts/README.md`.
- shared contracts catalog (`_meta/REGISTRY.md`) - add 14 adoption rows for `internal_IP_manager` in Section 2; verified via `tools/contract-lag.ps1` (0 unparsed).
- `tasks/TASK-0010_contract-sync-20261017.md` - clause audit, surface classification, tactical plan, and static audit record.

### TASK-11 - Report the test lab to the portfolio (TEST-LAB 0.1)
- shared contracts catalog (`test-lab/PROPOSAL-2026-11-11-internal-ip-manager-inventory.md`) - file inventory proposal (parts A-E) under TEST-LAB 0.1.
- `docs/contracts/TEST-LAB.md` - create pointer file for `TEST-LAB` contract.
- `docs/contracts/README.md` - add `TEST-LAB` pointer index row.
- `CLAUDE.md` - declare shared contracts catalog location.
- shared contracts catalog (`_meta/REGISTRY.md`) - add `TEST-LAB` adoption row for `internal_IP_manager`.
- `tasks/TASK-0011_test-lab-report.md` - record spec metadata, owner inputs, tactical plan, and static audit block.

### TASK-12 - Switch off full builds and slow tests between releases (the 5 s line)
- `CLAUDE.md` - document the 5 s line between releases (canon `TESTING_AND_QA.md` §2); fast checks (`pwsh -File .\build.ps1 check`, grep, diff) between releases; full build, `/verify`, and publish moved to release pre-flight; measured timings table.
- `build.ps1` - add `check` task for fast static validation (column constants, log hygiene, verification tags; completes in ~0.33 s).
- `docs/VALIDATION.md` - update validation ladder with the 5 s boundary between releases and the `RELEASE` audit outcome.
- `.claude/commands/` (`verify.md`, `spec-dev.md`, `spec-tech.md`, `fix.md`) - restrict between-release verification to fast checks (<= 5 s); move full builds and `/verify` smoke to release pre-flight.
- `.claude/agents/` (`implementer.md`, `rd-lead.md`) - update build/validation guidance to fast checks between releases.
- `tasks/TASK-0012_fast-checks-between-releases.md` - inventory, fast/release classification, tactical plan, and self-audit.

### TASK-7 - Canon and contracts synchronisation
- `src/UserMessages.vb` - new `UserMessages.ShowError`: failure dialogs say what happened plus one next step, with the exception text only as secondary details; used for the file read, file save, refresh and router sync failures in `src/Form1.vb`, and the "Add by IP" range message no longer says "Please".
- `src/Palette.vb`, `src/Form1.vb` - the status and DHCP indicator colours come from the shared catalog palette (state.ok, neutral, accent, state.warning day tones) instead of hex literals; the R and L DHCP cells use black text on their plates (4.56:1 and 6.8:1).
- `docs/SECURITY.md` - permission inventory (empty, dated, capability rows), network-surface inventory (ICMP ping, reverse DNS, TP-Link router client, no listening port) and the untrusted-input result for `ipnew.txt` and router replies.
- `docs/DOCUMENT_REGISTRY.jsonl`, `docs/README.md` - registry of the 23 maintained files in `docs/`; the index gains the new rows and the provenance of the four method documents.
- `docs/contracts/NO-ROLE.md`, `docs/contracts/README.md` - declare no role in contracts outside the index; `ipnew.txt` is private user data.
- `.sza-canon.json` - re-sync to canon 2026.11.12.3 (version, digest, `reconciledOn`) and declare the document registry; `CLAUDE.md` - architecture map names the new files.
- `tasks/TASK-0007_canon-and-contracts-sync.md` - plan, assumed decisions, release items and self-audit.

### TASK-8 - In-app help (F1 and a `?` button, layer form)
- `src/HelpAsk.vb`, `src/HelpMap.vb`, `src/help-map.json` - new. The one resolver: F1 at the window (never global) and the `?` button (glyph `app.help`, name and tooltip "Help (F1)") both call `HelpAsk.Ask`, which reads the embedded help map and shows the layer.
- `src/HelpLayer.vb`, `src/HelpContent.vb`, `src/HelpGlyph.vb` - new. A read-only numbered layer over the live window with a panel of markers (Tab, hover), closed by Esc, F1 or a click outside; the English help text of the main window and the settings dialog; the glyph drawn from the catalog geometry.
- `src/Form1.vb`, `src/FormSettings.vb` - one hook line each; the settings dialog is 36 px wider so the button fits at the end of the first row, and its router fields get control names.
- `src/internal_IP_manager.vbproj` - embeds `help-map.json`.
- `scripts/check-help.ps1`, `build.ps1` - the help gate (windows against the map, reasons, the 11 message sites, element names still real) with a `CHECK-VERDICT` line, run by `build.ps1 check`.
- `docs/contracts/CONTEXT-HELP.md`, `docs/contracts/README.md`, `docs/DOCUMENT_REGISTRY.jsonl`, `CLAUDE.md`, `README.md` - pointer at 0.2 and what is built, registry rows, the help files named, the README feature line.
- `tasks/TASK-0008_in-app-help.md`, `tasks/TASK-8-in-app-help/INDEX.md` - assumed decisions, plan, release items and self-audit.

### TASK-6 router DHCP sync

### Phase 01 - settings and secret storage
- `src/Columns.vb` - add `Col.Dhcp` constant for the DHCP indicator column.
- `src/AppSettings.vb` - add `RouterHost`, `RouterUser`, DPAPI-protected `RouterPasswordProtected`, and `SetRouterPassword`/`GetRouterPassword` helpers (CurrentUser scope).
- `src/FormSettings.vb` - add router host/login/password fields built in code (designer untouched) and bind them through `RouterHost`/`RouterUser`/`RouterPassword`.

### Phase 02-03 - RouterClient (TP-Link "stok" login + DHCP)
- `src/RouterClient.vb` - new. TP-Link Archer BE550 web client. Login (verified live): password RSA-**PKCS#1 v1.5**, signature RSA-**OAEP(SHA-1)**, credential hash **SHA-256("admin"+password)**, AES-CBC body, signature AES-key fields as short forms **`k=`/`i=`**, 53-char signature chunks, `confirm=true` to pass the single-session limit. Authenticated requests: **HMAC-SHA256** signature with the hash replaced by **SHA-256(encrypted body)** (REPLACE_HASH). DHCP lease/reservation read (`GetLeasesAsync`/`GetReservationsAsync`) and reservation create/update (`SetReservationAsync` - `operation=insert`/`update` with the item as JSON in `new=`, dash-separated MAC, no delete). All verified live: login, lease + reservation read, and a reservation insert (added on a free IP, then removed for cleanup via `operation=remove&old=<json>`).

### Phase 04 - sync engine
- `src/RouterSync.vb` - new. MAC-keyed merge of router DHCP state into the table (sets `Col.Dhcp`, fills blank Name/MAC) and `ComputePushSet` (app-wins, never deletes).

### Phase 05 - sync UI
- `src/Form1.vb` - add `Col.Dhcp` to the schema, a synthetic "DHCP" indicator column (R/L glyph + colour) in `ConfigureDataGridView`/`CellFormatting`, a code-built "Sync Router" toolbar button, the `tsbSyncRouter_Click` orchestration (login → read → merge → push → summary), and router-field persistence in `tsbSettings_Click`.
