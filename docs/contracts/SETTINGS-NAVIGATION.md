# SETTINGS-NAVIGATION - pointer

| Field | Value |
| --- | --- |
| Contract | `SETTINGS-NAVIGATION` |
| Version | 2.7, active |
| Home | Shared catalog, `settings-navigation/`; resolution is in CLAUDE.md |
| Role | Consumer |

The contract requires a start-side page rail, a first page with theme and language, About last with the complete resource set, preserved state and measured page-switch timings (`2.4`-`2.6` optional cross-window/heading features unused; `2.7` `ABOUT-PAGE` tracked in `INTIPM-0027`).
`FormSettings` (`src/FormSettings.vb`), `src/SettingsRail.vb`, `src/SettingsPages.vb`, `src/AboutPage.vb` and `src/UiTiming.vb` implement the start-side rail, General/Router/About pages and page-switch timing (`INTIPM-0009`).
Outward About resources (site/portal, support contact, download/update page, repository page; section 3 rule 3) await live URLs from `INTIPM-0023` Phase 4 (`INTIPM-0013`, dated exception without end date). Status remains `partial 2.7` under the dated section 3 exception until release timings and captures run.
