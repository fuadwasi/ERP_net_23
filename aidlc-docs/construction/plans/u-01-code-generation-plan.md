# U-01 Code Generation Plan - Tenant and isolation

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-01 - Tenant and isolation
**Stories**: US-001, US-002, US-003, US-004
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/TenancyEntities.cs; src/Erp.Application/TenantService.cs; src/Erp.Infrastructure/Persistence/ErpDbContext.cs; src/Erp.Infrastructure/Persistence/TenantSessionContextInterceptor.cs; src/Erp.Infrastructure/Persistence/Migrations/20261215155955_InitialCreate.cs

## Repository Interfaces and Unit of Work Boundaries
ITenantRepository, IPlanRepository, ITenantDomainRepository, ITenantSubscriptionRepository, ITenantLegalDocumentRequirementRepository, ITenantMembershipRepository, IAuditRepository, ICacheVersionRepository
Tenant registration/provisioning/suspension/retirement own a Unit of Work transaction; audit append and cache invalidation occur inside the same unit-use-case boundary; repositories never expose IQueryable.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Tenant metadata and configuration entries use tenant-scoped versioned keys; suspension/lifecycle writes bump tenant cache versions; no credentials or tokens cached.

## Legal Rule Handling
Tenant creation materializes Bangladesh jurisdiction defaults (BD, BDT, Asia/Dhaka, bn-BD/en) and legal-document requirement placeholders; no labour-law constants are hardcoded in tenant logic.

## Tests and Acceptance Links
CoreSmokeTests.Ops_WhenRunning_HealthReadinessAndMetricsReportServiceState; CoreSmokeTests.TenantProvisioning_WhenApproved_DefaultsToBangladeshJurisdictionAndLocale; TenantAuthApiTests.TenantLifecycle_WhenSuspended_InvalidatesCachesRevokesSessionsAndAudits; TenantAuthApiTests.TenantIsolation_WhenForeignTenantResourceRequested_ReturnsNotFound; TenantAuthApiTests.TenantIsolation_WhenClientSuppliedTenantMismatches_RejectsRequest; TenantAuthApiTests.Registration_WhenMandatoryDuplicateCheck_ReturnsConflict; CoverageApiTests.Document_WhenNotHeld_CanBeDeletedAndTenantDomainAddedAndRetired

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
