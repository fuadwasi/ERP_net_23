# U-10b Code Generation Plan - API, integrations, entitlements, search, notifications and governance ops

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-10b - API, integrations, entitlements, search, notifications and governance ops
**Stories**: US-039, US-040, US-041, US-046, US-047, US-049, US-053, US-054
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/OperationsEntities.cs; src/Erp.Application/BulkAndModulesService.cs (IntegrationService, search, entitlements, notifications, idempotency); src/Erp.Api/Program.cs; src/Erp.Api/EndpointsOps.cs; src/Erp.Api/ApiSupport.cs; docs/api/openapi.yaml; tests/Erp.ArchitectureTests/ArchitectureTests.cs

## Repository Interfaces and Unit of Work Boundaries
IApiClientRepository, IWebhookRepository, IEntitlementRepository, INotificationMessageRepository, IIdempotencyRepository, ISearchRepository
Integrations live in Application services; idempotency stored in DB per tenant with request hash; architecture tests enforce dependency direction, repository/UoW, no DbContext in API, no SMTP outside adapter, direct IMemoryCache confinement; OpenAPI is generated from running API and committed.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Entitlements, modules and permissions are cached tenant-scoped with invalidation on write; search results are not cached; no API secrets/tokens cached.

## Legal Rule Handling
Localized error/notification content uses stable codes and bn-BD/en resources; Bangladesh defaults validated; operational metrics/alerts support email queue/cache/jobs; documented agy governance and issue log evidence.

## Tests and Acceptance Links
DocumentsBulkIntegrationsApiTests.Integrations_WhenClientCreatedAndRotated_SecretReturnedOnceAndHashedInDb; Integrations_WhenWebhookEntitlementAndNotificationsUsed_WorkAndAreAudited; CoverageApiTests.EmailAdmin_WhenQueueInspectedAndIdempotencyReplayed_WorksAndConflictsOnDifferentBody; BulkImport_WhenPartialSuccessAndAllOrNothing_CommitsAccordingToModeAndBanglaPreserved (US-054); CoreSmokeTests.Ops_WhenRunning_HealthReadinessAndMetricsReportServiceState; CoreSmokeTests.Demo_WhenSignedIn_CanReadDashboardData; ArchitectureTests (all 12 tests); all endpoint negative/401/403/404/409/422 tests across suites

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
