# U-01 NFR Requirements - Tenant and isolation

**Unit**: U-01 - Tenant and isolation
**Date**: 2026-12-15

## Targets and Controls
Tenant isolation is enforced at API authorization, EF query filters and SQL Server RLS; requests returning cross-tenant data must return 404. P95 read latency target <= 300 ms; lifecycle writes audited; no secret exposure; all user-visible messages localized.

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
