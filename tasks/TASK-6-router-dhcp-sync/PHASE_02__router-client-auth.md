# Phase 02 - Router client authentication

**Strategic spec:** [`../TASK-6-router-dhcp-sync.md`](../TASK-6-router-dhcp-sync.md)
**Tactical index:** [`INDEX.md`](INDEX.md)
**Status:** ⬜ Not started
**Depends on:** Phase 01
**Steps done:** 0 / 4

## Objective
A self-contained `RouterClient` that logs into the TP-Link "stok" web interface (RSA/MD5/
AES-CBC handshake) and exposes an authenticated, encrypted request primitive.

## Files touched
| File | New / Modified | Line budget |
|------|:--------------:|------------:|
| `./RouterClient.vb` | New | ≤ 420 |

> Crypto-heavy. If it heads past ~420 lines, split the crypto primitives into a separate
> `RouterCrypto.vb` helper (extraction step) rather than overflowing the file.
> Exact wire-format correctness is proven at `/verify` against the live router, not by these
> static checks — keep functions small and named so the verify run can be diagnosed.

## Steps

### Step 02.1 - Crypto primitives
**Files:** `RouterClient.vb`
**Depends on:** - start of phase

**Prompt for developer:**
> Add `Imports System.Security.Cryptography` and `Imports System.Text`. Implement private
> helpers: `RsaEncrypt(modulusHex As String, exponentHex As String, data As String) As String`
> (PKCS#1 v1.5, block-chunked to the key size, hex output), `AesEncrypt`/`AesDecrypt` using
> AES-CBC/PKCS7 with a per-session key+iv (16-byte ASCII), and `Md5Hex(s As String) As String`.
> No network calls here.

**Verification:**
- `RouterClient.vb` exists.
- `Function RsaEncrypt`, `Function AesEncrypt`, `Function AesDecrypt`, `Function Md5Hex` each
  declared once.

**Status:** `[ ]` not done

---

### Step 02.2 - Client shape and session state
**Files:** `RouterClient.vb`
**Depends on:** Step 02.1

**Prompt for developer:**
> Declare `Friend Class RouterClient` with a constructor taking host, user, password. Hold a
> single `HttpClient` (cookie container enabled), and private session fields: `_stok As String`,
> the AES key/iv, and a `_seq As Integer`. Add `Public ReadOnly Property IsLoggedIn As Boolean`
> (true when `_stok` is non-empty). Implement `IDisposable` to dispose the `HttpClient`.

**Verification:**
- `Friend Class RouterClient` declared once.
- Constructor accepts three parameters (host, user, password).
- `Property IsLoggedIn` declared once; `Implements IDisposable` present.

**Status:** `[ ]` not done

---

### Step 02.3 - Login handshake
**Files:** `RouterClient.vb`
**Depends on:** Step 02.2

**Prompt for developer:**
> Implement `Public Async Function LoginAsync() As Task`. Steps, all POSTs to
> `http://<host>/cgi-bin/luci/;stok=/login?form=<form>`:
> (1) `form=keys`, body `operation=read` → parse `data.password = [n,e]` (RSA key for the
> password). (2) `form=auth`, body `operation=read` → parse `data.seq` and `data.key = [n,e]`
> (RSA key for the signature). (3) build the login: RSA-encrypt the password with the keys
> from (1); generate the AES key+iv; encrypt `operation=login&password=<rsaPwd>&confirm=true`
> with AES → `data`; compute `hash = Md5Hex(user & password)`; build the signature string
> (`key=<aesKeyIv>&...&h=<hash>&s=<seq + len(data)>`) and RSA-encrypt it with the key from (2)
> → `sign`. (4) `form=login`, form fields `sign` and `data` → read `Set-Cookie: sysauth=...`
> and the AES-decrypted `data.stok`; store `_stok`, init `_seq`. Throw a descriptive exception
> on any non-success response. Detect the firmware variant (AES-wrapped vs simplified ≥1.11.0)
> by the RSA key length and branch accordingly.

**Verification:**
- `Public Async Function LoginAsync() As Task` declared once.
- The three login form names `"keys"`, `"auth"`, `"login"` each appear.
- `_stok` is assigned inside `LoginAsync`.

**Status:** `[ ]` not done

---

### Step 02.4 - Authenticated request primitive
**Files:** `RouterClient.vb`
**Depends on:** Step 02.3

**Prompt for developer:**
> Implement `Private Async Function RequestAsync(path As String, body As String) As Task(Of String)`
> that POSTs to `http://<host>/cgi-bin/luci/;stok=<_stok>/<path>`, AES-encrypting the body and
> AES-decrypting the response `data` (per the firmware variant), incrementing `_seq`, and
> returning the decrypted JSON text. Throw if not logged in.

**Verification:**
- `Private Async Function RequestAsync` declared once with `(path, body)` signature.
- `_stok` is referenced in the request URL construction.

**Status:** `[ ]` not done

## Phase done criteria
- [ ] Every `Step 02.*` is `[x] done`.
- [ ] `dotnet build internal_IP_manager.sln` succeeds.
- [ ] Grep for `TODO(phase-02)` returns zero hits.
- [ ] Changelog entry added for `RouterClient.vb` (+ `RouterCrypto.vb` if extracted).

## Handoff notes
Established: `RouterClient` can log in and run authenticated encrypted requests. No DHCP
semantics yet. The plaintext password lives only in memory inside the client instance.

## Rollback plan
Revert phase commit(s). New file only; deleting it and its changelog entry fully reverts.
