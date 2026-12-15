# U-07 Code Generation Plan - Audit, governance and support access

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-07 - Audit, governance and support access
**Stories**: US-033, US-034, US-048
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/OperationsEntities.cs; src/Erp.Application/AuditService.cs; src/Erp.Application/LegalAndGovernanceService.cs; src/Erp.Application/BulkAndModulesService.cs (DataGovernanceService); src/Erp.Infrastructure/Persistence/Repositories.cs

## Repository Interfaces and Unit of Work Boundaries
IAuditRepository, IRetentionPolicyRepository, IExportRepository, ISupportAccessGrantRepository
Audit appends serialize per process to preserve chain ordering within a request; audit events are stored in the same context/transaction where applicable; exports/deletion/governance operations use Unit of Work and audit.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Audit and governance queries are not cached; tenant suspension/retirement and role/permission changes trigger cache invalidation through the cache version stores; no export tokens cached.

## Legal Rule Handling
Legal hold blocks deletion of held documents; retention policies are configurable versioned governance controls; audit chain provides tamper evidence for legal-rule approvals and support access; support access never bypasses RLS/tenant validation.

## Tests and Acceptance Links
EmailLegalLocalizationApiTests.Audit_WhenChainIntact_VerificationPassesAndTamperDetectionFails; DocumentsBulkIntegrationsApiTests.ExportDownload_WhenExpiredOrUnauthorized_ReturnsNotFoundOrForbiddenAndAudits; Retention_WhenLegalHoldActive_SkipsDeletionAndUpdatesPolicies; TenantAuthApiTests.SupportAccess_WhenApproved_CreatesTimeLimitedScopedGrantAndAuditAndRevocationBlocks; TenantAuthApiTests.TenantLifecycle_WhenSuspended_InvalidatesCachesRevokesSessionsAndAudits

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
