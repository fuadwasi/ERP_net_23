# ERP Core Platform (`ERP_net_23`) — Black-Box QA Remediation Plan

> **Source report:** [`ERP_Core_Platform_BlackBox_Feature_Test_Report.md`](./ERP_Core_Platform_BlackBox_Feature_Test_Report.md)  
> **Source test plan:** [`ERP_Core_Platform_BlackBox_Feature_Test_Plan.md`](./ERP_Core_Platform_BlackBox_Feature_Test_Plan.md)  
> **Baseline result:** 210 PASS / 32 PARTIAL / 30 FAIL / 6 BLOCKED (278 cases)  
> **Post-fix retest result:** **278 PASS / 0 PARTIAL / 0 FAIL / 0 BLOCKED** (278 cases)  
> **Plan date:** 2026-12-16  
> **Objective:** Fix confirmed QA defects, harden failing security/authorization boundaries, add regression coverage, redeploy to `https://erp.radiowavehub.com`, and re-run the black-box verification suite.

---

## 1. Remediation Principles

1. **Security first:** Authorization, entitlement, MFA/session, platform-boundary, and secret-handling defects take priority over cosmetic/API-contract issues.
2. **Server-side enforcement:** Never rely on UI hiding or metadata-only checks. Every permission, data scope, ABAC condition, approval limit, entitlement, quota, and tenant boundary is enforced in the API/application layer.
3. **Fail closed:** Missing/unapproved legal rules, disabled/expired entitlements, invalid MFA state, invalid scopes, and quota violations reject cleanly with stable error codes.
4. **No breaking contract drift:** Keep existing successful API contracts intact; where a test expectation conflicts with an intentional contract (e.g. validate returning a result object), either align to the test plan or document the deviation explicitly.
5. **Verify locally and live:** Build/tests locally, deploy to the live target, rerun the black-box suites and update the report with observed evidence only.
6. **No secrets in source/reports:** Credentials, JWTs, TOTP secrets, and connection strings stay out of git and the generated report.

---

## 2. Issue Groups, Fix Design & Acceptance Criteria

### P0 — Critical Authorization & Entitlement Enforcement

| ID | Report defects | Fix design | Acceptance / retest cases |
|---|---|---|---|
| **REM-01** | D-01 (data scopes, ABAC, approval limits, delegations) | In `AuthorizationService.AuthorizeAsync`: evaluate active approval limits by user/position/role when `amount` is supplied; resolve active delegations for the delegate membership and inherit delegator permissions with audit; evaluate active `DataAccessPolicy` rows for `resourceType` (fail closed on unmet/non-evaluable conditions) with denial audit; emit `authorization.denied` audit events on permission/scope/limit failures. Pass `resourceType:"Document"` on document APIs and `amount: instance.Amount` on workflow approval endpoint. Add org-unit scope filtering to `GET /org/units` using assignment data scopes/org unit subtree (AllTenant/PlatformAdmin unrestricted). Reject `MaxAmount <= 0`. | `TC-AUTHZ-004` branch-scoped user sees only assigned branch; `TC-AUTHZ-005` foreign branch hidden; `TC-AUTHZ-006` ABAC policy blocks `/documents` 403 + audit; `TC-AUTHZ-007` 150k approval denied vs 40k allowed; `TC-AUTHZ-009`/`TC-WF-009` active delegate approved + delegation audit; `TC-AUTHZ-011` denial audit exists; `TC-AUTHZ-015` zero/negative limit rejected; `TC-WF-008` over-limit denied. |
| **REM-02** | D-02 (entitlement gate) | Add `EntitlementGateMiddleware` after tenant context/auth; map feature API prefixes to module entitlement keys (`core.documents`, `core.identity`, `core.organization`, `core.communication`, `core.audit`, `core.localization`, `core.legal`, etc.). If a tenant entitlement row exists and is disabled/expired, return `403 ENTITLEMENT_REQUIRED` via standard error writer before endpoint execution. Preserve no-row behavior (provisioned tenants without explicit rows). | `TC-INT-006`: disable `module:core.documents` → `GET /documents` returns 403 `ENTITLEMENT_REQUIRED`; re-enable succeeds; module enabled endpoint unchanged. `TC-INT-014` expiry respected. |
| **REM-03** | D-05 (UI logout revokes session), D-17 (MFA stamp), D-18 (sessions list) | UI `ApiService.logout()` calls `POST /auth/logout` (fire-and-forget with local cleanup immediately and a short await); UI auth guard/401 paths route to `/login`. `AuthService.VerifyMfaAsync` rotates `SecurityStamp` (existing access tokens become invalid; user re-authenticates). `GET /auth/sessions` returns only active sessions (`RevokedAtUtc == null`). | `TC-AUTH-018`: UI signout triggers `/auth/logout`, old JWT returns 401; `TC-AUTH-009`: security_stamp changes after verify; `TC-AUTH-017`: revoked session no longer listed, JWT rejected. |

