# PRODUCT-IDENTITY - pointer

| Field | Value |
| --- | --- |
| Contract | `PRODUCT-IDENTITY` |
| Version | 0.11, draft (`0.8` pinned-tab optional; `0.9` 128 px `header.png` covers `CONTEXT-HELP` 0.7 cap-height range; `0.10` empty site screenshot set; `0.5`/`0.7`/`0.11` N/A) |
| Home | Shared catalog, `product-identity/`; resolution is in CLAUDE.md |
| Role | Producer of manifest schema 1 |
| Status | Partial. Rungs 1 to 3 and the source bindings of rung 4 are checked (`Test-ProductIdentity.ps1` PASS, 6 files). Packaged appearance is release evidence. |

The [identity manifest](../../assets/identity/identity-manifest.json) lists the original IP Manager SVG and its renditions.
The master and its renditions use the repository's MIT licence. Regenerate them with `pwsh -NoProfile -Sta -File scripts/build-identity.ps1`.
Run the same command with `-Check` to compare output byte for byte.

| Surface | Binding |
| --- | --- |
| `app.exe-ico`, `app.titlebar` | The same nine-frame ICO is embedded in the Windows executable and used by the main form. |
| `app.about`, `help.head` | The same embedded PNG appears next to the About and native help headings. |
| `readme.head` | The README displays the SVG next to the product name. |
| `site.icon`, `site.brand` | `site/favicon.ico` and `site/assets/mark.svg` are site copies of the ICO and SVG master validated by `scripts/check-release-surfaces.ps1` (`site/PROVENANCE.txt`). |
| Control glyphs | `src/glyphs/` keeps catalog SVGs by `ICON-SET` vocabulary id. The help gate checks command glyph coverage. |

The diagram inventory is empty. The README file listing is text, and generated UI captures are identified in
the [documentation index](../README.md). Store, tray, installer and family surfaces remain inapplicable. The release walk covers the installed appearance and both help layers.
