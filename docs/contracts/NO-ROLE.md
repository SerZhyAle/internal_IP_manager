# NO-ROLE - pointer

| Field | Value |
| --- | --- |
| Contract | every catalog contract not listed in [README.md](README.md) |
| Home | Shared catalog; resolution is in CLAUDE.md |
| Role | None |
| Re-read | 2026-12-03 |

This repository declares no role in any contract outside the index. Two cases are stated so the next run does
not re-ask:

- **`ipnew.txt` is not a shared format.** It is this app's own user-authored device list. No catalog contract
  describes it, and no other product reads or writes it (the catalog holds no mention of it outside this
  repository's own test-lab report). The rule of INVARIANT 10 still applies to it as user data: a reader for
  every version that ever wrote it, which is why the loader renames legacy headers and adds missing columns.
- **`LAN-DISCOVERY` does not apply.** That contract is the mDNS and DNS-SD announcement of SZA services. This app
  announces nothing and browses for nothing; its ICMP and ARP scan of a user-typed range is its own feature
  (see [../SECURITY.md](../SECURITY.md) section 2).

The settings file (`settings.json`) is private to the app and is likewise not a shared format.
