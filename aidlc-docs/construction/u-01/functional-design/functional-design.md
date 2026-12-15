# U-01 Functional Design - Tenant and isolation

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-01 - Tenant and isolation
**Stories**: US-001, US-002, US-003, US-004
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
Tenant, TenantDomain, Plan, TenantSubscription, TenantLegalDocumentRequirement, TenantMembership (tenant scope), CacheVersionStamp

## Business Rules and Validation
Unique tenant code/domain; server-derived tenant context from validated JWT membership; never trust client-supplied tenant headers; EF Core global query filters plus SQL Server row-level security; BD/BDT/Asia/Dhaka/bn-BD/en defaults; suspension/retirement revokes sessions and invalidates tenant cache; domain add/verify lifecycle; plan entitlement metadata.

## API Surface
POST/GET /api/v1/tenants, POST /api/v1/tenants/{id}/provision, POST /api/v1/tenants/{id}/domains, POST /api/v1/tenants/{id}/suspend, /reactivate, /retire, GET /api/v1/tenants/current/usage

## Acceptance Mapping
CoreSmokeTests.Ops_WhenRunning_HealthReadinessAndMetricsReportServiceState; CoreSmokeTests.TenantProvisioning_WhenApproved_DefaultsToBangladeshJurisdictionAndLocale; TenantAuthApiTests.TenantLifecycle_WhenSuspended_InvalidatesCachesRevokesSessionsAndAudits; TenantAuthApiTests.TenantIsolation_WhenForeignTenantResourceRequested_ReturnsNotFound; TenantAuthApiTests.TenantIsolation_WhenClientSuppliedTenantMismatches_RejectsRequest; TenantAuthApiTests.Registration_WhenMandatoryDuplicateCheck_ReturnsConflict; CoverageApiTests.Document_WhenNotHeld_CanBeDeletedAndTenantDomainAddedAndRetired

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
