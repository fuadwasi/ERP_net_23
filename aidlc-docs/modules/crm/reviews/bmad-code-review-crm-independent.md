# Independent Code Review - CRM Module Implementation

**Reviewer:** Independent review subagent (fresh context, read-only; architecture, tenant security, correctness, concurrency, tests, hygiene)  
**Date:** 2026-12-19  
**Scope:** `feature/crm-quotations-module` (U-CRM-01..07) against CRM Specification Rev 0.2, execution plan and AI-DLC evidence

## Round 1 Findings (Initial Verdict: FAIL)

| # | Severity | File / Area | Finding | Disposition |
|---|---|---|---|---|
| 1 | Major | `CrmService.Acceptance.cs` / document evidence | Acceptance fetched document by id only (`IgnoreQueryFilters`) without tenant check; cross-tenant id could leak document file name into evidence under bypass connections. | Fixed: document must exist and `TenantId == tenantId`, otherwise 404; added `Acceptance_WhenEvidenceDocumentBelongsToAnotherTenant_ReturnsNotFoundAndDoesNotAccept`. |
| 2 | Major | `CrmService.cs` idempotency | Key lookup occurred before transaction and key row was inserted after action; concurrent same-key requests both reached action, loser returned 409 instead of replaying winner response. | Fixed: key row reserved/saved inside transaction before action; unique-index loser replays stored response; added `Acceptance_WhenConcurrentRetryUsesSameIdempotencyKey_ReplaysSingleAtomicCommit`. |
| 3 | Major | `CrmService.Quotations.cs` refresh prices | `apply:true` invalidated an approved draft even when `differences.Count == 0` and wrote no audit row. | Fixed: apply/invalidate/audit only when `differences.Count > 0`; added `RefreshPrices_WhenNoDifferencesOnApprovedDraft_KeepsApprovalValidWithoutAudit`. |
| 4 | Minor | Demo seed / bulk import cache | `CrmMetadata` cache not invalidated after demo seed or CRM bulk import commit. | Fixed: seed + `crm-*` import invalidate `CrmMetadata`; cache-priming assertions added in `CrmBulkImportDemoApiTests`. |
| 5 | Minor | Line edit/delete/refresh | Missing `deal.Stage == Open` check on update/delete line and refresh prices. | Fixed with `DEAL_ALREADY_CLOSED` checks under transaction. |
| 6 | Minor | Quotation version creation | `MaxVersion + 1` computed without deal lock; concurrent create could hit unique index. | Fixed: `CreateQuotationAsync`/`CreateVersionAsync` lock deal row (`GetByIdForUpdateAsync`) inside transaction. |
| 7 | Minor | PDF cache key | `sourceKey` excluded live party/company display names; first-generation PDF unique race remains accepted low-risk minor. | Fixed names in `sourceKey`; concurrent first PDF generation still relies on retry (documented accepted residual). |
| 8 | Minor | Create/reference/settings audit atomicity | Several writes saved business entity before audit append (two saves). | Fixed: deal/quotation creates use transaction; reference/settings/PDF methods let `AppendAuditAsync` persist change + audit in one `SaveChanges`; add-line audit captures pre-invalidation status. |
| 9 | Minor | Bilingual notifications/PDF | Raw `Approved`/`Rejected` values passed to bn-BD templates, expiry-soon date formatted UTC, raw English PDF status. | Fixed: localized `crm.decision.approved/rejected` resources, Dhaka-formatted expiry date, Bengali PDF status labels, bilingual seeding; bn-BD PDF + seeded resource assertions added. |
| 10 | Minor | Input validation | Free-text comment/note/reason/withdrawal/rejection fields lacked max-length checks; price-list-item update validated request-only effective dates. | Fixed lengths (1000/512) and merged effective-date validation. |
| 11 | Minor | Dashboard reads | Dashboard loads tenant deals/quotations and filters in memory; correctness and index-backed tenant predicates verified. | Accepted minor: bounded per-tenant dataset; performance optimization backlog item. |
| 12 | Minor | Tests | Missing regressions for items 1-4, 9. | Added real-SQL API tests (3 new acceptance/refresh tests, cache and bilingual assertions). |

## Round 2 Re-Review

- Confirmed items 1-3 and the supporting fixes resolved.
- New Major regression found: the new bn-BD literals in `CrmPdfRenderer.cs` and `DbSeeder.Crm.cs` had been written as ASCII `?` characters (encoding corruption during batch edit).
- Fixed using native UTF-8 Bengali text; local stale test-DB localization rows for the two new keys were removed so the idempotent seeder inserted the corrected text; added Unicode assertions in `CrmDemoPdfApiTests`.

## Round 3 Final Re-Review (Verdict: PASS)

- Raw bytes verified valid Bengali code points (`U+0980..U+09FF`) in PDF status labels and seeded CRM decision resources; no literal `?` sequences.
- Added bn-BD PDF text extraction and seeded-resource Unicode assertions pass.
- No Blocking/Major findings remain. Accepted minors: dashboard in-memory filtering (per-tenant scale follow-up), first PDF generation concurrent unique retry.

**Final Verdict:** PASS (independent re-review, 2026-12-19). Final full local suite after remediation: Unit 37/37, Architecture 30/30, API 148/148 (real SQL Server), Angular 33/33 + production build, CRM Playwright 3/3, `dotnet format --verify-no-changes`, web/e2e lint + format checks.

BMAD agent: bmad-code-review
