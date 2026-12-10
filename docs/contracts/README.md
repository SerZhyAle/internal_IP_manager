# Contracts Index - internal_IP_manager

This repository implements and consumes contracts from the shared contracts catalog.
Per canon `CONTRACTS.md` and `contract-sync` discipline, contracts are cited by ID and never duplicated locally.
Pointers below record this product's role, target version, and compliance or remediation status.

| Contract | Target Version | Role | Implementation Status | Notes |
| --- | --- | --- | --- | --- |
| [`REPO-STAMP`](REPO-STAMP.md) | 0.14 | Consumer | Current | `.sza-canon.json` (`schemaVersion: "1.0"`, `role: "internal"`, `channels: []` pending the public cutover in `INTIPM-0023` Phase 4) |
| [`REPO-LAYOUT`](REPO-LAYOUT.md) | 0.12 | Consumer | Current | Overlay A layout (`src/`, `publishing/winget/`, `site/`, `docs/`, `tasks/`, `r0..rw.ps1`); rule 8 exempt while `role: "internal"` |
| [`RULE-DELIVERY`](RULE-DELIVERY.md) | 0.13 | Consumer | Current | SZA plugin delivery (`2026.11.30.2`) |
| [`HARNESS-PROFILE`](HARNESS-PROFILE.md) | 0.25 | Consumer | Current | `.sza-profile.json` (`legacyTicketIdPatterns`, no `commands.compileCheck`, 0.23-0.25 defaults) |
| [`DOC-INTERNAL-QUALITY`](DOC-INTERNAL-QUALITY.md) | 0.14 | Consumer | Current | Technical documentation in `docs/`, `DOCUMENT_REGISTRY.jsonl` (36 records, tracked under `role: "internal"`) |
| [`DOC-EXTERNAL-QUALITY`](DOC-EXTERNAL-QUALITY.md) | 0.14 | Consumer | Partial (`INTIPM-0023`; live Pages/WinGet at release) | Public static site (`site/index.html`, `site/privacy.html`) and WinGet locale metadata |
| [`PACKAGE-VERSIONING`](PACKAGE-VERSIONING.md) | 0.11 | Producer / Consumer | Partial (`INTIPM-0023`; stamping self-test passing, binary read-back at release) | Windows dotted family (`vYY.MMDD.HHmm`), `scripts/version-stamp.ps1`, `build.ps1 package` |
| [`CONTEXT-HELP`](CONTEXT-HELP.md) | 0.8 | Consumer | Partial (rung 1 held; `INTIPM-0030` code fix implemented; rung 3 walk pending) | Native F1 help with product mark and shared command glyphs |
| [`PRODUCT-IDENTITY`](PRODUCT-IDENTITY.md) | 0.11 | Producer | Partial (rungs 1-3 and source checks held; release observation pending) | One mark for Explorer, main title bar, About, help and README |
| [`UI-SIZING`](UI-SIZING.md) | 1.5 | Consumer | Partial (release DPI captures pending: `INTIPM-0009`) | `UiTokens.vb` implements 32/48 baselines, text scale and single DPI composition |
| [`BUTTONS`](BUTTONS.md) | 2.4 | Consumer | Partial (`INTIPM-0030` touch naming implemented; release captures pending) | `CommandRow.vb` wrapping commands with glyphs and Cancel-then-OK dialog answers |
| [`BOOLEAN-OPTION`](BOOLEAN-OPTION.md) | 2.3 | None | Not applicable | No boolean option exists (`CheckBox`/`RadioButton` absent in `src/*.vb`, checked 2026-12-03) |
| [`COLLAPSIBLE-GROUP`](COLLAPSIBLE-GROUP.md) | 1.3 | None | Not applicable | Every settings rail page is one topic; no group exists or is planned |
| [`SETTINGS-NAVIGATION`](SETTINGS-NAVIGATION.md) | 2.7 | Consumer | Partial (release timings pending; outward URLs held in `INTIPM-0013`/`0023`; `ABOUT-PAGE` in `INTIPM-0027`) | Start-side rail, General/Router/About pages, timing harness |
| [`ABOUT-PAGE`](ABOUT-PAGE.md) | 1.1 | Consumer | Partial (rules 1-5 met in source, `INTIPM-0027`; `section 4` release captures/version/link check pending) | Settings About page (`src/AboutPage.vb`, `src/Theme.vb`); rules 6-7 N/A (desktop GUI, no watch app/face) |
| [`ICON-RENDER`](ICON-RENDER.md) | 0.28 | Consumer | Partial (release DPI/HC captures pending: `INTIPM-0009`) | Zero mixed sibling sets (`0.25`), `Palette` gate PASS, commands/help draw vectors in current ink |
| [`ICON-SET`](ICON-SET.md) | 0.49 | Consumer | Partial (release walk pending: `INTIPM-0009`, `INTIPM-0017`) | All 11 embedded SVGs in `src/glyphs/` match catalog at `0.49` by SHA-256 |
| [`TEST-LAB`](TEST-LAB.md) | 0.1 | Consumer / Reporter | Current | Windows test lab inventory proposal filed 2026-11-11 (`TASK-0011`) |
| [`DIAGNOSTIC-REPORT`](DIAGNOSTIC-REPORT.md) | 0.16 | Consumer | Partial (`INTIPM-0030` Roslyn direct-call vectors passing; release export pending) | `DiagnosticReport.vb` local zip export (`0.16` mail handoff N/A) |
| [`RELEASE-LEDGER`](RELEASE-LEDGER.md) | 0.3 | Producer | Partial (`INTIPM-0014`, `INTIPM-0023`; first release writes build/channel events) | Ledger at `docs/releases/` (`app`, `channels: [github, winget]`, tracked under `role: "internal"`) |

Contracts outside this index are covered by [NO-ROLE.md](NO-ROLE.md): no role, `ipnew.txt` is private user data, not a shared format.
