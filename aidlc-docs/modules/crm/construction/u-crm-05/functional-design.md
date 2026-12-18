# U-CRM-05 Functional Design

**Title:** Director dashboard, snapshot PDF and queued notifications
**Stories:** US-CRM-023..025
**Date:** 2026-12-19

- Dashboard uses Asia/Dhaka calendar-month boundaries converted to UTC: won deal count/value by WonAt, accepted count by AcceptedAt, sent count by SentAt regardless later status, same-month ratio labelled, outstanding pipeline for Sent unexpired, lost counts by reason and needs-reassignment indicator; drill-down metrics for each figure.
- PDF renders from stored snapshots (company, deal/version, dates, customer, lines/qty/unit prices/totals, terms, hash), embeds Bangla font, adds DRAFT watermark only for Draft, stores content hash/document key and reuses immutable output.
- In-app notifications and queued email for approval requested/decided, deal Won and expiry approaching; dedupe/idempotency keys prevent duplicates; no inline SMTP.

BMAD agent: Amelia
