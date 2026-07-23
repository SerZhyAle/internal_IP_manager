# Phase 03 - Router client DHCP read/write

**Strategic spec:** [`../TASK-6-router-dhcp-sync.md`](../TASK-6-router-dhcp-sync.md)
**Tactical index:** [`INDEX.md`](INDEX.md)
**Status:** ⬜ Not started
**Depends on:** Phase 02
**Steps done:** 0 / 3

## Objective
Typed read of DHCP leases and reservations, and an add/update of a single reservation, on top
of the Phase 02 request primitive.

## Files touched
| File | New / Modified | Line budget |
|------|:--------------:|------------:|
| `./RouterClient.vb` | Modified | ≤ 420 |

## Steps

### Step 03.1 - DHCP record types
**Files:** `RouterClient.vb`
**Depends on:** - start of phase

**Prompt for developer:**
> Add two immutable record-like structures: `Friend Structure DhcpLease` with `Mac`, `Ip`,
> `Name`, `LeaseTime` (all `String`), and `Friend Structure DhcpReservation` with `Mac`, `Ip`,
> `Comment`, `Enabled As Boolean`. Normalize MAC to upper-case colon form on construction (a
> shared `NormalizeMac` helper, matching `MacToSortKey` conventions in `Form1`).

**Verification:**
- `Structure DhcpLease` and `Structure DhcpReservation` each declared once.
- `DhcpReservation` exposes `Mac`, `Ip`, `Comment`, `Enabled`.

**Status:** `[ ]` not done

---

### Step 03.2 - Read leases and reservations
**Files:** `RouterClient.vb`
**Depends on:** Step 03.1

**Prompt for developer:**
> Implement `Public Async Function GetLeasesAsync() As Task(Of List(Of DhcpLease))` calling
> `RequestAsync("admin/dhcps?form=client&operation=load", ...)` and parsing
> `{macaddr, ipaddr, name, leasetime}` items. Implement
> `Public Async Function GetReservationsAsync() As Task(Of List(Of DhcpReservation))` calling
> `admin/dhcps?form=reservation&operation=load` and parsing `{mac, ip, comment, enable}` items.
> Tolerate missing fields (default to "").

**Verification:**
- `Public Async Function GetLeasesAsync` and `Public Async Function GetReservationsAsync` each
  declared once.
- The strings `form=client` and `form=reservation` each appear once.

**Status:** `[ ]` not done

---

### Step 03.3 - Add/update a reservation
**Files:** `RouterClient.vb`
**Depends on:** Step 03.2

**Prompt for developer:**
> Implement `Public Async Function SetReservationAsync(mac As String, ip As String, comment As String) As Task(Of Boolean)`
> that, on the `admin/dhcps` `form=reservation` endpoint, issues `operation=add` (or
> `operation=edit` when a reservation for that MAC already exists) with the given MAC/IP/
> comment and `enable=on`. Return success from the response. **Write path only — no delete
> operation is implemented** (strategic §2 non-goal).

**Verification:**
- `Public Async Function SetReservationAsync` declared once with `(mac, ip, comment)` signature.
- No `operation=del`/`operation=delete` string exists anywhere in `RouterClient.vb`.

**Status:** `[ ]` not done

## Phase done criteria
- [ ] Every `Step 03.*` is `[x] done`.
- [ ] `dotnet build internal_IP_manager.sln` succeeds.
- [ ] Grep for `TODO(phase-03)` returns zero hits.
- [ ] Changelog entry added for `RouterClient.vb`.

## Handoff notes
Established: the client can read both DHCP lists and add/update one reservation. The "never
delete" constraint is enforced by the *absence* of any delete call.

## Rollback plan
Revert phase commit(s).
