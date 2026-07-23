# Phase 01 - Settings and secret storage

**Strategic spec:** [`../TASK-6-router-dhcp-sync.md`](../TASK-6-router-dhcp-sync.md)
**Tactical index:** [`INDEX.md`](INDEX.md)
**Status:** ✅ Done
**Depends on:** none - foundation phase
**Steps done:** 4 / 4

## Objective
Store router host, admin user, and a DPAPI-protected admin password in settings, expose them
through the settings dialog, and add the DHCP column constant other phases consume.

> **Path note:** source moved under `src/` mid-session; all paths below are `./src/...`.

## Files touched
| File | New / Modified | Line budget |
|------|:--------------:|------------:|
| `./src/Columns.vb` | Modified | ≤ 30 |
| `./src/AppSettings.vb` | Modified | ≤ 120 |
| `./src/FormSettings.vb` | Modified | ≤ 150 |

> **`*.Designer.vb` is a read-only zone** (CLAUDE.md). The new router controls are therefore
> built **programmatically in `FormSettings.vb`** (declare private fields, create + position
> them, add to `Controls`, grow the form), not in the designer. The existing designer controls
> are left untouched.

## Steps

### Step 01.1 - Add the DHCP column constant
**Files:** `Columns.vb`
**Depends on:** - start of phase

**Prompt for developer:**
> In module `Col`, add `Public Const Dhcp As String = "DHCP"`. This is the synthetic column
> name used by the grid indicator and the sync engine.

**Verification:**
- `Public Const Dhcp As String = "DHCP"` matches exactly once in `Columns.vb`.

**Status:** `[x]` done

---

### Step 01.2 - Add router access fields to AppSettings (password via DPAPI)
**Files:** `AppSettings.vb`
**Depends on:** - start of phase

**Prompt for developer:**
> Add `Public Property RouterHost As String = "192.168.1.1"` and
> `Public Property RouterUser As String = "admin"`. Add a serialized property
> `Public Property RouterPasswordProtected As String` that holds the DPAPI-encrypted
> password as Base64 (never the plaintext). Add two non-serialized helpers:
> `<JsonIgnore> Public WriteOnly Property RouterPassword As String` (or a
> `SetRouterPassword(value)` method) that encrypts via
> `ProtectedData.Protect(..., DataProtectionScope.CurrentUser)` and stores Base64 into
> `RouterPasswordProtected`, and `Friend Function GetRouterPassword() As String` that
> decrypts it (returns "" on empty/failure, logging via `Debug.WriteLine`). Add
> `Imports System.Security.Cryptography` and `Imports System.Text.Json.Serialization`.

**Verification:**
- `RouterHost`, `RouterUser`, `RouterPasswordProtected` each declared once.
- `ProtectedData.Protect` and `ProtectedData.Unprotect` each referenced once.
- `GetRouterPassword` declared once; no property writes the plaintext password into a
  serialized field (grep: plaintext password only flows through Protect/Unprotect).

**Status:** `[x]` done

---

### Step 01.3 - Add router controls programmatically (no designer edit)
**Files:** `src/FormSettings.vb`
**Depends on:** Step 01.2

**Prompt for developer:**
> In `FormSettings.vb`, declare private fields `txtRouterHost`, `txtRouterUser`,
> `txtRouterPassword` (TextBoxes; password box `UseSystemPasswordChar = True`) plus their
> labels. Add a private `BuildRouterControls()` that creates, positions (below the IP-range
> row), and adds them to `Me.Controls`, then grows `Me.ClientSize` and repositions the OK/
> Cancel buttons so everything stays visible. Call it from `FormSettings_Load` (before
> populating values). Do **not** edit `FormSettings.Designer.vb`.

**Verification:**
- `txtRouterHost`, `txtRouterUser`, `txtRouterPassword` each declared once as private fields.
- `UseSystemPasswordChar = True` present.
- `Me.Controls.Add(txtRouterPassword)` present; `FormSettings.Designer.vb` is unchanged.

**Status:** `[x]` done

---

### Step 01.4 - Bind router fields in FormSettings
**Files:** `FormSettings.vb`
**Depends on:** Step 01.3

**Prompt for developer:**
> Add public properties `RouterHost`, `RouterUser`, `RouterPassword As String` on
> `FormSettings`. In `FormSettings_Load`, populate `txtRouterHost`/`txtRouterUser`/
> `txtRouterPassword` from those properties. In `btnOk_Click`, after the IP-range validation
> passes, copy the three textbox values back into the properties before setting
> `DialogResult.OK`. Trim host/user. Do not validate the password (any value allowed).

**Verification:**
- Properties `RouterHost`, `RouterUser`, `RouterPassword` each declared once on `FormSettings`.
- `FormSettings_Load` assigns `txtRouterHost.Text`, `txtRouterUser.Text`, `txtRouterPassword.Text`.
- `btnOk_Click` reads all three textboxes into the properties.

**Status:** `[x]` done

## Phase done criteria
- [ ] Every `Step 01.*` is `[x] done`.
- [ ] `dotnet build internal_IP_manager.sln` succeeds (this phase touches a designer file and wiring).
- [ ] Grep for `TODO(phase-01)` returns zero hits.
- [ ] Changelog entry added for every file in "Files touched".

## Handoff notes
Established: settings carry `RouterHost`/`RouterUser` plus a DPAPI-protected password with
get/set helpers; `Col.Dhcp` exists. Form1 wiring of these into the dialog call happens in
Phase 05 (the `tsbSettings_Click` handler reads/writes the new fields).

## Rollback plan
Revert phase commit(s). No persisted-data migration; old `settings.json` loads unchanged
(new fields default).
