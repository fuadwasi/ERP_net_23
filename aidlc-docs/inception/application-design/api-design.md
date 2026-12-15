# API Design

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)
**Requirements**: BR-15, BR-25, F-15, FR-API-01..04, FR-COM, FR-LOC, D-12, D-14

## 1. Conventions

- Base path `/api/v1`; REST resource nouns in plural lowercase kebab-case; actions via sub-resource (`/tenants/{id}/suspend`, `/roles/{id}/permissions`, `/email-queue/{id}/retry`). OpenAPI contract committed at `docs/api/openapi.yaml` and matched to mapped routes by API test.
- JSON UTF-8 camelCase; timestamps ISO-8601 UTC (`Z`); dates `yyyy-MM-dd`; IDs GUID strings.
- Paging: query `page` (default 1, >=1), `pageSize` (default 20, max 200); response `{ items, page, pageSize, totalCount }`.
- Correlation: `X-Correlation-Id` accepted or generated; echoed on responses and included in error bodies/logs/audit.
- Idempotency: `Idempotency-Key` header supported/required for side-effecting commands (tenant onboarding, invitations, email enqueue/test, imports, workflow submit, exports); records store key+request hash+status/response; same key+same body replays response, same key+different body returns 409 `IDEMPOTENCY_CONFLICT`.
- Locale: `Accept-Language` and/or `X-Locale` support `bn-BD`/`en`; resolution explicit request → user preference → tenant default → `en`; response sets `Content-Language`/`X-Resolved-Locale`.
- Auth: JWT access bearer for users (with active session/membership); API clients authenticate via API key/client credentials using hashed secrets and scopes; `401 UNAUTHENTICATED` when missing/invalid, `403 FORBIDDEN`/`PERMISSION_DENIED` when lacking permission, `404 NOT_FOUND` for cross-tenant or missing resources (no existence leak), `409 CONFLICT` for invalid state/uniqueness/idempotency, `423 ACCOUNT_LOCKED`, `403 MFA_REQUIRED` when privileged access requires MFA, `410 GONE`/`422` for expired invitation tokens, `429 RATE_LIMIT_EXCEEDED` with `Retry-After`.
- Validation/error envelope: `{ code, message, details: [{ field, code, message }], correlationId }`; error codes stable/language-neutral; message localized; no stack traces/secrets. Standard statuses 400/401/403/404/409/413/415/422/423/429/500.

## 2. Endpoint Groups (v1)

