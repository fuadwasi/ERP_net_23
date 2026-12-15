# Module Contract and Extension Framework

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**Author**: Winston (Architect)
**Requirements**: BR-22, BR-23, F-22, FR-MOD-01..02, D-22, D-26, AMD-01, AMD-02

## 1. Purpose

The Core Platform is a modular monolith whose future ERP modules (HR, CRM, Finance, Sales, Inventory, Procurement, Fleet) plug in through a **Module Manifest and Extension Contract**. A module registers permissions, navigation, configuration definitions, versioned localization resources, legal-policy metadata, jobs, events, migrations and entitlement hooks without editing core entities, core switch statements or another module's internals.

## 2. Manifest Fields

| Field | Required | Description |
|---|---|---|
| `moduleId` | Yes | Unique stable code (for example `core.organization`, `hr.employees`); lowercase namespace recommended |
| `displayName` | Yes | Product display name; localized names via localization resources |
| `version` | Yes | SemVer of module manifest/business version |
| `coreCompatibilityRange` | Yes | SemVer range supported (for example `>=1.0.0 <2.0.0`) checked at registration/upgrade |
| `permissions` | Yes (may be empty for infrastructure-only) | Module/resource/action permission definitions with stable code `module.resource.action` and localization key for description |
| `navigation` | Optional | Navigation entries localized by resource keys with required permission and order |
| `configurationDefinitions` | Optional | Keys, types, default values, allowed scopes, validation patterns, mandatory minimum flags, sensitivity |
| `localization` | Yes | Versioned resource metadata declaring module keys in required baseline locales `bn-BD` and `en` plus template keys; missing either baseline locale fails registration/contract test |
| `legalPolicy` | Optional | Legal-policy extension metadata (jurisdiction BD, rule keys/parameters schema, statutory template keys, effective-dating/approval behavior, legal review required flag) |
| `jobs` | Optional | Background/recurring job definitions with tenant-aware execution, timezone, schedule, retry/dead-letter and idempotency metadata |
| `events` | Optional | Published/subscribed integration events with versioned payload contracts (cross-module integration only) |
| `migrations` | Optional | Ordered module migration descriptors (`id`, `version`, `dependsOn`) applied after core migrations with compatibility checks |
| `entitlementHooks` | Yes (may declare feature key) | Feature/module entitlement feature key and default enabled state; access requires entitlement and authorization |
| `dataOwnership` | Yes | Tables/aggregates owned by module and stable IDs/contracts exposed; no direct access to another module's data |

## 3. Registration and Extension Lifecycle

1. `IModuleRegistry.Register(manifest)` validates required fields, unique `moduleId`, non-empty `bn-BD`/`en` localization metadata, permission code uniqueness, configuration key uniqueness, compatibility with current core version and no duplicate feature keys; failure prevents startup/contract test fails with details.
2. Built-in modules register deterministically at startup; external/future modules call registry during module composition/plugin discovery. No core switch edits; module contracts are resolved through DI.
3. Tenant enablement is stored in `TenantModuleEnablements` and gated by `FeatureEntitlements` for the module feature key; disabling preserves data. Enabling validates compatibility and applies/validates module migrations.
4. Module upgrade validates new manifest compatibility range, ordered migrations/idempotency, contract tests and preserves existing tenant data/audit; migration failures roll back per transaction and record audit.
5. Module contracts are versioned and additive where possible; breaking payload changes require new event/contract version and compatibility range bump.

## 4. Module Service Interfaces and Ownership Examples

- **Core.Organization** owns OrganizationUnits, Positions, Assignments, Reporting and exposes `IOrganizationQuery` contracts.
- **Core.Identity** owns Users, Sessions, Memberships, Invitations and exposes authentication/membership contracts.
- **Core.Authorization** owns Roles, Permissions, RoleAssignments, ApprovalLimits, Delegations and exposes `IAuthorizationService`.
- **Core.Communication** owns email provider metadata, queue/templates/messages and exposes `ICommunicationService` (enqueue only) and admin queue contracts.
- **Core.Legal** owns Bangladesh rule sets/versions, statutory calendars/holidays/templates/signoffs and exposes `ILegalRuleProvider`/`IStatutoryCalendarProvider`/`IStatutoryTemplateProvider`.
- **Core.Bulk** owns import/export framework and exposes `IBulkImportFramework` registration for modules (template, mapper, validators, permissions, export projection).
- **Core.Caching/Audit/Documents/Numbering/Jobs/Api** expose `ICacheService`, `IAuditService`, `IDocumentStorage`/document service, `INumberSequenceService`, `IScheduledJobService` and API client/webhook contracts.

## 5. Contract Enforcement and Tests

- Architecture tests verify non-core modules only depend on core contract assemblies, do not reference another module's internal types/DbContext, and every registered manifest declares required fields + `bn-BD`/`en` localization metadata.
- Contract tests instantiate test module registration, verify duplicate module ID returns conflict, invalid compatibility/missing baseline locale fails validation, and disabling/re-enabling preserves data.
- Legal-policy hook tests verify a module can declare legal rule parameters and statutory template keys without adding hardcoded labour-law constants to core.
- Module enablement tests verify feature flags/entitlements never bypass server authorization.

BMAD agent: Winston
