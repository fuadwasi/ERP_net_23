# Entity Relationship Diagram (ERD) and Table Contract

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - Application Design
**Author**: Winston (Architect)
**Database**: SQL Server 2022, EF Core migrations; Unicode `nvarchar`, UTC `datetime2`, `Guid` primary keys; row-level security on tenant tables.

## 1. ERD Diagram

```mermaid
erDiagram
    Plans ||--o{ TenantSubscriptions : assigned
    Tenants ||--o{ TenantDomains : has
    Tenants ||--o{ TenantSubscriptions : has
    Tenants ||--o{ TenantLegalDocumentRequirements : requires
    Tenants ||--o{ TenantMemberships : has
    Tenants ||--o{ Invitations : has
    Users ||--o{ TenantMemberships : holds
    Users ||--o{ UserSessions : owns
    Users ||--o{ PasswordRecoveryTokens : recovers
    Tenants ||--o{ Roles : defines
    Roles ||--o{ RolePermissions : grants
    Permissions ||--o{ RolePermissions : maps
    TenantMemberships ||--o{ RoleAssignments : receives
    TenantMemberships ||--o{ DataAccessPolicies : scoped_by
    RoleAssignments ||--o{ ApprovalLimits : limits
    TenantMemberships ||--o{ Delegations : delegates
    Tenants ||--o{ OrganizationUnits : contains
    OrganizationUnits ||--o{ Positions : has
    OrganizationUnits ||--o{ EmployeeOrganizationAssignments : assigns
    Tenants ||--o{ ReportingRelationships : records
    ConfigurationDefinitions ||--o{ ConfigurationValues : valued
    ConfigurationValues ||--o{ ConfigurationVersions : versions
    Tenants ||--o{ EmailProviderConfigurations : configures
    SecretReferences ||--o{ EmailProviderConfigurations : secures
    EmailProviderConfigurations ||--o{ EmailQueueMessages : sends
    EmailQueueMessages ||--o{ EmailDeliveryAttempts : attempts
    Tenants ||--o{ EmailSuppressions : suppresses
    Tenants ||--o{ NotificationTemplates : templates
    Tenants ||--o{ NotificationMessages : notifies
    LocalizationResources }o--|| ModuleRegistrations : owned_by
    Tenants ||--o{ AuditEvents : audits
    WorkflowDefinitions ||--o{ WorkflowInstances : instantiates
    WorkflowInstances ||--o{ WorkflowTransitions : transitions
    Tenants ||--o{ DocumentMetadata : documents
    Tenants ||--o{ NumberSequences : sequences
    NumberSequences ||--o{ SequenceAllocations : allocations
    ScheduledJobs ||--o{ JobExecutions : executes
    Tenants ||--o{ ApiClients : clients
    WebhookSubscriptions ||--o{ WebhookDeliveries : delivers
    Tenants ||--o{ FeatureEntitlements : entitles
    ModuleRegistrations ||--o{ TenantModuleEnablements : enabled
    Tenants ||--o{ ImportBatches : imports
    ImportBatches ||--o{ ImportRows : rows
    Tenants ||--o{ ExportRequests : exports
    BangladeshLegalRuleSets ||--o{ BangladeshLegalRuleVersions : versions
    StatutoryCalendars ||--o{ StatutoryHolidays : holidays
    StatutoryCalendars ||--o{ StatutoryTemplates : templates
    BangladeshLegalRuleVersions ||--o{ LegalReviewSignoffs : reviewed
    StatutoryCalendars ||--o{ LegalReviewSignoffs : reviewed
    Tenants ||--o{ SupportAccessGrants : grants
    Tenants ||--o{ RetentionPolicies : retention
    Tenants ||--o{ CacheVersionStamps : versions
    Tenants ||--o{ IdempotencyRecords : idempotency
```

**Text fallback**: The relational model is tenant-partitioned. Plans define subscriptions held by tenants; tenants own domains, legal-document requirements, subscriptions, memberships, invitations, roles, organization units, positions, assignments, reporting relationships, configuration values/versions, email provider configurations/queue messages/attempts/suppressions, notification templates/messages, audit events, workflow definitions/instances/transitions, document metadata, number sequences/allocations, scheduled jobs/executions, API clients, webhook subscriptions/deliveries, feature entitlements, module enablements, import batches/rows, export requests, support access grants, retention policies and cache version stamps. Users own sessions, password recovery tokens and memberships; memberships receive role assignments, data access policies, approval limits and delegations. Roles grant permissions through role-permissions. Secret references secure provider configurations. Legal rule sets own versions and legal review signoffs; statutory calendars own holidays and statutory templates.

