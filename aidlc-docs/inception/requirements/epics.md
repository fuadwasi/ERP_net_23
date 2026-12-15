# Epics

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - User Stories
**Sources**: approved PRD (I-1..I-6, F-01..F-26), SRS FR/NFR groups, BR-01..BR-25, AMD-01..AMD-05, D-01..D-31

| Epic | Initiative | Title | Goal / acceptance outcomes | Requirement links | Dependencies | Risks |
|---|---|---|---|---|---|---|
| EP-01 | I-1 | Tenant registry, onboarding and isolation | Tenants are registered, provisioned with BD/BDT/Asia/Dhaka/bn-BD/en defaults, lifecycle-managed and strictly isolated server-side with RLS/EF filters | BR-01, BR-02, F-01, F-02, FR-TEN-01..08, NFR-SEC-02 | U-01 base; SQL Server; auth context | Cross-tenant leakage; invalid lifecycle transitions |
| EP-02 | I-1 | Central identity, authentication and sessions | Central identity login (email/employee ID), PBKDF2 hashing, lockout, JWT/refresh rotation, MFA mandatory for admins, safe recovery, session revocation, audit | BR-03, F-03, FR-IDN-01..09, NFR-SEC-01 | EP-01 tenant membership | Token/session abuse; account enumeration |
| EP-03 | I-1 | Memberships, invitations and user lifecycle | Multi-tenant memberships, hashed single-use invitations queued via email, lifecycle suspend/disable/terminate preserving audit and identity; bulk user import | BR-03, BR-04, BR-21, F-04, FR-USR-01..05, FR-IDN-07 | EP-01, EP-02, EP-08 queued email | Invitation leakage; orphan identity |
| EP-04 | I-2 | Organization structure and effective dating | Business units, branches, departments, teams, positions, reporting relationships, effective-dated assignments/transfers with as-of history and cache invalidation | BR-04, BR-05, F-05, FR-ORG-01..07 | EP-01, EP-02; cache foundation | Overwriting history; overlap errors |
| EP-05 | I-2 | Layered authorization and approval authority | Roles, permission catalog, 9 data scopes, ABAC, approval limits, delegation, SoD/self-approval refusal, server-side enforcement on API/jobs/exports | BR-06, F-06, FR-AUTH-01..08, NFR-SEC-03 | EP-01, EP-02, EP-04 | Authorization bypass; stale permissions |
| EP-06 | I-3 | Configuration, versions and secrets | Scoped versioned config resolution with non-overridable platform/legal minimums, effective dates, history, cache invalidation, secret references and masked secret store | BR-07, BR-08, F-07, FR-CFG-01..07 | EP-01, cache foundation, audit | Secret leakage; minimum bypass |
| EP-07 | I-3 | Tenant email provider, templates and queue operations | Tenant provider metadata with secret refs, versioned bn-BD/en templates, enqueue/low-level queue row creation, queue admin inspect/preview/cancel/retry/suppression/metrics and retention cleanup | BR-08, BR-09, BR-18, F-08, F-09, F-10, FR-COM-01..04, FR-COM-08..14, NFR-COM-01 | EP-06 secrets, EP-13 localization, audit | Credential exposure; queue abuse |
| EP-08 | I-4 | Database email queue dispatcher and configurable scheduled worker | Every email is dispatched only by the hosted worker; no direct SMTP; default 60s configurable via Communication:EmailQueue:*; due/priority/scheduled; locks/leases; retries/backoff/jitter/dead-letter; attempts; heartbeat/metrics | BR-09, F-08, F-09, F-10, FR-COM-01..10, FR-COM-11..13, NFR-COM-01, AMD-03 | EP-07, SQL Server, background worker | Duplicate sends; stalled dispatcher; backoff errors |
| EP-09 | I-4 | Workflow and approval engine | Versioned workflow definitions/instances, amount/conditional/multi-level routing, delegation, rejection/resubmission, self-approval refusal, transition audit | BR-10, BR-06, F-11, FR-WKF-01..05 | EP-04, EP-05, EP-07 notifications | Incorrect routing; SoD breach |
| EP-10 | I-4 | Audit, governance and data lifecycle | Hash-chained append-only audit events, query/verify, retention policies, legal hold, tenant export package, controlled deletion, support access governance | BR-11, BR-17, F-12, F-02, FR-AUD-01..05, FR-DAT-01..03, FR-SUP-01..03 | EP-01, EP-02, audit store | Tampering; export leakage; hold bypass |
| EP-11 | I-4 | Documents, numbering and scheduled jobs | Tenant-scoped document metadata/storage/validation/download/version/legal hold, concurrency-safe sequences with gap policy/statutory hook, tenant-aware scheduled jobs with retry/history/cancel | BR-12, BR-13, BR-14, F-13, F-14, F-15, FR-DOC-01..02, FR-NUM-01, FR-JOB-01 | EP-01, EP-10, SQL Server | Unsafe upload; duplicate sequence; cross-tenant job |
| EP-12 | I-4 | API, integration, search and notifications | REST /api/v1 OpenAPI, API clients/scopes/rate limits/idempotency/correlation, webhooks queued, tenant/scope-filtered Bangla search, in-app notifications | BR-15, BR-16, BR-18, F-15, F-26, FR-API-01..04, FR-SRCH-01, FR-COM-14 | EP-01..EP-11 | Broken contract; flag bypass; search leak |
| EP-13 | I-5 | Bangla/English localization foundation | Module-owned versioned bn-BD/en resources/templates, fallback chain, stable error code + localized message, Bangla Unicode/collation/search/fonts, BDT/Asia/Dhaka formatting, mandatory PDF/export integrity, missing-key tests, Playwright bilingual flows | BR-18, F-10, F-17, F-18, FR-LOC-01..07, NFR-LOC-01, AMD-02 | EP-01, cache foundation | Missing keys; Bangla rendering/encoding failures |
| EP-14 | I-5 | Bangladesh jurisdiction and labour-law framework | BD/BDT/Asia/Dhaka/bn-BD/en defaults; versioned effective-dated approval/legal-review legal rule packs; as-of resolution; mandatory-minimum refusal naming rule/version; statutory calendars/holidays/templates/registers/notices bn/en; statutory numbering hooks; HR/Payroll contract boundary; disclaimer/sign-off | BR-19, F-19, FR-LGL-01..10, NFR-LGL-01, AMD-01 | EP-01, EP-06, EP-11, EP-13 | Unreviewed legal content; minimum bypass; history loss |
| EP-15 | I-5 | Tenant-safe in-memory cache foundation | ICacheService cache-aside over IMemoryCache; tenant-scoped versioned keys/platform namespace; per-feature TTL/toggles; invalidation on writes/publications/security changes; single-flight; bounded size; failure fallback; metrics; no secrets; direct-IMemoryCache confinement; multi-instance coherence | BR-20, F-20, FR-CCH-01..08, NFR-CCH-01, AMD-04 | EP-01 tenant context | Cross-tenant cache leak; stale auth/config; stampede |
| EP-16 | I-5/I-6 | Entitlements, admin console, module contract, bulk import/export and verification operations | Entitlements gate modules and feature flags never bypass authorization; Angular platform/tenant console in bn-BD/en with server-enforced boundaries; module manifest/registry/upgrade contract tests; shared CSV/XLSX bulk import/export with dry run/modes/background/errors/expiring secure downloads; agy verification evidence/issue log and production operations | BR-02, BR-16, BR-17, BR-21, BR-22, BR-23, BR-24, BR-25, F-02, F-16, F-17, F-21, F-22, F-23, F-24, F-25, FR-ENT-01, FR-UI-01..03, FR-IMP-01..04, FR-MOD-01..02, FR-GOV-01..02, FR-OPS-01..04, AMD-05 | All core services | Scope/late integration risk; verification drift; unverified release |

