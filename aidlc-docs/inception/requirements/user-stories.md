# User Stories and Acceptance Criteria

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - User Stories
**Source**: Approved BRD/PRD/SRS, AMD-01..AMD-05, decisions D-01..D-31, personas and epics.
**Convention**: Every acceptance criterion is Given/When/Then and names its test using `Method_WhenCondition_ExpectOutcome`.

## US-001: Register and provision a tenant with Bangladesh defaults

- **Unit**: U-01
- **Epic**: EP-01
- **Trace**: BR-01, BR-02, F-01, F-16, FR-TEN-01..04, FR-TEN-07, FR-ENT-01, AMD-01
- **Story**: As a Platform administrator, I want to register a company tenant, approve provisioning, assign a plan and invite the owner, so that the tenant starts isolated with Bangladesh jurisdiction and locale defaults and a governed provisioning history.

### Acceptance Criteria

1. **Given** no tenant exists with code BENGAL, **When** I register code BENGAL with legal name and approve provisioning, **Then** tenant is created with country BD, currency BDT, timezone Asia/Dhaka, default language bn-BD, supported bn-BD,en, status Active and provisioning history.
   - **Test**: `TenantProvisioning_WhenApproved_DefaultsToBangladeshJurisdictionAndLocale`
   - **QA Checkpoint**: `QA-001-01`
2. **Given** tenant code BENGAL already exists, **When** I register another tenant with code BENGAL, **Then** API returns 409 TENANT_CODE_CONFLICT and no second tenant is created.
   - **Test**: `TenantRegistration_WhenCodeDuplicate_ReturnsConflict`
   - **QA Checkpoint**: `QA-001-02`
3. **Given** a legal-document checklist is configured for category Garments, **When** I provision the tenant, **Then** the checklist is recorded as tenant/category configuration rather than one universal hardcoded list.
   - **Test**: `TenantProvisioning_WhenCategoryConfigured_RecordsConfigurableLegalChecklist`
   - **QA Checkpoint**: `QA-001-03`

---

## US-002: Suspend, reactivate and retire a tenant safely

- **Unit**: U-01
- **Epic**: EP-01
- **Trace**: BR-01, BR-02, F-01, F-02, FR-TEN-04, FR-CCH-04
- **Story**: As a Platform administrator, I want to suspend, reactivate and retire a tenant and see access and caches update, so that lifecycle changes take effect immediately and are audited without losing tenant history.

### Acceptance Criteria

1. **Given** an active tenant exists with cached config and sessions, **When** I suspend the tenant, **Then** status becomes Suspended, tenant cache version increments, active sessions are revoked and access is denied.
   - **Test**: `TenantLifecycle_WhenSuspended_InvalidatesCachesRevokesSessionsAndAudits`
   - **QA Checkpoint**: `QA-002-01`
2. **Given** a suspended tenant exists, **When** I reactivate it and then attempt an invalid transition to PendingProvisioning, **Then** reactivation succeeds and invalid transition returns 409 INVALID_TENANT_TRANSITION.
   - **Test**: `TenantLifecycle_WhenInvalidTransition_ReturnsConflict`
   - **QA Checkpoint**: `QA-002-02`
3. **Given** a tenant is retired, **When** I list tenant resources, **Then** retired tenant remains queryable by platform admin with full history and cannot be reactivated without authorized restore.
   - **Test**: `TenantLifecycle_WhenRetired_PreservesHistoryAndRequiresAuthorizedRestore`
   - **QA Checkpoint**: `QA-002-03`

---

## US-003: Enforce server-side tenant isolation

- **Unit**: U-01
- **Epic**: EP-01
- **Trace**: BR-01, F-01, F-06, FR-TEN-05..06, FR-AUTH-07, NFR-SEC-02
- **Story**: As a Security / Operations Owner, I want to request tenant A resources using tenant B identity or spoofed tenant header, so that cross-tenant data is never returned and attempts are denied and audited.

### Acceptance Criteria

1. **Given** tenant A has a document and tenant B user is authenticated, **When** tenant B calls GET tenant A document with X-Tenant-Id set to tenant A, **Then** API resolves membership server-side and returns 404 without leaking existence.
   - **Test**: `TenantIsolation_WhenForeignTenantResourceRequested_ReturnsNotFound`
   - **QA Checkpoint**: `QA-003-01`
2. **Given** tenant A member sends a foreign TenantId header on create, **When** I submit a create request for tenant B, **Then** request is rejected 403 TENANT_MISMATCH and no row is written.
   - **Test**: `TenantIsolation_WhenClientSuppliedTenantMismatches_RejectsRequest`
   - **QA Checkpoint**: `QA-003-02`
3. **Given** SQL Server RLS is enabled and session context is set to tenant B, **When** a query attempts to read tenant A rows, **Then** EF filter and RLS return zero tenant A rows.
   - **Test**: `TenantIsolation_WhenQueryRunsUnderOtherTenantSession_ReturnsNoRows`
   - **QA Checkpoint**: `QA-003-03`

---

## US-004: Resolve tenant domains and separate platform from tenant administration

- **Unit**: U-01
- **Epic**: EP-01
- **Trace**: BR-01, BR-17, F-02, F-17, FR-TEN-07, FR-UI-01
- **Story**: As a Platform administrator, I want to map unique tenant domains and enforce separate platform and tenant admin boundaries, so that users resolve the right tenant at login and tenant administrators cannot access platform operations.

### Acceptance Criteria

1. **Given** tenant domain bengal.example.test is unassigned, **When** I register it for tenant BENGAL, **Then** domain is stored unique and resolves to BENGAL at login.
   - **Test**: `TenantDomain_WhenRegistered_ResolvesTenantAndRejectsDuplicates`
   - **QA Checkpoint**: `QA-004-01`
2. **Given** a tenant administrator is authenticated for tenant A, **When** they call a platform-only tenant registry endpoint, **Then** server returns 403 PLATFORM_ACCESS_REQUIRED and UI hides no substitute for API check.
   - **Test**: `AdminBoundary_WhenTenantAdminCallsPlatformEndpoint_ReturnsForbidden`
   - **QA Checkpoint**: `QA-004-02`
3. **Given** a duplicate domain is registered for another tenant, **When** I save the domain, **Then** API returns 409 DOMAIN_ALREADY_ASSIGNED.
   - **Test**: `TenantDomain_WhenDuplicate_ReturnsConflict`
   - **QA Checkpoint**: `QA-004-03`

---

## US-005: Cache hit avoids database calls and miss populates the cache

- **Unit**: U-14
- **Epic**: EP-15
- **Trace**: BR-20, F-20, FR-CCH-01, FR-CCH-02, FR-CCH-03, FR-CCH-05, NFR-PERF-04, AMD-04
- **Story**: As a Module developer, I want to read localization resources through ICacheService cache-aside, so that repeated tenant reference reads avoid repository and database calls while misses load safely.

### Acceptance Criteria

1. **Given** cache is empty for tenant A localization bn-BD, **When** I read localization through the cached service twice, **Then** first call loads from repository once and second call is served from cache with hit metric.
   - **Test**: `Cache_WhenHit_ReturnsCachedValueWithoutRepositoryCall`
   - **QA Checkpoint**: `QA-005-01`
2. **Given** cache is disabled by Platform:Cache:Enabled=false, **When** I read configuration twice, **Then** both reads call repository and no cache hit is recorded.
   - **Test**: `Cache_WhenDisabled_AlwaysLoadsFromRepository`
   - **QA Checkpoint**: `QA-005-02`
3. **Given** repository throws a transient failure during a miss, **When** I request the value, **Then** service surfaces a controlled error and does not cache the failure.
   - **Test**: `Cache_WhenRepositoryFails_DoesNotCacheFailure`
   - **QA Checkpoint**: `QA-005-03`

---

## US-006: Guarantee tenant-scoped cache keys and never cache secrets

- **Unit**: U-14
- **Epic**: EP-15
- **Trace**: BR-20, F-20, FR-CCH-01, FR-CCH-06, NFR-CCH-01, AMD-04
- **Story**: As a Security / Operations Owner, I want to inspect cache key policy and attempt cross-tenant and secret caching, so that one tenant never reads another tenant's cache entry and secrets are never stored in cache.

### Acceptance Criteria

1. **Given** tenant A and tenant B have different config values for the same key, **When** I read config for tenant B after tenant A populated cache, **Then** tenant B receives its own value because keys include tenant:{tenantId}:{feature}:{key}:v{version}.
   - **Test**: `Cache_WhenDifferentTenantsReadSameKey_ReturnsTenantIsolatedValues`
   - **QA Checkpoint**: `QA-006-01`
2. **Given** a secret reference or password is passed to cache policy, **When** application attempts to set or get it via cache service, **Then** cache refuses or bypasses secret-like keys and increments rejected metric.
   - **Test**: `Cache_WhenSecretKeyAttempted_NeverStoresSecret`
   - **QA Checkpoint**: `QA-006-02`
3. **Given** a platform-global lookup is cached, **When** I inspect the key, **Then** key uses platform: namespace and contains no tenant-private data.
   - **Test**: `Cache_WhenPlatformGlobalKeyed_UsesPlatformNamespace`
   - **QA Checkpoint**: `QA-006-03`

---

## US-007: Invalidate caches on writes, publications and security changes

- **Unit**: U-14
- **Epic**: EP-15
- **Trace**: BR-20, F-20, FR-CCH-04, FR-ORG-06, AMD-04
- **Story**: As a Tenant administrator, I want to change configuration, roles, localization and organization data, so that subsequent reads reflect the committed change immediately and other tenants' caches remain intact.

### Acceptance Criteria

1. **Given** resident permission cache exists for tenant A, **When** a role permission is changed for user X, **Then** invalidation bumps affected tenant/security version and next read denies removed permission.
   - **Test**: `Cache_WhenPermissionChanged_InvalidatesStaleAuthorization`
   - **QA Checkpoint**: `QA-007-01`
2. **Given** organization tree is cached for tenant A, **When** I create a department and then query the tree, **Then** new tree includes department from refreshed version.
   - **Test**: `Cache_WhenOrganizationWritten_InvalidatesOrganizationTree`
   - **QA Checkpoint**: `QA-007-02`
