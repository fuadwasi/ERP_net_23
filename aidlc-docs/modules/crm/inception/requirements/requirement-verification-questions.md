# Requirements Verification Questions - CRM Module

**Module:** CRM Quotations & Deal Management (`crm.quotations`)  
**Date:** 2026-12-19  
**Responder/authority:** Product Owner standing directive ("proceed with the plan") with recommended defaults from the approved execution plan/pipeline; answers recorded by John (BMAD PM) for gate verification, subject to Product Owner review/confirmation at the Requirements gate.  
**BMAD agent: John**

Answer every question by selecting a lettered option (or writing the Other text) after `[Answer]:`. Defaults in the pipeline/execution plan are proposed answers; Product Owner may change them before the design gate.

## Q1 - Deployment model (D-CRM-01 / spec D-01)
Should CRM be added as a tenant-scoped ERP module in ERP_net_23 or built as the spec's standalone single-company app?
A. Tenant-scoped ERP module `crm.quotations` inside ERP_net_23 (recommended; confirmed by user directive 2026-12-18)
B. Standalone single-company app without tenant columns
[Answer]: A

## Q2 - Acceptance actor and evidence (D-CRM-02 / OQ-01)
Who may record acceptance and what evidence channels are allowed?
A. Salesperson (own deal) or Sales Director (any tenant deal) with evidence type + reference and optional signed-copy upload; channels SignedCopy, Email, PhoneNote, Other (recommended)
B. Sales Director only
C. Salesperson only
Other: ___
[Answer]: A

## Q3 - 15-day validity semantics (OQ-03 / D-03)
What does "valid for 15 days" mean for acceptance?
A. 15 × 24 hours from `SentAt` as an exact UTC instant; acceptance at or after `ValidUntil` refused (recommended per spec D-03)
B. Valid through the 15th calendar day in Asia/Dhaka
[Answer]: A

## Q4 - Director scope (OQ-04)
Which deals can a Sales Director see and act on?
A. All deals/quotations in the same tenant (recommended)
B. Only own region/deals
[Answer]: A

## Q5 - Quantity type (OQ-05 / D-05)
What quantity values are valid on quotation lines?
A. Positive integers >= 1 only; decimals rejected `LINE_QUANTITY_INVALID` (recommended)
B. Fractions allowed
[Answer]: A

## Q6 - PDF terms text (OQ-06)
How should customer-facing PDF terms be controlled?
A. Configurable CRM setting `Crm:Quotation:PdfTermsText`, default empty until supplied, shown when set (recommended)
B. Hardcoded terms text
[Answer]: A

## Q7 - Self-approval when sole Director (OQ-07 / D-07)
Can a Director approve a quotation they created?
A. No by default; optional setting `Crm:Approval:AllowSelfApprovalForSoleDirector` default false, enabled only with explicit audited reason (recommended)
B. Always allowed for sole Director
[Answer]: A

## Q8 - Draft discard permission (OQ-08)
Who may discard an unsent Draft quotation?
A. Salesperson for own Draft; Sales Director for any Draft in tenant; discard becomes Cancelled/DiscardedDraft and never hard-deletes (recommended)
B. Director only
[Answer]: A

## Q9 - Deal stages (OQ-09)
Which deal stages are required in v1?
A. Only Open, Won, Lost (recommended; Won only by acceptance)
B. Add intermediate stages such as ProposalSent
[Answer]: A

## Q10 - Currency (OQ-10)
Which currency is supported in v1?
A. BDT only with decimal(18,2) storage and lakh display (recommended)
B. Multi-currency
[Answer]: A

## Q11 - Performance target (OQ-11 / NFR-10)
What performance baseline should v1 follow?
A. Platform baseline: page default 50/max 200, indexed dashboard queries, interactive ≤2 s target and server p95 ≤500 ms where feasible; report measured live baseline without overstating SLA (recommended)
B. A different contractual performance SLA
[Answer]: A

## Q12 - Bulk/demo test data placement
Where should Acme exact scenario and BulkVolume data be seeded on the test server?
A. DEMO = AcmeScenario (exact December dashboard figures); DEMO2 = BulkVolume (100–120 customers, 50 products, 500 deals, ~900 quotes, 20–25 salespeople) (recommended)
B. Both profiles on DEMO only
[Answer]: A

## Q13 - Test-server target and accounts
Should the module deploy to the existing test server with seeded dedicated CRM accounts (Rahim, Karim, Director, CRM Admin; bulk users) whose credentials are only in gitignored `CREDENTIALS.md`?
A. Yes — existing DEMO/DEMO2 test server and dedicated synthetic accounts (recommended)
B. Use a separate/new server or different accounts
[Answer]: A

## Q14 - Acceptance evidence file storage
Where should optional signed acceptance copy/evidence files be stored?
A. Core document storage/document metadata via existing `IDocumentStorage`/document module, served only through authorized CRM routes (recommended)
B. Local filesystem path bypassing core document module
[Answer]: A

## Q15 - Audit storage
Where should CRM audit events live?
A. Core hash-chained append-only `AuditEvents` (`IAuditService.AppendAsync`) with CRM projections; no mutable duplicate CRM audit table (recommended)
B. Separate mutable CRM audit table
[Answer]: A

## Q16 - Email notifications
Which delivery channel should CRM notifications use?
A. In-app `NotificationMessage` + queued email via `ICommunicationService`/`EmailQueueMessages` only; dispatcher default 60s configurable; no direct SMTP (recommended)
B. Direct SMTP sends from CRM service
[Answer]: A

## Q17 - Caching scope
Which CRM data may be cached through `ICacheService`?
A. Only safe low-churn reference/config/navigation metadata with tenant-scoped versioned keys and invalidation; never deals, quotations, approvals, evidence, PDFs, PII or secrets (recommended)
B. All CRM reads including deals/quotations
[Answer]: A

## Q18 - Idempotency lifetime/store
How should send/accept/approve idempotency keys behave?
A. Scoped same key+same request replays original result; same key different request returns `IDEMPOTENCY_KEY_REUSED`; 30-day lifetime via CRM-scoped idempotency records if core 24h store is insufficient (recommended)
B. No idempotency/replay or 24h only
[Answer]: A

## Q19 - Out-of-scope exclusions
Confirm the v1 exclusions.
A. No invoices, payments, delivery, stock, discounts, taxes, per-line price overrides, multi-currency, customer portal, payroll, leads, marketing, customer service, Lost reopen, or intermediate deal stages (recommended)
B. Include some excluded features
[Answer]: A

## Q20 - Recommended FR treatment
How should the 26 RECOMMENDED functional requirements be handled?
A. Implement them where feasible and trace; any deferred item must be explicitly PO-accepted and documented (recommended)
B. Implement only mandatory 73 FRs
[Answer]: A

BMAD agent: John
