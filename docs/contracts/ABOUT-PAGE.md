# ABOUT-PAGE - pointer

| Field | Value |
| --- | --- |
| Contract | `ABOUT-PAGE` |
| Version | 1.1, active |
| Home | Shared catalog, `about-page/`; resolution is in CLAUDE.md |
| Role | Consumer |
| Status | Partial (`rules 1-5` met in `src/AboutPage.vb` and `src/Theme.vb`, `INTIPM-0027`; `rules 6-7` N/A; `section 4` release captures, version-equals-build check and live link check pending release) |

The contract requires every program to carry an About surface showing a concise description, running version from build metadata, localized author block (`Serhii Zhyhunenko`, `https://sza.od.ua`) on the surface itself, the program's own page when answering, and help/documentation links, contacting no network on open.

In `internal_IP_manager`, `src/AboutPage.vb` implements the About rail destination with description, running version, standalone author block (`Author: Serhii Zhyhunenko - https://sza.od.ua`, clickable `LinkLabel` styled via `Palette.*` in `src/Theme.vb`), licence, privacy, file paths, Help and Export diagnostics. Opening About contacts no network. The product site link awaits a live URL from `INTIPM-0023` Phase 4 (`INTIPM-0013`). Rules 6 (small surfaces / CLI) and 7 (companion apps and watch faces) are not applicable. Section 4 release captures (`--capture`), version-equals-build check and live link check remain for release pre-flight (`INTIPM-0027`).
