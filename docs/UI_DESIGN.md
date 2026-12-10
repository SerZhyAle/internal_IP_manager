# UI design profile - internal_IP_manager

The product's own profile under the shared UI contracts. The contract text lives in the catalog; the pointers in
[contracts/](contracts/README.md) name the versions this product implements. This file records only the
product-specific choices: tokens, permanent variants, inventories and what the release run measures. Ticket:
`tasks/archive/INTIPM-0009_unified-ui-contracts.md`, plan `tasks/TASK-9-unified-ui-contracts/INDEX.md`.

## 1. Tokens

One resolver, `src/UiTokens.vb`, turns the saved choices into the metrics of a window. No component carries a size
number of its own.

| Token | Pointer | Touch | Scales with |
| --- | --- | --- | --- |
| Target (command and rail row height, help button side) | 32 | 48 | interface size, DPI |
| Horizontal padding per side | 12 | 16 | interface size, DPI |
| Glyph | 16 | 20 | interface size, DPI, text size up to 1.25 |
| Glyph-to-caption gap, command gap, wrapped-row gap | 8 | 8 | interface size, DPI |
| Group gap | 16 | 16 | interface size, DPI |
| Corner radius / border | 4 / 1 | 4 / 1 | interface size, DPI |

- Interface size: Normal 1.0, Large 1.25, Very large 1.5. Compact (0.75) is read from a settings file that holds it
  and shown in the selector only then; it is offered to everyone after its smallest targets are measured at the
  release run (proposed floors: pointer 24, touch 36 logical px).
- Text size: Normal 1.0, Large 1.25, Very large 1.5, independent of the interface size. Text and rows grow first;
  glyphs grow by at most 25 percent over their tier.
- Input profile: Mouse and keyboard (Pointer) or Touch, read when a window opens; no input event switches it.

## 2. Permanent variants

| Variant | Contract | Reason |
| --- | --- | --- |
| Dialog answers OK and Cancel are text-only | BUTTONS | Simple, obvious answers |
| The help command is icon-only under Pointer profile (tooltip and accessible name "Help (F1)"), and shows caption "Help" beside `app.help` under Touch profile | BUTTONS | A familiar repeated command with sighted touch naming under section 11 item F |
| No overflow menu: all seven main commands stay visible and wrap whole; the window minimum width fits the widest | BUTTONS | Seven commands fit; hiding one would cost more than wrapping |
| The rail glyph policy is monochrome | SETTINGS-NAVIGATION | Permitted policy; one ink for three destinations |
| The rail is always visible, with no child level; the window is a fixed dialog sized once for its largest page | SETTINGS-NAVIGATION | Three destinations; no narrow layout exists, so no adaptation is needed |
| No collapsible groups; General separates Appearance and Scanning with plain headings | COLLAPSIBLE-GROUP | Six short rows fit without disclosure; every page is one topic |
| No boolean option exists | BOOLEAN-OPTION | The product has no on/off setting |
| Language selector holds one entry, `English` | APP-SETTINGS | The only locale; the row keeps its place for a second one |
| Native fields (text boxes, drop-downs) and the device table keep platform heights; their rows reach the target | UI-SIZING | Native controls; the row, not the field, carries the target |
| Native scrollbars and drop-down lists keep the system look in the dark theme | WINDOWS-UI | No WinForms API themes them; the release run reports the measured gap |
| The system message boxes keep the system's button order | WINDOWS-UI | System-owned dialogs; every destructive prompt already has a safe default |

## 3. Command inventory

| Surface | Command | Glyph | Kind |
| --- | --- | --- | --- |
| Main row | Save (Ctrl+S) | `action.save` | caption and glyph |
| Main row | Refresh Online (busy caption `Checking..` reserved) | `action.refresh` | caption and glyph |
| Main row | Settings | `app.settings` | caption and glyph |
| Main row | Add by IP | `action.scan` | caption and glyph |
| Main row | Sort by (menu, trailing `nav.dropdown`) | `action.sort` | caption, glyph, marker |
| Main row | Sync Router | `action.sync` | caption and glyph |
| Main row | Help | `app.help` | icon only (Pointer) / caption and glyph (Touch) |
| Settings first row | Help | `app.help` | icon only (Pointer) / caption and glyph (Touch) |
| Settings answers | Cancel, OK (primary, accent) | none | text only |
| About | Help, Export diagnostics.. | `app.help`, `action.export` | caption and glyph |

## 4. Settings inventory

| Rail destination | Glyph | Rows |
| --- | --- | --- |
| General (first) | `app.settings` | Appearance: Theme, Language, Input, Interface size, Text size; Scanning: IP Range |
| Router | `system.wifi` | Router, Login, Password |
| About (last) | `app.info` | description, version, author (`Serhii Zhyhunenko` - `https://sza.od.ua`), licence, privacy, program files, Help, Export diagnostics.. |

OK validates the range, then commits every page at once; Cancel drops every change; a page switch only changes
which page is visible. The last page shown reopens next time. Outward About resources (site, support, download,
repository) remain omitted while `INTIPM-0023` Phase 4 public release is held (`INTIPM-0013`); the `ABOUT-PAGE`
author credit block is implemented in `INTIPM-0027` (release captures and live link check pending), and
`INTIPM-0030` implemented the `DiagnosticReport.vb` `0.16` conformance fixes, Touch help naming, and Settings help-mark accessible name; full build and release-tier captures remain pending.

## 5. Theme

System, Light and Dark, applied to every attached window when OK commits and when Windows changes its app colour.
A Windows high-contrast theme wins: the surface and text roles then return system colours. Roles and their light
and dark values live in `src/Palette.vb`; text pairs are held at 4.5:1 and measured by the harness.

The product mark in the main caption, About and the two help layers comes from the same master.
The help layers put each command glyph beside its name and draw it in the current text colour. The shared
command definitions and the existing SVG resources drive both the window glyphs and the help glyphs.
See the local [PRODUCT-IDENTITY pointer](contracts/PRODUCT-IDENTITY.md) for the artwork inventory.

## 6. What the release run measures

`internal_IP_manager.exe --capture <folder>` renders the main window and every settings page for six scenarios
(light and dark, Normal to Very large, pointer and touch, large text) and writes `report.txt` with row heights,
widths against content, targets, the Cancel-then-OK order, the unchanged window rectangle across pages and the
contrast of every text pair; it exits 1 when a line fails. The release run repeats it at 100, 150 and 200 percent
display scale and in high contrast. Page-switch timings (at least 20 warm and 20 first-visit samples, p95 and
maximum) are read from About > Export diagnostics.. after switching pages.