## 2. Table Contract

Every table below is created by EF Core migration and checked for migration parity. Columns not repeated: `Id` (`uniqueidentifier` PK), `CreatedAtUtc`/`UpdatedAtUtc` as applicable (`datetime2`), and tenant tables include `TenantId` (`uniqueidentifier`, FK to Tenants, RLS predicate). Timestamps are UTC; `rowversion` is used on queue messages and sequences for concurrency. Platform-global tables have nullable `TenantId` for future tenant overrides; platform seeds use `NULL` and never contain tenant-private data.

| Table | Purpose / key columns | PK / FK / Unique / Index | RLS | Migration parity check |
|---|---|---|---|---|
| `Tenants` | Id, Code unique, Name, LegalName, Status, Country default BD, Currency default BDT, TimeZone default Asia/Dhaka, DefaultLanguage default bn-BD, SupportedLanguages default bn-BD,en, PlanCode, MaxUsers, ProvisioningHistoryJson | PK Id; UQ Code | No (platform-owned; only tenant own row readable via membership) | Columns/defaults/lifecycle status present |
| `Plans` | Code unique, Name, MaxUsers, FeaturesJson, IsActive, CreatedAtUtc | PK Id; UQ Code | No (platform catalog) | Plan/entitlements metadata |
| `TenantDomains` | TenantId, Domain unique | FK TenantId; UQ Domain; IX TenantId | Yes | RLS + unique domain |
| `TenantSubscriptions` | TenantId, PlanCode, MaxUsers, FeaturesJson, Status, EffectiveFromUtc | FK TenantId; IX TenantId | Yes | Plan/limits metadata |
| `TenantLegalDocumentRequirements` | TenantId, Category, DocumentName, IsRequired | FK TenantId; UQ TenantId+Category+DocumentName | Yes | Configurable checklist not universal |
| `Users` | Email, NormalizedEmail unique, EmployeeId nullable, DisplayName, PasswordHash, PreferredLanguage, Status, MfaEnabled, MfaSecretProtected, MfaRecoveryCodesJson, AccessFailedCount, LockoutEndUtc, SecurityStamp, IsPlatformAdmin | PK Id; UQ NormalizedEmail; IX EmployeeId | No (central identity; tenant access via membership) | PBKDF2 hash, security stamp, MFA/lockout columns |
| `PasswordRecoveryTokens` | UserId, TokenHash unique, ExpiresAtUtc, ConsumedAtUtc nullable, Purpose, RequestedByIp | FK UserId; UQ TokenHash; IX UserId+ExpiresAtUtc | No (central identity, service-scoped) | Hashed single-use recovery token/expiry |
| `UserSessions` | UserId, TenantId nullable, RefreshTokenHash unique, ExpiresAtUtc, RevokedAtUtc, ReplacedBySessionId | FK UserId; UQ RefreshTokenHash; IX UserId | No (scoped in service; tenant filter when tenant set) | Hashed refresh token + expiry/revocation |
| `TenantMemberships` | TenantId, UserId, Status, EmployeeReference nullable, InvitedByUserId, InvitedAtUtc, JoinedAtUtc | FK TenantId, UserId; UQ TenantId+UserId; IX UserId; IX TenantId+EmployeeReference | Yes | Membership separate from identity; employee-ID lookup index |
| `Invitations` | TenantId, Email, EmployeeId nullable, RoleId, DataScope, OrgUnitId nullable, TokenHash unique, ExpiresAtUtc, Status, InvitedByUserId, AcceptedAtUtc | FK TenantId, RoleId; UQ TokenHash; IX TenantId+Email | Yes | Hashed single-use token/expiry |
| `Roles` | TenantId nullable, Code, Name, IsSystem, Version | UQ TenantId+Code; IX TenantId | Yes (tenant-overridable catalog; platform NULL rows read-only) | Role version for cache invalidation; TenantId in unique key |
| `Permissions` | Code unique, Module, Resource, Action, DescriptionKey | PK Id; UQ Code; IX Module | No (catalog global) | Seeded permission catalog |
| `RolePermissions` | RoleId, PermissionId | PK RoleId+PermissionId; FK RoleId, PermissionId | Via role | Role permission grants |
| `RoleAssignments` | TenantId, MembershipId, RoleId, DataScope, OrgUnitId nullable | FK TenantId, MembershipId, RoleId, OrgUnitId; IX TenantId+MembershipId | Yes | Nine scopes + org unit scope |
| `DataAccessPolicies` | TenantId, RoleId nullable, MembershipId nullable, ResourceType, DataScope, ConditionsJson, IsActive | FK TenantId, RoleId, MembershipId; IX TenantId+ResourceType | Yes | ABAC/contextual policy and record scope definitions |
| `ApprovalLimits` | TenantId, RoleId nullable, PositionId nullable, UserId nullable, Currency, MaxAmount, IsActive | FK TenantId; IX TenantId+RoleId | Yes | Amount-based approval authority |
| `Delegations` | TenantId, DelegatorMembershipId, DelegateMembershipId, ScopeJson, StartsAtUtc, EndsAtUtc, IsActive | FK TenantId; IX TenantId+DelegateMembershipId | Yes | Effective-dated delegation |
| `OrganizationUnits` | TenantId, Type (BusinessUnit/Branch/Department/Team), Code, Name, ParentId nullable, IsActive | FK TenantId, ParentId; UQ TenantId+Code; IX TenantId+ParentId | Yes | Hierarchy + effective lookup |
| `Positions` | TenantId, Code, Title, Grade, OrganizationUnitId nullable, IsActive | FK TenantId, OrganizationUnitId; UQ TenantId+Code | Yes | Position catalog |
| `EmployeeOrganizationAssignments` | TenantId, EmployeeReference, EmployeeName, OrganizationUnitId, PositionId nullable, EffectiveFrom date, EffectiveTo date nullable, Reason, ApprovedByUserId | FK TenantId, OrganizationUnitId, PositionId; IX TenantId+EmployeeReference+EffectiveFrom | Yes | Effective-dated history without overwrite |
| `ReportingRelationships` | TenantId, EmployeeReference, ManagerEmployeeReference, RelationshipType, EffectiveFrom, EffectiveTo nullable, IsActing, IsDelegated | FK TenantId; IX TenantId+EmployeeReference+EffectiveFrom | Yes | Matrix/primary effective dating |
| `ConfigurationDefinitions` | Key unique, DisplayNameKey, DescriptionKey, DataType, DefaultValue, AllowedScopesCsv, IsOverridable, IsMandatoryMinimum, ValidationPattern, Sensitivity | UQ Key | No (global definition metadata) | Definitions + mandatory flag |
| `ConfigurationValues` | TenantId nullable, Key, Scope, ScopeReference, Value, EffectiveFromUtc, EffectiveToUtc nullable, Version | FK TenantId; IX TenantId+Key+Scope+EffectiveFromUtc | Yes (tenant rows) | Effective date resolution + history |
| `ConfigurationVersions` | TenantId nullable, Key, Scope, ScopeReference, Version, PreviousValue, NewValue, EffectiveFromUtc, ChangedByUserId, ChangedAtUtc, ApprovalMetadata | IX TenantId+Key+Version | Yes (tenant rows) | Full change history/audit |
| `SecretReferences` | TenantId, Name, ProviderKey, MaskedHint, Version, LastRotatedAtUtc, IsRevoked | FK TenantId; UQ TenantId+Name+Version | Yes | No secret material column |
| `EmailProviderConfigurations` | TenantId, Host, Port, UseTls, Username, FromAddress, FromName, ReplyTo, SecretReferenceId, MaxPerCycle, IsActive, IsDefault | FK TenantId, SecretReferenceId; IX TenantId+IsActive | Yes | Provider metadata only + secret ref |
| `EmailQueueMessages` | TenantId, ToAddress/ToDisplayName, Cc, Bcc, FromAddress/FromName, ReplyTo, Subject, HtmlBody, TextBody, TemplateKey, Locale, TemplateVersion, TemplateDataProtected, ProviderConfigurationId, Status, Priority, ScheduledForUtc, AvailableAtUtc, AttemptCount, MaxAttempts, NextAttemptAtUtc, LockOwner, LockLeaseExpiresAtUtc, LastErrorCode/Masked, ProviderMessageId, IdempotencyKey, CorrelationId, CreatedByUserId, CreatedAtUtc, UpdatedAtUtc, SentAtUtc, RowVersion | FK TenantId, ProviderConfigurationId, CreatedByUserId; IX QueuePoll (Status, AvailableAtUtc, Priority, ScheduledForUtc); UQ TenantId+IdempotencyKey where applicable | Yes | All queue columns/status/locks/backoff/idempotency including CreatedByUserId |
| `EmailDeliveryAttempts` | TenantId, EmailQueueMessageId, AttemptNumber, StartedAtUtc, FinishedAtUtc, Outcome, ProviderResponseCode, ProviderResponseMasked, DurationMs | FK EmailQueueMessageId; IX MessageId+AttemptNumber | Yes | Attempt history |
| `EmailSuppressions` | TenantId, EmailAddress, Reason, CreatedAtUtc | FK TenantId; UQ TenantId+EmailAddress | Yes | Bounce/suppression state |
| `NotificationTemplates` | TenantId nullable, Module, TemplateKey, Locale, Version, SubjectTemplate, HtmlTemplate, TextTemplate, Status, PlaceholdersJson, PublishedAtUtc | UQ TenantId+Module+TemplateKey+Locale+Version; IX TenantId | Yes (tenant-overridable catalog; platform NULL rows read-only) | Versioned bn-BD/en templates |
| `NotificationMessages` | TenantId, RecipientUserId, TemplateKey, Locale, TemplateVersion, Title, Body, LinkUrl, Status, ReadAtUtc, ArchivedAtUtc | FK TenantId; IX RecipientUserId+Status | Yes | In-app notification persistence |
| `LocalizationResources` | TenantId nullable, Module, ResourceKey, Locale, Version, Text, Status, UpdatedByUserId, PublishedAtUtc | UQ TenantId+Module+ResourceKey+Locale+Version; IX Module+Locale+Status | Yes (tenant-overridable catalog; platform NULL rows read-only) | bn-BD/en versioned resources |
| `AuditEvents` | TenantId nullable, SequenceNumber, ActorUserId nullable, ActorMembershipId nullable, SupportGrantId nullable, Action, ResourceType, ResourceId, Outcome, CorrelationId, IpAddress, DetailsJson, PreviousHash, EventHash, OccurredAtUtc | IX TenantId+SequenceNumber; IX TenantId+OccurredAtUtc; UQ TenantId+SequenceNumber | Yes for tenant events | Append-only hash chain |
| `WorkflowDefinitions` | TenantId nullable, Code, Version, Name, StepsJson, ConditionsJson, Status, CreatedAtUtc | UQ TenantId+Code+Version | Yes | Versioned definitions |
| `WorkflowInstances` | TenantId, DefinitionId, DefinitionVersion, EntityType, EntityId, Amount, Currency, CurrentStep, Status, SubmittedByUserId | FK TenantId, DefinitionId; IX TenantId+Status | Yes | Instance state/version |
| `WorkflowTransitions` | TenantId, WorkflowInstanceId, Step, Decision, ActorUserId, Comment, OccurredAtUtc | FK WorkflowInstanceId; IX InstanceId+OccurredAtUtc | Yes | Full transition audit |
| `DocumentMetadata` | TenantId, FileName, ContentType, SizeBytes, Sha256, Category, Version, PreviousVersionId nullable, StorageKey, UploadedByUserId, IsDeleted, LegalHold | FK TenantId; IX TenantId+Category; IX TenantId+Sha256 | Yes | Tenant-scoped document metadata/version/legal hold |
| `NumberSequences` | TenantId, Module, DocumentType, BranchReference, FinancialYear, Prefix, Pattern, Padding, NextValue, GapPolicy, ResetPolicy, StatutoryHookKey nullable, IsActive, RowVersion | UQ TenantId+Module+DocumentType+BranchReference+FinancialYear; IX TenantId | Yes | Concurrency + gap policy + statutory hook key |
| `SequenceAllocations` | TenantId, NumberSequenceId, AllocatedNumber, AllocatedAtUtc, Status, Reason | FK NumberSequenceId; IX SequenceId+Status | Yes | Allocation/gap audit |
| `ScheduledJobs` | TenantId nullable, Name, JobType, ScheduleCron, NextRunAtUtc, TimeZone, IsRecurring, IsEnabled, Status, IdempotencyKey | IX TenantId+NextRunAtUtc; IX Status | Yes for tenant jobs | Tenant-aware scheduling/cancel |
| `JobExecutions` | TenantId nullable, ScheduledJobId, Status, StartedAtUtc, FinishedAtUtc, AttemptNumber, ErrorMasked, CorrelationId | FK ScheduledJobId; IX ScheduledJobId+StartedAtUtc | Yes for tenant jobs | Retry/history/dead-letter |
| `ApiClients` | TenantId, ClientId unique, Name, SecretHash, ScopesCsv, IsActive, LastUsedAtUtc, RevokedAtUtc | FK TenantId; UQ ClientId; IX TenantId | Yes | Hashed client secret/scopes/rotation |
| `WebhookSubscriptions` | TenantId, EventTypesCsv, TargetUrl, SecretReferenceId, IsActive | FK TenantId, SecretReferenceId; IX TenantId | Yes | Webhook config/secret ref |
| `WebhookDeliveries` | TenantId, WebhookSubscriptionId, EventType, PayloadJson, Status, Attempts, NextAttemptAtUtc, LastStatusCode | FK WebhookSubscriptionId; IX TenantId+Status+NextAttemptAtUtc | Yes | Queued delivery/retry/history |
| `FeatureEntitlements` | TenantId, FeatureKey, IsEnabled, LimitValue, Source, ExpiresAtUtc | FK TenantId; UQ TenantId+FeatureKey | Yes | Plan/tenant entitlement |
| `ModuleRegistrations` | ModuleId unique, DisplayName, Version, CoreCompatibilityRange, ManifestJson, IsEnabledByDefault, RegisteredAtUtc | UQ ModuleId | No (platform registry) | Manifest+compatibility |
| `TenantModuleEnablements` | TenantId, ModuleId, IsEnabled, EnabledAtUtc | FK TenantId; UQ TenantId+ModuleId | Yes | Tenant module enablement |
| `ImportBatches` | TenantId, ImportType, FileName, Mode, IsDryRun, Status, TotalRows, ValidRows, ErrorRows, CommittedRows, IdempotencyKey, ErrorReportExportId nullable, CreatedByUserId, CompletedAtUtc | FK TenantId; UQ TenantId+IdempotencyKey; IX TenantId+Status | Yes | Dry run/modes/idempotency/background |
| `ImportRows` | TenantId, ImportBatchId, RowNumber, Status, RawDataJson, ErrorsJson | FK ImportBatchId; IX BatchId+RowNumber | Yes | Row/field error report |
| `ExportRequests` | TenantId, ExportType, Format, Status, FileName, StorageKey, DownloadTokenHash, ExpiresAtUtc, CreatedByUserId, CompletedAtUtc, ConsumedAtUtc | FK TenantId; IX TenantId+Status; IX DownloadTokenHash | Yes | Hashed expiring download token |
| `BangladeshLegalRuleSets` | TenantId nullable, Code, Jurisdiction, LegalSourceTitle, Name, Status, CreatedAtUtc | UQ TenantId+Code; IX Jurisdiction | Yes (tenant-overridable catalog; platform NULL rows read-only) | Rule-set metadata + legal source |
| `BangladeshLegalRuleVersions` | TenantId nullable, RuleSetId, Version, EffectiveFrom date, EffectiveTo date nullable, Status, LegalReviewReference, ApprovedByUserId nullable, ApprovedAtUtc nullable, ParametersJson, LabelsJson, CreatedByUserId, RetiredAtUtc nullable | FK RuleSetId; UQ TenantId+RuleSetId+Version; IX RuleSetId+EffectiveFrom+Status | Yes (tenant-overridable catalog; platform NULL rows read-only) | Versioned effective-dated approval |
| `StatutoryCalendars` | TenantId nullable, Jurisdiction, Version, EffectiveFrom, EffectiveTo nullable, Status, LegalReviewReference, ApprovedByUserId, ApprovedAtUtc | IX Jurisdiction+EffectiveFrom | Yes for tenant rows | Versioned calendar |
| `StatutoryHolidays` | StatutoryCalendarId, Date, NameBn, NameEn, Type, IsRestDay | FK StatutoryCalendarId; IX CalendarId+Date | Via calendar | Bangla/English holiday names |
| `StatutoryTemplates` | TenantId nullable, Jurisdiction, TemplateKey, Locale, Version, Title, BodyTemplate, Status, EffectiveFrom, EffectiveTo nullable, LegalReviewReference | UQ TenantId+TemplateKey+Locale+Version; IX Jurisdiction | Yes (tenant-overridable catalog; platform NULL rows read-only) | bn-BD/en statutory templates |
| `LegalReviewSignoffs` | TenantId nullable, RuleVersionId nullable, StatutoryCalendarId nullable, ReviewerName, ReviewerOrganization, SignoffReference, SignedAtUtc, Scope, Status | FK RuleVersionId (BangladeshLegalRuleVersions), FK StatutoryCalendarId (StatutoryCalendars); IX RuleVersionId; IX StatutoryCalendarId | Yes for tenant rows | Qualified legal review signoff with explicit FKs |
| `SupportAccessGrants` | TenantId, SupportEngineerUserId, RequestedByUserId, ApprovedByUserId nullable, Purpose, ScopePermissionsCsv, StartsAtUtc, ExpiresAtUtc, Status, RevokedAtUtc, RevocationReason | FK TenantId; IX TenantId+SupportEngineerUserId+Status | Yes | Explicit time-limited revocable grant |
| `RetentionPolicies` | TenantId nullable, DataCategory, RetentionDays, UpdatedByUserId | UQ TenantId+DataCategory | Yes for tenant rows | Retention/legal hold policy |
| `CacheVersionStamps` | TenantId nullable, Namespace, Version, UpdatedAtUtc | UQ TenantId+Namespace; IX TenantId | Yes for tenant rows | Cache invalidation versioning |
| `IdempotencyRecords` | TenantId nullable, Key, RequestHash, StatusCode, ResponseJson, ExpiresAtUtc | UQ TenantId+Key; IX ExpiresAtUtc | Yes for tenant rows | API idempotency replay/conflict |