3. **Given** localization resource is published for bn-BD, **When** I read the resource, **Then** published text is returned and publication is audited.
   - **Test**: `Cache_WhenLocalizationPublished_InvalidatesResourceCache`
   - **QA Checkpoint**: `QA-007-03`

---

## US-008: Provide cache resilience, single-flight, bounded size and metrics

- **Unit**: U-14
- **Epic**: EP-15
- **Trace**: BR-20, F-20, FR-CCH-05, FR-CCH-07, FR-CCH-08, NFR-CCH-01
- **Story**: As a Platform support engineer, I want to exercise concurrent misses, size limits, failure fallback and observability, so that cache adds resilience and measurable behavior without unbounded growth or stampedes.

### Acceptance Criteria

1. **Given** ten concurrent requests miss the same tenant key, **When** all call GetOrCreateAsync simultaneously, **Then** repository loader runs once and all callers receive the same value (single-flight).
   - **Test**: `Cache_WhenConcurrentMiss_LoadsSingleFlight`
   - **QA Checkpoint**: `QA-008-01`
2. **Given** max entries is configured to 2 and three distinct keys are cached, **When** I populate three entries, **Then** size bound evicts/rejects entries and eviction metric increments.
   - **Test**: `Cache_WhenMaxEntriesExceeded_EnforcesBoundAndMetricsEviction`
   - **QA Checkpoint**: `QA-008-02`
3. **Given** cache metrics endpoint is queried after hits, misses and invalidations, **When** I inspect metrics, **Then** hit, miss, eviction, invalidation and duration metrics are present without sensitive payloads.
   - **Test**: `CacheMetrics_WhenQueried_ExposeCountersWithoutSensitiveData`
   - **QA Checkpoint**: `QA-008-03`

---

## US-009: Maintain Bangla and English localization resources with completeness checks

- **Unit**: U-10a
- **Epic**: EP-13
- **Trace**: BR-18, F-18, FR-LOC-01, FR-LOC-02, FR-LOC-04, NFR-LOC-01, AMD-02
- **Story**: As a Localization / Translation Reviewer, I want to create, publish and retire bn-BD and en resources for module keys, so that every required key exists in both baseline locales, publication is audited and missing keys fail tests.

### Acceptance Criteria

1. **Given** a resource key has bn-BD and en draft entries, **When** I publish both versions, **Then** published resources are served and publication is audited with actor and version.
   - **Test**: `Localization_WhenBothLocalesPublished_ServesLocalizedTextWithAudit`
   - **QA Checkpoint**: `QA-009-01`
2. **Given** a key exists in en but is missing in bn-BD, **When** the localization completeness test runs, **Then** test fails with missing key and locale details.
   - **Test**: `Localization_WhenBaselineKeyMissing_FailsCompletenessCheck`
   - **QA Checkpoint**: `QA-009-02`
3. **Given** validation fails with stable code VALIDATION_REQUIRED, **When** I request the error with Accept-Language bn-BD and then en, **Then** response contains same code with Bangla message for bn-BD and English for en.
   - **Test**: `Localization_WhenErrorRequested_ReturnsStableCodeAndLocalizedMessage`
   - **QA Checkpoint**: `QA-009-03`

---

## US-010: Resolve display language through fallback chain and format locale-aware values

- **Unit**: U-10a
- **Epic**: EP-13
- **Trace**: BR-18, F-18, FR-LOC-03, FR-LOC-05, FR-LOC-07, NFR-LOC-01, AMD-02
- **Story**: As an Employee, I want to use user preference, explicit request locale and unsupported locale while viewing dates, numbers and currency, so that display language resolves as request over user over tenant default over English and formatting preserves stored meaning.

### Acceptance Criteria

1. **Given** user prefers en, tenant default is bn-BD, request sends X-Locale bn-BD, **When** I fetch a localized response, **Then** explicit request bn-BD overrides user preference and response header reports bn-BD.
   - **Test**: `Localization_WhenRequestLocaleProvided_OverridesUserPreference`
   - **QA Checkpoint**: `QA-010-01`
2. **Given** user has no preference and tenant default is bn-BD, **When** I fetch without Accept-Language, **Then** response uses bn-BD; unsupported xx-YY falls back to tenant default then en.
   - **Test**: `Localization_WhenUnsupportedLocale_AppliesFallbackChain`
   - **QA Checkpoint**: `QA-010-02`
3. **Given** stored amount is 125000.50 BDT at 2026-12-15T10:00:00Z, **When** I render display in bn-BD with Asia/Dhaka, **Then** formatted display uses BDT/Dhaka time while stored UTC and numeric values remain unchanged.
   - **Test**: `Localization_WhenFormattingDisplay_LocaleDoesNotChangeStoredValues`
   - **QA Checkpoint**: `QA-010-03`

---

## US-011: Render Bangla and English email templates, PDFs and CSV/XLSX exports

- **Unit**: U-10a
- **Epic**: EP-13
- **Trace**: BR-18, F-10, F-18, FR-LOC-06, NFR-LOC-01, AMD-02
- **Story**: As a Localization / Translation Reviewer, I want to render email templates, a statutory/PDF document and CSV/XLSX exports in Bangla and English, so that Bangla Unicode renders and round-trips correctly and automated PDF text-integrity tests are mandatory.

### Acceptance Criteria

1. **Given** template key Invite with bn-BD and en versions, **When** I render it with bn-BD data, **Then** rendered subject/body contain localized Bangla text and validated placeholders.
   - **Test**: `Template_WhenRenderedBangla_RendersLocalizedTextAndPlaceholders`
   - **QA Checkpoint**: `QA-011-01`
2. **Given** Bangla document text contains conjunct characters, **When** I generate a PDF through the PDF rendering contract, **Then** PDF embeds Bangla-capable font and extracted text matches normalized input.
   - **Test**: `Pdf_WhenBanglaTextRendered_PreservesUnicodeAndFontEmbedding`
   - **QA Checkpoint**: `QA-011-02`
3. **Given** CSV/XLSX export contains employee name হাসান in bn-BD, **When** I export and re-import the file, **Then** UTF-8 Bangla text round-trips without corruption and headers are localized.
   - **Test**: `Export_WhenBanglaTextExported_RoundTripsUtf8WithoutCorruption`
   - **QA Checkpoint**: `QA-011-03`

---

## US-012: Create, approve, resolve and retire versioned Bangladesh legal rule packs

- **Unit**: U-10a
- **Epic**: EP-14
- **Trace**: BR-19, F-19, FR-LGL-01..04, FR-LGL-08..09, NFR-LGL-01, AMD-01
- **Story**: As a Compliance / Legal Reviewer, I want to create a Draft legal rule version, record legal review and approval, resolve as-of a date and retire it, so that legal history is versioned and effective-dated, approval is audited and historical lookups resolve the applicable version.

### Acceptance Criteria

1. **Given** a Draft rule set covers Bangladesh Labour Act 2006 overtime parameters effective 2026-01-01, **When** legal reviewer approves version 1 with review reference LR-001, **Then** version becomes Approved with legal review metadata and audit event; as-of 2026-06-01 returns version 1.
   - **Test**: `LegalRule_WhenApproved_ResolvesForEffectiveDateWithAudit`
   - **QA Checkpoint**: `QA-012-01`
2. **Given** approved version 1 is retired on 2027-01-01 and version 2 is approved effective 2027-01-01, **When** I resolve as-of 2026-12-31 and 2027-01-02, **Then** as-of dates resolve v1 and v2 respectively without overwriting history.
   - **Test**: `LegalRule_WhenAsOfDateQueried_ResolvesHistoricalVersion`
   - **QA Checkpoint**: `QA-012-02`
3. **Given** a Draft version lacks legal-review reference, **When** the Compliance / Legal Reviewer attempts approval, **Then** API returns 422 LEGAL_REVIEW_REQUIRED and status remains Draft.
   - **Test**: `LegalRule_WhenApprovalWithoutLegalReview_IsRejected`
   - **QA Checkpoint**: `QA-012-03`

---

## US-013: Prevent tenant configuration below mandatory Bangladesh legal minimum

- **Unit**: U-10a
- **Epic**: EP-14
- **Trace**: BR-19, F-19, FR-LGL-05, BR-RULE-05, AMD-01
- **Story**: As a Tenant administrator, I want to set a tenant policy value lower than the approved mandatory legal minimum, so that the system refuses the override with a stable error naming the violated rule key and version.

### Acceptance Criteria

1. **Given** approved rule version MANDATORY_ANNUAL_LEAVE_MIN is 20 days, **When** tenant sets annual leave to 15 days, **Then** API returns 422 LEGAL_MINIMUM_VIOLATION naming rule key and version and saves nothing.
   - **Test**: `LegalRule_WhenTenantUndercutsMandatoryMinimum_RejectsWithRuleVersion`
   - **QA Checkpoint**: `QA-013-01`
2. **Given** approved minimum is 20 days, **When** tenant sets annual leave to 25 days, **Then** stricter tenant value is accepted and audited.
   - **Test**: `LegalRule_WhenTenantExceedsMandatoryMinimum_AcceptsStricterPolicy`
   - **QA Checkpoint**: `QA-013-02`
3. **Given** no approved rule exists for a jurisdiction/key, **When** tenant attempts override validation, **Then** API returns 422 LEGAL_RULE_UNAVAILABLE and does not silently allow.
   - **Test**: `LegalRule_WhenMandatoryRuleMissing_RejectsTenantOverride`
   - **QA Checkpoint**: `QA-013-03`

---

## US-014: Manage statutory calendars, holidays, templates and numbering gap hooks

- **Unit**: U-10a
- **Epic**: EP-14
- **Trace**: BR-19, F-19, F-14, FR-LGL-06..07, FR-NUM-01, AMD-01
- **Story**: As an HR administrator, I want to maintain versioned statutory calendars, festival holidays and localized statutory templates and numbering policy, so that statutory calendars and templates resolve by date and locale and numbering honors statutory gap policy.

### Acceptance Criteria

1. **Given** approved statutory calendar version 1 includes Bangladesh festival holidays for 2026, **When** I resolve calendar as-of 2026-03-26, **Then** response lists applicable Bengali/English holiday names and weekend rest days from that calendar version.
   - **Test**: `StatutoryCalendar_WhenResolvedAsOf_ReturnsVersionedHolidays`
   - **QA Checkpoint**: `QA-014-01`