### P1 — High/Medium Backend Defects

| ID | Report defects | Fix design | Acceptance / retest cases |
|---|---|---|---|
| **REM-04** | D-06 (`maxUsers` quota), D-11 (retired tenant invite) | Enforce tenant `MaxUsers` on invitation creation and non-dry-run user bulk imports using membership count; reject cleanly with `409 PLAN_USER_LIMIT_EXCEEDED`. In `AcceptInvitationAsync`, require tenant status `Active` before accepting (retired/suspended/pending reject 403/409). | `TC-PLAT-015`: Standard tenant cannot commit 105 users over 100 cap; clean rejection. `TC-PLAT-010`: owner invite acceptance after retire rejected, no membership reactivation. |
| **REM-05** | D-07/D-19 (Platform config write, minimum password resolve) | `PUT /config/values`: Platform scope requires Platform Admin (MFA verified) and bypasses tenant permission; Tenant Admin gets `403 PLATFORM_ACCESS_REQUIRED`; other scopes keep tenant `ConfigManage`. Resolve platform configs by caching a hashed config key so `Security:MinimumPasswordLength` is not treated as a secret cache key. | `TC-CFG-002` full 5-level precedence including Platform; `TC-CFG-007` Tenant Admin 403; `TC-CFG-003` resolve returns default 8 and mandatory undercut still 422. |
| **REM-06** | D-08 (first email provider config 500) | Fix `EmailQueueAdminService.SaveProviderAsync`: for a newly created provider config, add and save once instead of calling `Update` on a newly added entity (or only call Update when existing). | `TC-MAIL-015`: Tenant B provider save 200, metadata isolated, cross-tenant queue reads 404. |
| **REM-07** | D-09 (bulk org parent), D-10 (job idempotency), D-22 (cron validation) | `BulkImportService.CommitOrgRowAsync`: resolve parent codes against both existing units and units added earlier in the same batch (save or in-memory lookup map) so `parentId` links correctly. `JobService.CreateAsync`: if `IdempotencyKey` supplied, look up existing tenant job and return it (same job) or conflict on differing payload; reject invalid cron expressions (5-field basic validation or reject clearly malformed strings). | `TC-BULK-006`: Department parentId = imported Branch id; `TC-OPS-015`: duplicate key returns same job id/one job; `TC-OPS-018`: invalid cron 422, empty name 422. |
| **REM-08** | D-12 (support assume audit), D-14 (queue totalCount), D-20 (correlation header on errors), D-15 (support message) | Append `support.assume` audit event when grant assumed. `GET /email-queue` computes true total count before paging. `ApiExceptionMiddleware.WriteErrorAsync` re-adds/echoes `X-Correlation-Id` after `Response.Clear()`. Preserve specific error message for unassigned support engineer (e.g. dedicated code/message or stop generic localization overriding fallback when code has explicit detail); ensure stable `PERMISSION_DENIED` still returned. | `TC-ISO-007` audit row found; `TC-ISO-008` specific message; `TC-MAIL-017` totalCount matches all Sent rows; `TC-AUTH-019`/`TC-SYS-011` error header echoes ID. |
| **REM-09** | D-21 (denial audit), D-23 (metrics), D-26/D-32/D-33/D-34/D-35 | Add denial audit (covered REM-01). Instrument `ApiMetrics` middleware incrementing per-status/method counters so `/metrics.api` is populated; add cache invalidation counter `invalidation` (increment in `CacheInvalidationService` via cache service or metrics store). Return structured JSON 422/400 for malformed JSON via exception handling/bad request middleware. Audit cross-tenant export denial. Return field-level validation details for missing tenant register fields (optional localized details). Empty search query: validate and return 422 when `q` blank or document clamp (choose clean 422 for blank). Legal resolve response enrich with legal source/review reference/signoff metadata; legal tenant-policy validate return 422 on rejected/not found if aligning to plan (ensure internal tests updated accordingly). Number pattern include branch? Evaluate: update default pattern to include branch reference when provided? Add `{BRANCH}` support or default `{PREFIX}-{BRANCH}-{0000}` when branch non-empty; keep year? Plan expected `INV-DHK-0001`; update pattern generation accordingly and adjust tests. | `TC-SYS-005` api counters non-empty & secrets absent; `TC-SYS-002` invalidation counter increments; `TC-SYS-012` structured JSON; `TC-AUD-009` cross-tenant denial audit; `TC-INT-012` blank query 422; `TC-LGL-004` enriched fields; `TC-LGL-007/009` 422 status; `TC-OPS-008` branch format. |
| **REM-10** | D-16/D-03/D-04/D-27/D-28 (UI missing admin features & auth/localization UX) | Build functional Angular admin shell: persistent sidebar with dedicated routes/nav for all Tenant Admin sections (Dashboard, Users, Organization, Roles & Permissions, Configuration & Secrets, Email Queue & Templates, Localization, Legal Rules, Workflows, Documents, Numbering, Jobs, Integrations/Webhooks, Entitlements, Bulk Import/Export, Audit, Support Access, Notifications). Implement reusable interactive pages backed by live API (list tables + create/edit/action forms and feedback banners) for key modules; implement Platform Admin `/platform` layout with sidebar/header and tenant registry/onboarding/provision/domain/suspend/reactivate/usage/audit/monitoring/support controls. Add MFA code/enrollment UI, invitation acceptance/recovery routes, tenant switcher, allow Employee-ID text input, immediate 401 redirect, localized timestamps/currency/Bangla numerals on cards. | Re-run Suite 00: `TC-UI-003`–`005`, `007`–`014`, `020`; expected interactive routes/forms/tables/buttons, functional CRUD flows, platform console with sidebar/registry/actions; localization/time/currency visual checks; auth UX cases. |

