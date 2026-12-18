# U-CRM-03 NFR Design

**Title:** Send, approval loop, validity/expiry, rejection/withdrawal, audit history
**Date:** 2026-12-19

Design mechanisms: tenant-scoped queries/RLS, server-side authorization and validation, stable error codes, transactional Unit of Work with audit/email in same transaction, metadata-only cache invalidation, localized resources and deterministic tests. Verification through real SQL Server integration tests, pure unit policy tests, architecture tests and Angular/Playwright checks.

BMAD agent: Amelia
