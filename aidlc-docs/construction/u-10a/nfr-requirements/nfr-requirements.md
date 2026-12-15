# U-10a NFR Requirements - Localization and Bangladesh legal-rule foundation

**Unit**: U-10a - Localization and Bangladesh legal-rule foundation
**Date**: 2026-12-15

## Targets and Controls
Bangla PDF must embed a Unicode font and preserve text; both locales must be complete or completeness check fails; legal approvals/retirements audited; no hardcoded user-visible strings; response caching bounded by TTL; all timestamps stored UTC and displayed in Asia/Dhaka.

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
