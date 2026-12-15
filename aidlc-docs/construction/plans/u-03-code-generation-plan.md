# U-03 Code Generation Plan - Organization and effective dating

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-03 - Organization and effective dating
**Stories**: US-020, US-021, US-022
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/OrganizationEntities.cs; src/Erp.Application/OrganizationService.cs; src/Erp.Infrastructure/Persistence/Repositories.cs

## Repository Interfaces and Unit of Work Boundaries
IOrganizationUnitRepository, IPositionRepository, IEmployeeAssignmentRepository, IReportingRelationshipRepository
Each org mutation runs in a Unit of Work transaction; transfer closes prior assignment and inserts new one atomically; org cache invalidation performed after successful write.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Organization tree and unit metadata use tenant-scoped cache keys; org writes bump organization namespace version.

## Legal Rule Handling
Effective dating supports statutory/HR assignment history; timestamps UTC; transfer/effective date validation uses Bangladesh business timezone for date boundaries; no labour-law constants embedded in org logic.

## Tests and Acceptance Links
TenantAuthApiTests.Organization_WhenHierarchyCreated_ReturnsTenantScopedTreeAndRejectsDuplicate; Transfer_WhenEffectiveDateSet_ClosesPreviousAndOpensNewAssignmentAndPreservesHistory; Reporting_WhenMultipleTypes_ReturnsAllActiveRelationshipsAndRejectsInvalidRange; CoverageApiTests.Organization_WhenPositionsUnitsAndDeletionRequested_HandlesInUseAndReportsInvalidType

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
