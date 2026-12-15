# Personas

**Project**: ERP Core Platform & Foundation (`ERP_net_23`)
**Version**: 1.0
**Date**: 2026-12-15
**AI-DLC Stage**: INCEPTION - User Stories
**Sources**: knowledge document, binding amendments AMD-01..AMD-05, approved BRD/PRD/SRS

| ID | Persona | Goals | Pains | Key journeys | Bangla/English and admin needs |
|---|---|---|---|---|---|
| P-01 | Platform Administrator | Onboard tenants, manage plans/entitlements/global config, monitor platform, govern support access | Manual tenant provisioning, weak tenant isolation, unclear audit trail | Onboard Bangladesh tenant, suspend/reactivate, review platform audit, approve support grant | Platform admin console in preferred language; localized errors; Bangla/English tenant defaults |
| P-02 | Platform Support Engineer | Diagnose customer issues safely and quickly | Permanent broad access is risky; missing queue/cache diagnostics | Request scoped support grant, inspect queue/cache metrics, expire/revoke access | Time-limited audited access; queue/cache observability; no secret exposure |
| P-03 | Tenant Owner | Own tenant lifecycle, legal compliance and subscription use | Unclear statutory obligations, tenant settings that may breach legal minimums | Configure company profile, review legal rule packs/sign-offs, tenant export/exit | Bangla/English admin screens; legal review status and disclaimer; localized exports |
| P-04 | Tenant Administrator | Manage users, roles, organization, configuration, communication, localization | Cross-tenant mistakes, hidden authorization gaps, unmanaged email failures | Invite users, configure roles/config/SMTP metadata, inspect/retry email queue, publish translations | Persistent language switcher; localized queue/template screens; permission-scoped navigation |
| P-05 | HR Administrator | Set up organization/effective-dated assignments and consume statutory templates | Historical transfers overwriting history; hardcoded labor rules | Create branches/departments, transfer employee with effective date, resolve statutory calendar/holiday, render Bangla/English notices | Bilingual Org/legal screens; effective-date pickers; Bangla statutory document rendering |
| P-06 | HR Officer | Operate scoped HR data and approvals | Cannot see scope boundaries; confusing validation errors | Manage assigned branch employees, submit approvals, preview legal rule versions | Localized validation codes/messages; Bangla/English search |
| P-07 | Compliance / Legal Reviewer | Review, approve and retire Bangladesh labour-law rule packs and statutory templates | Unreviewed rule publication, missing audit/history | Create Draft rule version, attach legal review reference, approve/retire, verify audit and effective dates | Bangla/English legal labels/templates; not-legal-advice disclaimer; audit history |
| P-08 | Localization / Translation Reviewer | Keep all user-visible text complete in bn-BD and en | Missing keys discovered late, broken Bangla rendering | Maintain versioned resources/templates, publish, run missing-key check, verify PDF/export Bangla integrity | Unicode normalization, collation/search, font embedding, UTF-8 round-trip |
| P-09 | Finance Manager / Branch Manager / Department Manager | Approve within limit/scope and see right reports | Self-approval risk, expired delegation, scope leakage | Approve/reject workflow steps, delegate authority, view scoped reports/exports | Localized approval/notification emails; Bangla/English display preferences |
| P-10 | Employee / Worker | Access own records and receive clear localized communication | No corporate email, confusing English-only screens/messages | Employee-ID login, preferred language Bangla/English, read/archive notifications, receive queued invitations/emails | Bangla-first UI/documents; phone normalization; optional Bangla numerals |
| P-11 | Auditor / External Consultant | Inspect scoped records/audit without broad access | Unclear audit integrity or temporary access boundaries | Read audit (permission/tenant scope), verify hash chain, use assigned/external membership | Read-only screens; localized audit labels; expiring access |
| P-12 | Module Developer | Add future ERP modules through stable contracts | Core coupling, inconsistent auth/localization/queue/cache/import patterns | Register module manifest, consume ICommunicationService/ICacheService/legal-rule/bulk import contracts, run contract/architecture tests | Versioned bn-BD/en module resources required; no core edits |
| P-13 | Security / Operations Owner | Protect secrets, tenant isolation, backups, DR, monitoring | Secret leakage, duplicate email sends, cache staleness | Configure secret references, review metrics/alerts, test backup/restore and cache/queue incidents | Ops runbooks; security alerts; audit-safe logs |
| P-14 | Delivery Lead / Product Owner | Govern BMAD batches, AI-DLC gates, `agy` verification closure and release decisions | Unresolved findings slipping past gates; scope/delivery risk | Approve story/design/unit gates, review `AGY-xxx` issue log, waive only with documented rationale, approve release | Bilingual docs/reports; audit links; gate evidence |
| P-15 | External Consultant | Access one or more tenants with explicitly assigned scoped functions | Over-privileged or cross-tenant access | Sign in centrally, select tenant membership, perform assigned read/approved setup tasks, switch tenants without data leakage | Localized UI; explicit tenant selection; no cross-tenant visibility |

## Cross-persona UX Principles

- Bangla (`bn-BD`) and English (`en`) are first-class on every screen; language resolution is explicit request/UI locale → user preference → tenant default → English fallback, and the choice persists.
- Every list/search/export is server-authorized with tenant/role/scope filters; UI hiding is never the control.
- Errors show a stable code plus localized message and correlation ID; no hardcoded user-visible strings.
- Admin journeys cover bulk import/export with dry run, progress and localized error reports, plus queue visibility/retry/cancel and labour-law/calendar/template review.

BMAD agent: Sally
