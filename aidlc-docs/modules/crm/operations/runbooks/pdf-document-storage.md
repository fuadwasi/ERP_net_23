# Runbook: CRM PDF and Document Storage

1. Quotation PDFs render from server-side line/total snapshots and content hash; Draft artifacts carry a `DRAFT` watermark, Sent/Accepted/final artifacts never do.
2. Stored `CrmQuotationPdf` record is keyed by `TenantId + QuotationId` and caches `SourceContentHash = contentHash|status|locale|termsHash|partySnapshot`, document storage key, file hash and generation metadata. Any change to status, locale, terms, party/company names or content regenerates the PDF and returns updated `X-Content-Hash`/`X-Pdf-Hash`/`ETag` headers.
3. Storage path configured by `Storage__LocalPath` (replace with object storage adapter in production). PDF download requires `crm.quotations.pdf` and ownership/director access; cross-owner/cross-tenant returns 404.
4. Verify integrity: compare response `X-Content-Hash` with SHA-256 of downloaded bytes; check stored record hash equals file hash. On corruption/missing stored blob, the service regenerates from snapshots and overwrites the record.
5. Incident: if storage unavailable, PDF generation fails cleanly (no partial record update); restore storage path/backups or object store, then re-request. Audit events `crm.quotation.pdf.generate` record hash, locale, draft flag and version. Retain per document retention policy.

BMAD agent: Winston
