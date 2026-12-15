# Runbook: Temporary Support Access Governance

1. Support engineer requests grant: `POST /api/v1/platform/support-access/grants` with tenantId, supportEngineerUserId, purpose, scopePermissions (least privilege explicit list), expiryAtUtc (short, e.g. <= 4 hours). Request is audited.
2. Platform owner/approver approves: `POST /api/v1/platform/support-access/grants/{id}/approve`; grant remains time-limited and scoped.
3. Engineer assumes grant: `POST /api/v1/platform/support-access/grants/{id}/assume?tenantId=...`; request context carries grant id; all actions audited with support grant reference; tenant isolation/RLS remains enforced unless explicitly granted scope; never bypasses legal minimums or security controls.
4. Monitor tenant history `GET /api/v1/support-access/history`; review purpose/actions; expiry enforced automatically.
5. Revoke early: `POST /api/v1/platform/support-access/grants/{id}/revoke` with reason; audit recorded; sessions/tokens using grant blocked.
6. Access reviews quarterly; no standing support access; credentials/secrets never shared directly with support; use secret references/audited operations.

BMAD agent: Winston
