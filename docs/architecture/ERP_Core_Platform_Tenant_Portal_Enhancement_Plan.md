# Tenant Portal Enhancement Plan — Users, Organization Links, Profile Data, Modules, Table Width & Black-Box Testing

| Field | Value |
|---|---|
| Date | 2026-12-18 |
| Target | `https://demo.erp.radiowavehub.com`, `https://demo1.erp.radiowavehub.com` (Tenant Portal), `https://erp.radiowavehub.com` (Platform Portal) |
| Test plan | `docs/testing/ERP_Core_Platform_BlackBox_Feature_Test_Plan.md` (372 cases) |
| Test report | `docs/testing/ERP_Core_Platform_Tenant_BlackBox_Test_Report.md` (local artifact, gitignored) |

## Checklist / Phases

### Phase 1 — Discover & Plan
- [x] Review tenant admin screens against the attached black-box plan.
- [x] Identify broken links: User ↔ Position/Department/Role, Manager/Reporting lines, Organization hierarchy, Modules status, table width.
- [x] Define plan and test report location; test report kept untracked/gitignored.

### Phase 2 — User ↔ Organization ↔ Role Linkage
- [x] Enrich tenant/platform user list with role codes, designation/position title, department/org unit, manager, employee reference, phone, employee ID, MFA, joining date.
- [x] Add dedicated Tenant User Profile page `/users/:id` showing:
  - profile/contact and role(s)
  - organization unit, position, hierarchy chain, current/history assignments
  - manager/reporting lines with assign manager form
  - assign/transfer department & position form
  - joining information
  - promotion/appraisal career events (with add form)
  - daily/weekly/monthly attendance log (with add form)
  - leave types, allocations/remaining, leave requests (with apply form)
  - approval rules/limits applicable to the user's role/position/user
  - user addresses CRUD with BD district/state dropdowns
- [x] Update tenant Users table columns: phone, employee ID, role, designation/position, department/unit, manager, joined, status, membership, MFA, Profile/Edit actions.
- [x] Organization Units table shows readable parent code/name and an indented hierarchy view instead of raw GUIDs.
- [x] EF Core migration `EmployeeProfileEnhancements` adds EmployeeCareerEvents, AttendanceRecords, LeaveTypes, LeaveAllocations, LeaveRequests with SQL RLS FILTER+BLOCK predicates.

### Phase 3 — Tenant Module Visibility & Table Width
- [x] Enrich `/api/app/modules` with tenant-effective status (`isEnabled`, `isGlobalEnabled`).
- [x] Tenant Modules page shows global status and tenant status badges, disables conflicting buttons when globally disabled.
- [x] Widen tenant admin content/table area (`platform-wide`, max-width 1720) matching Platform Admin.

### Phase 4 — Black-Box Testing & Report
- [x] Local regression suites executed (API 124/124, Angular 24/24, production build).
- [x] Live black-box smoke executed against Tenant/Platform portals for the fixed features and key cases from the test plan.
- [x] Report generated at `docs/testing/ERP_Core_Platform_Tenant_BlackBox_Test_Report.md` (ignored by git).

### Phase 5 — Deploy
- [x] Publish API (Linux x64) + Angular production bundle, deploy atomically with backup, run migration/seed, verify tenant profile/modules/users/table layout live.

## Extended Pass ? 2026-12-18

- [x] Company Profile & Addresses page (`/company-profile`) with profile edit, quota `current/max`, domains, tenant office address CRUD (BD districts) and onboarding legal-document checklist CRUD.
- [x] Pending Invitations table with Resend/Cancel; invite form Department/Position selectors; lifecycle confirmation + reason + self-protection; Users search + page size.
- [x] Organization Units/Positions Edit/Delete with in-use protection; Reporting Lines table; transfer pickers and as-of/history lookup.
- [x] Roles permission catalog, custom role edit/delete + system role protection; readable assignments + remove; limits Role/Position/User + delete; Delegations table + revoke + datetime inputs; ABAC Data Access Policies form/table.
- [x] Configuration effective resolve + history + custom definition form + richer secrets table; Email providers/suppressions tables, queue status filter, preview/attempts, template preview/edit; Localization Text/search/filter/server paging/missing check; Legal versions/approve/retire/calendars/templates/sign-offs; Workflow filter/history/resubmit; Document hold/version history; Numbering allocations/void; Job executions; Webhook deliveries; Notification user picker; Audit actor/details; Event Logs server paging + severity/date filters.
- [x] Local suites re-run: API 124/124, Unit 25/25, Architecture 26/26, Angular 24/24; production build; redeployed to live with backup `/opt/erp-backups/abp-full-20261218160952`.
- [x] Updated gitignored test report with live evidence and remaining per-suite gaps.

### Continuation Pass ? Suite 02 + Suites 03?06 Remaining Gaps

