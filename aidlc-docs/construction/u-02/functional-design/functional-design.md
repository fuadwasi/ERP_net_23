# U-02 Functional Design - Identity, authentication and memberships

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Unit**: U-02 - Identity, authentication and memberships
**Stories**: US-016, US-017, US-018, US-019
**Date**: 2026-12-15
**Source**: approved requirements (BRD/PRD/SRS), stories/acceptance criteria, trace matrix, Application Design and AMD-01..AMD-05

## Aggregates and Data
User, UserCredential, UserSession, PasswordRecoveryToken, Invitation, TenantMembership, RefreshToken family/session

## Business Rules and Validation
Central identity separate from memberships; PBKDF2 password hashing; account lockout on repeated failures; JWT access + rotating refresh tokens; refresh reuse revokes session family; mandatory MFA for platform/tenant admin/owner accounts; recovery request is anti-enumeration and queues email only; invitation tokens hashed with expiry; employee-ID-only invitations supported without unsafe recovery; membership suspension/reactivation/termination revokes sessions; tenant selection issues tenant-bound token.

## API Surface
POST /api/v1/auth/login, /refresh, /logout, /mfa/enroll, /mfa/verify, /session/tenant, /sessions, DELETE /auth/sessions/{id}; POST /api/v1/auth/recovery/request; POST/GET /api/v1/invitations, POST /invitations/{id}/resend, POST /invitations/accept; GET /api/v1/auth/memberships

## Acceptance Mapping
TenantAuthApiTests.Invitation_WhenCreated_QueuesLocalizedEmailAndStoresHashedToken; Invitation_WhenExpired_RejectsAcceptance; Invitation_WhenEmployeeIdOnly_SupportsNonEmailInvitationWithoutUnsafeRecovery; Auth_WhenRepeatedFailures_LocksAccountAndAudits; Auth_WhenRefreshTokenReused_RevokesSessionFamily; Recovery_WhenRequested_IsAntiEnumerationAndQueuesEmailOnly; UserLifecycle_WhenDisabled_RevokesSessionsAndPreservesIdentity; AdminBoundary_WhenTenantAdminWithoutMfaCallsProtectedEndpoint_ReturnsMfaRequired; CoverageApiTests.Account_WhenUserManaged_PreferencesSessionsResendSuspendReactivateTerminateWork; CoverageApiTests.UserPreferences_WhenUpdated_PersistsLanguagePreference; PolicyTests password/MFA/TOTP/security tests; E2E invalid credentials and sign-in flow

## Notes
- All state-changing operations are tenant-scoped, audited where required, and return stable error codes with localized messages.
- Values are stored in UTC and displayed in the tenant/user timezone (`Asia/Dhaka` default); currency defaults to `BDT`.
- No user-visible string is hardcoded in domain/application logic; localization resources and templates are resolved via platform services.

BMAD agent: Amelia
