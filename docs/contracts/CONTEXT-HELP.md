# CONTEXT-HELP - pointer

| Field | Value |
| --- | --- |
| Contract | `CONTEXT-HELP` |
| Version | 0.8, draft |
| Home | Shared catalog, `in-app-help/`; resolution is in CLAUDE.md |
| Role | Consumer |
| Status | Partial: layer form built on both windows, rung 1 held, `INTIPM-0030` heading-mark naming implemented, rung 3 walk pending |

The contract asks for in-app help on every window: F1 handled at the window, a `?` button in the top-right
corner, and an answer in the form the product chooses per window.

In `internal_IP_manager` both windows (`Form1`, `FormSettings`) answer F1 and carry a `?` button with the
`app.help` glyph and the name "Help (F1)". The answer is the layer form on both: a read-only picture of the
window with numbered pins, a panel with one numbered marker per element, closed by Esc, F1 or a click outside.
Both layer titles show the `help.head` rendition and each qualifying entry uses the same `ICON-SET` glyph
as the command. The layer applies the artwork placement of section 11 items Q and R. This single-executable
tool provides native help, so HTML page anatomy, a favicon and conformance rung 2 (including 0.8 section 13
capture-freshness carry-forward) are inapplicable. Section 12 (`0.7`) settings heading mark accessible naming is implemented in `INTIPM-0030`: when a layer surface heading omits the product name (`"Settings"` in `src/help-map.json`), `HelpLayer` passes `HelpMap.ProductName()` (`"IP Manager"`) to `ProductIdentity.HeaderMark`, setting `AccessibleRole.Graphic` and `AccessibleName`.

- **Help map:** `src/help-map.json`, embedded in the exe, read by the resolver (`HelpAsk.Ask`) and by the gate.
- **Help text:** `src/HelpContent.vb`, English only (the UI ships one locale).
- **Gate (rung 1):** `scripts/check-help.ps1`, run by `pwsh -File .\build.ps1 check`. It checks the mapped windows, entries and shared command glyph assets.
- **Message boxes:** one grouped `none` row in the map (rule 4), counted by the gate.
- **Not yet proven:** the walk (F1 and the button on both windows, all four dismissals, keyboard, focus return,
  a layer opened during a running scan) and the compile. Both belong to the release pre-flight
  (`build.ps1 rebuild`, then `/verify --build`). The catalog registry row stays `partial` until then.

Layer implementation: `INTIPM-0008`. Product artwork and element glyphs: `INTIPM-0017`.
