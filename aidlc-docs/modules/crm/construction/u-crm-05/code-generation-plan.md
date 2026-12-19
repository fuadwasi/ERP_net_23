# U-CRM-05 Code Generation Plan

**Title:** Director dashboard, snapshot PDF and queued notifications
**Stories:** US-CRM-023..025
**Date:** 2026-12-19

## Steps
1. Dashboard uses Asia/Dhaka calendar-month boundaries converted to UTC: won deal count/value by WonAt, accepted count by AcceptedAt, sent count by SentAt regardless later status, same-month ratio labelled, outstanding pipeline for Sent unexpired, lost counts by reason and needs-reassignment indicator; drill-down metrics for each figure.
2. PDF renders from stored snapshots (company, deal/version, dates, customer, lines/qty/unit prices/totals, terms, hash), embeds Bangla font, adds DRAFT watermark only for Draft, stores content hash/document key and reuses immutable output.
3. In-app notifications and queued email for approval requested/decided, deal Won and expiry approaching; dedupe/idempotency keys prevent duplicates; no inline SMTP.

## Tests / Verification
- CrmDemoPdfApiTests Acme dashboard exact 7/420000/7-of-18, drill, PDF DRAFT/snapshot/hash/ownership, queued email/notifications
- Unit CrmPolicyTests Dhaka month/lakh formatting

## Acceptance Evidence
Implementation and test results are recorded in `construction/crm-implementation-evidence.md` and `construction/build-and-test/build-test-report.md`.

BMAD agent: Amelia