2. **Given** statutory notice template is published in bn-BD and en, **When** I render the template in both locales, **Then** both localized versions render with placeholders validated.
   - **Test**: `StatutoryTemplate_WhenRendered_SupportsBanglaAndEnglish`
   - **QA Checkpoint**: `QA-014-02`
3. **Given** a sequence has GapPolicy NoGaps and statutory hook enabled, **When** two concurrent allocations execute and one fails before commit, **Then** gap policy/statutory hook records and enforces the configured behavior with audit.
   - **Test**: `StatutoryNumbering_WhenGapPolicyConfigured_EnforcesPolicyHook`
   - **QA Checkpoint**: `QA-014-03`

---

## US-015: Honor the HR/Payroll contract boundary and legal disclaimer

- **Unit**: U-10a
- **Epic**: EP-14
- **Trace**: BR-19, F-19, FR-LGL-08..09, AMD-01
- **Story**: As a Module developer, I want to consume legal-rule, calendar and template contracts from a future HR/Payroll module without changing core internals, so that the core exposes stable contracts and disclaimers and contains no hardcoded payroll logic.

### Acceptance Criteria

1. **Given** a legal-rule consumer requests rule parameters as-of a date, **When** the module uses the ILegalRuleProvider contract, **Then** core returns versioned parameters, calendar and template references without HR/Payroll-specific calculation code.
   - **Test**: `LegalRule_WhenConsumedViaContract_ReturnsRulesWithoutCorePayrollLogic`
   - **QA Checkpoint**: `QA-015-01`
2. **Given** a legal rule response is returned, **When** I inspect metadata, **Then** response includes not-legal-advice disclaimer and legal review sign-off requirement metadata.
   - **Test**: `LegalRule_WhenReturned_IncludesDisclaimerAndSignOffMetadata`
   - **QA Checkpoint**: `QA-015-02`
3. **Given** an architecture test scans core modules, **When** it checks for hardcoded labour-law constants, **Then** no hardcoded statutory constants are found; rules are data-driven.
   - **Test**: `Architecture_WhenScanForHardcodedLabourRules_FindsNone`
   - **QA Checkpoint**: `QA-015-03`

---

## US-016: Authenticate with email or employee ID, lockout and rotating sessions

- **Unit**: U-02
- **Epic**: EP-02
- **Trace**: BR-03, F-03, FR-IDN-01..03, FR-IDN-06, FR-IDN-08, NFR-SEC-01
- **Story**: As an Employee, I want to sign in with email or employee ID, fail attempts, refresh and revoke sessions, so that authentication is secure, lockout protects accounts and session rotation revokes compromised tokens.

### Acceptance Criteria

1. **Given** active member exists with verified email, **When** I login with correct password, **Then** access token and hashed rotating refresh token are issued, last login and audit event recorded.
   - **Test**: `Auth_WhenValidCredentials_IssuesTokensAndAuditsLogin`
   - **QA Checkpoint**: `QA-016-01`
2. **Given** account is active, **When** I fail password five times then try correct password, **Then** account locks with 423 ACCOUNT_LOCKED and attempts are audited.
   - **Test**: `Auth_WhenRepeatedFailures_LocksAccountAndAudits`
   - **QA Checkpoint**: `QA-016-02`
3. **Given** a refresh token is used twice, **When** I present the rotated token family again, **Then** token reuse is rejected and session family is revoked.
   - **Test**: `Auth_WhenRefreshTokenReused_RevokesSessionFamily`
   - **QA Checkpoint**: `QA-016-03`

---

## US-017: Enforce mandatory admin MFA and safe recovery

- **Unit**: U-02
- **Epic**: EP-02
- **Trace**: BR-03, F-03, FR-IDN-04..05, NFR-SEC-01, AMD-02
- **Story**: As a Tenant administrator, I want to enroll TOTP MFA, use recovery codes and recover password without account enumeration, so that privileged admin accounts require MFA before privileged access and recovery is anti-enumeration and audited.

### Acceptance Criteria

1. **Given** platform administrator or tenant owner has not enrolled MFA, **When** they call a privileged admin endpoint, **Then** API returns 403 MFA_REQUIRED and prompts enrollment.
   - **Test**: `Auth_WhenAdminWithoutMfa_RequiresMfaEnrollment`
   - **QA Checkpoint**: `QA-017-01`
2. **Given** MFA enrolled and a tenant setting attempts to disable admin MFA, **When** admin updates MFA policy, **Then** admin MFA remains mandatory while standard user policy may be configured.
   - **Test**: `Auth_WhenTenantTriesDisableAdminMfa_RemainsMandatory`
   - **QA Checkpoint**: `QA-017-02`
3. **Given** unknown and known email request recovery, **When** both submit recovery request, **Then** both receive identical generic response; token stored hashed with expiry and only known email sends queued message.
   - **Test**: `Recovery_WhenRequested_IsAntiEnumerationAndQueuesEmailOnly`
   - **QA Checkpoint**: `QA-017-03`

---

## US-018: Invite users and accept single-use invitations through the email queue

- **Unit**: U-02
- **Epic**: EP-03
- **Trace**: BR-03, BR-09, F-04, F-08, F-10, FR-IDN-07, FR-COM-02..03, AMD-02, AMD-03
- **Story**: As a Tenant administrator, I want to invite a user by email with role and locale, resend and accept the invitation, so that invitation token is hashed, single-use and expiring and the invite email is queued not sent inline.

### Acceptance Criteria

1. **Given** tenant admin invites new user with role Employee and locale bn-BD, **When** I submit invitation, **Then** membership status Invited, hashed token stored, email queue row created with bn-BD template snapshot and request returns queued status without SMTP.
   - **Test**: `Invitation_WhenCreated_QueuesLocalizedEmailAndStoresHashedToken`
   - **QA Checkpoint**: `QA-018-01`
2. **Given** an invitation token is already accepted, **When** I attempt to accept it again, **Then** API returns 409 INVITATION_ALREADY_USED.
   - **Test**: `Invitation_WhenReused_ReturnsConflict`
   - **QA Checkpoint**: `QA-018-02`
3. **Given** invitation expired, **When** I accept it, **Then** API returns 410/422 INVITATION_EXPIRED and no membership is activated.
   - **Test**: `Invitation_WhenExpired_RejectsAcceptance`
   - **QA Checkpoint**: `QA-018-03`

---

## US-019: Manage memberships, tenant selection and user lifecycle

- **Unit**: U-02
- **Epic**: EP-03
- **Trace**: BR-03, BR-04, F-04, F-03, FR-USR-01..04, FR-IDN-06
- **Story**: As an External Consultant, I want to switch between two tenant memberships and suspend/disable/reactivate a user, so that the same identity gets separate tenant contexts and lifecycle actions revoke access without deleting audit history.

### Acceptance Criteria

1. **Given** consultant holds memberships in tenant A and tenant B, **When** I authenticate and select tenant B, **Then** session context resolves tenant B membership roles only and cannot see tenant A data.
   - **Test**: `Membership_WhenTenantSelected_ResolvesOnlySelectedTenantAccess`
   - **QA Checkpoint**: `QA-019-01`
2. **Given** active user has sessions, **When** I disable the user, **Then** sessions revoked, future login rejected, central identity and history preserved.
   - **Test**: `UserLifecycle_WhenDisabled_RevokesSessionsAndPreservesIdentity`
   - **QA Checkpoint**: `QA-019-02`
3. **Given** suspended user attempts invalid transition to Terminated then Active, **When** lifecycle service validates transitions, **Then** Terminated can follow Suspended and reactivation requires authorized action; invalid transitions return 409.
   - **Test**: `UserLifecycle_WhenTransitionInvalid_ReturnsConflict`
   - **QA Checkpoint**: `QA-019-03`

---

## US-020: Manage organization units, positions and hierarchy

- **Unit**: U-03
- **Epic**: EP-04
- **Trace**: BR-05, F-05, FR-ORG-01..02, FR-ORG-06
- **Story**: As an HR administrator, I want to create business units, branches, departments, teams, positions and parent links, so that the organization tree is tenant-scoped, unique-coded and cacheable.

### Acceptance Criteria

1. **Given** tenant exists, **When** I create business unit, branch, department, team and a position, **Then** all are persisted tenant-scoped with parent links and returned in organization tree.
   - **Test**: `Org_WhenHierarchyCreated_ReturnsTenantScopedTree`
   - **QA Checkpoint**: `QA-020-01`
2. **Given** department code FIN already exists in tenant, **When** I create another department with code FIN, **Then** API returns 409 ORG_CODE_CONFLICT.
   - **Test**: `Org_WhenCodeDuplicate_ReturnsConflict`
   - **QA Checkpoint**: `QA-020-02`
3. **Given** branch/department exists, **When** I delete a unit referenced by active assignment, **Then** API returns 409 ORG_UNIT_IN_USE and preserves assignment integrity.
   - **Test**: `Org_WhenUnitReferenced_RefusesDeletion`
   - **QA Checkpoint**: `QA-020-03`

---

## US-021: Transfer an employee with effective dating and historical integrity

- **Unit**: U-03
- **Epic**: EP-04
- **Trace**: BR-04, BR-05, F-05, FR-ORG-03, FR-ORG-05, FR-ORG-07, AMD-01
- **Story**: As an HR Officer, I want to transfer an employee from Gazipur branch to Chattogram branch effective 2026-07-01, so that previous assignment closes and new assignment opens on the effective date and historical context remains unchanged.

### Acceptance Criteria

1. **Given** employee has open Gazipur assignment, **When** I create transfer to Chattogram effective 2026-07-01, **Then** old assignment effective-to becomes 2026-06-30 and new assignment effective-from is 2026-07-01 with approver/reason.
   - **Test**: `Transfer_WhenEffectiveDateSet_ClosesPreviousAndOpensNewAssignment`
   - **QA Checkpoint**: `QA-021-01`
2. **Given** transfer recorded as above, **When** I query employee organization as-of 2026-06-30 and 2026-07-01, **Then** as-of 2026-06-30 returns Gazipur and as-of 2026-07-01 returns Chattogram.
   - **Test**: `Transfer_WhenAsOfQueried_ResolvesHistoricalOrganization`
   - **QA Checkpoint**: `QA-021-02`