| Group | Representative routes | Auth / permission |
|---|---|---|
| Tenants/platform | `POST /tenants`, `POST /tenants/{id}/provision`, `GET /platform/tenants`, `POST /tenants/{id}/suspend|reactivate|retire`, `GET /platform/usage` | Platform admin JWT; tenant list platform permission |
| Auth | `POST /auth/login`, `POST /auth/refresh`, `POST /auth/logout`, `GET /auth/memberships`, `POST /auth/session/tenant`, `POST /auth/mfa/enroll|verify`, `POST /auth/recovery/request|confirm`, sessions list/revoke | Public login/recovery with validation/rate limits; authenticated for others |
| Users/memberships/invitations | `GET/POST /users`, `POST /users/{id}/suspend|disable|reactivate|terminate`, `PUT /users/me/preferences` (language/timezone display preference), `POST /invitations`, `POST /invitations/{id}/resend`, `POST /invitations/accept`, `GET /memberships` | `users.*`, `invitations.*` + tenant membership; preference route self-only |
| Organization | `GET/POST /org/units`, `POST /org/units/{id}/children` or parent in create, `DELETE /org/units/{id}`, `GET/POST /org/positions`, `POST /org/transfers`, `GET /org/employees/{reference}/assignment?asOf=`, `GET/POST /org/reporting` | `organization.*`, branch/dept scope |
| Roles/authz | `GET/POST /roles`, `POST /roles/{id}/permissions`, `POST /roles/assignments`, `GET /permissions`, `POST /approval-limits`, `POST /delegations` | `authorization.*` |
| Configuration/secrets | `GET/POST /config/definitions`, `PUT /config/values`, `GET /config/resolve?key=...`, `GET /config/history`, `POST /secrets`, `POST /secrets/{id}/rotate`, `GET /secrets` (metadata only) | `config.*`, `secrets.*` |
| Communication/email queue | `POST /email-providers`, `POST /email/test`, `POST /communications/enqueue`, `GET /email-queue`, `GET /email-queue/{id}`, `POST /email-queue/{id}/cancel|retry`, `GET/POST /email-queue/suppressions`, `GET /communications/templates`, `POST /communications/templates` | `communication.email.*`, tenant scoped |
| Audit/governance/support | `GET /audit`, `GET /audit/verify`, `GET/POST /support-access/grants`, `POST /support-access/grants/{id}/approve|revoke`, `GET /retention-policies`, `PUT /retention-policies`, `POST /data-exports`, `GET /data-exports/{id}/download?token=` | `audit.*`, `support.*`, `data-governance.*` |
| Workflow | `POST /workflow/definitions`, `POST /workflow/instances`, `POST /workflow/instances/{id}/approve|reject|resubmit|cancel`, `POST /workflow/simulate` | `workflow.*` |
| Documents | `POST /documents` multipart, `GET /documents`, `GET /documents/{id}/download`, `POST /documents/{id}/versions`, `POST /documents/{id}/legal-hold` | `documents.*` |
| Numbering/jobs | `POST /numbering/sequences`, `POST /numbering/sequences/{id}/allocate`, `GET /jobs`, `POST /jobs`, `POST /jobs/{id}/cancel`, `GET /jobs/{id}/executions` | `numbering.*`, `jobs.*` |
| API clients/webhooks | `POST /api-clients`, `POST /api-clients/{id}/rotate`, `GET /api-clients`, `POST /webhook-subscriptions`, `GET /webhook-subscriptions/{id}/deliveries` | `integrations.*` |
| Entitlements/search/notifications | `GET/PUT /entitlements`, `GET /search?q=`, `GET /notifications`, `POST /notifications/{id}/read|archive` | `entitlements.*`, search/notification permissions |
| Localization | `GET/POST /localization/resources`, `POST /localization/resources/{id}/publish|retire`, `GET /localization/resolve?key=&locale=`, `GET /localization/check` | `localization.*` |
| Bangladesh legal | `GET/POST /legal/rule-sets`, `POST /legal/rule-sets/{id}/versions`, `POST /legal/rule-versions/{id}/approve|retire`, `GET /legal/rules/resolve?key=&asOf=`, `POST /legal/tenant-policy/validate`, `GET/POST /legal/calendars`, `GET /legal/calendars/resolve?asOf=`, `GET/POST /legal/templates`, `POST /legal/signoffs` | `legal.*` (compliance reviewer/admin); tenant policy validate tenant admin |
| Modules | `GET /modules`, `POST /modules/register` (platform), `POST /modules/{id}/enable|disable` (tenant) | `modules.*` |
| Bulk import/export | `GET /imports/templates/{type}`, `POST /imports` multipart, `GET /imports/{id}`, `GET /imports/{id}/errors`, `POST /imports/{id}/cancel`, `POST /exports`, `GET /exports/{id}`, `GET /exports/{id}/download?token=` | `imports.*`, `exports.*` |
| Operations | `GET /health`, `GET /health/ready`, `GET /metrics`, `GET /openapi/v1.json` (dev) | Public health/metrics restricted or standard ops; no secrets |

## 3. Security and Contract Details

- Tenant context validated server-side from token membership (or support grant); client TenantId/header mismatch -> 403 `TENANT_MISMATCH`; cross-tenant resource -> 404.
- Response DTOs never include password hashes, refresh tokens, secret values, protected template data, internal hashes or stack traces; secret metadata returns masked hint only.
- Multipart uploads enforce content type/size/extension allowlist, sanitized filename, malware-scan hook; downloads set safe `Content-Disposition`.
- Export/data-download tokens are accepted via `X-Download-Token` header (preferred) or query string token; access-log middleware redacts `token` query values and logs never include token material; downloads are one-time/expiring.
- Rate limiting applied globally/tenant/client with `429` + `Retry-After`; login/recovery tighter per-IP/account.
- OpenAPI exported/committed at `docs/api/openapi.yaml`; API tests assert all mapped routes documented and error envelope/idempotency/paging/localization consistent.
- Backward compatibility: additive v1 changes; breaking changes introduce `/api/v2`; response header versioning documented.

BMAD agent: Winston
