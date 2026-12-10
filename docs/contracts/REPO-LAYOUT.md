# REPO-LAYOUT - pointer

| Field | Value |
| --- | --- |
| Contract | `REPO-LAYOUT` |
| Version | 0.12, draft (`0.12` rule 8: exempt from local-only untracking while `.sza-canon.json` `role` is `"internal"` per `INTIPM-0028`) |
| Home | Shared catalog, `rule-adoption/`; resolution is in CLAUDE.md |
| Role | Consumer |

The repository follows Overlay A source layout:
- root: `README.md`, `LICENSE`, `CLAUDE.md`, `AGENTS.md`, `build.ps1`, `r0.ps1`..`r3.ps1`, `rs.ps1`, `rm.ps1`, `rw.ps1`
- `src/` - flat VB.NET WinForms application sources (`.sln` at root)
- `site/` and `publishing/winget/` - static Pages site and WinGet manifests for the public cutover in `INTIPM-0023` Phase 4
- `docs/` - repository technical documentation, contract pointers in `docs/contracts/`, and release ledger in `docs/releases/`
- `tasks/` - gitignored specifications, task journal (`tasks/spec-catalog.jsonl`), release plan files (`RELEASE_QUEUE.md`, `RELEASE_READY.md`, `RELEASE_DONE.md`), and `tasks/archive/`
- `temp/` and `tmp/` - gitignored scratch and build output directories
The current internal distribution uses `build.ps1 publish`. The public cutover adds GitHub Releases and WinGet.
