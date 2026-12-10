# BUTTONS - pointer

| Field | Value |
| --- | --- |
| Contract | `BUTTONS` |
| Version | 2.4, active |
| Home | Shared catalog, `buttons/`; resolution is in CLAUDE.md |
| Role | Consumer |
| Status | Partial (`2.4` read; touch naming implemented in `INTIPM-0030`; release captures pending) |

The contract sets one command system: content-fit widths, whole-button wrapping, equal row heights, glyph beside caption for substantive commands, semantic palette roles and the answer order Cancel then the affirmative action.
`src/CommandRow.vb`, `src/CommandRenderer.vb`, `src/HelpAsk.vb`, `src/UiTokens.vb` and `src/FormSettings.vb` implement the wrapping command row, glyphs, Cancel-then-OK dialog answers (`INTIPM-0009`; 2.1-2.4 read in `INTIPM-0025`, 2.2 Wear OS N/A and 2.4 optional compact MAYs unused), and the section 11 item F touch naming route (`INTIPM-0030`: `helpButton` displays the visible `"Help"` caption beside `app.help` when `InputProfile.Touch` is active and stays icon-only under `InputProfile.Pointer`, retaining `"Help (F1)"` as `AccessibleName` and tooltip). Release-tier captures and runtime verification remain pending; registry status stays `partial 2.4` under the dated section 3 exception until proven.