## Epic to Story Mapping

| Epic | Stories |
|---|---|
| EP-01 | US-001, US-002, US-003, US-004 |
| EP-02 | US-016, US-017 |
| EP-03 | US-018, US-019 |
| EP-04 | US-020, US-021, US-022 |
| EP-05 | US-023, US-024, US-025 |
| EP-06 | US-026, US-027, US-028 |
| EP-07 | US-029, US-032 |
| EP-08 | US-030, US-031, US-051 |
| EP-09 | US-035 |
| EP-10 | US-033, US-034, US-048 |
| EP-11 | US-036, US-037, US-038 |
| EP-12 | US-039, US-040, US-041 |
| EP-13 | US-009, US-010, US-011 |
| EP-14 | US-012, US-013, US-014, US-015, US-052 |
| EP-15 | US-005, US-006, US-007, US-008, US-050 |
| EP-16 | US-042, US-043, US-044, US-045, US-046, US-047, US-049, US-053, US-054 |

## In Scope Summary

All 54 user stories trace to one of these epics and cover tenant isolation, identity/auth/MFA/invitations, organization/effective dating, authorization, configuration/secrets, queued email + 60s configurable dispatcher, audit/governance/support access, workflow, documents/numbering/jobs, API/integration/entitlements/search/notifications, localization, Bangladesh labour law, caching, module contract, bulk import/export, admin console, `agy` verification governance and production operations. Payment gateway integration and detailed HR/Payroll execution remain out of scope per D-11 and AMD-01 contract boundary.

BMAD agent: Sofia
