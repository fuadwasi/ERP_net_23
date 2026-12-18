# U-CRM-03 NFR Requirements

**Title:** Send, approval loop, validity/expiry, rejection/withdrawal, audit history
**Date:** 2026-12-19

- Reliability: transaction/locks around send; idempotent expiry; no duplicate notices/audit.
- Security: permissions and ownership enforced server-side; audit append-only.
- Observability: expiry job health/callable run; correlation IDs in audit.

BMAD agent: Amelia
