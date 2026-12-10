# HARNESS-PROFILE - pointer

| Field | Value |
| --- | --- |
| Contract | `HARNESS-PROFILE` |
| Version | 0.25, draft |
| Home | Shared catalog, `rule-adoption/`; resolution is in CLAUDE.md |
| Role | Consumer |

The repository configures local harness behavior via `.sza-profile.json` at repository root (`version: "1"`).
The profile declares `paths` (`tasks/`, `tasks/archive/`, `tasks/spec-catalog.jsonl`, release plan files), `grammar.ticketIdPattern` (`^INTIPM-\d{4}$`), `grammar.legacyTicketIdPatterns` (`["^TASK-\\d{4}$"]`), and `probes.enabled: false`.
`commands.compileCheck` is omitted (declared absence: release build exceeds 5 s); `paths.releasesDir` (`docs/releases`), `runner.passCeiling` (`0.23`), `paths.localDocumentRegistry` (`0.24`), and `site.sitemapLastmod` (`0.25`) use contract defaults (wire `1.0` unchanged).
