# Phase 04 - Sync engine (merge + push set)

**Strategic spec:** [`../TASK-6-router-dhcp-sync.md`](../TASK-6-router-dhcp-sync.md)
**Tactical index:** [`INDEX.md`](INDEX.md)
**Status:** ⬜ Not started
**Depends on:** Phase 01, Phase 03
**Steps done:** 0 / 3

## Objective
Pure merge logic over the in-memory table: apply router state into rows, fill blanks, mark the
DHCP column, and compute the set of reservations to push (app-wins, MAC-keyed, no deletes).

## Files touched
| File | New / Modified | Line budget |
|------|:--------------:|------------:|
| `./RouterSync.vb` | New | ≤ 220 |

> Keep this UI-agnostic: it operates on a `DataTable` and `RouterClient` record lists, returns
> a result summary, and performs no `Invoke`/`HttpClient` calls. The caller (Phase 05) owns
> threading and network.

## Steps

### Step 04.1 - Sync result type
**Files:** `RouterSync.vb`
**Depends on:** - start of phase

**Prompt for developer:**
> Create `Friend Module RouterSync` (or a `Friend Class`). Add a structure
> `Friend Structure SyncSummary` with counters: `LeasesRead`, `ReservationsRead`, `RowsUpdated`,
> `BlanksFilled`, `Pushed`, `SkippedNoMac` (all `Integer`), and a `Notes As List(Of String)`.

**Verification:**
- `Module RouterSync` (or `Class RouterSync`) declared once.
- `Structure SyncSummary` declared once exposing `Pushed` and `SkippedNoMac`.

**Status:** `[ ]` not done

---

### Step 04.2 - Merge router state into the table
**Files:** `RouterSync.vb`
**Depends on:** Step 04.1

**Prompt for developer:**
> Implement `Friend Function MergeFromRouter(table As DataTable, leases As List(Of DhcpLease),
> reservations As List(Of DhcpReservation), summary As SyncSummary) As SyncSummary`.
> Match rows by normalized MAC first, then by IP4 for rows with no MAC. For each match: set
> `Col.Dhcp` to `"Reserved"` if the MAC/IP is in reservations, else `"Lease"` if in leases,
> else leave/clear. Fill **only empty** `Col.Name` and `Col.Mac` from router data (mirror the
> blank-fill rule already in `Form1.SetDeviceStatus`). Bump `Col.ModifiedAt` only on rows
> actually changed. Update `summary` counters. Do **not** add or delete rows here.

**Verification:**
- `Friend Function MergeFromRouter` declared once.
- `Col.Dhcp` is assigned in the function.
- No `table.Rows.Add` and no `table.Rows.Remove`/`Delete` calls exist in `RouterSync.vb`.

**Status:** `[ ]` not done

---

### Step 04.3 - Compute the push set (app-wins)
**Files:** `RouterSync.vb`
**Depends on:** Step 04.2

**Prompt for developer:**
> Implement `Friend Function ComputePushSet(table As DataTable, reservations As List(Of
> DhcpReservation)) As List(Of DhcpReservation)`. For every row with a non-empty MAC and a
> valid IP4, emit a reservation (MAC→IP4, comment from `Col.Name`). Include a row when no
> reservation exists for its MAC, **or** when one exists with a different IP (app-wins —
> overwrite). Skip rows whose MAC is empty (count them as `SkippedNoMac` in the caller). The
> returned list is what Phase 05 feeds to `RouterClient.SetReservationAsync`.

**Verification:**
- `Friend Function ComputePushSet` declared once returning `List(Of DhcpReservation)`.
- The function reads `Col.Mac` and `Col.IP4`.

**Status:** `[ ]` not done

## Phase done criteria
- [ ] Every `Step 04.*` is `[x] done`.
- [ ] `dotnet build internal_IP_manager.sln` succeeds.
- [ ] Grep for `TODO(phase-04)` returns zero hits.
- [ ] Changelog entry added for `RouterSync.vb`.

## Handoff notes
Established: deterministic, testable merge/push-set logic with no UI or network coupling.
App-wins and never-delete are encoded here (push-set overwrite + absence of row/reservation
removal).

## Rollback plan
Revert phase commit(s). New file only.
