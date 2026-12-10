# ICON-RENDER - pointer

| Field | Value |
| --- | --- |
| Contract | `ICON-RENDER` |
| Version | 0.28, draft |
| Home | Shared catalog, `iconography/`; resolution is in CLAUDE.md |
| Role | Consumer |

The contract governs vector rendering, high contrast, and theme-adapted glyph display.
The main commands (`src/CommandRow.vb`), Settings rail (`src/SettingsRail.vb`), Help and About commands render the embedded catalog vectors in their current ink (`src/Palette.vb`, checked by `build.ps1 check`).
The native help labels (`src/HelpLayer.vb`) use those same command vectors at text size.
Static check (2026-12-03, `INTIPM-0025`): zero mixed sibling sets (`0.25` section 25); `0.27` compact pointer sizes and `0.28` identity-ink page header glyph are optional and unused.
The adoption row remains `partial 0.28` under the dated section 3 exception pending release DPI and high-contrast captures (`INTIPM-0009`).
