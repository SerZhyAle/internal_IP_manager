# RELEASE-LEDGER - pointer

| Field | Value |
| --- | --- |
| Contract | `RELEASE-LEDGER` |
| Version | 0.3, draft (`0.3` rule 1: `docs/releases/` stays tracked under `role: "internal"`) |
| Home | Shared catalog, `release-ledger/`; resolution is in CLAUDE.md |
| Role | Producer |

The repository keeps its release ledger in `docs/releases/` (`channels.json`, `builds.json`, `history.jsonl`, rendered `RELEASES.md`), written only through the `sza` plugin's `tools/harness/releases/release-ledger.ps1`.
`channels.json` declares one package (`app`, `IP Manager`) and two public channels: `github` (`SerZhyAle/internal_IP_manager`) and `winget` (`SerZhyAle.InternalIPManager`). Machine-local drop paths remain excluded from the ledger (rule 9).
`build.ps1` hooks `build`, `rebuild`, `publish`, `package`, and `run` through `Invoke-ReleaseLedgerBuild` to record the last build per package and kind.
Authorized public releases record channel events via `release-ledger publish` (or `confirm`).
