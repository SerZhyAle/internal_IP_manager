# UI-SIZING - pointer

| Field | Value |
| --- | --- |
| Contract | `UI-SIZING` |
| Version | 1.5, active (`1.1`-`1.5` read 2026-12-03; `1.2`-`1.3` N/A, `1.4` single DPI composition, `1.5` compact default unused) |
| Home | Shared catalog, `ui-sizing/`; resolution is in CLAUDE.md |
| Role | Consumer |

The contract sets stable pointer and touch profiles, ordinary 32 and 48 unit targets, tested compact targets and independent text enlargement.
`src/UiTokens.vb` implements the 32/48 baselines, independent text scale and single DPI composition (`INTIPM-0009`), keeping Compact hidden from the selector unless already saved. Status remains `partial 1.5` under the dated section 3 exception pending release-tier 100/150/200% DPI captures and target measurements.
