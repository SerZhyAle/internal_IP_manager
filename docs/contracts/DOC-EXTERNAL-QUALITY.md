# DOC-EXTERNAL-QUALITY - pointer

| Field | Value |
| --- | --- |
| Contract | `DOC-EXTERNAL-QUALITY` |
| Version | 0.14, draft |
| Home | Shared catalog, `documentation-quality/`; resolution is in CLAUDE.md |
| Role | Consumer |
| Status | Partial (static site and WinGet metadata prepared in `INTIPM-0023` and `INTIPM-0028`; live Pages and WinGet verification pending first authorized release) |

Public user-facing documentation lives in:

- `site/index.html` - landing page, WinGet and GitHub Releases install instructions, per-user data location and legacy private-drop migration steps.
- `site/privacy.html` - plain-language privacy policy derived from `docs/SECURITY.md`.
- `publishing/winget/SerZhyAle.InternalIPManager.locale.en-US.yaml` - WinGet listing metadata pointing to the canonical Pages and GitHub URLs.
- `README.md` - repository overview and developer/user quick start.

`scripts/check-release-surfaces.ps1` validates the `site/` allowlist, single `<h1>`, canonical/`og:url` metadata, relative links, sitemap coverage, `sza-kit.css` provenance hash and placeholder absence on every `build.ps1 check` and GitHub Pages workflow run.
