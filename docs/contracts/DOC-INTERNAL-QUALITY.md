# DOC-INTERNAL-QUALITY - pointer

| Field | Value |
| --- | --- |
| Contract | `DOC-INTERNAL-QUALITY` |
| Version | 0.14, draft |
| Home | Shared catalog, `documentation-quality/`; resolution is in CLAUDE.md |
| Role | Consumer |

The repository maintains an internal technical documentation corpus in `docs/` (`README.md`, `AGENT_MEMORY.md`, `CODE_QUALITY.md`, `SPEC_LIFECYCLE.md`, `VALIDATION.md`, `SECURITY.md`, `UI_DESIGN.md`), contract pointers in `docs/contracts/`, and release ledger view `docs/releases/RELEASES.md` (`role: render`).
Per `0.14` item AA, `docs/DOCUMENT_REGISTRY.jsonl` (36 records, declared via `.sza-canon.json` `docRegistryFile`) stays tracked under `role: "internal"` and is validated by `document_registry/validate.ps1` (reverse coverage and path checks); `pwsh -File .\build.ps1 check` enforces fast checks.
