# Security posture - internal_IP_manager

What this tool can touch and send, and how it treats input it did not write. Canon home:
`SECURITY_AND_PRIVACY.md` sections 7 and 9. Reconciled against `src/` on 2026-11-25 for public GitHub Releases
and WinGet distribution (`INTIPM-0023`). The hosted privacy policy in `site/privacy.html` and the About page
privacy summary in `src/AboutPage.vb` are derived directly from the two inventories below.

## 1. Permission inventory

Declared permissions: none (empty, last reconciled 2026-11-25). A WinForms app has no permission manifest and
requests no elevation (no `requestedExecutionLevel`, no registry write, no startup hook in `src/`). Where the OS
declares nothing, a row describes the capability the app takes (section 7 item 8):

| Capability | Where | Consumed by | One-sentence justification |
| --- | --- | --- | --- |
| Reads and writes `ipnew.txt` under `%LocalAppData%\internal_IP_manager\` (or an existing `ipnew.txt` beside the resolved executable or working directory for legacy private drops) | `DeviceListStore.vb`, `Form1.vb` (`LoadCsvFile`, `SaveCsvFile`) | Start-up load, Save, save-on-close | The device list is the app's own data file; per-user storage ensures portable/WinGet launches from any working directory share one list |
| Reads and writes `%LocalAppData%\internal_IP_manager\settings.json` | `AppSettings.vb` | Settings dialog, Add by IP, Sync Router | Settings are stored per Windows user; the router password is stored only under DPAPI (CurrentUser scope) |
| Extracts bundled native .NET runtime files under `%TEMP%\.net` by default, or under the location set by `DOTNET_BUNDLE_EXTRACT_BASE_DIR` | .NET single-file host, enabled by `build.ps1 package` | Public executable startup | The bundled Windows runtime can start from the single executable shipped in the ZIP |
| Starts `arp.exe -a <ip>` (no shell, `UseShellExecute` false) | `Form1.vb` (`GetMacFromArpAsync`) | Refresh Online, Add by IP | Reads the OS ARP cache to fill a blank MAC; generates no traffic of its own |
| Reads `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize` value `AppsUseLightTheme` (read only) | `Theme.vb` (`ReadSystemDark`) | Start-up and every system preference change | The System theme follows the Windows app colour choice |
| Calls `DwmSetWindowAttribute` (dark title bar attribute) on the app's own windows | `Theme.vb` (`ApplyTitleBar`) | Every theme change | The title bar matches the theme; no other window is touched |
| Writes one diagnostic zip at a path the user picks in a save dialog | `DiagnosticReport.vb`, `AboutPage.vb` | Settings > About > Export diagnostics.. | The user hands it to whoever troubleshoots; it holds counts, versions and set or unset flags, redacted by content (addresses, MAC addresses, Windows user and machine names), never the device list, router address, login or password |
| Writes PNG captures and `report.txt` into the folder named after `--capture` | `UiCapture.vb`, `ApplicationEvents.vb` | Only a developer start with `--capture <folder>`; the app then exits without opening its window | Release evidence (captures, geometry, contrast) can show the active device list; settings are changed in memory only and never saved |
| Launches the default browser for the fixed URL `https://sza.od.ua` (`Process.Start`, `UseShellExecute` true) | `AboutPage.vb` (`OpenExternalUrl`) | Settings > About > author link (only on user click) | Opens the author's website when the user activates the `ABOUT-PAGE` credit link; opening About contacts nothing |

No prompt exists for these capabilities, so no justification sentence is shown at run time.

## 2. Network-surface inventory

No surface opens a listening port (no listener or server type in `src/`). Every row below is off until the user
clicks the button named in it, and ends when that one action ends.

