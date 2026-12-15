# U-08 Code Generation Plan - Workflow and approval engine

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-08 - Workflow and approval engine
**Stories**: US-035
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/OperationsEntities.cs; src/Erp.Application/OperationsService.cs (WorkflowService); src/Erp.Infrastructure/Persistence/Repositories.cs

## Repository Interfaces and Unit of Work Boundaries
IWorkflowRepository
WorkflowService enforces transitions and self-approval using current membership identity; transition history and audit append inside a Unit of Work; approval limits/authorization remain in U-04.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Workflow definitions can be cached per tenant/version; workflow instances/transitions are not cached; definition writes invalidate workflow namespace.

## Legal Rule Handling
Approval routing uses BDT amounts and effective-dated delegation from U-04; audit records approval decisions; no workflow rule bypasses legal minimum or segregation-of-duties controls.

## Tests and Acceptance Links
EmailLegalLocalizationApiTests.Workflow_WhenSelfApprovalAttempted_RejectsAndMultiLevelApprovalRoutesAndAudits; CoverageApiTests.WorkflowAndJobs_WhenListedAndCancelled_CoverAdminManagementPaths

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
