# PACKAGE-VERSIONING - pointer

| Field | Value |
| --- | --- |
| Contract | `PACKAGE-VERSIONING` |
| Version | 0.11, draft (`0.10` section 10 accepted 2026-11-22 via `fms-a:S4813`; `0.11` affects FastMediaSorter Android only) |
| Home | Shared catalog, `package-versioning/`; resolution is in CLAUDE.md |
| Role | Producer / Consumer |

IP Manager is registered under the Windows desktop `dotted` rendering:

- **Clock:** one validated `Europe/Malta` local minute per release (years 2000-2099; 2099-2100 requires a compatible amendment).
- **GitHub tag:** `vYY.MMDD.HHmm` (e.g. `v26.0926.2322`).
- **WinGet `PackageVersion` and PE `ProductVersion`:** `YY.MMDD.HHmm` (e.g. `26.0926.2322`).
- **Numeric PE `FileVersion` and `AssemblyVersion`:** `YY.int(MMDD).int(HHmm).0` (e.g. `26.926.2322.0`).
- **Monotonicity (P2):** `scripts/version-stamp.ps1` rejects any pin that does not strictly exceed previous git tags, release ledger entries, or `-PreviousVersion`.
- **Implementation:** `scripts/version-stamp.ps1` (fast self-test wired into `build.ps1 check`), `scripts/stamp-winget.ps1`, `build.ps1 package -Tag <v...>`, and `.github/workflows/release.yml`. Binary PE read-back and live WinGet verification remain release-tier evidence (`INTIPM-0023` Phase 4).
