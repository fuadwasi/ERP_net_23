# ADR-0001: Tenancy, Identity, Effective Dating and Authorization Decisions

**Status**: Accepted (Requirements batch; D-01..D-09, D-11..D-17)
**Date**: 2026-12-15
**Decider**: Product Owner with Winston (Architect)

## Context
The knowledge document leaves isolation, identity, employee boundary, organization/effective dating, authorization, configuration, secrets, workflow, communication, billing, API, localization, NFRs, data governance and support access open. Requirements batch recorded D-01..D-31 with binding amendments AMD-01..AMD-05.

## Decisions
- **D-01 program scope**: whole Core Platform program PRD; first wave I-1 Tenant & Identity and I-2 Organization & Authorization; foundations (U-14 caching, U-10a localization/legal, U-11 module contract, U-12 bulk) delivered early/after core services.
- **D-02 tenant isolation**: shared SQL Server database with `TenantId` on tenant tables, EF Core global query filters, SQL Server RLS session context, server-resolved tenant context, tenant-scoped cache/queue/storage/audit; cross-tenant returns 404. Hybrid dedicated database out of current scope.
- **D-03 identity**: central `Users` identity separate from `TenantMemberships`; email/employee-ID login; PBKDF2-HMAC-SHA256 password hash; lockout/throttle; hashed single-use expiring invitation/recovery tokens; JWT access + rotating refresh sessions; mandatory TOTP MFA for admins (and standard-user MFA policy).
- **D-04 user vs employee**: identity is not an employee record; future HR owns detailed employment data; Core supplies stable identifiers, employee references, effective-dated assignments and integration events. Termination/suspension disables membership/sessions without deleting identity/audit.
- **D-05 effective dating**: organization assignments/reporting/config/legal rules are effective-dated additive versions; never overwrite history; as-of resolution returns context effective on date.
- **D-06 authorization**: RBAC roles + module/resource/action permissions + nine data scopes (`Own`, `Assigned`, `DirectReports`, `Team`, `Department`, `Branch`, `BusinessUnit`, `AllTenant`, `Explicit`) + ABAC context + approval limits/delegations + SoD/self-approval refusal; enforced server-side on APIs/jobs/reports/exports; hidden UI never authorization.
- **D-07 configuration**: resolution Platform → Tenant → Branch → Module → User; definitions declare allowed scope/validation/sensitivity/overridable; mandatory platform/compliance minimums non-overridable; versioned values with effective dates and audit.
- **D-08 secrets/residency**: `SecretReference` metadata only in DB; secret material in secret store/vault, dev env/user store; no secrets in logs/cache/queue/git; rotation/revocation; Bangladesh hosting/data-residency preference recorded and verified in production readiness.
- **D-09 workflow**: reusable versioned definitions/instances with conditional/amount routing, multi-level approvals, delegation, escalation, rejection/resubmission, timeout, simulation and transition audit; modules own business data.
- **D-11 billing**: plans/subscriptions/entitlements built; external payment gateway integration deferred.
- **D-12 API**: REST `/api/v1`, OpenAPI committed, JWT + API clients/keys, idempotency, correlation IDs, paging, rate limits, error contract with stable codes/localized messages.
- **D-13 localization/Bangladesh rules**: bn-BD/en first-class, module-owned versioned resources/templates, fallback chain, Bangla Unicode/collation/fonts, locale-aware formatting, search filtered; legal rules are versioned effective-dated data.
- **D-14 NFR**: 95% interactive requests ≤2s and p95 ≤500ms; 2000 concurrent active users; reports/exports p95 ≤10s or background; 99.9% availability, RPO ≤1h/RTO ≤4h via Warm Standby DR; queue dispatcher 60s default/due p95 ≤120s; cache hit ≥90%/instrumented zero DB call on repeat; coverage API/domain ≥80%, console ≥65%, zero warnings/lint.
- **D-15 data governance**: retention per category, legal hold blocks deletion, tenant-scoped export, controlled audited deletion, audit retention ≥90 days.
- **D-16 support access**: explicit purpose-scoped time-limited least-privileged SupportAccessGrant approved and revocable; grant-ID audited; tenant admin review history.
- **D-17 audit tamper resistance**: append-only hash-chained audit events; query/verify; no secrets/PII over-collection; alert on tampering.

## Consequences
Every tenant table has TenantId/RLS; all protected paths share authorization evaluator; org/config/legal changes create versions; secrets never persisted directly; payment/HR detailed execution deferred; performance/security/DR evidence required at readiness.

BMAD agent: Winston