| Surface | On by default | What turns it on | How long it lives | What leaves, to where |
| --- | --- | --- | --- | --- |
| ICMP echo (`Ping.SendPingAsync`, 1 s timeout, concurrency 20) | Off | Refresh Online (addresses already in the table that parse as IPs) or Add by IP (the range typed in Settings, at most 254 addresses) | Until every address has answered or timed out | An ICMP echo to each address. The range is user-typed and is not limited to private prefixes |
| Reverse DNS (`Dns.GetHostEntryAsync`) | Off | Same two buttons, only for an address that answered the ping | Per address, bounded by the system resolver | The device's IP address, as a lookup to the system-configured DNS resolver |
| TP-Link router web client (`RouterClient`) | Off | Sync Router, and only when a router address and password are set | One click: login, DHCP read, reservation writes (insert or update, never delete), then disposed; 15 s timeout per request | HTTP POSTs to the router address in Settings (default `192.168.1.1`, `http://` added when no scheme is typed). The login handshake sends the password RSA-encrypted and later requests AES-encrypted; reservation writes carry MAC, IP and comment |

Facts that bound the claims:

- No telemetry: the project has no `PackageReference` and no third-party NuGet dependencies (checked in
  `internal_IP_manager.vbproj`), and nothing in `src/` sends data anywhere but the three rows above.
- Bundled third-party notices: self-contained release ZIPs include `LICENSE` (MIT) and `THIRD-PARTY-NOTICES.txt`
  covering the 11 vendored Material Icons SVGs in `src/glyphs/` (Apache 2.0) and the bundled .NET 8 Runtime /
  Windows Desktop Runtime (MIT). The product mark in `assets/identity/` is original MIT-licensed artwork.
- The tracked `ipnew.txt` in git contains only the CSV header line (zero device rows); `build.ps1 check` fails if
  any device row is committed, and `build.ps1 package` excludes `ipnew.txt` and `settings.json` via an explicit
  allowlist.
- The router password is held in `settings.json` only as a DPAPI blob; it exists in plain text in memory for the
  duration of one Sync Router click and in the Settings dialog while it is open.
- Known limit of the router row: with the default `http://` the handshake keys are fetched over the same
  cleartext channel, so an attacker already on the LAN path could substitute them. The router offers only this
  web protocol; typing an `https://` address uses normal certificate validation.

## 3. Untrusted input

Two inputs are not trusted: `ipnew.txt` (it may be edited or replaced outside the app) and the router's replies.

| Check (canon section 9) | `ipnew.txt` loader | Router replies |
| --- | --- | --- |
| Refuse by size before reading | Met. `LoadCsvFile` checks `FileInfo.Length` against a 10 MB cap before reading | Met. `PostFormAsync` checks `Content-Length` and caps stream buffering at 2 MB |
| Paths from the document | None. The file name is the fixed `ipnew.txt`; nothing inside the file names a path | None. Replies supply only strings that become table cells |
| Value handed to a shell | None. `arp.exe` runs with `UseShellExecute` false on an address that passed `IPAddress.TryParse` or was generated from the validated range; the About link launch passes only the compile-time constant `https://sza.od.ua`, never file or user input | None. Outbound bodies are built with `JsonSerializer` and `Uri.EscapeDataString` |
| Malformed content | A row with the wrong field count is normalized (short rows padded with `""`, extra fields joined into the last column) and surfaced in a warning dialog, logged via `Debug.WriteLine`; `SaveCsvFile` escapes embedded quotes (`""`); a duplicate header name raises and is shown via `UserMessages.ShowError`; no crash path found | Invalid JSON, a missing `data`, `password`, `seq` or `stok` property, or a short key array raises, reaches the Sync Router handler, shows a message and disposes the client |
| Worst-case test with a bound | Not met. The tool has no tests by design, so no time or memory bound is measured. The parser regex has no nested quantifiers; its worst case is not measured | Not applicable: `System.Text.Json` with its default depth limit, no hand-written scanner |

(The previously parked data-safety defects in `LoadCsvFile` and `SaveCsvFile` - dropped malformed rows and unescaped double quotes - were fixed in `INTIPM-0019`; size caps were added in `INTIPM-0020`.)
