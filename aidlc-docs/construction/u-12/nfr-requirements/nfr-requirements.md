# U-12 NFR Requirements - Bulk import/export framework

**Unit**: U-12 - Bulk import/export framework
**Date**: 2026-12-15

## Targets and Controls
Limits and background threshold >500 rows; processing must not block request thread for large files; UTF-8 with Bangla preserved; error report localized; idempotent replay; single-use expiring download; audit all imports/exports/cancellations; cancellation idempotent or explanatory.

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
