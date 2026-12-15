# U-02 NFR Requirements - Identity, authentication and memberships

**Unit**: U-02 - Identity, authentication and memberships
**Date**: 2026-12-15

## Targets and Controls
Auth endpoints rate-limited; password hash iterations 210,000 PBKDF2-SHA256; MFA secrets and SMTP-like secrets protected with AES-GCM and never returned; access tokens short-lived; refresh tokens hashed; all sessions revoked on disable/reset; no PII in logs beyond identifiers.

## Security and Compliance
- Enforce server-side authentication/authorization on every endpoint; never trust client-provided tenant IDs without membership validation.
- Secrets, tokens and passwords are never stored in plaintext, logs, cache values or audit details.
- Bangladesh jurisdiction defaults (`BD`, `BDT`, `Asia/Dhaka`, `bn-BD`, `en`) apply; legal rules are versioned, effective-dated and approval controlled.
- All outbound email is queued in the database and delivered by the scheduled dispatcher (default 60 seconds, configurable); no inline SMTP from request paths.

## Verification
- Unit tests are pure (no database/network/file system/SMTP/real clock dependency for business rules).
- Integration/API tests run against real SQL Server (or configured test SQL Server instance).
- Architecture tests enforce layer boundaries, no direct SMTP outside the adapter, direct `IMemoryCache` confinement and no `DbContext` leakage.

BMAD agent: Amelia
