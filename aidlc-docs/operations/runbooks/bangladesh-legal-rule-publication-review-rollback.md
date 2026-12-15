# Runbook: Bangladesh Legal Rule Publication, Legal Review and Rollback

**Policy**: all legal rule content is configurable, versioned, effective-dated and approval/legal-review controlled. No tenant setting may undercut mandatory Bangladesh legal minimums. Legal content requires qualified legal review and is not legal advice without it.
1. Draft: register rule set (`POST /api/v1/legal/rule-sets`, jurisdiction `BD`, legal source title citing Bangladesh Labour Act, 2006 / Labour Rules, 2015 as applicable) and version (`POST /{id}/versions`, effectiveFrom/effectiveTo, parametersJson, labelsJson, status Draft). Draft versions never resolve.
2. Legal review: qualified Bangladesh legal/compliance reviewer reviews parameters/source/template/calendar. Record signoff via `POST /api/v1/legal/signoffs` with reviewer name/organization/reference/scope.
3. Approve version: `POST /api/v1/legal/rule-versions/{versionId}/approve` with non-empty `legalReviewReference`. Missing reference returns 422 `LEGAL_REVIEW_REQUIRED`. Approval is audited and invalidates legal resolution cache.
4. Verify resolution: `GET /api/v1/legal/rules/resolve?key=...&asOf=YYYY-MM-DD` returns correct version for historical/as-of dates and disclaimer "not legal advice"; statutory calendars resolved as-of with bn/en names; statutory templates rendered and approved similarly.
5. Tenant configuration safety: `POST /api/v1/legal/tenant-policy/validate` rejects undercut with `LEGAL_MINIMUM_VIOLATION` + ruleKey/version/requiredMinimum; tenant stricter values allowed.
6. Rollback/supersede: create a new version with corrected parameters/effective date (preferred; preserves history) and approve after legal review; retire incorrect future version via `POST /api/v1/legal/rule-versions/{id}/retire` (audited). Do not edit approved rows in DB manually; audit hash chain detects tampering (`GET /api/v1/audit/verify`).
7. Seeded rule packs remain Draft/PendingLegalReview until reviewed; production go-live requires recorded legal/compliance signoff for all active rule packs.

BMAD agent: Winston
