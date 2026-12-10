# ICON-SET - pointer

| Field | Value |
| --- | --- |
| Contract | `ICON-SET` |
| Version | 0.49, draft |
| Home | Shared catalog, `iconography/`; resolution is in CLAUDE.md |
| Role | Consumer |

The contract provides the glyph vocabulary and its geometry.
Main, Settings and About commands share vocabulary IDs (`src/CommandGlyphs.vb`) with their native help entries (`src/HelpContent.vb`). Sort's dropdown marker (`nav.dropdown`) and the three Settings rail destinations (`app.settings`, `system.wifi`, `app.info`) use their own catalog IDs.
All 11 embedded SVGs in `src/glyphs/` match the catalog at `0.49` by SHA-256 (verified 2026-12-03, `INTIPM-0025`); `0.44` (`app.logo`) and `0.45` (`action.rename`) are unused.
The adoption row remains `partial 0.49` under the dated section 3 exception pending release build and capture evidence (`INTIPM-0009`, `INTIPM-0017`).