3. **Given** an overlapping open assignment exists, **When** I attempt to create overlapping assignment with earlier date without closure, **Then** API rejects overlap 409 ASSIGNMENT_OVERLAP.
   - **Test**: `Transfer_WhenOverlapAttempted_ReturnsConflict`
   - **QA Checkpoint**: `QA-021-03`

---

## US-022: Maintain effective-dated reporting relationships

- **Unit**: U-03
- **Epic**: EP-04
- **Trace**: BR-05, F-05, FR-ORG-04, FR-ORG-05, AMD-01
- **Story**: As an HR administrator, I want to create primary, secondary and matrix manager relationships with effective dates, so that reporting authority resolves correctly by date and preserves history.

### Acceptance Criteria

1. **Given** employee has no reporting relationship, **When** I create primary manager relationship effective 2026-01-01, **Then** relationship stored with type Primary and effective dates and visible in as-of query.
   - **Test**: `Reporting_WhenCreated_ResolvesManagerAsOfDate`
   - **QA Checkpoint**: `QA-022-01`
2. **Given** employee has primary manager and a matrix manager, **When** I query reporting as-of an applicable date, **Then** both Primary and Matrix relationships are returned with manager ids.
   - **Test**: `Reporting_WhenMultipleTypes_ReturnsAllActiveRelationships`
   - **QA Checkpoint**: `QA-022-02`
3. **Given** relationship effective-to is before effective-from, **When** I save it, **Then** API returns 422 INVALID_EFFECTIVE_RANGE.
   - **Test**: `Reporting_WhenEffectiveRangeInvalid_ReturnsValidationError`
   - **QA Checkpoint**: `QA-022-03`

---

## US-023: Enforce roles, permissions, data scopes and ABAC server-side

- **Unit**: U-04
- **Epic**: EP-05
- **Trace**: BR-06, F-06, FR-AUTH-01..04, FR-AUTH-07..08, NFR-SEC-03
- **Story**: As a Security / Operations Owner, I want to assign role with Branch data scope and ABAC context to a manager and call APIs directly, so that authorization is enforced on server for every path and hidden UI is never the control.

### Acceptance Criteria

1. **Given** manager has role with branch Gazipur scope and permission document.read, **When** manager requests Chattogram document and Gazipur document, **Then** Chattogram returns 404/403 and Gazipur returns 200.
   - **Test**: `Authz_WhenDataScopeBranchEnforced_DeniesForeignBranch`
   - **QA Checkpoint**: `QA-023-01`
2. **Given** user lacks role permission document.export, **When** they call export endpoint directly with valid token, **Then** API returns 403 PERMISSION_DENIED and records security denial audit.
   - **Test**: `Authz_WhenPermissionMissing_ReturnsForbiddenEvenIfUiHidden`
   - **QA Checkpoint**: `QA-023-02`
3. **Given** ABAC rule denies export when record state is Posted and user is accountant, **When** accountant attempts export of Posted record, **Then** ABAC denies with 403 ABAC_DENIED.
   - **Test**: `Authz_WhenAbacConditionFails_DeniesOperation`
   - **QA Checkpoint**: `QA-023-03`

---

## US-024: Enforce approval limits, delegation, separation of duties and self-approval refusal

- **Unit**: U-04
- **Epic**: EP-05
- **Trace**: BR-06, F-06, F-11, FR-AUTH-05..06, FR-WKF-02, FR-WKF-05
- **Story**: As a Branch manager, I want to approve a claim within limit, attempt self-approval, use expired delegation and conflicting duty, so that approval authority is checked against current limit, delegation window and separation-of-duties rules.

### Acceptance Criteria

1. **Given** branch manager has approval limit 100000 BDT and claim is 50000, **When** manager approves claim, **Then** approval succeeds and audit event records authority/limit.
   - **Test**: `Authz_WhenWithinApprovalLimit_AllowsApproval`
   - **QA Checkpoint**: `QA-024-01`
2. **Given** user is the claim creator and approver, **When** user attempts self-approval, **Then** API returns 403 SELF_APPROVAL_NOT_ALLOWED.
   - **Test**: `Authz_WhenSelfApprovalAttempted_IsRejected`
   - **QA Checkpoint**: `QA-024-02`
3. **Given** delegation expired yesterday, **When** delegate attempts approval, **Then** API returns 403 DELEGATION_EXPIRED.
   - **Test**: `Authz_WhenDelegationExpired_DeniesApproval`
   - **QA Checkpoint**: `QA-024-03`

---

## US-025: Consistent tenant-safe rejection semantics

- **Unit**: U-04
- **Epic**: EP-05
- **Trace**: BR-01, BR-06, F-06, FR-AUTH-07, FR-API-01, NFR-SEC-03
- **Story**: As an Auditor, I want to call protected endpoints unauthenticated, unauthorized, for missing records and cross-tenant ids, so that responses use correct 401/403/404/409/422/429 semantics without leaking cross-tenant existence.

### Acceptance Criteria

1. **Given** no token is supplied, **When** I call a protected endpoint, **Then** API returns 401 UNAUTHENTICATED with correlation ID.
   - **Test**: `Api_WhenUnauthenticated_Returns401`
   - **QA Checkpoint**: `QA-025-01`
2. **Given** valid tenant A member calls tenant B resource id, **When** I call GET by id, **Then** API returns 404 not 403 so existence is not leaked.
   - **Test**: `Api_WhenCrossTenantIdRequested_Returns404`
   - **QA Checkpoint**: `QA-025-02`
3. **Given** request fails validation on required field, **When** I submit invalid body, **Then** API returns 422 with stable code, field details and localized message.
   - **Test**: `Api_WhenValidationFails_Returns422WithLocalizedDetails`
   - **QA Checkpoint**: `QA-025-03`

---

## US-026: Resolve configuration precedence and enforce mandatory platform minimums

- **Unit**: U-05
- **Epic**: EP-06
- **Trace**: BR-07, F-07, FR-CFG-01..02, FR-CFG-06, FR-CFG-07, AMD-04
- **Story**: As a Tenant administrator, I want to set tenant, branch, module and user values over platform defaults and attempt to lower a mandatory minimum, so that effective value follows Platform then Tenant then Branch then Module then User and mandatory minimums are non-overridable.

### Acceptance Criteria

1. **Given** platform default pageSize=20, tenant=50, branch=30, **When** I resolve config for branch, **Then** branch value 30 wins and resolution source is returned.
   - **Test**: `Config_WhenScopesSet_ResolvesInPrecedenceOrder`
   - **QA Checkpoint**: `QA-026-01`
2. **Given** platform mandatory minimum sessionTimeout is non-overridable, **When** tenant admin sets lower value, **Then** API returns 422 CONFIG_MINIMUM_VIOLATION and old value remains.
   - **Test**: `Config_WhenMandatoryMinimumUndercut_Rejected`
   - **QA Checkpoint**: `QA-026-02`
3. **Given** user preference is permitted for language, **When** user sets en while tenant default is bn-BD, **Then** user value wins for permitted key and stored regional/legal values remain unchanged.
   - **Test**: `Config_WhenUserPreferenceSet_ResolvesForUserOnly`
   - **QA Checkpoint**: `QA-026-03`

---

## US-027: Version configuration changes with effective dates, history and cache invalidation

- **Unit**: U-05
- **Epic**: EP-06
- **Trace**: BR-07, BR-20, F-07, F-20, FR-CFG-03..04, FR-CCH-04
- **Story**: As a Tenant administrator, I want to change a configuration value with effective date and view history, so that a new version is created, old versions remain queryable, audit recorded and cache refreshed.

### Acceptance Criteria

1. **Given** config key currency has version 1 BDT, **When** I change it to USD effective 2026-12-01, **Then** version 2 is created with previous value, changed-by/at, effective date and audit.
   - **Test**: `Config_WhenChanged_CreatesVersionAndAudits`
   - **QA Checkpoint**: `QA-027-01`
2. **Given** version 2 exists, **When** I query history and effective value at 2026-11-30 and 2026-12-01, **Then** 2026-11-30 resolves v1 BDT and 2026-12-01 resolves v2 USD.
   - **Test**: `Config_WhenEffectiveDateQueried_ResolvesCorrectVersion`
   - **QA Checkpoint**: `QA-027-02`
3. **Given** config cached for tenant, **When** I commit a new version, **Then** invalidation bumps tenant config version and next read returns new value.
   - **Test**: `Config_WhenCommitted_InvalidatesTenantConfigCache`
   - **QA Checkpoint**: `QA-027-03`

---

## US-028: Store secrets only by reference and mask them everywhere

- **Unit**: U-05
- **Epic**: EP-06
- **Trace**: BR-08, F-07, F-08, FR-CFG-05, NFR-SEC-04, AMD-03
- **Story**: As a Security / Operations Owner, I want to save SMTP credential as a secret reference, retrieve metadata and verify logs/cache/API, so that secret material is written only to the secret store and never appears in responses, logs, cache or queue rows.

### Acceptance Criteria

1. **Given** tenant admin saves SMTP password via secret API, **When** I inspect DB, API response, queue and logs, **Then** DB stores only SecretReference metadata, response masks value, logs/cache contain no secret.
   - **Test**: `Secret_WhenSaved_StoredOnlyInSecretStoreAndMasked`
   - **QA Checkpoint**: `QA-028-01`
2. **Given** secret reference exists, **When** I rotate it, **Then** new secret version stored and reference updated; old secret revoked per policy; rotation audited.
   - **Test**: `Secret_WhenRotated_UpdatesReferenceAndRevokesOld`
   - **QA Checkpoint**: `QA-028-02`
3. **Given** non-authorized tenant member requests secret metadata export, **When** I call secret endpoint, **Then** API returns 403 SECRET_ACCESS_DENIED.
   - **Test**: `Secret_WhenUnauthorized_ReturnsForbidden`
   - **QA Checkpoint**: `QA-028-03`

---

## US-029: Enqueue email durably without sending inline

