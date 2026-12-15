# Integration / API Test Instructions

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Suite**: `tests/Erp.ApiTests` (xUnit + `WebApplicationFactory<Program>` + real SQL Server)
**Command**: `dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj`
**Verified result**: **92 passed, 0 failed, 0 skipped** (~22-70s) against real SQL Server

## Real database setup
- The test fixture requires a real SQL Server database (SQL Server 2022+; verified locally against SQL Server 2025 Developer with Windows auth).
- Set `ERPNET_TEST_CONNECTION` (from environment, `.env`, or fallback `Server=localhost;Database=ErpNet_Test;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False`).
- The fixture applies the real EF Core migration `20261215155955_InitialCreate` (including RLS policies) and `DbSeeder` to a clean/reused database. Recreate the database if schema changes:
  `sqlcmd -S localhost -E -C -Q "IF DB_ID('ErpNet_Test') IS NOT NULL BEGIN ALTER DATABASE ErpNet_Test SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ErpNet_Test; END"`
- Seed credentials are deterministic test fixtures: `demo@erp.local` / `TestDemo!2026` (demo tenant `DemoAdministrator`), platform `admin@erp.local` / `TestAdmin!2026` (MFA enrolled lazily). These are test-only, documented fixtures, not production secrets.
- Email queue background dispatcher is disabled in tests (`Communication:EmailQueue:Enabled=false`); tests call `IEmailDispatcher.DispatchDueAsync()` explicitly and assert captured emails via `CaptureEmailStore` (`CaptureEmailProviderAdapter`) so no network/SMTP is used.

## Test classes and coverage (92 tests)
| File | Tests | Scope |
|---|---|---|
| `CoreSmokeTests.cs` | 5 | Health/readiness/metrics, localized error contract, tenant provisioning defaults (BD defaults), admin MFA boundary, signed-in dashboard smoke |
| `TenantAuthApiTests.cs` | 19 | Tenant isolation/RLS behavior, registration conflicts, invitations/expired/employee-ID, auth lockout/refresh reuse/MFA/recovery anti-enumeration, user lifecycle, tenant suspend/retire cache invalidation + session revoke, organization hierarchy/transfer history/reporting, config precedence/mandatory minimum/versioning/cache invalidation, secret masking, support access grants |
| `EmailLegalLocalizationApiTests.cs` | 22 | Dispatcher default 60s/config override, enqueue persisted-not-inline, scheduled/cancel, transient retry/backoff, permanent dead-letter + admin retry, suppression, provider per-tenant secret isolation, concurrent dispatcher claim/priority/no duplicates, legal rule effective dating/approval/minimum refusal/calendars/templates/signoff, localization completeness/resolution, template placeholder error, PDF Bangla font/Unicode, audit tamper chain, workflow self-approval/multi-level/reject/resubmit |
| `DocumentsBulkIntegrationsApiTests.cs` | 13 | Document upload/download/version/legal hold and unsafe type rejection; concurrent numbering uniqueness/gap policy; job retry/history/cancel; API client secret once/hash/rotation; webhooks/entitlements/notifications (read/archive/cross-tenant 404)/search; module manifest/locale/duplicate/lifecycle; bulk import dry-run/localized error report/idempotent replay/conflict; partial vs all-or-nothing with Bangla; XLSX/templates; background threshold >500 rows; export expiry/cross-tenant/audit; retention/legal-hold cleanup; US-054 user import |
| `CoverageApiTests.cs` | 10 | Account management/preferences/sessions/resend/suspend/reactivate/terminate; positions/org unit in-use delete/invalid reporting type; roles/permissions/assignments/approval limits/delegations/data policies; config/legal/localization/template lifecycle; email admin/idempotency conflict; workflow/job/module/client/webhook/retention list paths; document deletion/domain add/tenant retire; user preferences locale; org unit import; import cancellation |
| `CacheServiceTests.cs` | 12 | In-process cache behavior and tenant isolation/secret rejection/TTL expiry with no DB |
| `SecurityAndCacheIsolationTests.cs` | 11 | Direct SQL RLS/catalog write-block test, real-DB cache bypass/invalidation, two-instance persisted version coherence, cross-tenant localization/template/legal isolation, legal signoff enforcement and per-document requirements CRUD, weighted locale/header preference resolution, encrypted queue template data, tenant retention override, platform resource/template publish denial |

## Negative path and security coverage
- 401/403/404/409/410/422/415/429 contract checks appear across auth, MFA/role, tenant isolation, workflow self-approval, template validation, import conflict, rejected file type, idempotency conflict, tenant/domain conflicts, export expiry/unauthorized, and rate-limit tests (`CoreSmokeTests`, `TenantAuthApiTests`, `DocumentsBulkIntegrationsApiTests`, `CoverageApiTests`).
- Correlation IDs, security headers, CORS and rate-limit 429 behavior are implemented in `Program.cs`/`ApiSupport.cs`; `ArchitectureTests` enforce no `DbContext` in API, no direct SMTP outside `EmailInfrastructure.cs`, direct `IMemoryCache` confinement, repository/UoW boundaries, no hardcoded labour-rule constants and no plaintext secret properties.

## Environment notes
- SQL Server 2022 Docker container could not be started locally (WSL/Linux containers unavailable); integration tests were executed against local SQL Server real engine with the same migration/RLS path. CI workflow uses SQL Server 2022 service container.
- Coverage command: `dotnet test tests/Erp.ApiTests/Erp.ApiTests.csproj --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory artifacts/coverage`

BMAD agent: Amelia
