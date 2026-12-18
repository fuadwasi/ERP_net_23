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