- [x] Server-side list paging/search/sort middleware + reusable `app-table-bar` wired to tenant tables (Organization, Roles/Assignments/Limits/Delegations/Policies, Config/Secrets, Email Templates/Providers/Suppressions, Legal, Workflows, Documents, Numbering, Jobs, Integrations, Entitlements, Retention, Support, Notifications, Sessions, Modules).
- [x] Users filters by status, system role and department/unit; full option lists for form pickers.
- [x] Reporting line End/Delete; ABAC data-access-policy Edit/Delete; approval limit Edit.
- [x] Self-service My Profile and Change My Password forms/endpoints.
- [x] Verified live paging/search/sort/boundary behavior and CRUD temp records; redeployed (backup `/opt/erp-backups/abp-full-20261218162438`) and appended evidence to gitignored test report.

### Continuation Pass 2 ? Remaining Suite 02 + Delegation + Platform Tables

- [x] Users global sorting; tenant/platform audit filters (action/actor/outcome/date/search/page size); Email Queue recipient search; Delegation edit/update.
- [x] Platform Support Grants table + Assume, Platform Plans/Config/Audit/Localization/Tenants paging/search/sort/page-size controls.
- [x] Local suites re-run (API 124/124, Angular 24/24, builds), live API/UI verified, redeployed with backup `/opt/erp-backups/abp-full-20261218163345`, report appended (Section 8).

### Continuation Pass 3 ? Suites 07?15 Backlog Fixes

- [x] Email provider edit/delete + suppression remove + scheduled enqueue + template preview; API client revoke/status; webhook secret picker + test delivery; bulk import batch history/error CSV/cancel + organization-units templates.
- [x] Global Search header + `/search` page; legal resolve/validate/render tools; workflow definition dropdowns; document related resource fields; numbering branch dropdown; job datetime-local; retention cleanup button; support grant revoke reason/columns; notification body/link/status filter.
- [x] Local suites re-run (API 124/124, Angular 24/24, build), live API/browser verified, redeployed (backup `/opt/erp-backups/abp-full-20261218164338`), report Section 9 appended.

### Employee Workspace Pass

- [x] `/me` My Workspace for employee self profile, attendance, leave balances/requests, apply leave, manager team leave approvals.
- [x] `GET /api/app/me/workspace` effective permissions + permission-filtered sidebar menu; non-admin login landing `/me`.
- [x] Attendance single list API/UI with day/week/month grouping and Entry time, Out time, Total working time, Working day status, Note/remarks columns.
- [x] User detail/workspace alignment CSS; seeded manager relationship (Nusrat manages Mahmudul) for approval demo.
- [x] Verified live with `nusrat.jahan@erp.local`; API 124/124, Angular 24/24, builds passed; deployed with backup `/opt/erp-backups/abp-full-20261218170100`.

### Final Backlog Pass

- [x] Legal multi-holiday calendar entry/display/resolve, formatted statutory template render preview; localization Bangla PDF tool; email provider validation/toggle polish; self-service workspace/password API test; employee permission negative sweep.
- [x] Local suites: API 125/125, Unit 25/25, Architecture 26/26, Angular 24/24; builds passed; live verified; deployed (backup `/opt/erp-backups/abp-full-20261218171712`); report Section 11 appended.


### Tenant QA Hardening Pass (Black-Box Plan Sweep)

- [x] Executed remaining API-verifiable tenant/platform cases across Auth, Users, Organization, Authorization, Config/Secrets, Email, Localization, Legal, Workflow, Documents/Numbering/Jobs, Integrations/Entitlements, Bulk Import/Export, Audit, Platform administration, Security and Paging; recorded per-case evidence in the gitignored tenant black-box test report.
- [x] Email idempotency key now rejects same key with different payload (`409 IDEMPOTENCY_CONFLICT`); number sequence padding validated (`422`) and defaults safely when omitted.
- [x] Legal rule version approval rejects overlapping effective dates that cannot supersede an earlier approved version (`409 LEGAL_RULE_AMBIGUOUS`).
- [x] Invitation acceptance validates/normalizes Bangladesh phone numbers; re-inviting an active tenant member returns `409`; self-delegation returns `422`.
- [x] Bulk organization/user import invalidates tenant Organization and Permissions caches so imported units are immediately visible.
- [x] All SQL Server `DateTime` values are normalized to UTC on write/read so API timestamps serialize with `Z` and offset-bearing inputs (e.g. expired entitlements) enforce correctly on non-UTC servers.
- [x] Email dispatcher clears transient `LastError` after a successful cycle and readiness/metrics expose `lastError`, preventing sticky `503 not-ready`.
- [x] Tenant event log endpoints now require `audit.read`; standard employees receive `403`.
- [x] Configuration value writes validate declared data types and mandatory minimums for Platform and tenant scopes.
- [x] Address create/delete enforces owner or `users.manage` (and `config.manage` for tenant-owned addresses) so employees cannot delete another user's address.
- [x] Tenant user list sorting now applies globally before paging; user enrichment preloads users/role assignments to avoid N+1 queries.
- [x] Role permission caches are tenant-scoped so role permission updates invalidate active user access immediately.
- [x] Local suites: API 132/132 (fresh SQL Server DB), Unit 25/25, Architecture 26/26, Angular Vitest 24/24, Angular production build passed; live deployed with backup `/opt/erp-backups/abp-full-20261218191428`; report Section 12 appended.
