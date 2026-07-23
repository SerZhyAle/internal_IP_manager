# Phase 05 - Sync UI and orchestration

**Strategic spec:** [`../TASK-6-router-dhcp-sync.md`](../TASK-6-router-dhcp-sync.md)
**Tactical index:** [`INDEX.md`](INDEX.md)
**Status:** ⬜ Not started
**Depends on:** Phase 02, Phase 04
**Steps done:** 0 / 4

## Objective
Surface the feature: settings dialog carries router fields, a DHCP indicator column appears,
and a toolbar button runs the full sync (read → merge → push) without blocking the UI.

## Files touched
| File | New / Modified | Line budget |
|------|:--------------:|------------:|
| `./Form1.vb` | Modified | ≤ 640 |

> `Form1.vb` is already ~535 lines (over the ~500 budget). **Back it up to `tmp/` before
> editing.** Keep new logic delegated to `RouterClient`/`RouterSync`; this phase only adds the
> handler, the column, and wiring — no business logic in the form. Add the toolbar button and
> DHCP grid column **programmatically** (mirroring `colStatus` in `ConfigureDataGridView`) so
> no `*.Designer.vb` is hand-edited.

## Steps

### Step 05.1 - Persist router fields through the settings dialog
**Files:** `Form1.vb`
**Depends on:** - start of phase

**Prompt for developer:**
> In `tsbSettings_Click`, before `ShowDialog`, set `dlg.RouterHost`, `dlg.RouterUser` from
> `AppSettings.Instance` and `dlg.RouterPassword` from `AppSettings.Instance.GetRouterPassword()`.
> On `DialogResult.OK`, write them back: `RouterHost`, `RouterUser`, and the password via the
> DPAPI setter, then `Save()`.

**Verification:**
- `tsbSettings_Click` references `dlg.RouterHost`, `dlg.RouterUser`, `dlg.RouterPassword`.
- `AppSettings.Instance.GetRouterPassword()` is called in the handler.

**Status:** `[ ]` not done

---

### Step 05.2 - Add the DHCP indicator column
**Files:** `Form1.vb`
**Depends on:** Step 05.1

**Prompt for developer:**
> In `ConfigureDataGridView`, after `colStatus`, add a read-only `DataGridViewTextBoxColumn`
> bound to `Col.Dhcp` (name `"colDhcp"`, header `"DHCP"`). In `DataGridView1_CellFormatting`,
> add a branch for `colDhcp` that renders a non-colour-only cue: text `"R"` (reserved) / `"L"`
> (lease) / `""` plus a distinct back colour, so the state is readable without relying on
> colour alone (strategic §3.2 accessibility).

**Verification:**
- `colDhcp` and `.DataPropertyName = Col.Dhcp` present in `ConfigureDataGridView`.
- `DataGridView1_CellFormatting` references `"colDhcp"`.

**Status:** `[ ]` not done

---

### Step 05.3 - Add the sync toolbar button in code
**Files:** `Form1.vb`
**Depends on:** Step 05.2

**Prompt for developer:**
> In `Form1_Load`, create a `ToolStripButton` (`Text = "Sync Router"`, text display style),
> add it to `toolStripMain.Items`, and `AddHandler` its `Click` to a new
> `tsbSyncRouter_Click`. (Created in code to avoid editing `Form1.Designer.vb`.)

**Verification:**
- A `ToolStripButton` with `Text = "Sync Router"` is created in `Form1_Load`.
- `AddHandler` wires it to `tsbSyncRouter_Click`.

**Status:** `[ ]` not done

---

### Step 05.4 - Orchestrate the sync
**Files:** `Form1.vb`
**Depends on:** Step 05.3

**Prompt for developer:**
> Implement `Private Async Sub tsbSyncRouter_Click(...)`. Guard against missing host/password
> (prompt to open Settings). Disable the button and show progress text. On a background path,
> create a `RouterClient` from `AppSettings`, `LoginAsync`, read leases + reservations. Marshal
> the merge into the UI thread (`Me.Invoke`) via `RouterSync.MergeFromRouter`; compute the push
> set with `RouterSync.ComputePushSet`; for each, await `SetReservationAsync` (app-wins),
> counting `Pushed`/`SkippedNoMac`. Set `isDataModified = True` if any row changed. Always
> dispose the client and re-enable the button in `Finally`. Show a `SyncSummary` MessageBox:
> leases/reservations read, rows updated, blanks filled, pushed, skipped-no-MAC, plus any
> single-session note. Wrap network in `Try/Catch` with a descriptive error dialog (no secrets
> in the message).

**Verification:**
- `Private Async Sub tsbSyncRouter_Click` declared once.
- Handler references `RouterSync.MergeFromRouter`, `RouterSync.ComputePushSet`, and
  `SetReservationAsync`.
- A `Finally` block disposes the `RouterClient` and re-enables the button.

**Status:** `[ ]` not done

## Phase done criteria
- [ ] Every `Step 05.*` is `[x] done`.
- [ ] `dotnet build internal_IP_manager.sln` succeeds.
- [ ] Grep for `TODO(phase-05)` returns zero hits.
- [ ] `Form1.vb` backed up to `tmp/` before editing; post-edit size noted in changelog.
- [ ] Changelog entry added for `Form1.vb`.
- [ ] **Live-run deferred:** an actual sync against `192.168.1.1` runs only at `/verify`, and
      only after the INDEX pre-implementation blockers (owner sign-off + single-session
      research) are checked.

## Handoff notes
Established: the full user-facing flow exists and compiles. Behavioural correctness (real
login, real read, real reservation write) is unproven until `/verify` on the live router —
that is the gate, not this phase.

## Rollback plan
Restore `Form1.vb` from the `tmp/` backup and revert phase commit(s).