- **Unit**: U-06
- **Epic**: EP-07
- **Trace**: BR-09, F-08, F-10, FR-COM-01..03, FR-COM-11..12, NFR-COM-01, AMD-03
- **Story**: As a Module developer, I want to call ICommunicationService enqueue inside a unit of work and test-email action, so that the email row is persisted with full tenant/template/locale metadata and no SMTP or direct send occurs on request.

### Acceptance Criteria

1. **Given** a triggering action calls EnqueueAsync with template Invite and recipient locale bn-BD, **When** the unit of work commits, **Then** EmailQueueMessages row has TenantId, recipients, sender, subject, rendered content, template key/locale/version, status Queued, idempotency/correlation and locale snapshot; no SMTP client invoked.
   - **Test**: `EmailQueue_WhenEnqueued_PersistsRowAndNeverSendsInline`
   - **QA Checkpoint**: `QA-029-01`
2. **Given** tenant admin clicks send test email, **When** I call test endpoint, **Then** response returns queued status and queue row exists; capture transport count unchanged until dispatcher runs.
   - **Test**: `EmailQueue_WhenTestRequested_EnqueuesAndShowsQueuedStatus`
   - **QA Checkpoint**: `QA-029-02`
3. **Given** enqueue fails inside transaction, **When** the business transaction rolls back, **Then** queue row and triggering state both roll back consistently.
   - **Test**: `EmailQueue_WhenTransactionRollsBack_RollsBackQueueRow`
   - **QA Checkpoint**: `QA-029-03`

---

## US-030: Run the scheduled dispatcher every 60 seconds by default with configurable interval

- **Unit**: U-06
- **Epic**: EP-08
- **Trace**: BR-09, F-08, F-09, FR-COM-04..05, FR-COM-09, NFR-PERF-03, AMD-03
- **Story**: As a Platform support engineer, I want to inspect dispatcher configuration and run due-only dispatch with override, so that dispatcher defaults to 60 seconds, changes interval via configuration without code change and dispatches only due rows respecting priority.

### Acceptance Criteria

1. **Given** Communication:EmailQueue:DispatchIntervalSeconds is unset, **When** dispatcher validates options, **Then** effective interval is 60 seconds.
   - **Test**: `Dispatcher_WhenUnset_DefaultsTo60Seconds`
   - **QA Checkpoint**: `QA-030-01`
2. **Given** DispatchIntervalSeconds is set to 15, **When** dispatcher starts next cycle, **Then** validation accepts 15 and scheduler uses 15 seconds without code change.
   - **Test**: `Dispatcher_WhenConfigured_UsesOverrideInterval`
   - **QA Checkpoint**: `QA-030-02`
3. **Given** queue has one due Queued row, one future ScheduledForUtc row and one high-priority due row, **When** dispatcher runs one cycle, **Then** only due rows are dispatched with higher-priority row ordered first; future row stays Queued.
   - **Test**: `Dispatcher_WhenCycleRuns_DispatchesDueRowsByPriority`
   - **QA Checkpoint**: `QA-030-03`

---

## US-031: Claim messages safely and handle retries, backoff and dead-letter

- **Unit**: U-06
- **Epic**: EP-08
- **Trace**: BR-09, F-09, FR-COM-06..07, FR-COM-09, NFR-COM-01, NFR-PERF-03, AMD-03
- **Story**: As a Platform support engineer, I want to run concurrent dispatchers, simulate transient and permanent provider failures, so that no message is double-sent across concurrent dispatchers, attempts are recorded and transient failures retry with backoff until dead-letter.

### Acceptance Criteria

1. **Given** two dispatcher instances run concurrently against one due row, **When** both attempt claim, **Then** transactional lock/lease grants one claim, the other skips and provider sends exactly once.
   - **Test**: `Dispatcher_WhenConcurrent_ClaimsOnceAndSendsOnce`
   - **QA Checkpoint**: `QA-031-01`
2. **Given** provider returns transient error, **When** first attempt fails, **Then** row becomes Queued for retry with NextAttemptAtUtc exponential backoff+jitter and EmailDeliveryAttempts attempt 1 recorded.
   - **Test**: `Dispatcher_WhenTransientFailure_RetriesWithBackoffAndRecordsAttempt`
   - **QA Checkpoint**: `QA-031-02`
3. **Given** message reaches MaxAttempts or permanent failure, **When** dispatcher processes failure, **Then** status becomes DeadLettered with masked error, alert metric increments and attempt history retained.
   - **Test**: `Dispatcher_WhenPermanentOrExhausted_DeadLettersWithHistory`
   - **QA Checkpoint**: `QA-031-03`

---

## US-032: Operate queue: cancel, retry, suppress, monitor and clean up

- **Unit**: U-06
- **Epic**: EP-07
- **Trace**: BR-09, F-08, F-09, FR-COM-08..10, FR-COM-13, NFR-COM-01, AMD-03
- **Story**: As a Tenant administrator, I want to inspect queue preview, cancel queued message, retry dead-letter, add suppression and check metrics/cleanup, so that admin operations are permission- and tenant-scoped, audited, and queue health/backlog/retention are observable.

### Acceptance Criteria

1. **Given** a queued message exists for tenant A, **When** tenant admin cancels it, **Then** status Cancelled, dispatcher skips it and audit records cancel action.
   - **Test**: `EmailQueue_WhenAdminCancels_AuditedAndNotDispatched`
   - **QA Checkpoint**: `QA-032-01`
2. **Given** a DeadLettered message exists for tenant A, **When** authorized admin retries it, **Then** status returns to Queued with updated handling and audit records retry.
   - **Test**: `EmailQueue_WhenAdminRetriesDeadLetter_RequeuesAndAudits`
   - **QA Checkpoint**: `QA-032-02`
3. **Given** old Sent/DeadLettered rows exceed RetentionDays and an active suppression exists, **When** cleanup job runs and a queued message targets suppressed address, **Then** cleanup deletes expired rows per policy and suppressed recipient message moves to Suppressed with metrics updated.
   - **Test**: `EmailQueue_WhenCleanupAndSuppressionRun_RespectsPolicyAndMetrics`
   - **QA Checkpoint**: `QA-032-03`

---

## US-033: Record tamper-evident audit events and detect tampering

- **Unit**: U-07
- **Epic**: EP-10
- **Trace**: BR-11, F-12, FR-AUD-01..05, NFR-SEC-06
- **Story**: As an Auditor, I want to perform privileged actions, query audit and verify hash chain, so that audit events are append-only hash-chained, queryable only with tenant/permission scope and tampering is detected.

### Acceptance Criteria

1. **Given** tenant admin changes a role permission, **When** event is recorded, **Then** audit event includes actor, tenant, action, resource, timestamp, outcome, correlation and change details with previous hash/hash.
   - **Test**: `Audit_WhenPrivilegedAction_RecordsHashChainedEvent`
   - **QA Checkpoint**: `QA-033-01`
2. **Given** tenant has sequence of audit events, **When** I call verify endpoint, **Then** chain verification returns valid for intact chain.
   - **Test**: `Audit_WhenChainIntact_VerificationPasses`
   - **QA Checkpoint**: `QA-033-02`
3. **Given** a stored audit row hash or payload is altered, **When** verification runs, **Then** verification reports broken chain at the tampered event and audit tamper alert is raised.
   - **Test**: `Audit_WhenEventTampered_DetectionFailsVerification`
   - **QA Checkpoint**: `QA-033-03`

---

## US-034: Apply retention, legal hold, tenant export and controlled deletion

- **Unit**: U-07
- **Epic**: EP-10
- **Trace**: BR-11, F-12, F-17, FR-DAT-01..03, D-15
- **Story**: As a Tenant Owner, I want to place a record under legal hold, run retention cleanup, request tenant export and deletion, so that retention honors legal hold, export is authorized and expiring, deletion is audited and preserves required records.

### Acceptance Criteria

1. **Given** a document and audit record are under legal hold and older than retention, **When** retention job runs, **Then** held records are retained and non-held expired records follow retention policy.
   - **Test**: `Retention_WhenLegalHoldActive_SkipsDeletionAndAudits`
   - **QA Checkpoint**: `QA-034-01`
2. **Given** tenant owner requests data export, **When** I authorize and generate export, **Then** secure expiring download token produced; unauthorized/expired download returns 404/403; export excludes secrets.
   - **Test**: `DataGovernance_WhenExportRequested_ProducesExpiringAuthorizedDownload`
   - **QA Checkpoint**: `QA-034-02`
3. **Given** tenant exit deletion is requested with active legal hold, **When** deletion runs, **Then** deletion is blocked for held data and audited actions explain retained records.
   - **Test**: `DataGovernance_WhenLegalHoldBlocksDeletion_AuditsRetention`
   - **QA Checkpoint**: `QA-034-03`

---

## US-035: Run versioned workflows with conditional approvals and delegation

- **Unit**: U-08
- **Epic**: EP-09
- **Trace**: BR-10, BR-06, F-11, FR-WKF-01..05, FR-AUTH-05..06
- **Story**: As a Finance manager, I want to start a workflow for an expense, route by amount, approve/reject and delegate, so that multi-level conditional approvals enforce authority, self-approval refusal and full transition audit.

### Acceptance Criteria

1. **Given** workflow definition v1 has amount step threshold 50000, **When** claim of 75000 is submitted, **Then** instance routes to required higher-level step and returns InProgress.
   - **Test**: `Workflow_WhenAmountExceedsThreshold_RoutesToHigherLevelStep`
   - **QA Checkpoint**: `QA-035-01`
2. **Given** claim creator is also step approver, **When** creator attempts approve, **Then** API returns 403 SELF_APPROVAL_NOT_ALLOWED and no state change.
   - **Test**: `Workflow_WhenSelfApprovalAttempted_RejectsAndKeepsState`
   - **QA Checkpoint**: `QA-035-02`
3. **Given** approver rejects with reason and creator resubmits corrected claim, **When** workflow transitions recorded, **Then** rejection reasons and resubmission audit events exist and versioned definition id is recorded.
   - **Test**: `Workflow_WhenRejectedAndResubmitted_AuditsTransitions`
   - **QA Checkpoint**: `QA-035-03`

---

## US-036: Upload and download documents securely with versioning and legal hold

- **Unit**: U-09
- **Epic**: EP-11
- **Trace**: BR-12, F-13, FR-DOC-01..02, FR-DAT-01, D-18
- **Story**: As a Tenant administrator, I want to upload an allowed PDF, attempt a disallowed executable, download with authorization and version the file, so that files are validated, tenant-scoped, authorized and audited and legal hold protects retention.

