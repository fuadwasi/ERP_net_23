# U-04 Code Generation Plan - Authorization and approval authority

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-04 - Authorization and approval authority
**Stories**: US-023, US-024, US-025
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/IdentityEntities.cs; src/Erp.Application/AuthorizationService.cs; src/Erp.Api/ApiSupport.cs; src/Erp.Application/Policies.cs

## Repository Interfaces and Unit of Work Boundaries
IRoleRepository, IPermissionRepository, IRoleAssignmentRepository, IDataAccessPolicyRepository, IApprovalLimitRepository, IDelegationRepository, IAuditRepository
Authorization checks occur in API support layer for every endpoint using IAuthorizationService; role/policy/limit/delegation writes use Unit of Work; authorization failures raise 403/404 consistently.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Permission catalog and role assignments cached with tenant/platform scoped versioned keys; role/assignment/policy writes invalidate permissions namespace.

## Legal Rule Handling
Approval limits use BDT default currency, threshold evaluation server-side; delegation validity is effective-dated; auth decisions audited where required; no client-supplied tenant/role claims trusted.

## Tests and Acceptance Links
CoverageApiTests.Authorization_WhenRolesAndPoliciesManaged_ListsAndCreatesAllControls; CoverageApiTests.Account_WhenUserManaged_PreferencesSessionsResendSuspendReactivateTerminateWork (role setup); EmailLegalLocalizationApiTests.Workflow_WhenSelfApprovalAttempted_RejectsAndMultiLevelApprovalRoutesAndAudits; TenantAuthApiTests.AdminBoundary_WhenTenantAdminWithoutMfaCallsProtectedEndpoint_ReturnsMfaRequired; PolicyTests.Domain_WhenDataScopesConfigured_ContainsNineScopesAndBangladeshDefaults; API 401/403/404/409/422 scenarios across TenantAuthApiTests

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
