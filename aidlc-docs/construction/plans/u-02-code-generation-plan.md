# U-02 Code Generation Plan - Identity, authentication and memberships

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-02 - Identity, authentication and memberships
**Stories**: US-016, US-017, US-018, US-019
**Date**: 2026-12-15
**Author**: Amelia (Developer)
**Approval**: Approved by Product Owner (standing instruction) 2026-12-15; code and tests generated after Application Design / Units gates per pipeline.

## Files and Components
src/Erp.Domain/Entities/IdentityEntities.cs; src/Erp.Application/AuthService.cs; src/Erp.Application/AccountService.cs; src/Erp.Application/TenantContext.cs; src/Erp.Infrastructure/Services/SecurityAndCacheServices.cs (PBKDF2, AES protector, secret store); src/Erp.Api/EndpointsOrgAuthConfig.cs

## Repository Interfaces and Unit of Work Boundaries
IUserRepository, IUserSessionRepository, IPasswordRecoveryTokenRepository, IInvitationRepository, ITenantMembershipRepository, IAuditRepository
Auth/account services own Unit of Work transactions for identity, sessions and invitations; email sending is never inline—invitation/recovery emails are persisted to the queue via ICommunicationService; authentication middleware resolves membership server-side.

## Module Contract
- The unit uses shared platform contracts (module manifest, bulk import/export framework, legal-rule provider) where applicable; no core switch modifications are required for extension modules.
- Module/data ownership and permissions follow `aidlc-docs/inception/application-design/module-contract.md` and `bulk-import-export-design.md`.

## Localization
- All user-visible messages use `bn-BD`/`en` localization resources or templates with fallback chain; stable error codes accompany localized messages.
- Bangla Unicode, PDF font embedding and UTF-8 CSV/XLSX round-trip are covered by tests where the unit emits text/PDF/export output.

## Cache Usage
Resolved user/membership context is not cached with secrets; permissions/module caches invalidated on membership/role changes; tokens are never cached in the tenant cache.

## Legal Rule Handling
Invitation/recovery templates rendered in user/tenant locale with Bangla/English resources; no sensitive token values written to logs or audit; audit records capture auth events without credentials.

## Tests and Acceptance Links
TenantAuthApiTests.Invitation_WhenCreated_QueuesLocalizedEmailAndStoresHashedToken; Invitation_WhenExpired_RejectsAcceptance; Invitation_WhenEmployeeIdOnly_SupportsNonEmailInvitationWithoutUnsafeRecovery; Auth_WhenRepeatedFailures_LocksAccountAndAudits; Auth_WhenRefreshTokenReused_RevokesSessionFamily; Recovery_WhenRequested_IsAntiEnumerationAndQueuesEmailOnly; UserLifecycle_WhenDisabled_RevokesSessionsAndPreservesIdentity; AdminBoundary_WhenTenantAdminWithoutMfaCallsProtectedEndpoint_ReturnsMfaRequired; CoverageApiTests.Account_WhenUserManaged_PreferencesSessionsResendSuspendReactivateTerminateWork; CoverageApiTests.UserPreferences_WhenUpdated_PersistsLanguagePreference; PolicyTests password/MFA/TOTP/security tests; E2E invalid credentials and sign-in flow

## Execution and Verification
- Code generated in the prescribed construction order (foundations U-01, U-14, U-10a early; U-13 alongside).
- Verified with `dotnet build Erp.slnx`, `dotnet test Erp.slnx --settings coverlet.runsettings --collect:"XPlat Code Coverage"`, Angular tests/lint/format/build and Playwright E2E.
- Build/test evidence and pre-release `agy` verification results are recorded in `aidlc-docs/construction/build-and-test/build-and-test-summary.md`, `aidlc-docs/reviews/agy/issue-log.md`, `aidlc-docs/aidlc-state.md` and `aidlc-docs/audit.md`.

BMAD agent: Amelia