### Acceptance Criteria

1. **Given** tenant admin uploads a valid PDF under size limit, **When** filename/content-type validated and stored, **Then** DocumentMetadata records hash, size, category, version and upload audit; download requires permission.
   - **Test**: `Document_WhenValidUpload_StoresTenantScopedMetadataAndAudit`
   - **QA Checkpoint**: `QA-036-01`
2. **Given** a .exe file or oversized file is uploaded, **When** validation runs, **Then** API returns 415/413 or 422 FILE_TYPE_NOT_ALLOWED and stores nothing.
   - **Test**: `Document_WhenDisallowedType_RejectsUpload`
   - **QA Checkpoint**: `QA-036-02`
3. **Given** a second version is uploaded and legal hold applied, **When** I download and attempt retention deletion, **Then** latest/previous version resolvable, legal hold blocks deletion and download returns safe disposition.
   - **Test**: `Document_WhenVersionedAndHeld_RetainsHistoryAndBlocksDeletion`
   - **QA Checkpoint**: `QA-036-03`

---

## US-037: Allocate concurrency-safe number sequences honoring gap policy

- **Unit**: U-09
- **Epic**: EP-11
- **Trace**: BR-13, F-14, FR-NUM-01, D-19, AMD-01
- **Story**: As a Module developer, I want to allocate document numbers concurrently under AllowGaps and NoGaps policies, so that numbers are unique under concurrency and gap policy/statutory hook behavior is explicit and audited.

### Acceptance Criteria

1. **Given** sequence INV has pattern INV-{YYYY}-{0000} next value 1, **When** ten parallel allocations run, **Then** ten unique sequential numbers are returned with no duplicates.
   - **Test**: `Numbering_WhenConcurrent_AllocatesUniqueNumbers`
   - **QA Checkpoint**: `QA-037-01`
2. **Given** sequence has GapPolicy AllowGaps and an allocation transaction rolls back, **When** next allocation runs, **Then** gap is recorded/allowed per policy.
   - **Test**: `Numbering_WhenRollbackAndGapsAllowed_RecordsGap`
   - **QA Checkpoint**: `QA-037-02`
3. **Given** sequence has GapPolicy NoGaps, **When** allocation rolls back or statutory hook denies, **Then** configured policy rejects/compensates per NoGaps contract and records audit.
   - **Test**: `Numbering_WhenNoGapsPolicy_EnforcesNoGapBehavior`
   - **QA Checkpoint**: `QA-037-03`

---

## US-038: Schedule tenant-aware jobs with retry, history and cancellation

- **Unit**: U-09
- **Epic**: EP-11
- **Trace**: BR-14, F-15, FR-JOB-01, NFR-RES-02
- **Story**: As a Platform support engineer, I want to create a recurring tenant job, run it with failure, retry and cancel, so that jobs carry validated tenant context, execute idempotently with history/retry/dead-letter and can be cancelled.

### Acceptance Criteria

1. **Given** tenant job definition has schedule and timezone Asia/Dhaka, **When** job runs, **Then** execution records TenantId, status, timestamps, attempt and correlation; no cross-tenant context.
   - **Test**: `Job_WhenScheduled_ExecutesWithValidatedTenantContext`
   - **QA Checkpoint**: `QA-038-01`
2. **Given** first execution fails transiently, **When** retry policy runs, **Then** execution retried with backoff/idempotency key and history retains both attempts.
   - **Test**: `Job_WhenTransientFailure_RetriesWithHistory`
   - **QA Checkpoint**: `QA-038-02`
3. **Given** scheduled future job is cancelled, **When** cancellation executes, **Then** job status Cancelled and subsequent cycles skip it with audit.
   - **Test**: `Job_WhenCancelled_SkipsFutureExecutionAndAudits`
   - **QA Checkpoint**: `QA-038-03`

---

## US-039: Manage API clients, scopes, rate limits, idempotency and OpenAPI

- **Unit**: U-10b
- **Epic**: EP-12
- **Trace**: BR-15, BR-25, F-15, FR-API-01..04, FR-COM-02, D-12
- **Story**: As a Module developer, I want to register API client with scopes, authenticate, call command with idempotency key and inspect OpenAPI, so that integration access is hashed, scoped, rate-limited, idempotent and documented by committed OpenAPI.

### Acceptance Criteria

1. **Given** API client registered with scope org.read, **When** client calls allowed endpoint, **Then** request authenticated with tenant context, last-used updated and 200 returned.
   - **Test**: `ApiClient_WhenScopedCredentialUsed_AllowsAuthorizedScope`
   - **QA Checkpoint**: `QA-039-01`
2. **Given** same idempotency key and body submitted twice for a create command, **When** I retry create, **Then** first creates resource, second replays same response without duplicate row.
   - **Test**: `Idempotency_WhenSameKeyAndBodyRepeated_ReplaysResponse`
   - **QA Checkpoint**: `QA-039-02`
3. **Given** API contract is exported, **When** I compare committed docs/api/openapi.yaml, **Then** documented paths match mapped API routes and include error/idempotency/paging contracts.
   - **Test**: `OpenApi_WhenExported_MatchesRoutesAndContracts`
   - **QA Checkpoint**: `QA-039-03`

---

## US-040: Enforce entitlements, webhooks, search filtering and in-app notifications

- **Unit**: U-10b
- **Epic**: EP-12
- **Trace**: BR-16, BR-18, F-16, F-26, F-15, FR-ENT-01, FR-SRCH-01, FR-API-03, FR-COM-14
- **Story**: As a Tenant administrator, I want to disable a module entitlement, search records, create webhook and read notification, so that feature flags never bypass auth, search and notifications are tenant/permission filtered and webhooks deliver via background job.

### Acceptance Criteria

1. **Given** tenant lacks HR entitlement, **When** HR module endpoint is called by authorized tenant admin, **Then** API returns 403 ENTITLEMENT_REQUIRED even if UI flag hidden/enabled.
   - **Test**: `Entitlement_WhenModuleNotEntitled_DeniesAccess`
   - **QA Checkpoint**: `QA-040-01`
2. **Given** tenant A and B have records matching query, **When** tenant A user searches, **Then** only tenant A authorized records returned and Bangla normalized search matches equivalent text.
   - **Test**: `Search_WhenTenantAndScopeFiltered_ReturnsOnlyAuthorizedRecords`
   - **QA Checkpoint**: `QA-040-02`
3. **Given** webhook endpoint test and notification read/archive by recipient, **When** actions execute, **Then** webhook delivery is queued/retried with history; notification message read/archive is recipient-authorized and localized.
   - **Test**: `Notifications_WhenRecipientReads_UpdatesStatusWithAudit`
   - **QA Checkpoint**: `QA-040-03`

---

## US-041: Persist and read localized in-app notifications

- **Unit**: U-10b
- **Epic**: EP-12
- **Trace**: BR-18, F-10, FR-COM-14, AMD-02
- **Story**: As an Employee, I want to receive an in-app notification in preferred language, mark read and archive, so that notification content is localized snapshot per user locale and recipient-authorized lifecycle updates are audited.

### Acceptance Criteria

1. **Given** user locale is bn-BD and template key LeaveApproved, **When** notification is created, **Then** NotificationMessages row stores template key, bn-BD locale/version, Bangla title/body snapshot and Unread status.
   - **Test**: `Notification_WhenCreated_SnapshotsRecipientLocaleAndUnreadStatus`
   - **QA Checkpoint**: `QA-041-01`
2. **Given** notification belongs to another user, **When** user attempts read, **Then** API returns 404 and no data leaked.
   - **Test**: `Notification_WhenOtherUserReads_ReturnsNotFound`
   - **QA Checkpoint**: `QA-041-02`
3. **Given** owned unread notification is marked read then archived, **When** recipient updates, **Then** status transitions Unread to Read to Archived with audit.
   - **Test**: `Notification_WhenOwnerUpdatesStatus_TransitionsAndAudits`
   - **QA Checkpoint**: `QA-041-03`

---

## US-042: Register modules through the manifest contract without core edits

- **Unit**: U-11
- **Epic**: EP-16
- **Trace**: BR-22, BR-23, F-22, FR-MOD-01..02, D-22, D-26
- **Story**: As a Module developer, I want to register a new module manifest with permissions, navigation, bn-BD/en resources, config, jobs and localization, so that module is discovered and enabled per entitlement with contract tests proving isolation and upgrade compatibility.

### Acceptance Criteria

1. **Given** module manifest declares required fields and bn-BD/en resources, **When** registry loads at startup, **Then** module registered, modules endpoint lists manifest and duplicate ID returns conflict.
   - **Test**: `ModuleRegistry_WhenManifestValid_RegistersWithLocalizationAndPermissions`
   - **QA Checkpoint**: `QA-042-01`
2. **Given** module is not entitled for tenant, **When** tenant calls module feature, **Then** module features are denied by entitlement and authorization.
   - **Test**: `ModuleRegistry_WhenNotEntitled_DeniesFeature`
   - **QA Checkpoint**: `QA-042-02`
3. **Given** module manifest is missing required bn-BD or en resource metadata, **When** registry validates, **Then** startup/contract test fails with missing locale metadata error.
   - **Test**: `ModuleRegistry_WhenLocalizationIncomplete_FailsContractValidation`
   - **QA Checkpoint**: `QA-042-03`

---

## US-043: Import users or organization units from CSV/XLSX with dry run and error report

- **Unit**: U-12
- **Epic**: EP-16
- **Trace**: BR-21, F-21, F-23, FR-IMP-01, FR-IMP-03..04, AMD-02
- **Story**: As a Tenant administrator, I want to download localized template, upload CSV/XLSX, run dry run and review validation error report, so that import validates rows, supports UTF-8 Bangla, dry run writes nothing and errors are downloadable localized CSV/XLSX.

### Acceptance Criteria

1. **Given** valid CSV with English and Bangla names is uploaded with dryRun=true, **When** dry run executes, **Then** preview shows valid/error counts, no rows committed and import audited.
   - **Test**: `BulkImport_WhenDryRun_ValidatesAndCommitsNothing`
   - **QA Checkpoint**: `QA-043-01`
