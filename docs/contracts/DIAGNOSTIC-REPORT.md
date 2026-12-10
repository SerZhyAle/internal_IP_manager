# DIAGNOSTIC-REPORT - pointer

| Field | Value |
| --- | --- |
| Contract | `DIAGNOSTIC-REPORT` |
| Version | 0.16, draft |
| Home | Shared catalog, `diagnostic-report/`; resolution is in CLAUDE.md |
| Role | Consumer |
| Status | Partial (`src/DiagnosticReport.vb` updated for `0.16` in `INTIPM-0030` and checked via Roslyn direct-call vectors; release export verification pending) |

The contract defines the user-initiated diagnostic bundle: a zip named `<Product>-logs[-<version>]-yyyyMMdd-HHmmss.zip` with a count-only environment summary (`environment.txt`) and a human-readable report (`report.txt`), redaction by content before truncation/write, and no silent telemetry.
`src/DiagnosticReport.vb` implements local user-chosen zip export (`SaveFileDialog`) from `AboutPage` with no network call; `0.16` pre-send mail review and non-network mail handoff are inapplicable because no mail/share flow exists. This product writes no session log, so that family is stated unavailable (`session_log=unavailable`). `INTIPM-0030` switched `environment.txt` to `KEY=value` (`schema_version=1`), added `[Diag] LOG TRUNCATED` / `[Diag] LOG OMITTED` markers, added content-aware redaction (personal paths `<APP_DATA>`/`<USER>`, URL userinfo, structured JSON/query/connection-string fields, PEM blocks, exchange secrets), and verified all cases via `scripts/test-diagnostic-report.ps1` against `reference/redaction-structured-value.txt`. Release export verification remains pending.
Ticket: `tasks/archive/INTIPM-0009_unified-ui-contracts.md`, remediation `tasks/archive/INTIPM-0030_contract-conformance-code-gaps.md`.
