# Runbook: Tenant Suspension, Reactivation and Retirement

1. Record reason/ticket reference.
2. Suspend: `POST /api/v1/tenants/{id}/suspend`. Effects: tenant status Suspended, tenant sessions revoked, tenant cache versions invalidated, audit event recorded.
3. Verify: tenant users receive 401/403 on protected APIs; cross-tenant access still denied; audit shows lifecycle action.
4. Reactivate: `POST /api/v1/tenants/{id}/reactivate`. Users must sign in again; caches repopulate on demand.
5. Retire (permanent): `POST /api/v1/tenants/{id}/retire`. Retain data per retention policy/legal hold; do not hard-delete without legal review.
**Escalation**: if sessions remain valid, check JWT signing key consistency and session revocation table via support access procedure; do not disclose secrets.

BMAD agent: Winston
