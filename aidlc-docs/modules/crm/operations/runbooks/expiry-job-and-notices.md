# Runbook: CRM Expiry Job and Notices

1. Hosted job `CrmExpiryJob` runs a per-tenant sweep on a configurable interval; expired Sent quotations (`ValidUntilUtc <= now`) transition to Expired with system audit and update timestamp.
2. Expiring-soon window is tenant setting `Crm:Quotation:ExpiringSoonDays` (default 3). Each qualifying Sent quotation creates at most one `CrmNoticeLog` row with unique dedupe key `expiry-soon:QUOTATION_ID` plus in-app notification and queued localized email (`CrmExpirySoon`).
3. Monitor: core `/health/ready`, structured logs for `crm.expiry-sweep`, counts of Expired quotations, queued `CrmExpirySoon` email messages, failed dispatches/dead letters. Alert on repeated job exceptions or notice/email backlog growth.
4. Safe rerun: sweep is idempotent; re-running after partial failure does not duplicate notices because of the unique notice log dedupe key and transaction per quotation.
5. Incident: if sweep stalls, confirm service active and tenant entitlement enabled; check SQL connectivity/transaction locks on `CrmQuotations`; restart service only after capturing logs. Never manually delete notice logs or set Sent quotations to Expired by hand without audit approval.

BMAD agent: Winston
