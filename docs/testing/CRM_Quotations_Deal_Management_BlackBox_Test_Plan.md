# CRM Quotations & Deal Management — Black-Box Test Plan

> **Testing Perspective:** Pure **Black-Box Testing** (no source-code assumptions). Testers interact with the live ERP / CRM application as real users (**Salesperson**, **Sales Director**, **Tenant/CRM Administrator**) via the browser UI and public HTTP endpoints.  
> **Primary Objective:** Validate every mandatory and recommended requirement in [CRM_Quotations_Deal_Management_Complete.md](file:///c:/00_WorkingDir/LnD/ERP_net_23/docs/CRM_Quotations_Deal_Management_Complete.md) (Revision 0.2 governing), including all acceptance tests (`AT-*`), business rules (`BR-01`–`BR-22`), edge cases (`E-01`–`E-25`), reporting definitions (`Section 15`), multi-tenant ERP rules (`Section 4.4`, `NFR-16`), and **UI/workflow gap detection** (catching missing screens, disconnected forms, unpaged lists, or broken end-to-end loops).  
> **Currency & Time Basis:** Bangladeshi Taka (`৳` / `BDT`, lakh grouping e.g. `৳1,00,000`); timestamps stored in **UTC** and displayed/reported in **`Asia/Dhaka` (UTC+6)**.

---

## 1. Test Scope, Roles & Black-Box Pass / Fail Rules

### 1.1 Roles & Test Accounts

| Actor | Role Scope | Access Expectations |
|---|---|---|
| **Salesperson A** | Own deals & quotations | Create/edit own Open deals & Draft quotations, send eligible quotations, record acceptance/rejection/withdrawal, download own PDFs, view own audit history. Cannot see Salesperson B's deals (`404`), approve high-value quotes (`403`), reassign deals (`403`), or view Director dashboard (`403`). |
| **Salesperson B** | Own deals & quotations | Isolated from Salesperson A (`404` on all single-record, list, search, PDF, and audit queries). |
| **Sales Director** | All tenant deals & approvals | View all deals/quotations/audits, approve/reject high-value quotations (> `৳1,00,000`, except own-created quotes), reassign deal owners, view Director monthly dashboard & drill-downs. |
| **Director 2** (optional second approver) | Approval of Director 1's quotes | Required to verify separation of duties (`APPROVER_IS_CREATOR`) when Director 1 creates a > `৳1,00,000` quotation. |
| **Admin** | Reference data & CRM settings | Maintain Customers, Products, Price Lists, Salespeople, and CRM settings. Cannot view or mutate deals/quotations unless also granted a sales role. |
| **Secondary Tenant User** (Multi-Tenant ERP) | Separate tenant (`DEMO2`) | Zero visibility into primary tenant (`DEMO`) deals, quotations, customers, price lists, PDFs, or dashboards (`404`). |

*(Retrieve test credentials from the QA vault / local `CREDENTIALS.md`; never store real passwords in tracked test plans.)*

### 1.2 Black-Box Pass / Fail Rules (Gap & Defect Detection)

A test case **FAILS (Log as Bug)** if ANY of the following occurs:
1. **Missing UI Screen or Disconnected Workflow:** A backend capability exists or is required (e.g., creating a Draft quotation, refreshing prices, viewing version history, approving/rejecting high-value quotes, downloading PDFs, drilling down from Director dashboard), but the UI lacks the button, dropdown, or screen to complete the flow without manual API calls.
2. **Unpaged or Truncated Lists:** Deal, quotation, customer, product, or audit tables dump all records unpaged or silently cap results without server-side pagination/filtering.
3. **Business Rule Violation:** Client-supplied totals or unit prices are trusted, quantities `< 1` or decimals succeed, Sent quotations can be edited, Deals can be marked `Won` manually, > `৳1,00,000` quotes send without approval, or expired quotes can be accepted.
4. **Isolation / Security Failure:** Another salesperson's or another tenant's record returns `200` or `403` instead of `404`, or an unauthenticated request succeeds.

---

## 2. Test Suite Overview & Coverage Map

| Suite | Capability Area Covered | Requirement / AT Baseline | Test Case IDs | Count |
|---|---|---|---|---|
| 00 | CRM Navigation, Role-Based Menu Visibility, Bilingual (`bn-BD`/`en`) UI & BDT Lakh Formatting | `NFR-11`, `NFR-13`, `NFR-14`, `NFR-16` | `TC-CRM-UI-001` – `014` | 14 |
| 01 | Reference Data (Customers, Products, Price Lists & Versions, Salespeople) & CRM Settings | `4.3`, `5.2`, `16.3`, `BR-22`, `E-01`, `E-02`, `E-24` | `TC-CRM-REF-001` – `014` | 14 |
| 02 | Deal Creation, Stage/Customer Filtering, Server-Side Paging, Ownership & Reassignment | `FR-DEAL-001`–`011`, `AT-DEAL-01`–`11`, `NFR-09` | `TC-CRM-DEAL-001` – `020` | 20 |
| 03 | Draft Quotations, Product Selection, Quantity Checks, Server Totals, Price Snapshots & Refresh | `FR-QUO-001`–`015`, `AT-QUO-01`–`14`, `E-03`–`06`, `E-23` | `TC-CRM-QUO-001` – `022` | 22 |
| 04 | Quotation Lifecycle, Sent Immutability, Versioning, Discard Draft, Withdraw & Reject | `FR-LIFE-001`–`012`, `FR-REJ-001`, `AT-LIFE-01`–`08` | `TC-CRM-LIFE-001` – `018` | 18 |
| 05 | High-Value Approval (> `৳1,00,000`), `ContentHash` Binding, Invalidation & Separation of Duties | `FR-APP-001`–`010`, `AT-APP-01`–`12`, `E-07`, `E-08`, `E-17`, `E-19`, `E-20` | `TC-CRM-APP-001` – `018` | 18 |
| 06 | 15-Day Validity (`15 × 24h`), Boundary Acceptance, Synchronous Expiry, Job & Expiring-Soon Filter | `FR-EXP-001`–`009`, `AT-EXP-01`–`08`, `E-09`, `E-13` | `TC-CRM-EXP-001` – `014` | 14 |
| 07 | Atomic Acceptance, Evidence, Deal Won, Other-Version Cancellations, Locking & Idempotency | `FR-ACC-001`–`010`, `AT-ACC-01`–`12`, `E-10`–`12`, `E-25` | `TC-CRM-ACC-001` – `018` | 18 |
| 08 | Deal Lost Flow, Controlled Reason Codes, Finality (`v1`), Auto-Withdraw/Cancel & Race | `FR-REJ-001`–`006`, `AT-LOST-01`–`04`, `E-11`, `E-21`, `E-22` | `TC-CRM-LOST-001` – `012` | 12 |
| 09 | Director Monthly Dashboard, `Asia/Dhaka` Boundaries, Seed Scenario, Pipeline & Drill-Downs | `FR-DASH-001`–`008`, `AT-DASH-01`–`06`, `15`, `E-16` | `TC-CRM-DASH-001` – `014` | 14 |
| 10 | Printable Quotation PDF (`DRAFT` Watermark, Snapshot Prices, `ContentHash`, Bangla/English) | `FR-PDF-001`–`004`, `AT-PDF-01`–`03`, `NFR-04` | `TC-CRM-PDF-001` – `012` | 12 |
| 11 | In-App Notifications & Queued Email Outbox (Approval, Deal Won, Expiring Soon, Retries) | `FR-NOT-001`, `FR-NOT-002`, `FR-EXP-007` | `TC-CRM-NOTIF-001` – `010` | 10 |
| 12 | Audit History (Actor, UTC Time, Before/After, Correlation ID, Append-Only Protection) | `FR-AUD-001`–`006`, `AT-AUD-01`–`03`, `NFR-08` | `TC-CRM-AUD-001` – `012` | 12 |
| 13 | Ownership (`404`), Role (`403`), Multi-Tenant Isolation, Security & Out-of-Scope Guards | `4.2`, `4.4`, `NFR-01`–`03`, `AT-SEC-01`–`07`, `18` | `TC-CRM-SEC-001` – `018` | 18 |
| **Total** | **All CRM Quotations & Deal Management Capabilities** | — | — | **216** |

---

## 3. Detailed Black-Box Test Cases

### Suite 00: CRM Navigation, Role-Based UI, Bilingual (`bn-BD` / `en`) & Formatting (`NFR-11`, `NFR-13`, `NFR-14`, `NFR-16`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-UI-001` | CRM screens reachable from left-side ERP navigation | Signed in as Salesperson A | 1. Inspect left-side navigation menu.<br>2. Open Deals, Quotations, Expiring Soon. | Dedicated CRM navigation links appear, highlight active page, and load without console errors. |
| `TC-CRM-UI-002` | Salesperson does NOT see Director Dashboard or Admin Reference Maintenance links | Signed in as Salesperson A | 1. Inspect left-side menu.<br>2. Manually browse to Director Dashboard & CRM Reference Admin URLs. | Restricted links are hidden; manual URL access is denied cleanly (`403` / redirect). |
| `TC-CRM-UI-003` | Sales Director sees Pending Approvals queue & Director Dashboard | Signed in as Sales Director | 1. Inspect left-side menu and Director home screen. | Director Dashboard and Pending Approvals queue are clearly visible and accessible (`NFR-13`). |
| `TC-CRM-UI-004` | Admin without sales role cannot see or open Deals/Quotations | Signed in as Admin (no sales role) | 1. Inspect menu and attempt opening Deals / Quotations routes. | CRM Admin sees Reference Data & Settings only; Deals/Quotations remain blocked (`403`). |
| `TC-CRM-UI-005` | BDT currency displays with lakh grouping (`৳1,00,000`) | Deal/Quotation with `100000`, `100001`, `420000` | 1. Inspect amounts on Deal list, Quotation detail, and Director Dashboard. | Formatted with `৳` and South Asian lakh grouping (`৳1,00,000`, `৳4,20,000`); whole-taka without clutter when prices are whole (`D-06`, `NFR-11`). |
| `TC-CRM-UI-006` | Decimal paisa amounts (`1250.50`) render accurately without rounding loss | Product price `1250.50 BDT` | 1. Add line `Qty = 3` (`3,751.50`).<br>2. Inspect line total and quotation total. | Displays `৳3,751.50` accurately (`decimal(18,2)`). |
| `TC-CRM-UI-007` | Bilingual UI switch (`বাংলা` ↔ `English`) translates all CRM screens | Logged in as Salesperson & Director | 1. Switch UI language to `বাংলা` -> visit Deals, Quotation Editor, Approvals, Director Dashboard.<br>2. Switch back to `English`. | All CRM headings, labels, buttons, statuses, and validation errors translate cleanly with zero raw localization keys (`NFR-16`). |
| `TC-CRM-UI-008` | Timestamps displayed in `Asia/Dhaka` (UTC+6) | Quotation sent/accepted | 1. Compare UI `SentAt`, `ValidUntil`, `AcceptedAt`, and `WonAt` against UTC audit timestamp. | UI displays exact `Asia/Dhaka` (+6h) date/time (`NFR-12`). |
| `TC-CRM-UI-009` | Keyboard navigation (`Tab` / `Enter`) across Deal & Quotation forms | Desktop browser | 1. Navigate Deal creation, Line add, and Approval forms using keyboard only. | Logical tab order, real `<label>` associations, visible focus rings (`NFR-14`). |
| `TC-CRM-UI-010` | Mobile responsive layout (`390×844`) for Deals, Quotation lines & Approvals | Viewport `390×844` | 1. Open Deals list, Quotation detail, and Director Dashboard on mobile width. | Readable without clipped action buttons or broken page overflow (`NFR-14`). |
| `TC-CRM-UI-011` | Blocked action displays human-readable reason & stable error code | Trigger blocked action (e.g., send empty Draft) | 1. Click `Send` on Draft with 0 lines. | Clear user-friendly alert referencing the business rule (`QUOTATION_NO_LINES`), never a raw stack trace (`NFR-03`, `NFR-13`). |
| `TC-CRM-UI-012` | No `Won` manual status button or dropdown anywhere in Deal UI | Open Deal detail screen | 1. Inspect Edit Deal form and Stage controls. | Only `Edit details` and `Mark Lost` exist; zero manual `Mark Won` option (`BR-16`). |
| `TC-CRM-UI-013` | No generic quotation status dropdown on Quotation detail | Sent Quotation detail | 1. Inspect Quotation actions. | Only named action buttons (`Accept`, `Reject`, `Withdraw`, `Create New Version`, `Download PDF`) appear (`FR-LIFE-008`). |
| `TC-CRM-UI-014` | All out-of-scope modules (Invoices, Payments, Delivery, Stock, Discounts, Taxes) absent | All CRM screens | 1. Inspect Deal, Quotation Line, Settings, and Menu. | Zero discount/tax fields, zero invoice/payment/stock/delivery screens (`Section 4.2`, `Section 18`). |

---

### Suite 01: Reference Data (Customers, Products, Price Lists, Salespeople) & CRM Settings (`4.3`, `5.2`, `16.3`, `BR-22`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-REF-001` | Admin creates & lists active Customers | Signed in as Admin | 1. Create Customer `Acme Corporate Client` (active).<br>2. Search customer via Customer picker / `/customers?search=Acme`. | Customer appears in active list and is selectable on new Deals. |
| `TC-CRM-REF-002` | Inactive Customer cannot be selected for a new Deal (`E-01`) | Inactive Customer `OLD-CUST` | 1. Check Customer dropdown on Create Deal.<br>2. Attempt creating Deal with inactive `customerId` via API. | Inactive customer excluded from picker; API rejects `422` naming `customerId`. |
| `TC-CRM-REF-003` | Admin creates Products & Price List with Version | Signed in as Admin | 1. Create Product `Executive Sofa` (`SOFA-01`) and `Cushion` (`CUSH-01`).<br>2. Add both to Price List `STD-2026` v1 (`60,000` and `1,500` BDT). | Products and prices visible in Price List & Quotation line picker. |
| `TC-CRM-REF-004` | Updating Price List increments version without mutating old quotation lines | Existing Price List v1 | 1. Update `SOFA-01` price from `60,000` to `65,000` (Price List advances to v2).<br>2. Inspect existing Draft and Sent quotations. | Price List shows new price/version for future lines; existing quotation lines keep `60,000` (`BR-06`, `BR-21`). |
| `TC-CRM-REF-005` | Salesperson cannot create/edit Customers, Products, Price Lists, or Settings | Signed in as Salesperson A | 1. Attempt creating Product or updating Price List via UI or API. | Rejected `403` (`Section 5.2`). |
| `TC-CRM-REF-006` | Sales Director cannot maintain Reference Data or Settings without Admin role | Signed in as Sales Director (non-Admin) | 1. Attempt modifying Price List or Approval Threshold. | Rejected `403` (`Section 5.2`). |
| `TC-CRM-REF-007` | Admin views & updates High-Value Approval Threshold setting (`1,00,000` -> `1,50,000`) | Signed in as Admin | 1. Open CRM Settings.<br>2. Verify initial threshold is `1,00,000 BDT`, validity `15 days`, expiring window `3 days`, currency `BDT`, timezone `Asia/Dhaka`.<br>3. Change threshold to `1,50,000` and restore `1,00,000`. | Updates cleanly and writes an audit record (`FR-APP-009`, `16.3`). |
| `TC-CRM-REF-008` | Changing Approval Threshold does NOT alter already-sent quotations (`BR-22`, `E-24`) | Quotation Q1 Sent under `1,00,000` threshold | 1. Admin changes threshold to `5,00,000`.<br>2. Inspect Q1 approval record and status. | Q1 historical approval and Sent status remain untouched. |
| `TC-CRM-REF-009` | Changing Quotation Validity setting does NOT alter `ValidUntil` of already-sent quotes (`BR-22`, `E-24`) | Quotation Q1 Sent with 15-day `ValidUntil` | 1. Admin changes validity setting from `15` to `30` days.<br>2. Inspect Q1 `ValidUntil` vs newly sent Q2 `ValidUntil`. | Q1 keeps original `SentAt + 15 days`; Q2 gets `SentAt + 30 days`. (Restore `15` days afterward.) |
| `TC-CRM-REF-010` | Admin updates PDF Terms Text in CRM Settings (`OQ-06`) | Signed in as Admin | 1. Set PDF terms text (`"Valid for 15 days. 50% advance on order."`).<br>2. Generate PDF for a quotation. | Generated PDF displays updated terms text (`FR-PDF-002`). |
| `TC-CRM-REF-011` | Inactive Salesperson excluded from Deal Owner assignment (`E-02`) | Salesperson B deactivated | 1. Try creating Deal or reassigning Deal to inactive Salesperson B. | Rejected `422 OWNER_INACTIVE`. |
| `TC-CRM-REF-012` | Existing Open deals of deactivated Salesperson remain visible to Director as needing reassignment (`E-02`) | Salesperson B has 1 Open deal, then B deactivated | 1. Open Director Dashboard / Deals list. | Open deal is still intact and flagged for Director reassignment. |
| `TC-CRM-REF-013` | Negative product price in Price List rejected | Admin Price List editor | 1. Submit price `-100` for a product. | Rejected `422` validation error. |
| `TC-CRM-REF-014` | Bangla Unicode Customer & Product names preserved | Admin creates `মেসার্স পদ্মা ফার্নিচার` / `সেগুন কাঠের সোফা` | 1. Save Customer & Product -> select in Deal & Quotation -> generate PDF. | Exact UTF-8 Bangla preserved across UI, search, and PDF. |

---

### Suite 02: Deal Management, Filtering, Paging & Reassignment (`FR-DEAL-001`–`011`, `AT-DEAL-01`–`11`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-DEAL-001` | Create Deal with valid Customer, Owner & Expected Amount (`AT-DEAL-01`) | Active Customer & Salesperson A | 1. Open Create Deal form.<br>2. Select Customer, enter Expected Amount `80000` (and optional title/notes), submit. | `201 Created`; stage is `Open`; unique readable `DealNumber` (e.g. `DL-2026-...`) auto-generated. |
| `TC-CRM-DEAL-002` | Create Deal with missing/unknown Customer rejected (`AT-DEAL-02`) | Signed in as Salesperson A | 1. Submit Deal with blank or non-existent `customerId`. | `422` validation error naming `customerId`. |
| `TC-CRM-DEAL-003` | Negative Expected Amount rejected | Create Deal form | 1. Enter Expected Amount `-500` and submit. | `422` validation error (`ExpectedAmount >= 0`). |
| `TC-CRM-DEAL-004` | Deal Reference (`DealNumber`) is system-generated and read-only | Create/Edit Deal form | 1. Inspect Deal form for manual Deal Number input; try supplying `dealNumber` in API payload. | Client cannot override generated `DealNumber` (`Section 6.1`). |
| `TC-CRM-DEAL-005` | Salesperson A cannot view Salesperson B's Deal (`AT-DEAL-03`) | Deal owned by Salesperson B | 1. As Salesperson A, navigate to B's Deal URL or call `GET /deals/{dealId}`. | `404 RESOURCE_NOT_FOUND` (identical to a random non-existent ID). |
| `TC-CRM-DEAL-006` | Filter Deals by Stage (`Open`, `Won`, `Lost`) (`AT-DEAL-04`) | Deals in all 3 stages | 1. Select Stage filter `Open`, then `Won`, then `Lost`. | Each filter returns strictly matching deals. |
| `TC-CRM-DEAL-007` | Filter Deals by Customer (`AT-DEAL-05`) | Deals for Customer X & Y | 1. Select Customer X in filter. | Only Customer X's deals are returned. |
| `TC-CRM-DEAL-008` | Salesperson cannot bypass ownership via query filter (`AT-DEAL-06`) | Salesperson A & B both have deals | 1. As Salesperson A, list deals and supply `ownerId=<SalespersonB>` in query string. | Returns only Salesperson A's deals (or empty), never B's rows (`FR-DEAL-006`). |
| `TC-CRM-DEAL-009` | Update Open Deal details (Title, Expected Amount, Notes, Expected Close Date) | Open Deal owned by Salesperson A | 1. Edit Expected Amount from `80000` to `95000` and save. | Updates cleanly and records before/after in audit log. |
| `TC-CRM-DEAL-010` | Cannot edit Deal details once Deal is `Won` or `Lost` | Won Deal & Lost Deal | 1. Attempt `PATCH` / Edit on Won deal and Lost deal. | Refused (`409 DEAL_ALREADY_CLOSED`). |
| `TC-CRM-DEAL-011` | Attempt to set Stage to `Won` via Deal Edit / `PATCH` blocked (`AT-DEAL-09`, `E-18`) | Open Deal | 1. Send `PATCH` with `stage: "Won"`. | Refused `409 DEAL_WON_BY_ACCEPTANCE_ONLY`; stage stays `Open`. |
| `TC-CRM-DEAL-012` | Sales Director reassigns Deal Owner with reason (`AT-DEAL-10`) | Open Deal owned by A; active B | 1. As Director, open Deal -> click `Reassign Owner` -> select B + enter reason -> submit. | Owner changes to B; A loses access (`404`); B gains access; audited (`FR-DEAL-009`). |
| `TC-CRM-DEAL-013` | Reassign Deal Owner without reason rejected | Open Deal; Director | 1. Submit Reassign with blank reason. | Rejected `422` (`Reason` required). |
| `TC-CRM-DEAL-014` | Reassign Deal Owner to inactive Salesperson rejected (`AT-DEAL-11`) | Inactive Salesperson C | 1. Submit Reassign targeting C. | Rejected `422 OWNER_INACTIVE`. |
| `TC-CRM-DEAL-015` | Salesperson cannot reassign own or others' Deal (`AT-SEC-06`) | Open Deal owned by A | 1. As Salesperson A, look for Reassign button and call `/reassign` API. | Hidden in UI; API returns `403`. |
| `TC-CRM-DEAL-016` | View Ownership & Stage History on Deal detail (`FR-DEAL-010`) | Deal created by A, reassigned to B, then Won/Lost | 1. Open Deal detail -> inspect Ownership & Stage History section. | Shows chronological owner and stage changes with actor & `Asia/Dhaka` time. |
| `TC-CRM-DEAL-017` | Variance between Expected Amount and Accepted Quotation Total (`FR-DEAL-011`) | Deal Expected `80,000`; Accepted Quote `63,000` | 1. Open Won Deal detail. | Displays Expected (`৳80,000`), Won (`৳63,000`), and Variance (`-৳17,000`). |
| `TC-CRM-DEAL-018` | Deal List Server-Side Pagination (`NFR-09`) | 60+ deals in tenant | 1. Open Deals list -> inspect Network call.<br>2. Page through Page 1 -> Page 2. | Requests `page` & `pageSize` (default <= 50, max <= 200); `Next`/`Prev` fetch server pages cleanly. |
| `TC-CRM-DEAL-019` | Deal List Server-Side Sorting (`FR-FIND-006`) | 60+ deals | 1. Sort by `ExpectedAmount` / `CreatedAt` across Page 1 & Page 2. | Global server-side sort across pages. |
| `TC-CRM-DEAL-020` | Creating a Deal with Expected Amount `0` succeeds (`>= 0`) | Active Customer & Owner | 1. Create Deal with Expected Amount `0`. | Allowed (`201`); `Stage = Open`. |

---

### Suite 03: Quotation Creation, Calculation, Snapshots & Price Refresh (`FR-QUO-001`–`015`, `AT-QUO-01`–`14`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-QUO-001` | Create Draft Quotation on own Open Deal (`AT-QUO-01`) | Open Deal owned by Salesperson A | 1. Click `New Quotation` on Deal.<br>2. Inspect created record. | `Status = Draft`, `ApprovalStatus = NotRequired`, `VersionNumber = 1`, `TotalAmount = 0.00`, `Currency = BDT`. |
| `TC-CRM-QUO-002` | Cannot create Quotation on Won or Lost Deal (`AT-LOST-02`) | Won Deal & Lost Deal | 1. Attempt creating Draft on Won or Lost Deal. | Button disabled/hidden; API refuses `409 DEAL_ALREADY_CLOSED`. |
| `TC-CRM-QUO-003` | Add Quotation Line from Price List (`AT-QUO-02`, `AT-QUO-14`) | Draft quotation; Price List v3 (`Sofa 60,000`) | 1. Select `Sofa`, enter `Quantity = 1`, click `Add Line`. | `201`; `UnitPriceSnapshot = 60,000`, `LineTotal = 60,000`, `PriceListId` & `PriceListVersion = 3` stored. |
| `TC-CRM-QUO-004` | Reject Line Quantity `0` (`AT-QUO-03`) | Draft quotation | 1. Enter `Quantity = 0` -> submit. | `422 LINE_QUANTITY_INVALID` naming `quantity`. |
| `TC-CRM-QUO-005` | Reject Negative Line Quantity (`-2`) (`AT-QUO-04`) | Draft quotation | 1. Enter `Quantity = -2` -> submit. | `422 LINE_QUANTITY_INVALID`. |
| `TC-CRM-QUO-006` | Reject Decimal Line Quantity (`1.5`) (`AT-QUO-05`, `E-23`) | Draft quotation | 1. Enter `Quantity = 1.5` -> submit. | `422 LINE_QUANTITY_INVALID` (integer only). |
| `TC-CRM-QUO-007` | Multi-line Server Calculation (`AT-QUO-06`) | Draft quotation | 1. Add `Sofa (60,000) × 1` and `Cushion (1,500) × 2`. | Line totals `60,000` & `3,000`; Quotation `TotalAmount = ৳63,000`. |
| `TC-CRM-QUO-008` | Client-supplied Quotation Total ignored (`AT-QUO-07`) | Draft with `63,000` lines | 1. Tamper API request sending `totalAmount: 1`. | Server ignores client total and returns `63,000` (`FR-QUO-008`). |
| `TC-CRM-QUO-009` | Salesperson cannot type or override Unit Price in UI or API (`AT-QUO-10`, `E-06`) | Draft quotation | 1. Inspect Line Add/Edit form (Unit Price must be read-only/absent).<br>2. Send `unitPrice: 1` or `unitPriceSnapshot: 1` via API. | Read-only in UI; API refuses `422` or ignores client price, keeping price-list snapshot (`FR-QUO-013`). |
| `TC-CRM-QUO-010` | Price List change does NOT alter existing Draft lines (`AT-QUO-08`, `E-05`) | Draft line `Sofa @ 60,000` | 1. Admin updates `Sofa` price in Price List to `65,000`.<br>2. Re-open Draft quotation. | Draft line still shows `60,000` and total `60,000` (`BR-06`). |
| `TC-CRM-QUO-011` | Explicit "Refresh Prices" previews diff before applying (`AT-QUO-09`, `FR-QUO-014`) | Draft `Sofa @ 60,000`; Price List now `65,000` | 1. Click `Refresh Prices` -> inspect preview.<br>2. Cancel first (stays `60,000`), then Apply. | Preview shows old (`60,000`) vs new (`65,000`) before saving; Apply updates line to `65,000` and recalculates total. |
| `TC-CRM-QUO-012` | Product removed from Price List after line added (`FR-QUO-015`, `E-04`) | Draft with `Sofa @ 60,000` | 1. Admin removes `Sofa` from active Price List.<br>2. Open Draft and click `Send`. | Existing line stays at `60,000`; UI displays clear warning; quotation can still be sent! |
| `TC-CRM-QUO-013` | Adding a Product NOT on current Price List rejected (`PRICE_LIST_ITEM_UNAVAILABLE`) | Product removed from Price List | 1. Attempt adding removed product to a Draft. | `422 PRICE_LIST_ITEM_UNAVAILABLE`. |
| `TC-CRM-QUO-014` | Edit Line Quantity on Draft recalculates LineTotal & Quotation Total | Draft with `Cushion (1,500) × 2` | 1. Change `Quantity` from `2` to `5` and save. | Line total becomes `7,500`; Quotation total updates cleanly. |
| `TC-CRM-QUO-015` | Remove Line from Draft recalculates Quotation Total | Draft with 2 lines | 1. Click `Remove` on `Cushion` line. | Line removed; Quotation total drops to remaining line total. |
| `TC-CRM-QUO-016` | Empty Draft saved cleanly, but Send refused (`AT-QUO-13`, `E-03`) | Draft with 0 lines | 1. Save Draft -> succeeds.<br>2. Click `Send` (or remove last line then `Send`). | Send refused `422 QUOTATION_NO_LINES`. |
| `TC-CRM-QUO-017` | Duplicate Product on same quotation handled consistently | Draft already has `Sofa` | 1. Add `Sofa` again (either merges/updates or adds separate line with accurate sum). | Sum of all line totals equals `TotalAmount` without lost/double-counted lines. |
| `TC-CRM-QUO-018` | Product Code & Product Name snapshots preserved if Product renamed later | Draft line `Sofa (SOFA-01)` | 1. Admin renames product to `Luxury Sofa`.<br>2. Inspect existing Sent/Draft line. | Snapshot retains `Executive Sofa` at time of line creation (`Section 6.3`). |
| `TC-CRM-QUO-019` | Send eligible Draft (`<= 1,00,000`) succeeds immediately | Draft `63,000` with 2 lines | 1. Click `Send`. | `Status = Sent`, `SentAt` & `SentBy` populated, `ValidUntil = SentAt + 15 days`. |
| `TC-CRM-QUO-020` | Send supports `Idempotency-Key` retry (`FR-ACC-008`, `NFR-06`) | Draft `63,000` | 1. Send with `Idempotency-Key: K1`.<br>2. Retry identical Send with `K1`.<br>3. Reuse `K1` on a different quotation. | 1st succeeds; 2nd returns original Sent result; 3rd fails `409 IDEMPOTENCY_KEY_REUSED`. |
| `TC-CRM-QUO-021` | Very large line total (`decimal(18,2)`) calculates without overflow | High price × high qty (e.g. `99,99,999.99 × 10`) | 1. Add line and verify total. | Exact `decimal(18,2)` calculation and lakh formatting. |
| `TC-CRM-QUO-022` | Salesperson B cannot add/edit/delete lines on Salesperson A's Draft | A's Draft | 1. B calls `POST/PATCH/DELETE` lines on A's quotation. | `404 RESOURCE_NOT_FOUND`. |

---

### Suite 04: Quotation Lifecycle, Immutability, Versioning, Discard & Withdraw (`FR-LIFE-001`–`012`, `AT-LIFE-01`–`08`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-LIFE-001` | Sent Quotation is immutable — Edit Line Quantity rejected (`AT-QUO-11`) | Sent quotation v1 | 1. Verify Edit/Remove line buttons hidden in UI.<br>2. Call `PATCH .../lines/{lineId}` via API. | `409 QUOTATION_NOT_EDITABLE`. |
| `TC-CRM-LIFE-002` | Sent Quotation is immutable — Add/Delete Line & Refresh Prices rejected (`AT-QUO-12`) | Sent quotation v1 | 1. Call `POST .../lines`, `DELETE .../lines/{id}`, `POST .../refresh-prices`, `PATCH .../quotations/{id}`. | All rejected `409 QUOTATION_NOT_EDITABLE`. |
| `TC-CRM-LIFE-003` | Create New Version from Sent quotation copies lines into new Draft (`AT-LIFE-01`) | Sent v1 (`63,000`) | 1. Click `Create New Version` on v1.<br>2. Inspect v1 and v2. | New `v2` (`Draft`, `NotRequired`) created with copied lines & snapshot prices; `v1` stays `Sent` and untouched. |
| `TC-CRM-LIFE-004` | Version Numbers are sequential and never reused (`AT-LIFE-02`, `FR-LIFE-010`) | v1 `Sent`, v2 `Draft` (or `Discarded`) | 1. Discard v2, then click `Create New Version` from v1. | New version is `v3` (never reuses `v2`). |
| `TC-CRM-LIFE-005` | Deal Detail displays ALL quotation versions with number, status & details (`AT-LIFE-03`, `FR-FIND-005`) | Deal with v1 (`Rejected`), v2 (`Sent`), v3 (`Draft`) | 1. Open Deal detail -> inspect Versions list. | All 3 versions listed with `VersionNumber`, `Status`, `ApprovalStatus`, `TotalAmount`, `SentAt`, `ValidUntil`, and outcome. |
| `TC-CRM-LIFE-006` | Generic status update rejected (`AT-LIFE-04`, `FR-LIFE-008`) | Sent or Draft quotation | 1. Attempt `PATCH` with `status: "Accepted"` or `status: "Sent"`. | Refused (`409` / `400` / ignored — no generic status mutation). |
| `TC-CRM-LIFE-007` | Discard Draft marks Cancelled (`DiscardedDraft`) without hard-deleting (`AT-LIFE-05`, `FR-LIFE-011`) | Draft quotation v2 | 1. Click `Discard Draft`.<br>2. Inspect Deal's Versions list. | v2 remains visible in history with `Status = Cancelled`, `CancelReason = DiscardedDraft`. |
| `TC-CRM-LIFE-008` | Cannot Discard a Sent quotation | Sent quotation v1 | 1. Look for Discard on Sent row; call `POST .../discard` via API. | Hidden in UI; API refuses `409`. |
| `TC-CRM-LIFE-009` | Withdraw Sent quotation without reason rejected (`AT-LIFE-06`) | Sent quotation v1 | 1. Click `Withdraw`, leave reason blank, submit. | `422` validation error (reason required). |
| `TC-CRM-LIFE-010` | Withdraw Sent quotation with reason succeeds & blocks acceptance (`AT-LIFE-07`, `FR-LIFE-012`) | Sent quotation v1 | 1. Withdraw v1 with reason `"Customer requested revision"`.<br>2. Attempt `Accept` on v1. | `Status = Withdrawn`, `WithdrawalReason` saved; subsequent `Accept` returns `409 QUOTATION_NOT_ACCEPTABLE`. |
| `TC-CRM-LIFE-011` | Record Customer Rejection on Sent quotation with note (`FR-REJ-001`) | Sent quotation v1 | 1. Click `Record Rejection` -> enter note `"Price above budget"` -> submit.<br>2. Attempt `Accept` on v1. | `Status = Rejected`, `RejectedAt`, `RejectedBy`, `RejectionNote` saved; subsequent `Accept` returns `409 QUOTATION_NOT_ACCEPTABLE` (`AT-LIFE-08`). |
| `TC-CRM-LIFE-012` | Record Customer Rejection with blank note rejected | Sent quotation v1 | 1. Submit Reject with empty `RejectionNote`. | `422` validation error. |
| `TC-CRM-LIFE-013` | Rejected, Expired, Withdrawn, Cancelled, Accepted are all final (`Section 9.2`) | One quotation in each final state | 1. Attempt Send, Edit, Withdraw, Reject, Discard on each. | All refused; only `Create New Version` is allowed (when Deal is still `Open`). |
| `TC-CRM-LIFE-014` | Sales Director can record Rejection or Withdrawal on any Open deal | Sent quote owned by A | 1. As Director, record customer rejection on A's Sent quote. | Allowed per `Section 5.2` and audited with Director as actor. |
| `TC-CRM-LIFE-015` | Multiple Sent versions can coexist on an Open Deal until one is accepted | Open Deal | 1. Send v1, create v2, send v2. | Both v1 and v2 are `Sent` simultaneously (`AT-ACC-01` setup). |
| `TC-CRM-LIFE-016` | Creating New Version from an old Rejected/Expired version copies its snapshot lines | Expired v1 (`60,000`); Price List now `65,000` | 1. Create v2 from v1 and inspect prices. | Copied lines exist in Draft v2 and can be reviewed/refreshed explicitly before sending. |
| `TC-CRM-LIFE-017` | Quotation Lifecycle History endpoint/tab shows every state transition (`Section 10.3`) | Quotation transitioned `Draft -> Approved -> Sent -> Withdrawn` | 1. Open Quotation History tab (`/history`). | Displays complete chronological lifecycle events with actor & time. |
| `TC-CRM-LIFE-018` | Quotation List / Search supports server-side paging (`NFR-09`) | 60+ quotations | 1. Open Quotations list and page through results. | Server-side paging (default <= 50, max <= 200). |

---

### Suite 05: High-Value Approval (> `৳1,00,000`), `ContentHash` Binding & Separation of Duties (`FR-APP-001`–`010`, `AT-APP-01`–`12`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-APP-001` | Exactly `৳1,00,000` does NOT require approval (`AT-APP-01`, `BR-10`, `E-17`) | Draft totaling `100,000.00 BDT` | 1. Inspect `ApprovalStatus` (`NotRequired`).<br>2. Click `Send`. | Sends immediately without Director approval (`Status = Sent`). |
| `TC-CRM-APP-002` | `৳1,00,001` requires Director approval before Send (`AT-APP-02`, `E-17`) | Draft totaling `100,001.00 BDT` | 1. Click `Send` without submitting/approving. | Refused `409 APPROVAL_REQUIRED`; status stays `Draft`. |
| `TC-CRM-APP-003` | Submit > `৳1,00,000` Draft for approval & block Send while `Pending` (`AT-APP-03`) | Draft `1,20,000 BDT` | 1. Click `Submit for Approval`.<br>2. Attempt `Send` while `ApprovalStatus = Pending`. | `ApprovalStatus` becomes `Pending`; appears in Director's Pending Approvals queue; `Send` returns `409 APPROVAL_PENDING`. |
| `TC-CRM-APP-004` | Director approves Pending quotation & Salesperson sends (`AT-APP-04`) | Draft `1,20,000 BDT` submitted by Salesperson A | 1. As Director, open Pending Approvals -> click `Approve` with comment `"OK"`.<br>2. As Salesperson A, click `Send`. | `ApprovalStatus = Approved`; approver, timestamp & comment recorded; `Send` succeeds (`Status = Sent`). |
| `TC-CRM-APP-005` | Lowering approved Draft below threshold (`1,20,000 -> 90,000`) invalidates approval (`AT-APP-05`, `BR-11`) | Approved Draft `1,20,000` | 1. Salesperson edits line quantity lowering total to `90,000`.<br>2. Inspect `ApprovalStatus` and attempt `Send`. | Approval invalidated immediately (stale); `Send` refused or requires re-evaluation per `BR-11` (`AT-APP-05`). |
| `TC-CRM-APP-006` | Raising approved Draft (`1,20,000 -> 1,30,000`) invalidates approval (`AT-APP-06`) | Approved Draft `1,20,000` | 1. Salesperson increases line quantity to `1,30,000`.<br>2. Attempt `Send`. | Approval invalidated; `Send` refused (`409 APPROVAL_REQUIRED` / `APPROVAL_STALE`) until resubmitted and re-approved. |
| `TC-CRM-APP-007` | Changing line mix while keeping exact same total (`1,20,000`) invalidates `ContentHash` approval (`FR-APP-005`) | Approved Draft (`1,20,000`) | 1. Replace product A (`60,000 × 2`) with product B (`30,000 × 4`) = `1,20,000`.<br>2. Attempt `Send`. | `ContentHash` changed -> approval invalidated -> `Send` refused! |
| `TC-CRM-APP-008` | Director rejects approval with comment (`AT-APP-07`) | Pending approval (`1,20,000`) | 1. As Director, click `Reject Approval` with comment `"Reduce margin"`.<br>2. As Salesperson, attempt `Send`. | Status stays `Draft`, `ApprovalStatus = Rejected`, comment visible; `Send` returns `409 APPROVAL_REJECTED`. |
| `TC-CRM-APP-009` | Director rejecting approval without comment refused (`AT-APP-09`) | Pending approval | 1. Submit `Reject Approval` with empty comment. | `422` validation error (`FR-APP-004`). |
| `TC-CRM-APP-010` | Salesperson revises rejected Draft & resubmits — preserves full approval history (`AT-APP-08`, `FR-APP-007`) | Rejected approval record #1 | 1. Edit Draft lines -> click `Submit for Approval` again.<br>2. Director approves record #2. | Creates new approval record #2 (`Approved`); record #1 (`Rejected`) stays preserved in approval history. |
| `TC-CRM-APP-011` | Separation of Duties — Director cannot approve own-created quotation (`AT-APP-10`, `FR-APP-008`) | Director 1 creates Draft > `1,00,000` & submits | 1. As Director 1, attempt `Approve` on own quotation. | Refused `403 APPROVER_IS_CREATOR` (`E-19`). |
| `TC-CRM-APP-012` | Second Director approves Director 1's quotation cleanly (`E-19`) | Director 1 created quote; Director 2 active | 1. As Director 2, approve Director 1's pending quotation. | Succeeds (`Approved`); Director 1 can now send. |
| `TC-CRM-APP-013` | Salesperson cannot call Approve or Reject Approval (`AT-APP-12`) | Pending quotation | 1. As Salesperson A or B, call `/approve` or `/reject-approval`. | Refused `403` (`Section 5.2`). |
| `TC-CRM-APP-014` | Director approves stale `ContentHash` refused (`E-08`, `AT-APP-11`) | Director opens approval for hash `H1`, Salesperson edits to `H2` | 1. Director submits approval passing/targeting `H1` (or Send checks `H1 != H2`). | Refused `409 APPROVAL_STALE`. |
| `TC-CRM-APP-015` | Director Approve supports `Idempotency-Key` (`Section 10.3`) | Pending quotation | 1. Approve with `Idempotency-Key: APP-1`.<br>2. Repeat with `APP-1`. | 1st approves; 2nd replays original approval without duplicate record. |
| `TC-CRM-APP-016` | Submitting <= `1,00,000` Draft for approval handled cleanly | Draft `50,000` | 1. Check if `Submit for Approval` is hidden/disabled or cleanly rejected (`409`/`422`). | No unnecessary `Pending` lock on below-threshold drafts. |
| `TC-CRM-APP-017` | Salesperson does not resubmit after rejection — stays Draft (`E-20`) | Rejected approval | 1. Verify quotation remains `Draft`, never sent, and can be discarded. | Stays `Draft`; can be discarded (`DiscardedDraft`). |
| `TC-CRM-APP-018` | Director Pending Approvals list shows Deal Ref, Customer, Salesperson, Amount & RequestedAt | 3 pending approvals | 1. Open Director Pending Approvals screen. | All pending approvals visible with clear context and one-click review (`NFR-13`). |

---

### Suite 06: 15-Day Validity (`15 × 24h`), Synchronous Expiry & Expiring-Soon Filter (`FR-EXP-001`–`009`, `AT-EXP-01`–`08`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-EXP-001` | `ValidUntil` equals `SentAt + 15 × 24h` in `Asia/Dhaka` (`AT-EXP-01`) | Quotation sent `1 Dec 2026 10:00` Dhaka | 1. Inspect `SentAt` and `ValidUntil` on Quotation detail. | `ValidUntil` displays `16 Dec 2026 10:00` Asia/Dhaka (stored UTC `16 Dec 2026 04:00Z`). |
| `TC-CRM-EXP-002` | Acceptance refused after `ValidUntil` even if expiry job has NOT run (`AT-EXP-02`, `AT-EXP-05`, `FR-EXP-005`) | Sent quote past `ValidUntil`, job not yet run | 1. Click `Accept` with valid evidence. | Refused `409 QUOTATION_EXPIRED`; Deal remains `Open` (`E-09`). |
| `TC-CRM-EXP-003` | Boundary: Accept at `SentAt + 15 days - 1 second` succeeds (`AT-EXP-03`) | Controlled clock / test fixture at `T + 15d - 1s` | 1. Submit `Accept` with evidence at `ValidUntil - 1s`. | Accepted (`Status = Accepted`, Deal `Won`). |
| `TC-CRM-EXP-004` | Boundary: Accept at exact `ValidUntil` (`T + 15 days`) refused (`AT-EXP-04`, `FR-EXP-003`) | Controlled clock / fixture at exact `ValidUntil` | 1. Submit `Accept` at exact `ValidUntil`. | Refused `409 QUOTATION_EXPIRED` ("at or after `ValidUntil`"). |
| `TC-CRM-EXP-005` | Scheduled Expiry Job transitions overdue `Sent` quotes to `Expired` (`FR-EXP-004`) | Sent quote past `ValidUntil` | 1. Run/wait for expiry background job.<br>2. Inspect quotation status & `ExpiredAt`. | `Status = Expired`, `ExpiredAt` populated, audited with `ActorType = System`. |
| `TC-CRM-EXP-006` | Expiry Job is idempotent when run multiple times (`AT-EXP-06`, `FR-EXP-006`, `E-13`) | Overdue quote expired on Run 1 | 1. Trigger expiry job a 2nd time.<br>2. Inspect quotation and audit log. | No state change and no duplicate `Expired` audit rows. |
| `TC-CRM-EXP-007` | Expiry Job does NOT touch `Draft`, `Accepted`, `Rejected`, `Withdrawn`, or `Cancelled` | Quotes in all non-Sent statuses | 1. Run expiry job. | Only overdue `Sent` quotations transition to `Expired`. |
| `TC-CRM-EXP-008` | "Expiring Soon" filter (`days=3`) includes quote with 2 days left (`AT-EXP-07`) | Sent quote with `ValidUntil = now + 2 days` | 1. Open Expiring Soon view / `GET /quotations/expiring?days=3`. | Quote is included in the list. |
| `TC-CRM-EXP-009` | "Expiring Soon" filter (`days=3`) excludes quote with 4 days left (`AT-EXP-08`) | Sent quote with `ValidUntil = now + 4 days` | 1. Open Expiring Soon view (`days=3`). | Quote is excluded from the 3-day list. |
| `TC-CRM-EXP-010` | "Expiring Soon" list enforces Salesperson ownership (`FR-FIND-004`) | Salesperson A & B each have a quote expiring in 2 days | 1. As Salesperson A, open Expiring Soon list. | Only A's expiring quote appears; B's is hidden. |
| `TC-CRM-EXP-011` | Expiry job respects multi-tenant isolation (`Section 4.4`) | Overdue `DEMO` quote + valid `DEMO2` quote | 1. Run expiry job. | Expires `DEMO` quote under `DEMO` tenant audit without affecting `DEMO2`. |
| `TC-CRM-EXP-012` | Quotation expiring while Acceptance modal is open (`E-09`) | User opens Accept dialog at `ValidUntil - 5s`, clicks submit at `ValidUntil + 2s` | 1. Wait 7 seconds, then submit Accept. | Synchronous server check rejects with `409 QUOTATION_EXPIRED`. |
| `TC-CRM-EXP-013` | Rejected/Accepted/Cancelled quotation cannot expire later | Final quotes older than 15 days | 1. Run expiry job. | Statuses stay `Rejected`/`Accepted`/`Cancelled`. |
| `TC-CRM-EXP-014` | Expiry timestamp stored UTC & displayed `Asia/Dhaka` (`FR-EXP-009`) | Expired quote | 1. Compare UI display vs API UTC timestamp. | Exact +6h offset. |

---

### Suite 07: Acceptance, Atomic Deal Win, Locking & Idempotency (`FR-ACC-001`–`010`, `AT-ACC-01`–`12`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-ACC-001` | Accept Sent quotation wins Deal & cancels Draft/Sent siblings (`AT-ACC-01`, `AT-ACC-02`) | Open Deal with `v1 (Draft)`, `v2 (Sent)`, `v3 (Sent)` | 1. Accept `v2` with evidence ref `"Signed PO #99"` & channel `"Email"`.<br>2. Inspect Deal and all 3 versions. | `v2 = Accepted`; Deal `Stage = Won`, `WonAt` & `WonQuotationId = v2`; `v1` & `v3` both `Cancelled` (`AcceptedOtherVersion`). |
| `TC-CRM-ACC-002` | Acceptance does NOT cancel already-Expired, Rejected, or Withdrawn versions (`AT-ACC-12`) | Open Deal with `v1 (Expired)`, `v2 (Sent)` | 1. Accept `v2` with evidence. | `v2 = Accepted`; `v1` remains `Expired` (not overwritten with `Cancelled`). |
| `TC-CRM-ACC-003` | Acceptance without evidence reference or file rejected (`AT-ACC-03`, `E-25`) | Sent quotation v2 | 1. Click `Accept` leaving both Evidence Reference and File blank. | Refused `422 EVIDENCE_REQUIRED`. |
| `TC-CRM-ACC-004` | Acceptance with uploaded signed file (and/or reference) succeeds (`FR-ACC-002`) | Sent quotation v2 | 1. Upload signed PDF/image (`signed-quote.pdf`) as acceptance evidence and submit. | `Accepted` cleanly; evidence file downloadable only by authorized users (`NFR-04`). |
| `TC-CRM-ACC-005` | Acceptance records actor, timestamp, evidence reference & channel (`AT-ACC-11`, `FR-ACC-009`) | Accepted quotation v2 | 1. Inspect Quotation detail and Audit log. | `AcceptedAt`, `AcceptedBy`, `AcceptanceEvidenceRef`, `AcceptanceChannel` all populated. |
| `TC-CRM-ACC-006` | Atomic Rollback on mid-transaction failure (`AT-ACC-04`, `FR-ACC-006`) | Open Deal (`v1 Sent`, `v2 Sent`), failure injected before sibling cancel | 1. Execute Accept on `v2` during simulated failure. | Full rollback: Deal remains `Open`, `v1` & `v2` remain `Sent`; zero partial state. |
| `TC-CRM-ACC-007` | Concurrent Acceptances on two Sent versions serialize under Deal lock (`AT-ACC-05`, `E-10`) | Open Deal with `v1 (Sent)` and `v2 (Sent)` | 1. Fire simultaneous `Accept` on `v1` and `v2`. | Exactly one succeeds (`200`); the loser receives `409 DEAL_ALREADY_CLOSED`. |
| `TC-CRM-ACC-008` | Acceptance Idempotency retry returns original success (`AT-ACC-06`, `E-12`) | Sent `v2` | 1. Accept `v2` with `Idempotency-Key: ACC-1`.<br>2. Retry identical request with `ACC-1`. | 1st wins deal; 2nd returns original success without duplicate win audit event. |
| `TC-CRM-ACC-009` | Reusing `Idempotency-Key` for a DIFFERENT quotation refused (`AT-ACC-07`) | `ACC-1` used for `v2` | 1. Call Accept on `v1` with `Idempotency-Key: ACC-1`. | Refused `409 IDEMPOTENCY_KEY_REUSED`. |
| `TC-CRM-ACC-010` | Accepting another version on an already-Won Deal refused (`AT-ACC-08`) | Won Deal | 1. Attempt Accept on any version of that Deal. | Refused `409 DEAL_ALREADY_CLOSED`. |
| `TC-CRM-ACC-011` | Accepting a Draft, Rejected, Withdrawn, or Cancelled quotation refused (`FR-ACC-001`) | Draft `v1` | 1. Attempt `Accept` on Draft `v1`. | Refused `409 QUOTATION_NOT_ACCEPTABLE`. |
| `TC-CRM-ACC-012` | Salesperson B cannot accept Salesperson A's quotation | A's Sent quotation | 1. As B, call `POST .../accept`. | `404 RESOURCE_NOT_FOUND`. |
| `TC-CRM-ACC-013` | Director can record acceptance on any Open deal (`Section 5.2`) | A's Sent quotation | 1. As Director, record acceptance with evidence. | Allowed; `AcceptedBy` records Director. |
| `TC-CRM-ACC-014` | All audit rows from Acceptance (Accepted + Won + Cancellations) share one `CorrelationId` (`AT-AUD-03`) | Deal with `v1 (Sent)` and `v2 (Sent)` | 1. Accept `v2`.<br>2. Inspect audit events. | Accepted, Deal Won, and `v1` Cancelled rows share the same `CorrelationId`. |
| `TC-CRM-ACC-015` | Disallowed evidence file extension (`.exe`) rejected | Accept modal | 1. Upload `payload.exe` as evidence. | Rejected cleanly (`415` / `422`). |
| `TC-CRM-ACC-016` | Evidence file download blocked for unauthorized users (`NFR-04`) | Accepted quote in `DEMO` | 1. Salesperson B (other owner) and `DEMO2` user attempt downloading A's evidence file. | `404 RESOURCE_NOT_FOUND`. |
| `TC-CRM-ACC-017` | Acceptance after threshold setting increased still accepts valid Sent quote | Quote Sent when `<= 1,00,000` | 1. Accept valid Sent quote. | Accepted cleanly. |
| `TC-CRM-ACC-018` | Accepting a quotation with `0.00` or fractional paisa total updates Won value accurately | Sent quote `63,250.75` | 1. Accept -> check Deal & Dashboard won value. | Exact `63,250.75` reflected. |

---

### Suite 08: Deal Lost, Controlled Reasons, Finality & Concurrent Race (`FR-REJ-001`–`006`, `AT-LOST-01`–`04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-LOST-001` | Mark Open Deal Lost with controlled reason withdraws Sent & cancels Drafts (`AT-LOST-01`, `E-21`) | Open Deal with `v1 (Sent)` and `v2 (Draft)` | 1. Click `Mark Lost` -> select `PriceTooHigh` -> submit.<br>2. Inspect Deal and both versions. | Deal `Stage = Lost`, `LostAt`, `LostBy`, `LostReasonCode = PriceTooHigh`; `v1 = Withdrawn (DealLost)`; `v2 = Cancelled (DealLost)` in one transaction. |
| `TC-CRM-LOST-002` | Mark Lost with blank/missing reason refused (`AT-DEAL-07`, `FR-REJ-003`) | Open Deal | 1. Submit `Mark Lost` with empty `LostReasonCode`. | `422 LOST_REASON_REQUIRED`; Deal remains `Open`. |
| `TC-CRM-LOST-003` | Mark Lost with `Other` requires free-text explanation (`AT-LOST-04`, `FR-REJ-002`) | Open Deal | 1. Select `Other`, leave text blank -> submit.<br>2. Enter `"Client merged"` -> submit. | Blank fails `422`; with text succeeds and saves `LostReasonText`. |
| `TC-CRM-LOST-004` | Lost Deal is final — Reopen refused (`AT-LOST-03`, `FR-REJ-004`, `E-22`) | Lost Deal | 1. Check UI has no Reopen button; call reopen / `PATCH stage=Open`. | Refused `409 REOPEN_NOT_ALLOWED`. |
| `TC-CRM-LOST-005` | Cannot create new quotation version on a Lost Deal (`AT-LOST-02`) | Lost Deal | 1. Attempt `Create Quotation` or `Create New Version`. | Refused `409 DEAL_ALREADY_CLOSED`. |
| `TC-CRM-LOST-006` | Cannot accept any quotation on a Lost Deal (`AT-ACC-09`) | Lost Deal | 1. Attempt `Accept` on `v1`. | Refused `409 DEAL_ALREADY_CLOSED` / `QUOTATION_NOT_ACCEPTABLE`. |
| `TC-CRM-LOST-007` | Concurrent `Mark Lost` and `Accept` serialize under Deal lock (`AT-ACC-10`, `FR-ACC-010`, `E-11`) | Open Deal with Sent `v1` | 1. Submit `Mark Lost` and `Accept v1` simultaneously. | Exactly one commits (`Won` or `Lost`); the other fails `409 DEAL_ALREADY_CLOSED`. |
| `TC-CRM-LOST-008` | Cannot mark an already-Won Deal as Lost | Won Deal | 1. Attempt `Mark Lost` on Won Deal. | Refused `409 DEAL_ALREADY_CLOSED`. |
| `TC-CRM-LOST-009` | Cannot mark an already-Lost Deal as Lost again | Lost Deal | 1. Attempt `Mark Lost` again with different reason. | Refused `409 DEAL_ALREADY_CLOSED`; original `LostAt` & reason preserved. |
| `TC-CRM-LOST-010` | All 5 controlled `LostReasonCode` values selectable (`PriceTooHigh`, `CustomerChoseCompetitor`, `ProjectPostponed`, `NoResponse`, `Other`) | Open Deal | 1. Inspect `Mark Lost` dropdown options. | All 5 controlled codes present and localized in `bn-BD`/`en`. |
| `TC-CRM-LOST-011` | Salesperson B cannot mark Salesperson A's Deal Lost | A's Open Deal | 1. As B, call `POST .../mark-lost`. | `404 RESOURCE_NOT_FOUND`. |
| `TC-CRM-LOST-012` | Director can mark any Open Deal Lost with reason (`Section 5.2`) | A's Open Deal | 1. As Director, mark A's Deal Lost with `NoResponse`. | Succeeds; `LostBy` records Director. |

---

### Suite 09: Director Monthly Dashboard & Reporting Definitions (`FR-DASH-001`–`008`, `AT-DASH-01`–`06`, `Section 15`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-DASH-001` | Seed December Scenario exact totals (`AT-DASH-01`, `Section 15`) | Seed December data: 7 won (`৳4,20,000`), 18 sent, 7 accepted | 1. As Director, open Director Dashboard for December (`YYYY-12`). | Shows Deals Won = `7`, Total Won Value = `৳4,20,000`, Accepted of Sent = `7 of 18`. |
| `TC-CRM-DASH-002` | Won Value uses `WonQuotationId.TotalAmount`, NEVER `Deal.ExpectedAmount` (`Section 6.1`, `15`) | Deal Expected `5,00,000`; Accepted Quote `1,20,000` | 1. Check Director Dashboard Total Won Value. | Adds `1,20,000` (not `5,00,000`). |
| `TC-CRM-DASH-003` | `Asia/Dhaka` Month Boundary (`30 Nov 23:30 UTC` = `1 Dec 05:30 Dhaka`) (`AT-DASH-02`, `E-16`) | Deal won at `30 Nov 2026 23:30 UTC` | 1. View November dashboard vs December dashboard. | Counted in **December**, NOT November (`FR-DASH-008`). |
| `TC-CRM-DASH-004` | Quotation sent in Nov & accepted in Dec (`AT-DASH-03`) | Quote `Q1` `SentAt` in Nov, `AcceptedAt` in Dec | 1. View December dashboard `Accepted of Sent`. | Counted in December `Accepted` (`AcceptedAt`), NOT in December `Sent` (`SentAt`). |
| `TC-CRM-DASH-005` | Sent quotation later Rejected/Expired/Withdrawn still counts in month's `Sent` total (`Section 15`) | Quote sent in Dec, later Rejected in Dec | 1. View December dashboard `Sent` count. | Remains included in December `Sent` count ("regardless of later status"). |
| `TC-CRM-DASH-006` | Same-month ratio clearly labelled as same-month ratio, not cohort conversion (`FR-DASH-004`) | Director Dashboard | 1. Inspect percentage label next to `7 of 18`. | Explicitly labelled as same-month ratio (`38.9%` same-month ratio) with caveat/clarity. |
| `TC-CRM-DASH-007` | Outstanding Pipeline sums only Sent, unexpired quotations (`AT-DASH-06`, `FR-DASH-005`) | 2 Sent unexpired (`1,00,000`), 1 Sent overdue, 1 Draft (`50,000`) | 1. Inspect `Outstanding Pipeline` card on Director Dashboard. | Shows `৳1,00,000` (excludes overdue Sent and Draft). |
| `TC-CRM-DASH-008` | Lost Deals this month grouped by `LostReasonCode` (`AT-DASH-05`, `FR-DASH-006`) | 2 `PriceTooHigh`, 1 `NoResponse` lost in month | 1. Inspect `Lost Deals by Reason` breakdown. | Displays `PriceTooHigh: 2`, `NoResponse: 1`. |
| `TC-CRM-DASH-009` | Drill-down from every KPI to underlying Deals/Quotations (`FR-DASH-007`) | Seeded month data | 1. Click each KPI (`Deals Won`, `Accepted`, `Sent`, `Outstanding Pipeline`, `Lost`). | Navigates/opens filtered list showing the exact underlying records matching the KPI count. |
| `TC-CRM-DASH-010` | Salesperson blocked from Director Dashboard & Drill-down (`AT-DASH-04`, `AT-SEC-05`) | Signed in as Salesperson A | 1. Call `/dashboard/director` and `/dashboard/director/drill`. | Refused `403`. |
| `TC-CRM-DASH-011` | Month picker switches cleanly between months (`YYYY-MM`) | Data in Nov & Dec | 1. Switch month filter from Dec to Nov and back. | All figures recalculate accurately for the selected Dhaka calendar month. |
| `TC-CRM-DASH-012` | Empty month displays clean zeroes (`0`, `৳0`, `0 of 0`) without errors | Future empty month | 1. Select future month. | Clean zeroes, no division-by-zero (`NaN%`) error. |
| `TC-CRM-DASH-013` | Invalid month format rejected (`422`) | Director | 1. Call `?month=2026-13` or `bad`. | `422` validation error. |
| `TC-CRM-DASH-014` | Director Dashboard never leaks another tenant's figures (`Section 4.4`) | Won deals in `DEMO` and `DEMO2` | 1. Compare `DEMO` Director Dashboard vs `DEMO2` Director Dashboard. | Strictly isolated per tenant. |

---

### Suite 10: Printable Quotation PDF (`FR-PDF-001`–`004`, `AT-PDF-01`–`03`, `NFR-04`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-PDF-001` | Draft Quotation PDF shows `DRAFT` watermark (`AT-PDF-01`, `FR-PDF-001`) | Draft quotation | 1. Click `Preview / Download PDF` on Draft. | Generates PDF with visible `DRAFT` watermark. |
| `TC-CRM-PDF-002` | Sent Quotation PDF has NO `DRAFT` watermark & displays all required fields (`FR-PDF-002`) | Sent quotation | 1. Download PDF for Sent quotation.<br>2. Inspect content. | Shows Company Name, Deal Ref, Version, Sent Date & `ValidUntil` (`Asia/Dhaka`), Customer, Lines, Quantities, Unit Prices, Totals, and Settings Terms text. |
| `TC-CRM-PDF-003` | PDF uses stored snapshot prices after Price List changes (`AT-PDF-02`, `FR-PDF-003`) | Sent quote (`Sofa @ 60,000`); Price List later `65,000` | 1. Generate PDF after price list update. | PDF still prints `60,000` and original total. |
| `TC-CRM-PDF-004` | Stored PDF `ContentHash` matches subsequent regeneration (`AT-PDF-03`, `FR-PDF-004`) | Sent quotation | 1. Download PDF twice and verify stored hash metadata. | Hash matches identically across downloads. |
| `TC-CRM-PDF-005` | PDF renders Bangla UTF-8 text cleanly (Customer/Product/Terms) (`AMD-02`) | Quote with Bangla Customer & Product names in `bn-BD` | 1. Switch to `বাংলা` and download PDF. | Renders crisp Bangla conjuncts (`ক্ষ`, `জ্ঞ`) with embedded font—zero `□□□` tofu boxes. |
| `TC-CRM-PDF-006` | PDF for `Accepted`, `Rejected`, `Expired`, `Withdrawn`, `Cancelled` versions | Versions in later states | 1. Download PDF for `Accepted` & `Expired` versions. | Downloads cleanly showing stored snapshot and status. |
| `TC-CRM-PDF-007` | Salesperson B cannot download Salesperson A's quotation PDF (`AT-SEC-03`) | A's quotation | 1. As B, request `GET /quotations/{id}/pdf`. | `404 RESOURCE_NOT_FOUND`. |
| `TC-CRM-PDF-008` | Unauthenticated user cannot download PDF (`NFR-04`) | No auth token | 1. Request `/quotations/{id}/pdf` directly. | `401 Unauthorized`. |
| `TC-CRM-PDF-009` | Cross-tenant user cannot download PDF (`Section 4.4`) | `DEMO` quotation | 1. `DEMO2` requests `DEMO` PDF. | `404 RESOURCE_NOT_FOUND`. |
| `TC-CRM-PDF-010` | Director can download PDF for any salesperson's quotation | A's Sent quotation | 1. As Director, click `Download PDF`. | `200 application/pdf`. |
| `TC-CRM-PDF-011` | PDF displays `৳` BDT lakh formatting (`৳1,00,000`) | Quote `1,20,000` | 1. Inspect PDF totals. | Formatted cleanly in `BDT` lakh style. |
| `TC-CRM-PDF-012` | PDF download on non-existent quotation ID returns `404` | Random GUID | 1. Request `/quotations/{random}/pdf`. | `404 RESOURCE_NOT_FOUND`. |

---

### Suite 11: In-App Notifications & Queued Email Outbox (`FR-NOT-001`, `FR-NOT-002`, `FR-EXP-007`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-NOTIF-001` | Approval Requested notifies Director (In-App + Queued Email) | Salesperson submits > `1,00,000` quote | 1. Submit for approval.<br>2. Check Director's In-App Notifications & Email Queue. | In-app notification created for Director; email persisted to queue table (never sent inline). |
| `TC-CRM-NOTIF-002` | Approval Approved/Rejected notifies Salesperson (In-App + Queued Email) | Pending approval | 1. Director approves or rejects.<br>2. Check Salesperson Notifications & Email Queue. | Salesperson receives localized notification and queued email. |
| `TC-CRM-NOTIF-003` | Deal Won notifies Salesperson & Director | Sent quote accepted | 1. Accept quotation.<br>2. Check Notifications & Email Queue. | Deal Won notification & queued email created. |
| `TC-CRM-NOTIF-004` | Expiry Approaching (3 days before `ValidUntil`) notifies Salesperson (`FR-EXP-007`) | Sent quote with `ValidUntil = now + 2.5 days` | 1. Run expiry/reminder job.<br>2. Check Salesperson notifications & queue. | Approaching-expiry reminder sent once (no duplicate spam on repeat job runs). |
| `TC-CRM-NOTIF-005` | Queued CRM emails dispatch via scheduled 60s worker (`AMD-03`) | Capture mail sink | 1. Trigger CRM notification email.<br>2. Wait across 60s dispatch cycle. | Transitions `Queued -> Sent` via background dispatcher. |
| `TC-CRM-NOTIF-006` | Failed CRM email retries and moves to `DeadLettered` (`FR-NOT-002`) | Failing SMTP config | 1. Exhaust `MaxAttempts`. | Retries with backoff and transitions to `DeadLettered`. |
| `TC-CRM-NOTIF-007` | CRM email templates support `bn-BD` & `en` recipient locale | Recipient preferred locale `bn-BD` | 1. Trigger approval/win notification. | Queued email snapshots `bn-BD` localized subject/body. |
| `TC-CRM-NOTIF-008` | Non-owner Salesperson B does NOT receive Salesperson A's deal notifications | A submits/wins deal | 1. Inspect B's notifications. | Zero notifications for A's deals. |
| `TC-CRM-NOTIF-009` | Cross-tenant CRM notifications isolated | `DEMO` deal won | 1. Check `DEMO2` notifications & email queue. | Zero cross-tenant leak. |
| `TC-CRM-NOTIF-010` | Notification failure does not break Deal/Acceptance transaction if outbox is transactional | Healthy DB | 1. Accept quote and verify both Won state and queued notification persist cleanly. | Atomic consistency without partial state. |

---

### Suite 12: Audit History & Immutability (`FR-AUD-001`–`006`, `AT-AUD-01`–`03`, `NFR-08`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-AUD-001` | Deal Create, Update & Reassign recorded with actor, UTC time & before/after (`AT-AUD-01`) | Deal created, updated (`ExpectedAmount`), reassigned | 1. Open Deal Audit History (`/deals/{id}/audit`). | Shows `Created`, `Updated` (`OldValue`/`NewValue`), and `Reassigned` with actor & UTC timestamp. |
| `TC-CRM-AUD-002` | Quotation Create, Line Add/Edit/Remove & Send audited (`FR-AUD-002`) | Draft edited & sent | 1. Open Quotation Audit History (`/quotations/{id}/audit`). | Every draft mutation and Send event logged with actor & time. |
| `TC-CRM-AUD-003` | Approval Request, Approve & Reject Approval audited | Resubmitted quote | 1. Inspect audit trail. | Both approval request and decision rows present with actor & comment. |
| `TC-CRM-AUD-004` | Acceptance, Deal Won & Other-Version Cancellations share `CorrelationId` (`AT-AUD-03`) | Accept `v2` cancelling `v1` | 1. Inspect audit rows for Deal & both versions. | All rows from the single acceptance request share identical `CorrelationId` (`FR-AUD-006`). |
| `TC-CRM-AUD-005` | Deal Lost, Sent Withdrawal & Draft Cancellation audited | Mark Deal Lost | 1. Inspect Deal & Quotation audit trails. | Lost reason, Sent withdrawal (`DealLost`), and Draft cancellation (`DealLost`) recorded. |
| `TC-CRM-AUD-006` | System Expiry Job records `ActorType = System` (`FR-AUD-003`) | Quote expired by job | 1. Inspect audit row for `Expired`. | Clearly attributed to `System` process. |
| `TC-CRM-AUD-007` | Audit rows are append-only — Update/Delete refused (`AT-AUD-02`, `FR-AUD-004`) | Existing audit row | 1. Verify UI has no Edit/Delete; attempt `PUT/PATCH/DELETE` via API. | Refused (`405`/`403`); audit history intact. |
| `TC-CRM-AUD-008` | Salesperson A cannot read Audit History of Salesperson B's Deal or Quotation | B's Deal & Quote | 1. As A, request `/deals/{B}/audit` and `/quotations/{B}/audit`. | `404 RESOURCE_NOT_FOUND`. |
| `TC-CRM-AUD-009` | Sales Director can view Audit History across all tenant deals (`Section 5.2`) | Deals of A & B | 1. As Director, view audit on A's and B's deals. | Allowed (`200`). |
| `TC-CRM-AUD-010` | Admin (non-sales) cannot read Deal/Quotation audit details (`Section 5.2`) | Admin without sales role | 1. Attempt `/deals/{id}/audit`. | Denied (`403`). |
| `TC-CRM-AUD-011` | Failed/rejected action (e.g. `409` or `422`) does NOT write false state-change audit | Failed `Accept` on expired quote | 1. Attempt invalid Accept -> inspect Deal/Quote audit. | No false `Accepted` or `Won` audit row written (`NFR-08`). |
| `TC-CRM-AUD-012` | Audit list paginates server-side for active deals/quotations | 60+ audit events on one deal | 1. Page through Deal audit history. | Clean server-side pagination. |

---

### Suite 13: Ownership (`404`), Role (`403`), Multi-Tenant Isolation, Security & Out-of-Scope (`4.2`, `4.4`, `NFR-01`–`03`, `AT-SEC-01`–`07`)

| ID | Scenario | Preconditions | Steps | Expected Result |
|---|---|---|---|---|
| `TC-CRM-SEC-001` | Salesperson A blocked from Salesperson B's Quotation (`404`) (`AT-SEC-01`) | B's quotation ID | 1. As A, request `GET /quotations/{B_quoteId}`. | `404 RESOURCE_NOT_FOUND` (not `403`). |
| `TC-CRM-SEC-002` | Salesperson A listing/searching quotations excludes B's (`AT-SEC-02`) | Quotes owned by A & B | 1. As A, list/search quotations. | Only A's quotations returned. |
| `TC-CRM-SEC-003` | Guessed sequential/random IDs always return identical `404` (`AT-SEC-07`, `E-14`) | Missing ID vs B's ID | 1. Compare status code & error body for missing ID vs B's ID. | Identical `404 RESOURCE_NOT_FOUND` — zero existence enumeration. |
| `TC-CRM-SEC-004` | All CRM endpoints reject unauthenticated requests (`401`) (`AT-SEC-04`, `NFR-01`) | No auth token | 1. Call Deals, Quotations, Approvals, Dashboard, PDF, Reference, Audit without token. | Every endpoint returns `401`. |
| `TC-CRM-SEC-005` | Multi-Tenant Isolation: `DEMO2` cannot read or mutate `DEMO` Deals/Quotations (`Section 4.4`, `E-15`) | `DEMO` Deal/Quotation/PDF/Evidence IDs | 1. As `DEMO2` Sales Director, request `DEMO` IDs. | `404 RESOURCE_NOT_FOUND` everywhere. |
| `TC-CRM-SEC-006` | Spoofed `X-Tenant-Id` header on CRM endpoints rejected (`Section 4.4`) | Signed into `DEMO` | 1. Send `X-Tenant-Id: <DEMO2_Id>` on CRM requests. | Rejected `403 TENANT_MISMATCH`. |
| `TC-CRM-SEC-007` | Cross-tenant Customer / Product / PriceList reference rejected on Deal/Line create | `DEMO2` Customer/Product ID | 1. From `DEMO`, create Deal with `DEMO2` CustomerId or Line with `DEMO2` ProductId. | Rejected (`404` / `422`), never links foreign tenant master data. |
| `TC-CRM-SEC-008` | Stored & Reflected XSS payloads neutralized across CRM inputs (`NFR-03`) | Deal Title, Notes, Rejection Note, Customer Name, Evidence Ref | 1. Submit `<script>alert(1)</script>` and `<img src=x onerror=alert(1)>`.<br>2. View in UI & PDF. | Rendered safely as escaped text; zero JS execution. |
| `TC-CRM-SEC-009` | SQL injection payloads in Deal/Customer search & filters neutralized (`NFR-03`) | Search & filter inputs | 1. Submit `' OR 1=1; --` in search and filter fields. | Parameterized safely; zero SQL errors or extra rows. |
| `TC-CRM-SEC-010` | No sensitive customer PII beyond name/contact in logs (`NFR-15`) | Run CRM flows & inspect Event Logs / Server logs | 1. Inspect `/event-logs` and error responses. | Zero tokens, passwords, or sensitive payloads logged. |
| `TC-CRM-SEC-011` | HTTPS enforced; HTTP redirects or blocked (`NFR-03`) | Deployed URL | 1. Request `http://` CRM endpoints. | Redirects to `https://` or rejects insecure transport. |
| `TC-CRM-SEC-012` | Out-of-scope Invoices / Payments / Delivery / Stock routes do not exist (`Section 4.2`, `18`) | Running API & UI | 1. Verify no CRM invoice, payment, delivery, stock, discount, or tax endpoints/fields exist. | Absent (`404`). |
| `TC-CRM-SEC-013` | `Discount` or `Tax` fields sent in API payload are ignored or rejected (`Section 4.2`) | Add Line / Create Quote payload | 1. Send `discountPercent: 10`, `taxRate: 15`. | Server refuses or ignores them; `TotalAmount = sum(Quantity × UnitPriceSnapshot)`. |
| `TC-CRM-SEC-014` | Non-BDT currency override in API payload rejected (`OQ-10`, `Section 6.2`) | Create Quotation payload | 1. Send `currency: "USD"`. | Rejected `422` or enforced as `BDT`. |
| `TC-CRM-SEC-015` | Malformed JSON body on CRM write endpoints returns structured `400`/`422` (`NFR-03`) | `POST /deals` | 1. Send `{bad`. | Clean JSON error, no stack trace. |
| `TC-CRM-SEC-016` | Inactive / Suspended user token immediately blocked on CRM endpoints | Salesperson A suspended | 1. Suspend A, then A attempts Deal/Quotation action. | Rejected `401`/`403`. |
| `TC-CRM-SEC-017` | Role change (revoking `SalesDirector` from user) immediately blocks `/approve` & `/dashboard/director` | User demoted from Director to Salesperson | 1. Revoke Director role -> immediately call `/approve`. | Rejected `403` without waiting for token expiry. |
| `TC-CRM-SEC-018` | CRM transactional data is never leaked via shared cache across tenants/users | `DEMO` & `DEMO2` active | 1. Perform Deal/Quote reads & mutations in `DEMO`, then query `DEMO2`. | Zero stale or cross-tenant data returned. |

---

## 4. Recommended Black-Box Execution Order

1. **Pass 1 — Reference Data & Core Happy-Path (`Suites 00`–`04`):** Verify Admin setup (Customers, Products, Price Lists, Settings), Deal creation, Draft quotation line math, price snapshots, explicit price refresh, and Sent immutability.
2. **Pass 2 — High-Value Approval, Expiry & Atomic Outcomes (`Suites 05`–`08`):** Verify `1,00,000` vs `1,00,001` threshold, `ContentHash` invalidation on edit, separation of duties, 15-day (`15 × 24h`) synchronous expiry, atomic Deal `Won` + sibling cancellations, concurrency/idempotency, and `Lost` finality.
3. **Pass 3 — Director Dashboard, PDF, Notifications & Audit (`Suites 09`–`12`):** Verify the December seed figures (`7`, `৳4,20,000`, `7 of 18`), `Asia/Dhaka` month boundaries, drill-downs, PDF `DRAFT` watermark & snapshot fidelity, queued emails, and append-only correlation-linked audit rows.
4. **Pass 4 — Security, Ownership, Multi-Tenancy & Out-of-Scope Audit (`Suite 13`):** Verify `404` ownership isolation, `403` role guards, `DEMO` vs `DEMO2` tenant isolation, and absence of out-of-scope features (`discounts`, `taxes`, `invoices`, `payments`, `delivery`, `stock`).
