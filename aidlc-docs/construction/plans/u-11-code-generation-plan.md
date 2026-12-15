# U-11 Code Generation Plan - Module extension framework and manifest

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-11 - Module extension framework and manifest
**Stories**: US-042
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Application/BulkAndModulesService.cs (ModuleRegistry); src/Erp.Domain/Entities/OperationsEntities.cs; src/Erp.Infrastructure/Persistence/DbSeeder.cs; aidlc-docs/inception/application-design/module-contract.md

## Repository Interfaces and Unit of Work Boundaries
IModuleRepository, IEntitlementRepository, IAuditRepository
Modules register via manifest/IModuleRegistry without modifying core switch statements; module data ownership declared in manifest; module contract interfaces live in Application; enable/disable uses Unit of Work and audit.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Registered modules and tenant module enablement cached; module registration/enablement bump modules namespace; localized module resources invalidated separately.

## Legal Rule Handling
Manifest requires module IDs and localization locales including bn-BD/en; statutory/legal-policy hook keys allow future HR/Payroll modules to consume platform legal-rule contracts; no module bypasses platform legal minimums.

## Tests and Acceptance Links
DocumentsBulkIntegrationsApiTests.Module_WhenManifestValid_RegistersAndDuplicateOrMissingLocalizationRejected; CoverageApiTests.WorkflowAndJobs_WhenListedAndCancelled_CoverAdminManagementPaths (modules list); ArchitectureTests.Architecture_WhenApplicationInspected_NoDbContextOrEfUsage; ArchitectureTests.Architecture_WhenDependencyViolationDetected_FailsBuild

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
