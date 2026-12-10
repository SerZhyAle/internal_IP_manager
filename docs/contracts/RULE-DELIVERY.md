# RULE-DELIVERY - pointer

| Field | Value |
| --- | --- |
| Contract | `RULE-DELIVERY` |
| Version | 0.13, draft |
| Home | Shared catalog, `rule-adoption/`; resolution is in CLAUDE.md |
| Role | Consumer |

The repository consumes rules via the `sza` plugin (`2026.11.30.2`), with `canon.coreDigest` and `canon.docDigests` stamped in `.sza-canon.json`.
Repository-specific deltas and run-time slots are recorded in `CLAUDE.md`; universal canon rules are referenced from the plugin.
Evidence between releases stops at 5 seconds per canon `TESTING_AND_QA.md` §2.