## 3. Row-Level Security and Query Filter Plan

- **EF global query filter**: all `ITenantOwned` strict tenant entities filter by `TenantId == currentTenantId` unless platform admin; tenant-overridable catalog entities filter by `TenantId == null || TenantId == currentTenantId` (platform rows read-only); writes always set validated tenant ID; repository methods preserve tenant filter.
- **SQL Server RLS predicates**: migration creates schema-bound predicate functions and security policies with two behaviors:
  - **Strict tenant/platform-private** (`TenantDomains`, `TenantSubscriptions`, `TenantLegalDocumentRequirements`, `TenantMemberships`, `Invitations`, `RoleAssignments`, `DataAccessPolicies`, `ApprovalLimits`, `Delegations`, `OrganizationUnits`, `Positions`, `EmployeeOrganizationAssignments`, `ReportingRelationships`, `SecretReferences`, `EmailProviderConfigurations`, `EmailQueueMessages`, `EmailDeliveryAttempts`, `EmailSuppressions`, `NotificationMessages`, `AuditEvents`, `WorkflowInstances`, `WorkflowTransitions`, `DocumentMetadata`, `NumberSequences`, `SequenceAllocations`, `ScheduledJobs`, `JobExecutions`, `ApiClients`, `WebhookSubscriptions`, `WebhookDeliveries`, `FeatureEntitlements`, `TenantModuleEnablements`, `ImportBatches`, `ImportRows`, `ExportRequests`, `SupportAccessGrants`, `IdempotencyRecords`, tenant rows of `ConfigurationValues`/`ConfigurationVersions`): `(@TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS uniqueidentifier)) OR (CAST(SESSION_CONTEXT(N'IsPlatformAdmin') AS bit) = 1)`. Platform NULL rows in `AuditEvents`/`ScheduledJobs`/`JobExecutions`/`IdempotencyRecords` are visible only when `IsPlatformAdmin=1`, never to tenant sessions.
  - **Tenant-overridable catalog** (`Roles`, `NotificationTemplates`, `LocalizationResources`, `BangladeshLegalRuleSets`, `BangladeshLegalRuleVersions`, `StatutoryCalendars`, `StatutoryTemplates`, `RetentionPolicies`, `CacheVersionStamps`, `ConfigurationValues`/`ConfigurationVersions` platform defaults): `(@TenantId IS NULL) OR (@TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS uniqueidentifier)) OR (CAST(SESSION_CONTEXT(N'IsPlatformAdmin') AS bit) = 1)`; `WITH CHECK`/write predicate allows `TenantId IS NULL` only when `IsPlatformAdmin=1`, tenant sessions may write only their own `TenantId`.
