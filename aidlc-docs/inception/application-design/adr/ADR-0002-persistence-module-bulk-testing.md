# ADR-0002: Persistence, Module Contract, Bulk Data, Testing and Delivery Governance

**Status**: Accepted (D-18..D-26, D-20, D-31)
**Date**: 2026-12-15
**Decider**: Product Owner with Winston (Architect)

## Context
The platform must be a modular monolith that future modules extend without editing core internals, with repeatable bulk data handling and strict engineering quality levels. Assessment guidelines require planning before code, tests for every rule, clean linters, typed commits without AI co-author and no secrets in history.

## Decisions
- **D-18 document upload safety**: allowlisted MIME/extension, size limit, filename sanitization, tenant-scoped storage key, malware-scan hook, checksum, versioning, safe download disposition, retention/legal hold, audit.
- **D-19 number sequence gap policy**: concurrency-safe allocation (row lock/rowversion), scope tenant/branch/financial year/module/document type, explicit `AllowGaps`/`NoGaps` policy, sequence allocation audit and statutory gap hooks.
- **D-20 repository/release**: public repository until assessment results; typed commits (`feat`/`fix`/`refactor`/`docs`/`test`/`chore`); no AI tool co-author; no secrets/locks/caches; release tag `v1.0.0` only at final gate after `--no-ff` merge.
- **D-21 persistence**: repository interface per aggregate root + Unit of Work; EF Core implementations only in Infrastructure; no `DbContext` in API/Application/Domain; no generic `IRepository<T>` leaking `IQueryable`/EF types; business logic not in repositories/controllers; UoW owns use-case transaction boundaries.
- **D-22 module extension contract**: manifest declares module identity/version/compatibility, permissions, navigation, config definitions, versioned bn-BD/en localization metadata, legal-policy metadata, jobs, events, migrations, entitlement hooks and data ownership; registry validates and enables per tenant entitlement without core switch edits.
- **D-23 engineering enforcement**: SOLID dependency rules; architecture tests for dependency direction, DB context/repository/UoW, module isolation, no direct SMTP/provider usage outside email adapter, direct `IMemoryCache` confined to caching implementation, no hardcoded user-visible strings where feasible; mandatory pure unit tests per rule/edge case; coverage floors API/domain ≥80%, console ≥65%; zero warnings/lint; never disable linter rules.
- **D-24 bulk import/export**: shared CSV/XLSX framework; streaming validation; dry run; `AllOrNothing`/`PartialSuccess`; max 10,000 rows/10 MB; background job threshold >500 rows; localized error reports; module only supplies template/mapper/validators/permissions/projection.
- **D-25 bulk security**: idempotency key, tenant/permission/scope authorization, malware scan hook, expiring secure downloads, audit, retention, cancellation/retry, no secrets in exports.
- **D-26 future module enablement/upgrade**: tenant entitlement gates module; manifest/migrations compatibility check; ordered idempotent module migrations; contract tests; disable preserves data.
- **D-31 verification**: after each BMAD batch run `agy` print mode; evidence under `aidlc-docs/reviews/agy/`; log `AGY-xxx`; valid Blocking/Major fixed by owning specialist and re-verified; Minor fixed or PO-accepted with rationale; false positives cited; gate blocked with unresolved valid finding absent documented waiver; pre-release sweep required; `agy` does not author artifacts/replace BMAD review/gates/legal review.

## Consequences
Layer enforcement via csproj references and architecture tests; all modules use shared contracts; bulk framework is mandatory path; gates require clean issue log and verified evidence; typed commit history and public repo until release.

BMAD agent: Winston
