# Changelog

## [Unreleased] - TASK-6 router DHCP sync

### Phase 01 - settings and secret storage
- `src/Columns.vb` - add `Col.Dhcp` constant for the DHCP indicator column.
- `src/AppSettings.vb` - add `RouterHost`, `RouterUser`, DPAPI-protected `RouterPasswordProtected`, and `SetRouterPassword`/`GetRouterPassword` helpers (CurrentUser scope).
- `src/FormSettings.vb` - add router host/login/password fields built in code (designer untouched) and bind them through `RouterHost`/`RouterUser`/`RouterPassword`.

### Phase 02-03 - RouterClient (TP-Link "stok" login + DHCP)
- `src/RouterClient.vb` - new. TP-Link Archer BE550 web client. Login (verified live): password RSA-**PKCS#1 v1.5**, signature RSA-**OAEP(SHA-1)**, credential hash **SHA-256("admin"+password)**, AES-CBC body, signature AES-key fields as short forms **`k=`/`i=`**, 53-char signature chunks, `confirm=true` to pass the single-session limit. Authenticated requests: **HMAC-SHA256** signature with the hash replaced by **SHA-256(encrypted body)** (REPLACE_HASH). DHCP lease/reservation read (`GetLeasesAsync`/`GetReservationsAsync`) and reservation create/update (`SetReservationAsync` - `operation=insert`/`update` with the item as JSON in `new=`, dash-separated MAC, no delete). All verified live: login, lease + reservation read, and a reservation insert (added on a free IP, then removed for cleanup via `operation=remove&old=<json>`).

### Phase 04 - sync engine
- `src/RouterSync.vb` - new. MAC-keyed merge of router DHCP state into the table (sets `Col.Dhcp`, fills blank Name/MAC) and `ComputePushSet` (app-wins, never deletes).

### Phase 05 - sync UI
- `src/Form1.vb` - add `Col.Dhcp` to the schema, a synthetic "DHCP" indicator column (R/L glyph + colour) in `ConfigureDataGridView`/`CellFormatting`, a code-built "Sync Router" toolbar button, the `tsbSyncRouter_Click` orchestration (login → read → merge → push → summary), and router-field persistence in `tsbSettings_Click`.
