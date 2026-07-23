# Tactical plan: TASK-6 - router-dhcp-sync

**Strategic spec:** [`../TASK-6-router-dhcp-sync.md`](../TASK-6-router-dhcp-sync.md)
**Research inputs:** none (research resolved inline in strategic §6)
**Tier:** Strategic · **Priority:** 50
**Status:** Not started
**Phases:** 0 / 6 done
**Last updated:** 2026-06-27

> **Scope:** tactical, English, developer handoff. Every step has a verification predicate.
> Rationale lives in the strategic spec.

## Phase overview
| # | Phase | Depends on | Status | Steps | File |
|---|-------|-----------|--------|------:|------|
| 01 | settings-and-secret | - | ✅ Done | 4/4 | [PHASE_01__settings-and-secret.md](PHASE_01__settings-and-secret.md) |
| 02 | router-client-auth | 01 | ✅ Done | 4/4 | [PHASE_02__router-client-auth.md](PHASE_02__router-client-auth.md) |
| 03 | router-client-dhcp | 02 | ✅ Done | 3/3 | [PHASE_03__router-client-dhcp.md](PHASE_03__router-client-dhcp.md) |
| 04 | sync-engine | 01, 03 | ✅ Done | 3/3 | [PHASE_04__sync-engine.md](PHASE_04__sync-engine.md) |
| 05 | sync-ui | 02, 04 | 🚧 Built | 4/4 built | [PHASE_05__sync-ui.md](PHASE_05__sync-ui.md) |
| 06 | docs-cleanup | all | ⬜ Not started | 0/2 | [PHASE_06__docs-cleanup.md](PHASE_06__docs-cleanup.md) |

Legend: ⬜ Not started · 🚧 In Progress · ✅ Done · ⛔ Blocked · ⏭️ Skipped

## Pre-implementation blockers
Phase 01 may start before these clear (it touches no live router). **Phase 05 must not run a
real sync against the live router until both are checked.**
- [x] **Owner sign-off:** granted 2026-06-27 — full go-ahead to apply changes and sync the
      live router `192.168.1.1` (strategic §3.3, §7).
- [x] **Research (single-session):** acknowledged by owner; resolvable only by live run —
      observe at `/verify` whether API login drops the admin web session and warn in the
      summary (strategic §6.2).

## Completion gate
- [ ] All phases ✅ Done.
- [ ] User-facing docs updated only if strategic §8 mandates it (it does — one line).
- [ ] Changelog has an entry per modified file.
- [ ] `/spec-check TASK-6` returns Verified.

## How to track progress
1. Before a phase: flip its row to 🚧, update `Phases: X/N`.
2. During: flip a step to `[~]` when started, `[x]` when its Verification passes.
3. On phase done: confirm every step `[x]`, confirm Done Criteria, flip row to ✅, bump.
4. If blocked: flip to ⛔, log it; if the whole spec is blocked, set a `Block*` status.

## Change log
- 2026-06-27 - initial tactical plan authored by /spec-tech.