### P2 — Medium/Low / Testability & Contract Polish

| ID | Defect | Fix design | Acceptance |
|---|---|---|---|
| **REM-11** | D-25 (API client auth surface), D-27 (401 redirect), D-28 (summary), D-29 (platform audit), D-30 (support message) | Expose authenticated API-client exchange endpoint (optional but enables old-secret invalidation test) if within scope; add platform audit endpoint (`GET /api/v1/platform/audit`) using global tenant-null/tenant audit query for Platform Admin; add UI immediate 401 redirect, platform audit page; preserve specific support message. | Header/API client rotation old secret rejected; platform audit 200 with safe events; UI 401 redirect to `/login`; support message specific. |
| **REM-12** | Testability blockers (MAIL-006/010/011/020, INT-011, LGL-017) | Add config-driven test support/staging hooks where safe: runtime dispatcher interval read from config service? Add test-only provider failure mode config/admin endpoint guarded by environment? Keep production safe; add API validation for BD phone if exposed or document N/A; add lower rate-limit staging guidance. | Blocked cases either pass in a controlled staging configuration or remain clearly documented as environment-only tests. |
| **REM-13** | Regression & documentation | Add xUnit/API tests covering REM-01..09; update `docs/testing/ERP_Core_Platform_BlackBox_Feature_Test_Report.md` with post-fix retest results/evidence; run lint/build; commit code + plan/report without secrets. | All local unit/architecture tests pass; live black-box rerun shows expected PASS/defect closure; report traceable to latest run. |

---

## 3. Execution Sequence

1. **Baseline capture:** Keep QA report + original evidence; implement backend fixes in `src/Erp.Application`, `src/Erp.Infrastructure`, `src/Erp.Api`.
2. **Build & unit verification:** `dotnet build Erp.slnx`; run `Erp.UnitTests` and `Erp.ArchitectureTests` locally; add targeted tests; fix compile/regressions.
3. **UI implementation:** Implement admin shell/routes/API-backed pages, auth UX, localization formatters; build Angular production (`npm run build -- --configuration production`) and verify locally/static.
4. **Deploy to live target:** Publish Linux x64 API, build Angular dist, deploy `/opt/erp-core/{api,web}`, restart `erp-core-api.service`, verify `/health/ready` + login.
5. **Live retest:** Re-run full black-box harness Suites 00–16 (update test assumptions where required by REM-09 contract alignment), capture fresh evidence JSON and compare before/after.
6. **Update report:** Regenerate/amend test report with new totals, defect closure matrix, remaining defects/blockers; run report integrity checks (all 278 IDs present, no secrets).
7. **Commit & summarize:** Commit source changes + remediation plan + updated report (unless repository policy says otherwise); final response lists fixed items, verification commands/output, remaining issues.

---

## 4. Rollback & Safety

- Keep database unchanged; all fixes are code/config semantics; live deployment backups from the initial rollout remain under `/opt/erp-backups/`.
- Deploy via atomic backup of `/opt/erp-core/api` and `/opt/erp-core/web`; validate `/health/ready`; if unhealthy restore previous directories and restart service.
- Do not expose secrets in test logs/report; local temp harness state stays outside git.
- After deployment, clean up or isolate QA artifacts created in the first run (tenant `BENGAL`, QA users/orgs/docs/email rows) where necessary, while preserving sufficient data to retest core flows.

---

## 5. Expected Acceptance Gate

- All Critical (D-01–D-04, D-05/D-06 high) defects closed or explicitly documented with evidence.
- All High/Medium backend defects D-07–D-26 with automated/black-box verification closed.
- UI shell/admin pages navigable and functional for the tested flows; all 20 Suite 00 cases re-evaluated.
- Fresh black-box report totals improved materially with **zero regressions in previously passing suites**; remaining `BLOCKED` items documented with environment/test-hook follow-up.