2. **Given** row has invalid email and missing required field, **When** dry run/import runs, **Then** error report lists row, column, field, stable error code and localized message downloadable as CSV/XLSX.
   - **Test**: `BulkImport_WhenRowsInvalid_ProducesLocalizedErrorReport`
   - **QA Checkpoint**: `QA-043-02`
3. **Given** file with Bangla UTF-8 text is uploaded, **When** dry run parses file, **Then** Bangla values preserved without corruption and template headers are localized.
   - **Test**: `BulkImport_WhenBanglaUtf8_ValidatesWithoutCorruption`
   - **QA Checkpoint**: `QA-043-03`

---

## US-044: Execute partial-success or all-or-nothing imports, background jobs and secure exports

- **Unit**: U-12
- **Epic**: EP-16
- **Trace**: BR-21, F-21, F-23, FR-IMP-01..03, FR-DOC-02, NFR-ENG-03
- **Story**: As a Tenant administrator, I want to submit imports in both modes, exceed background threshold, retry with same idempotency key and download export, so that modes behave atomically/partially as chosen, large imports run in background, idempotency prevents duplicates and export downloads expire.

### Acceptance Criteria

1. **Given** import has mode PartialSuccess with two valid and one invalid row, **When** import commits, **Then** two valid rows created and failed row recorded in error report with status PartiallyCompleted.
   - **Test**: `BulkImport_WhenPartialSuccess_CommitsValidRowsAndReportsFailures`
   - **QA Checkpoint**: `QA-044-01`
2. **Given** import has mode AllOrNothing with one invalid row, **When** import executes, **Then** no rows committed and batch status Failed/Rejected with error report.
   - **Test**: `BulkImport_WhenAllOrNothingAndAnyInvalid_CommitsNothing`
   - **QA Checkpoint**: `QA-044-02`
3. **Given** export requested and download token used after expiry or by unauthorized tenant, **When** download attempted, **Then** valid before expiry succeeds, expiry/cross-tenant returns 404/403 and all actions audited.
   - **Test**: `ExportDownload_WhenExpiredOrUnauthorized_ReturnsNotFoundOrForbidden`
   - **QA Checkpoint**: `QA-044-03`

---

## US-045: Deliver platform and tenant admin console journeys in Bangla and English

- **Unit**: U-13
- **Epic**: EP-16
- **Trace**: BR-17, BR-18, F-02, F-17, FR-UI-01..03, NFR-LOC-01
- **Story**: As a Tenant administrator, I want to use console to manage users, organization, roles, config, email queue, localization and legal rules and switch language, so that key admin flows work in both languages with server authorization, route guards and localized errors.

### Acceptance Criteria

1. **Given** tenant admin signs in and selects tenant, **When** I open tenant admin dashboard, **Then** dashboard shows tenant-scoped summary and navigation; platform admin links absent and tenant APIs enforce boundary.
   - **Test**: `Ui_WhenTenantAdminSignsIn_ShowsTenantScopedNavigation`
   - **QA Checkpoint**: `QA-045-01`
2. **Given** user switches language from English to Bangla, **When** I reload key pages, **Then** labels, errors and date formatting update to bn-BD and preference persists.
   - **Test**: `Ui_WhenLanguageSwitched_PersistsAndLocalizesKeyFlows`
   - **QA Checkpoint**: `QA-045-02`
3. **Given** tenant admin opens platform tenant registry route directly, **When** route guard and API call execute, **Then** UI redirects to authorized page and API returns 403.
   - **Test**: `Ui_WhenTenantAdminNavigatesPlatformRoute_BlockedAndForbidden`
   - **QA Checkpoint**: `QA-045-03`

---

## US-046: Independently verify every BMAD batch with agy and maintain the issue log

- **Unit**: U-10b
- **Epic**: EP-16
- **Trace**: BR-24, F-24, FR-GOV-01..02, AMD-05, D-31
- **Story**: As a Delivery lead, I want to run agy print-mode verification after a BMAD batch, log findings and resolve/re-verify before gate approval, so that verification evidence, AGY-xxx issue log, owning-specialist fixes and standardized gate rule are present and auditable.

### Acceptance Criteria

1. **Given** a BMAD batch is generated, **When** verification runs, **Then** dated evidence file contains command, full prompt and raw agy output with AGY-xxx findings table and PASS/FAIL verdict.
   - **Test**: `Agy_WhenBatchGenerated_SavesCommandPromptOutputEvidence`
   - **QA Checkpoint**: `QA-046-01`
2. **Given** agy reports a valid Blocking finding, **When** gate review runs, **Then** gate approval is blocked until owning BMAD specialist fixes and re-verification evidence shows resolved.
   - **Test**: `Agy_WhenValidBlockingOpen_BlocksGateApproval`
   - **QA Checkpoint**: `QA-046-02`
3. **Given** agy reports a false positive, **When** triage runs, **Then** issue log records false positive with cited evidence and disposition.
   - **Test**: `Agy_WhenFalsePositive_CitesEvidenceInIssueLog`
   - **QA Checkpoint**: `QA-046-03`

---

## US-047: Operate the platform: migrations, seed, health, readiness, metrics and one-command start

- **Unit**: U-10b
- **Epic**: EP-16
- **Trace**: BR-25, F-25, FR-OPS-01..04, NFR-OPS-01, NFR-RES-01, D-14
- **Story**: As an Operations owner, I want to apply migrations and seed on SQL Server 2022, start stack with Docker Compose/Makefile and call health/metrics, so that clean database migrates/seeds, all suites and lint pass, health/readiness reflect services and release evidence is complete.

### Acceptance Criteria

1. **Given** SQL Server 2022 database is empty, **When** migrations and seed run, **Then** schema created, Bangladesh defaults, permissions, bn-BD/en resources, templates and Draft legal rule packs seeded.
   - **Test**: `Ops_WhenCleanDatabaseMigratedAndSeeded_AppliesSchemaAndBangladeshDefaults`
   - **QA Checkpoint**: `QA-047-01`
2. **Given** API, SQL Server and background dispatcher run, **When** I call /health, /health/ready and /metrics, **Then** health/readiness report DB and dispatcher state and metrics expose queue/cache/auth counters without secrets.
   - **Test**: `Ops_WhenRunning_HealthReadinessAndMetricsReportServiceState`
   - **QA Checkpoint**: `QA-047-02`
3. **Given** solution is built and suites run, **When** dotnet build/test and npm lint/test run, **Then** zero compiler warnings/lint findings, coverage floors met and all test suites pass.
   - **Test**: `Ops_WhenBuildAndTestRun_MeetsQualityFloors`
   - **QA Checkpoint**: `QA-047-03`

---

## US-048: Govern platform support access with explicit time-limited audited grants

- **Unit**: U-07
- **Epic**: EP-10
- **Trace**: BR-17, BR-01, F-02, F-17, FR-SUP-01..03, D-16
- **Story**: As a Platform support engineer, I want to request, approve, use, review and revoke a tenant-scoped support access grant, so that support access is explicit, purpose-specific, time-limited, least-privileged, audited and revocable without breaching tenant isolation.

### Acceptance Criteria

1. **Given** support engineer requests access to tenant A with business reason and scope users.read until 2026-12-15T22:00Z, **When** tenant owner approves the SupportAccessGrant, **Then** grant status Active with approver, purpose, scope, expiry and grant-ID audit tagging.
   - **Test**: `SupportAccess_WhenApproved_CreatesTimeLimitedScopedGrantWithAudit`
   - **QA Checkpoint**: `QA-048-01`
2. **Given** an Active support grant has expired or been revoked, **When** engineer calls tenant A API with the grant reference, **Then** API returns 403 SUPPORT_GRANT_EXPIRED_OR_REVOKED and audit records denial.
   - **Test**: `SupportAccess_WhenExpiredOrRevoked_ReturnsForbidden`
   - **QA Checkpoint**: `QA-048-02`
3. **Given** tenant A has support grant history, **When** tenant administrator reviews support-access history, **Then** grants, reasons, scope, actions, approval, expiry/revocation are visible only to authorized tenant administrators.
   - **Test**: `SupportAccess_WhenTenantReviewsHistory_ShowsAuditedGrantTimeline`
   - **QA Checkpoint**: `QA-048-03`

---

## US-049: Enforce architecture and engineering guardrails for SOLID, layers, no-SMTP and cache confinement

- **Unit**: U-10b
- **Epic**: EP-16
- **Trace**: BR-22, F-22, F-25, FR-COM-01, FR-CCH-01, FR-LOC-04, NFR-ENG-01..02, D-21, D-23
- **Story**: As a Delivery lead, I want to run architecture and unit-test guardrail suites in CI, so that dependency direction, repository/UoW, module isolation, no direct SMTP outside adapter, direct IMemoryCache confinement and no hardcoded user-visible strings are enforced.

### Acceptance Criteria

1. **Given** architecture test scans solution references, **When** it checks Domain/Application do not reference Infrastructure and API does not use DbContext, **Then** architecture suite fails on any dependency or DbContext leakage violation; repository-per-aggregate/no generic IRepository leaking IQueryable and cross-module isolation violations are also detected and fail the build.
   - **Test**: `Architecture_WhenDependencyViolationDetected_FailsBuild`
   - **QA Checkpoint**: `QA-049-01`
2. **Given** architecture test scans email provider libraries, **When** it searches for SmtpClient/MailKit/provider SDK usage outside the infrastructure email adapter, **Then** suite fails when a forbidden reference appears outside the adapter and passes when confined.
   - **Test**: `Architecture_WhenSmtpReferenceOutsideAdapter_Detected`
   - **QA Checkpoint**: `QA-049-02`
3. **Given** architecture test scans IMemoryCache and user-visible strings, **When** it checks direct IMemoryCache usage and hardcoded UI/API strings, **Then** suite fails on direct cache usage outside caching implementation or missing localization key usage.
   - **Test**: `Architecture_WhenDirectCacheOrHardcodedStringUsed_Detected`
   - **QA Checkpoint**: `QA-049-03`
4. **Given** unit test suite runs, **When** tests use fakes and time abstraction only, **Then** no database, network, file system, SMTP or real clock is touched by unit tests and a pure test audit check confirms clean isolation.
   - **Test**: `UnitTests_WhenExecuted_TouchNoExternalDependency`
   - **QA Checkpoint**: `QA-049-04`

