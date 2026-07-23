# Phase 06 - Docs cleanup

**Strategic spec:** [`../TASK-6-router-dhcp-sync.md`](../TASK-6-router-dhcp-sync.md)
**Tactical index:** [`INDEX.md`](INDEX.md)
**Status:** ⬜ Not started
**Depends on:** all
**Steps done:** 0 / 2

## Objective
Reflect the new capability in project docs and confirm the changelog is complete.

## Files touched
| File | New / Modified | Line budget |
|------|:--------------:|------------:|
| `./CLAUDE.md` | Modified | ≤ 30 delta |
| `./feature.md` | Modified | ≤ 20 delta |

## Steps

### Step 06.1 - Document the router-sync capability
**Files:** `CLAUDE.md`, `feature.md`
**Depends on:** - start of phase

**Prompt for developer:**
> Add a one-line architecture note to `CLAUDE.md` listing `RouterClient.vb` (TP-Link "stok"
> client) and `RouterSync.vb` (merge engine) alongside the existing component descriptions,
> and note that the router admin password is DPAPI-protected in `AppSettings`. Add a short
> feature entry to `feature.md` for "Sync with router (DHCP)". No router password or host
> secrets in docs.

**Verification:**
- `CLAUDE.md` references `RouterClient` and `RouterSync`.
- `feature.md` contains an entry mentioning router DHCP sync.

**Status:** `[ ]` not done

---

### Step 06.2 - Confirm changelog completeness
**Files:** `CLAUDE.md` (or the project changelog location)
**Depends on:** Step 06.1

**Prompt for developer:**
> Verify every file changed across phases 01–05 (`Columns.vb`, `AppSettings.vb`,
> `FormSettings.vb`, `FormSettings.Designer.vb`, `RouterClient.vb`, `RouterSync.vb`,
> `Form1.vb`) has a changelog entry. Add any missing entry.

**Verification:**
- A changelog entry exists for each of the seven files above.

**Status:** `[ ]` not done

## Phase done criteria
- [ ] Every `Step 06.*` is `[x] done`.
- [ ] See INDEX.md Completion gate.

## Handoff notes
See INDEX.md Completion gate. After this phase, run `/verify` against the live router (gated
by the INDEX pre-implementation blockers) and then `/spec-check TASK-6`.

## Rollback plan
Revert phase commit(s). Docs-only.