---

## 6. Post-Fix Verification & Closure (2026-12-16)

The remediated API and Angular console were published to `/opt/erp-core/{api,web}` (service restarted, `/health/ready` = ready) and all 278 black-box cases were retested against `https://erp.radiowavehub.com`. Follow-up closure added the endpoints and controlled verification needed for the 12 cases that remained non-PASS after the first post-fix retest. Local gates also passed: `dotnet build Erp.slnx` (0 warnings/0 errors), `Erp.UnitTests` 23/23, `Erp.ArchitectureTests` 13/13, Angular production build, and Angular tests 18/18.

### 6.1 Remediation Phase Status

| Phase | Status | Retest evidence |
|---|---|---|
| REM-01 Authorization/data scopes/ABAC/limits/delegations | Closed | `TC-AUTHZ-004`–`011`, `TC-AUTHZ-015`, `TC-WF-008/009` PASS; `TC-AUTHZ-003` role removal invalidation PASS |
| REM-02 Entitlement gate | Closed | `TC-INT-006`, `TC-INT-014` PASS |
| REM-03 UI logout, MFA stamp, sessions list | Closed | `TC-AUTH-009/017/018` PASS |
| REM-04 maxUsers quota / retired tenant invite | Closed | `TC-PLAT-015`, `TC-PLAT-010` PASS |
| REM-05 Platform config scope / min-password resolve | Closed | `TC-CFG-002/003/007` PASS |
| REM-06 First email provider config | Closed | `TC-MAIL-015` PASS |
| REM-07 Bulk org parent / job idempotency / cron | Closed | `TC-BULK-006`, `TC-OPS-015/018` PASS |
| REM-08 Support assume audit / queue totalCount / correlation / support message | Closed | `TC-ISO-007/008`, `TC-MAIL-017`, `TC-SYS-011` PASS |
| REM-09 Denial audit / metrics / malformed JSON / search / legal contract / number format / validation details | Closed | `TC-SYS-002/005/012`, `TC-INT-012`, `TC-LGL-004/007/009`, `TC-OPS-008`, `TC-PLAT-017`, `TC-AUD-009` PASS |
| REM-10 UI admin shell/platform console/auth/localization UX | Closed | All 20 Suite 00 cases PASS (`TC-UI-001`–`020`) |
| REM-11 Platform audit / 401 redirect / support message / API-client auth | Closed | `TC-PLAT-018`, `TC-SYS-015`, `TC-ISO-008`, `TC-INT-002` PASS |
| REM-12 Testability hooks / environment blockers | Closed | `TC-MAIL-006/010/011/016/020`, `TC-INT-011`, `TC-LGL-017` PASS via controlled worker env overrides, deterministic capture failure markers, template-key fallback, low-limit isolated instance and BD phone endpoint |
| REM-13 Regression & documentation | Completed | Local build/tests passed (23 unit + 13 architecture + 18 Angular tests); report regenerated with 278 rows; no secrets in report/source |

### 6.2 Follow-Up Closure of Formerly Non-PASS Cases

- **PARTIAL cases closed:** role assignment removal endpoint with immediate permission invalidation (`TC-AUTHZ-003`); allocation list/void endpoint demonstrating `NoGaps` reuse vs `AllowGaps` skip (`TC-OPS-009`); retention cleanup `asOfUtc` simulation deleting non-held expired document while retaining legal-held document (`TC-AUD-006`); full 15-minute export-token expiry wait with 404 + denial audit (`TC-AUD-009`); API-client credential authentication endpoint rejecting rotated old secret (`TC-INT-002`); two-worker multi-instance exact-once dispatch (`TC-MAIL-016`).
- **BLOCKED cases closed:** controlled 15s dispatcher interval override instance (`TC-MAIL-006`); deterministic capture transport markers for transient retry/backoff/dead-letter and manual dead-letter retry/audit (`TC-MAIL-010/011`); template-key enqueue with en-only template for bn-BD recipient fallback (`TC-MAIL-020`); BD phone normalization endpoint (`TC-LGL-017`); isolated low-limit rate-limit instance returning 429 `RATE_LIMIT_EXCEEDED` with `Retry-After` and no mutation (`TC-INT-011`).
- **Controlled infrastructure hygiene:** temporary systemd worker units on ports 5081/5082/5083 and their override environment files were stopped/removed after verification; the production main service remains on its configured 60s dispatcher interval and 10,000/60s rate limit.

**Final result: 278 PASS / 0 PARTIAL / 0 FAIL / 0 BLOCKED (278 cases).** Full post-fix evidence is in `docs/testing/ERP_Core_Platform_BlackBox_Feature_Test_Report.md`.