---

## US-050: Expire cache entries by TTL and honor per-feature toggles and multi-instance coherence

- **Unit**: U-14
- **Epic**: EP-15
- **Trace**: BR-20, F-20, FR-CCH-03, FR-CCH-05, FR-CCH-07, NFR-CCH-01, AMD-04
- **Story**: As a Platform support engineer, I want to set per-feature cache TTL/toggles, wait past TTL and simulate multi-instance version checks, so that entries expire explicitly, per-feature configuration is honored and multi-instance coherence prevents stale authorization/config data.

### Acceptance Criteria

1. **Given** Localization feature TTL is 3600 seconds and a test clock advances 3601 seconds, **When** I read a cached localization value, **Then** entry expires and next read loads fresh value from repository with attributable TTL expiry metric.
   - **Test**: `Cache_WhenTtlElapsed_ReloadsFromRepository`
   - **QA Checkpoint**: `QA-050-01`
2. **Given** Platform:Cache:Features:Permissions:Enabled=false while Localization remains true, **When** I read permissions and localization, **Then** permissions bypass cache and localization still serves from cache.
   - **Test**: `Cache_WhenFeatureDisabled_BypassesOnlyThatFeature`
   - **QA Checkpoint**: `QA-050-02`
3. **Given** two simulated app instances hold version 1 of a tenant config key and outbox invalidation/version bump to 2 occurs, **When** instance B checks version stamp before serving, **Then** instance B detects version change, invalidates/reloads and never serves stale config beyond documented staleness bound.
   - **Test**: `Cache_WhenMultiInstanceVersionBumps_DetectsAndRefreshes`
   - **QA Checkpoint**: `QA-050-03`

---

## US-051: Isolate tenant provider credentials, enforce sending limits, dispatch idempotency and queue alerts

- **Unit**: U-06
- **Epic**: EP-08
- **Trace**: BR-09, F-08, F-09, FR-COM-06, FR-COM-08..09, NFR-COM-01, AMD-03
- **Story**: As a Platform support engineer, I want to dispatch messages for two tenants with different provider configs and limits and simulate stalled queue, so that each message uses only its own tenant provider/secret, limits and idempotency are respected and stalled/backlog/dead-letter states alert.

### Acceptance Criteria

1. **Given** tenant A and tenant B each have a distinct EmailProviderConfiguration with secret references and different sending limits, **When** dispatcher processes due rows for both tenants, **Then** tenant A message resolves only tenant A provider/secret and tenant B resolves only tenant B provider/secret.
   - **Test**: `EmailQueue_WhenDispatchingTwoTenants_IsolatesProviderCredentials`
   - **QA Checkpoint**: `QA-051-01`
2. **Given** tenant A reaches per-tenant sending limit for the cycle, **When** dispatcher runs next batch for tenant B and tenant A, **Then** tenant A remaining messages stay Queued honoring limit while tenant B continues unaffected.
   - **Test**: `EmailQueue_WhenTenantLimitReached_DefersWithoutStarvation`
   - **QA Checkpoint**: `QA-051-02`
3. **Given** dispatcher idempotency key already recorded Sent for a row reprocessed after crash or heartbeat is stale beyond threshold, **When** dispatcher checks idempotency and queue metrics, **Then** no second send occurs; stalled heartbeat/backlog/dead-letter alert flags and metrics are set.
   - **Test**: `EmailQueue_WhenReprocessedOrStalled_EnforcesIdempotencyAndAlerts`
   - **QA Checkpoint**: `QA-051-03`

---

## US-052: Validate pluralization, Bangla numerals, branch calendars, statutory registers/forms, data residency and labour-law UAT

- **Unit**: U-10a
- **Epic**: EP-14
- **Trace**: BR-18, BR-19, F-17, F-18, F-19, FR-LOC-05..06, FR-LGL-01, FR-LGL-07, FR-LGL-09..10, FR-DAT-03, NFR-LOC-01, NFR-LGL-01, AMD-01, AMD-02
- **Story**: As a Compliance / Legal Reviewer, I want to validate template pluralization, optional Bangla numerals, branch operational calendars, statutory registers/forms, data-residency flag and execute a Bangladesh labour-law UAT scenario, so that Bangla/English templates, branch operational calendars, statutory registers/forms, data residency and labour-law UAT are verified and compliant.

### Acceptance Criteria

1. **Given** template contains plural placeholder count and locale bn-BD or en, **When** renderer validates placeholders/plural forms for both locales and rejects malformed template, **Then** valid plural renders localized correct form and malformed plural returns 422 TEMPLATE_PLACEHOLDER_INVALID.
   - **Test**: `Localization_WhenPluralTemplateRendered_ValidatesAndLocalizes`
   - **QA Checkpoint**: `QA-052-01`
2. **Given** Bangla numeral display option is enabled, **When** I format amount 125000 and date in bn-BD, **Then** display uses Bangla numerals per option while stored values stay numeric UTC unchanged.
   - **Test**: `Localization_WhenBanglaNumeralsEnabled_FormatsDisplayOnly`
   - **QA Checkpoint**: `QA-052-02`
3. **Given** tenant branch has operational calendar different from legal jurisdiction BD, **When** I resolve legal jurisdiction and branch calendar and render statutory register/form in bn-BD/en, **Then** legal jurisdiction remains BD while branch operational calendar resolves separately; statutory register/form templates render both languages; data-residency preference is recorded.
   - **Test**: `LegalRule_WhenBranchCalendarAndStatutoryRegisterRequested_PreservesLegalJurisdictionAndRendersBnEn`
   - **QA Checkpoint**: `QA-052-03`
4. **Given** Bangladesh labour-law UAT scenario executes effective date, minimum refusal and queued statutory notification, **When** UAT test run completes, **Then** UAT evidence records scenario with qualified legal review sign-off checklist and not-legal-advice disclaimer.
   - **Test**: `Uat_WhenBangladeshLabourLawScenarioRun_RecordsEvidenceAndSignoffChecklist`
   - **QA Checkpoint**: `QA-052-04`

---

## US-053: Enforce security headers, CORS allowlist, log retention/redaction and performance baselines

- **Unit**: U-10b
- **Epic**: EP-16
- **Trace**: BR-25, F-25, NFR-SEC-05, NFR-OBS-01, NFR-PERF-01..02, D-14
- **Story**: As a Security / Operations Owner, I want to call API over HTTPS/HTTP with cross-origin request, inspect logs/alerts and run baseline performance suite, so that required security headers/CORS allowlist, 90-day log retention/redaction alerts and measurable latency/concurrency baseline are verified.

### Acceptance Criteria

1. **Given** API responds to a request, **When** I inspect HTTP response headers and CORS preflight for disallowed origin, **Then** CSP, HSTS max-age >= 31536000 on HTTPS, nosniff, X-Frame-Options DENY and Referrer-Policy present; disallowed CORS origin rejected and no wildcard on authenticated routes.
   - **Test**: `Security_WhenResponseAndCorsChecked_EnforcesHeadersAndAllowlist`
   - **QA Checkpoint**: `QA-053-01`
2. **Given** sensitive data and security events are written to logs, **When** log pipeline processes and retention policy runs, **Then** logs redact secrets/PII, retain >=90 days per policy and security event alerts fire on lockout/denial/stalled queue.
   - **Test**: `Observability_WhenLogsAndAlertsProcessed_RedactsAndRetentionMeets90Days`
   - **QA Checkpoint**: `QA-053-02`
3. **Given** baseline performance suite runs representative auth/read/write/report scenarios, **When** load test executes at target concurrency, **Then** 95% interactive requests <=2s, p95 interactive <=500ms, reports <=10s or backgrounded, baseline supports 2000 concurrent users design target.
   - **Test**: `Performance_WhenBaselineSuiteRuns_MeetsLatencyAndConcurrencyTargets`
   - **QA Checkpoint**: `QA-053-03`

---

## US-054: Expose plan usage metadata, employee-ID invitations, API rate limiting and bulk user import

- **Unit**: U-10b
- **Epic**: EP-16
- **Trace**: BR-02, BR-03, BR-15, BR-21, F-01, F-03, F-15, F-21, FR-TEN-08, FR-IDN-09, FR-API-04, FR-USR-05, FR-IMP-04
- **Story**: As a Tenant administrator, I want to view plan usage/limits, invite via employee ID without corporate email, hit API rate limit and bulk import users, so that plan metadata and employee-ID invitations work securely, rate limit returns 429 and bulk user import uses the shared framework with tenant/permission isolation.

### Acceptance Criteria

1. **Given** tenant plan has maxUsers=100 and current usage 12, **When** I query tenant usage/limits, **Then** response returns plan code, entitlement/limits metadata and current usage without payment integration side effects.
   - **Test**: `TenantPlan_WhenUsageQueried_ReturnsEntitlementsAndLimits`
   - **QA Checkpoint**: `QA-054-01`
2. **Given** employee has employee ID EMP-100 and no corporate email, **When** HR admin invites via employee ID, **Then** invitation stored with employee-ID metadata and queued email/SMS extension contract; unverified phone is never sufficient proof for recovery.
   - **Test**: `Invitation_WhenEmployeeIdOnly_SupportsNonEmailInvitationWithoutUnsafeRecovery`
   - **QA Checkpoint**: `QA-054-02`
3. **Given** API client exceeds configured rate limit for tenant, **When** I call exhaust limit then next request, **Then** request returns 429 RATE_LIMIT_EXCEEDED with Retry-After metadata and no resource mutation.
   - **Test**: `Api_WhenRateLimitExceeded_Returns429WithRetryAfter`
   - **QA Checkpoint**: `QA-054-03`
4. **Given** tenant admin bulk imports users CSV in tenant A, **When** import validates permissions/tenant rows and reports results, **Then** valid users imported into tenant A only, tenant B rows rejected/not found, audit recorded.
   - **Test**: `BulkImport_WhenUsersImported_EnforcesTenantPermissionAndAudit`
   - **QA Checkpoint**: `QA-054-04`

---

BMAD agent: Sofia (stories, epics, QA, trace); BMAD agent: Sally (personas)
