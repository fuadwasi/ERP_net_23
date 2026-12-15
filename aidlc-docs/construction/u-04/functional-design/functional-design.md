# U-04 Functional Design - Authorization and approval authority

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-04 - Authorization and approval authority
**Stories**: US-023, US-024, US-025
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
Role, Permission, RoleAssignment, DataAccessPolicy, ApprovalLimit, Delegation

## Business Rules and Validation
Server-side RBAC with permission codes, nine data scopes (Own, Team, Branch, Department, OrganizationUnit, Tenant, etc.), ABAC conditions, approval limits in BDT, effective-dated delegations, segregation of duties, self-approval refusal; UI hiding or feature flags never grant/deny access; every API/job/report/export path checks permissions.

## API Surface
POST/GET /api/v1/roles, POST /roles/assignments, GET /roles/assignments, GET /permissions, POST/GET /api/v1/approval-limits, POST/GET /api/v1/delegations, POST/GET /api/v1/data-access-policies

## Acceptance Mapping
CoverageApiTests.Authorization_WhenRolesAndPoliciesManaged_ListsAndCreatesAllControls; CoverageApiTests.Account_WhenUserManaged_PreferencesSessionsResendSuspendReactivateTerminateWork (role setup); EmailLegalLocalizationApiTests.Workflow_WhenSelfApprovalAttempted_RejectsAndMultiLevelApprovalRoutesAndAudits; TenantAuthApiTests.AdminBoundary_WhenTenantAdminWithoutMfaCallsProtectedEndpoint_ReturnsMfaRequired; PolicyTests.Domain_WhenDataScopesConfigured_ContainsNineScopesAndBangladeshDefaults; API 401/403/404/409/422 scenarios across TenantAuthApiTests

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