- EF connection interceptor calls `sp_set_session_context` for `TenantId` and `IsPlatformAdmin` at connection open/transaction. Platform admin operations that cross tenants explicitly set `IsPlatformAdmin=1` and are audited.
- **Unique constraints on tenant-overridable catalogs** include `TenantId` (for example `UQ TenantId+Code`, `UQ TenantId+Module+TemplateKey+Locale+Version`); SQL Server treats NULL in unique indexes as a value, so one platform NULL row per key is enforced while tenant rows get separate overrides.
- **Startup/migrations**: run with platform context/`IsPlatformAdmin=1`; seed data includes platform permissions, roles, localization `bn-BD`/`en` resources, notification templates, configuration definitions (including canonical `Platform:Cache:*`, `Platform:Jurisdiction:*`, `Platform:Localization:*`, `Communication:EmailQueue:*`), built-in module registrations, plans/entitlements and Bangladesh legal rule packs in `Draft`/`PendingLegalReview` with not-legal-advice disclaimer (synthetic parameters; legal sign-off required before production).
- **No secrets**: no table has a plaintext password/SMTP password/token column; only hashes, protected storage (`TemplateDataProtected`, `MfaSecretProtected`) or `SecretReferences`.
- **Append-only audit**: application exposes insert/query/verify only; migration restricts no direct update path in repository. (Production DB roles may further deny UPDATE/DELETE on AuditEvents.)

