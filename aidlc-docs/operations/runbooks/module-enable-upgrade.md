# Runbook: Module Enablement and Upgrade

1. Module provider submits manifest: `moduleId`, displayName, semantic version, `coreCompatibilityRange`, both `bn-BD` and `en` localization locales, permissions, navigation/config/legal-policy hooks/jobs/events/migrations/entitlements, dataOwnership.
2. Register: `POST /api/v1/modules/register` (platform admin). Validation rejects missing localization/bad range (422) and duplicates (409); ledger/audit updated, module cache invalidated.
3. Module resources must supply Bangla/English localization resources and templates; completeness check `GET /api/v1/localization/check` must pass; no core switch edits required.
4. Enable/disable per tenant: `POST /api/v1/modules/{moduleId}/enable|disable` (tenant admin permission); entitlement feature key should exist (`PUT /api/v1/entitlements`) and be enabled for access checks; cache invalidated; audited.
5. Upgrade: deploy new module version compatible with core range, register updated manifest/migrations per module contract (platform migrations only from approved release process), verify manifest compatibility, run module tests/UAT, enable gradually.
6. Rollback: disable module (`disable`) to stop access; restore previous version artifact; data ownership remains per manifest—coordinate data migration rollback with backup/restore plan.

BMAD agent: Winston
