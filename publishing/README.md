# Publishing - IP Manager

Public release packaging and WinGet manifests for **IP Manager** (`SerZhyAle.InternalIPManager`).

## Frozen anchors

| Anchor | Value |
| --- | --- |
| WinGet `PackageIdentifier` | `SerZhyAle.InternalIPManager` |
| WinGet `PackageName` | `IP Manager` |
| Portable executable | `internal_IP_manager.exe` |
| Portable command alias | `internal_IP_manager` |
| Version profile | `PACKAGE-VERSIONING` 0.10 Windows desktop `dotted` (`vYY.MMDD.HHmm`) |
| GitHub repository | `https://github.com/SerZhyAle/internal_IP_manager` |
| Public documentation & privacy | `https://serzhyale.github.io/internal_IP_manager/` |

## Layout

- `publishing/winget/` - flat directory containing the three WinGet 1.12.0 manifests (strict CRLF line endings). Keep this folder flat with no extra files or archives so `winget validate --manifest publishing/winget` and `winget install --manifest publishing/winget` work directly.

## Release sequence (authorized releases only)

1. Choose and validate one Europe/Malta release minute pin:
   ```powershell
   pwsh -NoProfile -File .\scripts\version-stamp.ps1 -Tag v26.1125.1500
   ```
2. Build and verify the self-contained `win-x64` ZIP and `.sha256` sidecar:
   ```powershell
   pwsh -NoProfile -File .\build.ps1 package -Tag v26.1125.1500
   ```
3. Push the release tag (or run the GitHub Release workflow) to host the ZIP and `.sha256` on GitHub Releases.
4. Stamp all three manifests in `publishing/winget/` from the same tag pin and the published ZIP's SHA-256:
   ```powershell
   pwsh -NoProfile -File .\scripts\stamp-winget.ps1 -Tag v26.1125.1500 -Sha256 <SHA256>
   ```
5. Validate and local-install-test under a standard Windows user before submitting to `microsoft/winget-pkgs`:
   ```powershell
   winget validate --manifest publishing/winget
   winget install --manifest publishing/winget
   ```
   Launch the extracted ZIP and WinGet install on a Windows machine without .NET Desktop Runtime installed. Verify that a fresh public launch uses its per-user list even when the working directory contains an `ipnew.txt`. Save a row and relaunch from a second working directory to verify it persists. Separately verify that a private drop still opens its existing list.