## 4. Migration Parity Checklist

Every row in §2 must have a matching EF Core migration table and entity configuration; automated test/evidence compares migration-created tables/columns to this contract and verifies:
- [ ] Tenants, Plans, TenantDomains, TenantSubscriptions, TenantLegalDocumentRequirements
- [ ] Users, PasswordRecoveryTokens, UserSessions, TenantMemberships, Invitations
- [ ] Roles, Permissions, RolePermissions, RoleAssignments, DataAccessPolicies, ApprovalLimits, Delegations
- [ ] OrganizationUnits, Positions, EmployeeOrganizationAssignments, ReportingRelationships
- [ ] ConfigurationDefinitions, ConfigurationValues, ConfigurationVersions, SecretReferences
- [ ] EmailProviderConfigurations, EmailQueueMessages, EmailDeliveryAttempts, EmailSuppressions
- [ ] NotificationTemplates, NotificationMessages, LocalizationResources
- [ ] AuditEvents
- [ ] WorkflowDefinitions, WorkflowInstances, WorkflowTransitions
- [ ] DocumentMetadata, NumberSequences, SequenceAllocations, ScheduledJobs, JobExecutions
- [ ] ApiClients, WebhookSubscriptions, WebhookDeliveries, FeatureEntitlements
- [ ] ModuleRegistrations, TenantModuleEnablements, ImportBatches, ImportRows, ExportRequests
- [ ] BangladeshLegalRuleSets, BangladeshLegalRuleVersions, StatutoryCalendars, StatutoryHolidays, StatutoryTemplates, LegalReviewSignoffs
- [ ] SupportAccessGrants, RetentionPolicies, CacheVersionStamps, IdempotencyRecords
- [ ] RLS function/policy applied to tenant tables; queue polling/due index; legal effective-date index; unique constraints listed above
- [ ] Seed includes Bangladesh defaults, bn-BD/en localization, email templates, cache/jurisdiction config keys, permissions, modules and Draft/PendingLegalReview legal rule packs

BMAD agent: Winston
