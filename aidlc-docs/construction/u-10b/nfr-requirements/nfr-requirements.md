# U-10b NFR Requirements - API, integrations, entitlements, search, notifications and governance ops

**Unit**: U-10b - API, integrations, entitlements, search, notifications and governance ops
**Date**: 2026-12-15

## Targets and Controls
Correlation IDs and security headers on responses; rate limit 429 with Retry-After; idempotency conflicts 409; readiness checks database/cache/email queue; metrics expose queue/cache/http counters; API secrets hashed with SHA-256 and never listed; zero warnings/analyzers.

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
