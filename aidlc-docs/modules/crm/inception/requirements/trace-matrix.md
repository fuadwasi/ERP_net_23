# CRM Module Traceability Matrix v1

**Date:** 2026-12-19  
**Source:** `docs/CRM_Quotations_Deal_Management_Complete.md` Revision 0.2 + `srs.md` + `decisions.md`  
**Author:** John/Sofia (BMAD)  
**Status:** Draft for Requirements gate verification (pending Product Owner gate approval)  
**Purpose:** Trace all source requirements, business rules, amendments, settings, units, QA checkpoints and named tests.

## 1. Traceability Summary

| Artifact | Count |
|---|---|
| Functional requirements (73 MANDATORY + 26 RECOMMENDED) | 99 |
| Business rules (BR-01..BR-22) + BR-CRM-01..22 | 22 + 22 |
| Non-functional requirements | 16 |
| Acceptance tests | 88 |
| Edge cases | 25 |
| Settings | 9 |
| Business scenarios (spec C.5) | 9 |
| Amendments traced | AMD-01, AMD-02, AMD-03, AMD-04, AMD-05 |

## 2. Functional Requirement -> Unit -> Named Test Mapping
| FR ID | Priority | Implementation unit | Planned named test(s) |
|---|---|---|---|
| FR-DEAL-001 | MANDATORY | U-CRM-02 | `FR_DEAL_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-002 | MANDATORY | U-CRM-02 | `FR_DEAL_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-003 | MANDATORY | U-CRM-02 | `FR_DEAL_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-004 | MANDATORY | U-CRM-02 | `FR_DEAL_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-005 | MANDATORY | U-CRM-02 | `FR_DEAL_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-006 | MANDATORY | U-CRM-02 | `FR_DEAL_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-007 | MANDATORY | U-CRM-02 | `FR_DEAL_007_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-008 | MANDATORY | U-CRM-02 | `FR_DEAL_008_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-009 | MANDATORY | U-CRM-02 | `FR_DEAL_009_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-010 | RECOMMENDED | U-CRM-02 | `FR_DEAL_010_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DEAL-011 | RECOMMENDED | U-CRM-02 | `FR_DEAL_011_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-001 | MANDATORY | U-CRM-02 | `FR_QUO_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-002 | MANDATORY | U-CRM-02 | `FR_QUO_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-003 | MANDATORY | U-CRM-02 | `FR_QUO_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-004 | MANDATORY | U-CRM-02 | `FR_QUO_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-005 | MANDATORY | U-CRM-02 | `FR_QUO_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-006 | MANDATORY | U-CRM-02 | `FR_QUO_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-007 | MANDATORY | U-CRM-02 | `FR_QUO_007_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-008 | MANDATORY | U-CRM-02 | `FR_QUO_008_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-009 | MANDATORY | U-CRM-02 | `FR_QUO_009_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-010 | MANDATORY | U-CRM-02 | `FR_QUO_010_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-011 | MANDATORY | U-CRM-02 | `FR_QUO_011_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-012 | MANDATORY | U-CRM-02 | `FR_QUO_012_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-013 | MANDATORY | U-CRM-02 | `FR_QUO_013_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-014 | RECOMMENDED | U-CRM-02 | `FR_QUO_014_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-QUO-015 | RECOMMENDED | U-CRM-02 | `FR_QUO_015_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-001 | MANDATORY | U-CRM-02 | `FR_LIFE_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-002 | MANDATORY | U-CRM-02 | `FR_LIFE_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-003 | MANDATORY | U-CRM-02 | `FR_LIFE_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-004 | MANDATORY | U-CRM-02 | `FR_LIFE_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-005 | MANDATORY | U-CRM-02 | `FR_LIFE_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-006 | MANDATORY | U-CRM-03 | `FR_LIFE_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-007 | MANDATORY | U-CRM-03 | `FR_LIFE_007_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-008 | MANDATORY | U-CRM-03 | `FR_LIFE_008_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-009 | RECOMMENDED | U-CRM-03 | `FR_LIFE_009_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-010 | RECOMMENDED | U-CRM-03 | `FR_LIFE_010_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-011 | RECOMMENDED | U-CRM-03 | `FR_LIFE_011_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-LIFE-012 | RECOMMENDED | U-CRM-03 | `FR_LIFE_012_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-001 | MANDATORY | U-CRM-03 | `FR_APP_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-002 | MANDATORY | U-CRM-03 | `FR_APP_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-003 | MANDATORY | U-CRM-03 | `FR_APP_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-004 | MANDATORY | U-CRM-03 | `FR_APP_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-005 | MANDATORY | U-CRM-03 | `FR_APP_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-006 | MANDATORY | U-CRM-03 | `FR_APP_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-007 | MANDATORY | U-CRM-03 | `FR_APP_007_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-008 | MANDATORY | U-CRM-03 | `FR_APP_008_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-009 | RECOMMENDED | U-CRM-03 | `FR_APP_009_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-APP-010 | RECOMMENDED | U-CRM-03 | `FR_APP_010_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-001 | MANDATORY | U-CRM-03 | `FR_EXP_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-002 | MANDATORY | U-CRM-03 | `FR_EXP_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-003 | MANDATORY | U-CRM-03 | `FR_EXP_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-004 | MANDATORY | U-CRM-03 | `FR_EXP_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-005 | MANDATORY | U-CRM-03 | `FR_EXP_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-006 | MANDATORY | U-CRM-03 | `FR_EXP_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-007 | RECOMMENDED | U-CRM-03 | `FR_EXP_007_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-008 | RECOMMENDED | U-CRM-03 | `FR_EXP_008_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-EXP-009 | MANDATORY | U-CRM-03 | `FR_EXP_009_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-001 | MANDATORY | U-CRM-04 | `FR_ACC_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-002 | MANDATORY | U-CRM-04 | `FR_ACC_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-003 | MANDATORY | U-CRM-04 | `FR_ACC_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-004 | MANDATORY | U-CRM-04 | `FR_ACC_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-005 | MANDATORY | U-CRM-04 | `FR_ACC_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-006 | MANDATORY | U-CRM-04 | `FR_ACC_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-007 | MANDATORY | U-CRM-04 | `FR_ACC_007_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-008 | MANDATORY | U-CRM-04 | `FR_ACC_008_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-009 | MANDATORY | U-CRM-04 | `FR_ACC_009_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-ACC-010 | MANDATORY | U-CRM-04 | `FR_ACC_010_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-REJ-001 | MANDATORY | U-CRM-04 | `FR_REJ_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-REJ-002 | MANDATORY | U-CRM-04 | `FR_REJ_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-REJ-003 | MANDATORY | U-CRM-04 | `FR_REJ_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-REJ-004 | MANDATORY | U-CRM-04 | `FR_REJ_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-REJ-005 | MANDATORY | U-CRM-04 | `FR_REJ_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-REJ-006 | RECOMMENDED | U-CRM-04 | `FR_REJ_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-FIND-001 | MANDATORY | U-CRM-02 | `FR_FIND_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-FIND-002 | MANDATORY | U-CRM-02 | `FR_FIND_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-FIND-003 | MANDATORY | U-CRM-02 | `FR_FIND_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-FIND-004 | MANDATORY | U-CRM-02 | `FR_FIND_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-FIND-005 | RECOMMENDED | U-CRM-02 | `FR_FIND_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-FIND-006 | RECOMMENDED | U-CRM-02 | `FR_FIND_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DASH-001 | MANDATORY | U-CRM-05 | `FR_DASH_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DASH-002 | MANDATORY | U-CRM-05 | `FR_DASH_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DASH-003 | MANDATORY | U-CRM-05 | `FR_DASH_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DASH-004 | RECOMMENDED | U-CRM-05 | `FR_DASH_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DASH-005 | RECOMMENDED | U-CRM-05 | `FR_DASH_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DASH-006 | RECOMMENDED | U-CRM-05 | `FR_DASH_006_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DASH-007 | RECOMMENDED | U-CRM-05 | `FR_DASH_007_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-DASH-008 | MANDATORY | U-CRM-05 | `FR_DASH_008_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-PDF-001 | RECOMMENDED | U-CRM-05 | `FR_PDF_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-PDF-002 | RECOMMENDED | U-CRM-05 | `FR_PDF_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-PDF-003 | MANDATORY | U-CRM-05 | `FR_PDF_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-PDF-004 | RECOMMENDED | U-CRM-05 | `FR_PDF_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-NOT-001 | RECOMMENDED | U-CRM-05 | `FR_NOT_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-NOT-002 | RECOMMENDED | U-CRM-05 | `FR_NOT_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-AUD-001 | MANDATORY | U-CRM-03/U-CRM-04 | `FR_AUD_001_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-AUD-002 | MANDATORY | U-CRM-03/U-CRM-04 | `FR_AUD_002_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-AUD-003 | MANDATORY | U-CRM-03/U-CRM-04 | `FR_AUD_003_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-AUD-004 | MANDATORY | U-CRM-03/U-CRM-04 | `FR_AUD_004_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-AUD-005 | RECOMMENDED | U-CRM-03/U-CRM-04 | `FR_AUD_005_Unit/RealSqlApi` + matching AT test(s) per category |
| FR-AUD-006 | RECOMMENDED | U-CRM-03/U-CRM-04 | `FR_AUD_006_Unit/RealSqlApi` + matching AT test(s) per category |

## 3. Business Rules -> Tests
| BR | Verified by / named tests |
|---|---|
| BR-01 | AT-DEAL-01, AT-DEAL-02, validation tests |
| BR-02 | AT-DEAL-03, AT-SEC-01..03, AT-SEC-07 |
| BR-03 | AT-QUO-01 + deal/quotation FK schema test |
| BR-04 | AT-QUO-03..05, AT-QUO-14 |
| BR-05 | AT-QUO-02, AT-QUO-06, AT-QUO-07 |
| BR-06 | AT-QUO-08, AT-QUO-09, AT-QUO-10, AT-PDF-02 |
| BR-07 | AT-LIFE-04, AT-QUO-11, AT-QUO-12 |
| BR-08 | AT-LIFE-01, AT-LIFE-02 |
| BR-09 | AT-QUO-01, AT-APP-02 |
| BR-10 | AT-APP-01..04, AT-APP-11 |
| BR-11 | AT-APP-05, AT-APP-06, AT-APP-11 |
| BR-12 | AT-EXP-01..05, AT-EXP-07..08 |
| BR-13 | AT-QUO-11, AT-LIFE-07, AT-LIFE-08, AT-ACC-12 |
| BR-14 | AT-ACC-01, AT-ACC-02, AT-ACC-12 |
| BR-15 | AT-ACC-01..05, rollback/concurrency tests |
| BR-16 | AT-DEAL-09, AT-ACC-01 |
| BR-17 | AT-DEAL-07, AT-DEAL-08, AT-LOST-01 |
| BR-18 | AT-LOST-01..03, AT-ACC-09 |
| BR-19 | AT-AUD-01..03, audit tests |
| BR-20 | AT-DASH-01..06 |
| BR-21 | AT-QUO-08, AT-PDF-02 |
| BR-22 | Settings/BR-22 history test, AT-QUO-08 |

## 4. Business Requirement (BRD BR-CRM) Traceability
| BRD requirement | Source/rule | Implementation unit | Verification/test evidence |
|---|---|---|---|
| BR-CRM-01 | AMD-01/AMD-05; D-CRM-01; spec 4.4 | U-CRM-01 | Module manifest/entitlement + RLS/cross-tenant + architecture tests |
| BR-CRM-02 | BR-01/02; FR-DEAL-001..006; NFR-02 | U-CRM-01/U-CRM-02 | AT-DEAL-01..05, AT-SEC-01..03/07 |
| BR-CRM-03 | BR-03..05; FR-QUO-003..008 | U-CRM-02 | AT-QUO-02..07 |
| BR-CRM-04 | BR-06,21; FR-QUO-005,012..015 | U-CRM-02 | AT-QUO-08..10, AT-PDF-02 |
| BR-CRM-05 | BR-07/08; FR-LIFE-001..012; FR-QUO-010..011 | U-CRM-02/U-CRM-03 | AT-LIFE-01..05, AT-QUO-11..13 |
| BR-CRM-06 | BR-09/10; FR-APP-001..003,009 | U-CRM-03 | AT-APP-01..04,09,11..12 |
| BR-CRM-07 | BR-11; FR-APP-004..008,010 | U-CRM-03 | AT-APP-05..10 |
| BR-CRM-08 | BR-12/13; FR-EXP-001..009; AMD-02 | U-CRM-03 | AT-EXP-01..08, AT-QUO-11..12, AT-LIFE-08 |
| BR-CRM-09 | BR-14..16; FR-ACC-001..010; FR-REJ-005 | U-CRM-04 | AT-ACC-01..12, AT-LOST-01..04 |
| BR-CRM-10 | FR-ACC-008; NFR-06; E-12; D-CRM-17 | U-CRM-04 | AT-ACC-06/07 + idempotency tests |
| BR-CRM-11 | BR-16..18; FR-DEAL-007..009; FR-REJ-001..006 | U-CRM-02/U-CRM-04 | AT-DEAL-07..11, AT-LOST-01..04 |
| BR-CRM-12 | BR-19; FR-AUD-001..006; NFR-08 | U-CRM-03/U-CRM-04 | AT-AUD-01..03 + audit chain tests |
| BR-CRM-13 | BR-20; FR-DASH-001..008; NFR-09,12; AMD-02 | U-CRM-05 | AT-DASH-01..06 |
| BR-CRM-14 | FR-PDF-001..004; NFR-04 | U-CRM-05 | AT-PDF-01..03, AT-SEC-03 |
| BR-CRM-15 | FR-NOT-001..002; AMD-03; NFR-08 | U-CRM-05 | email queue/outbox/architecture no-SMTP tests |
| BR-CRM-16 | FR-FIND-001..006; NFR-09 | U-CRM-02 | AT-DEAL-04..06, paging/ownership/security tests (no caching of deal/quotation transactional data) |
| BR-CRM-17 | BR-22; spec 16.3 settings; FR-APP-009/EXP-008 | U-CRM-01/U-CRM-03 | settings/BR-22 tests |
| BR-CRM-18 | AMD-02; NFR-11,12,16 | U-CRM-06 | Angular i18n/Playwright/PDF tests |
| BR-CRM-19 | spec 4.3; execution plan 9; D-CRM-18 | U-CRM-07 | reference/import/demo seed tests |
| BR-CRM-20 | NFR-01..04; D-CRM-01; AMD-04 cache isolation | U-CRM-01..07 | RLS/cross-tenant/status matrix/cache isolation tests |
| BR-CRM-21 | AMD-05; delivery hygiene rules | all units / P7 | build/test/agy/clean-clone evidence |
| BR-CRM-22 | Module contract; additive migrations | U-CRM-01/U-CRM-07 | module enable/disable + core regression tests |

## 5. Non-Functional -> Evidence
| NFR | Verification approach |
|---|---|
| NFR-01 | 401 auth checks every route; permission/role tests |
| NFR-02 | Ownership 404 matrix AT-SEC-01..03/07; cross-tenant RLS tests |
| NFR-03 | HTTPS headers/config; 422 validation; sanitized errors tests |
| NFR-04 | PDF/evidence authorization tests AT-SEC-03 + upload/download tests |
| NFR-05 | Rollback injection/atomic transaction tests AT-ACC-04 |
| NFR-06 | Idempotency replay/conflict tests AT-ACC-06..07 |
| NFR-07 | Expiry worker rerun idempotency tests AT-EXP-06 |
| NFR-08 | Same-transaction/append-only audit tests AT-AUD-02..03 |
| NFR-09 | Paging default 50/max 200; query/index review |
| NFR-10 | Measured CRM list/dashboard live baseline + p95 report |
| NFR-11 | BDT/lakh formatting unit + UI/PDF tests |
| NFR-12 | UTC storage + Asia/Dhaka conversion/month boundary tests |
| NFR-13 | Blocked action code/message + Director queue UI tests |
| NFR-14 | Responsive/keyboard/accessibility Playwright checks |
| NFR-15 | Log review no PII beyond name/contact; secret scan |
| NFR-16 | Bangla/English resources + UI/PDF/Playwright locale tests |

## 6. Amendment Applicability (AMD-01..AMD-05)
| Amendment | Applicability | Trace/evidence |
|---|---|---|
| AMD-01 | BD/BDT/Asia/Dhaka platform defaults apply; CRM has no HR/payroll/labour-law rule-pack scope | BRD §7.1, SRS §14, BR-CRM-18, platform rules |
| AMD-02 | Bangla bn-BD + English en localization, BDT lakh, Asia/Dhaka display, Unicode/fonts | SRS §1/§12/§14, BR-CRM-18, U-CRM-06, localization/Playwright/PDF tests |
| AMD-03 | Queued-only email via `EmailQueueMessages`, configurable 60s dispatcher, no direct SMTP | SRS §1/§7/§14, BR-CRM-15, U-CRM-05, email queue/architecture tests |
| AMD-04 | Tenant-safe cache via `ICacheService`, versioned keys/invalidation/no secrets/never CRM deals/quotes | SRS §1/§14, BR-CRM-01/BR-CRM-17/BR-CRM-18/BR-CRM-19/BR-CRM-20, settings cache tests/architecture confinement |
| AMD-05 | Mandatory `agy` doc verification after each BMAD batch, evidence + AGY-CRM issue log, gate closure | SRS §13/§14, BR-CRM-21, `aidlc-docs/modules/crm/reviews/agy/` + state/audit |

## 7. Settings Traceability (9 required settings)
| Setting | Initial/default value | Owner/unit | Requirement/test trace |
|---|---|---|---|
| High-value approval threshold | 100000 BDT, strictly above | U-CRM-01/U-CRM-03 | FR-APP-009; BR-10; AT-APP-01/02; settings audit test |
| Quotation validity | 15 days (15×24h) | U-CRM-03 | FR-EXP-001/002; AT-EXP-01..05 |
| Default currency | BDT | U-CRM-01/U-CRM-05 | NFR-11; format/PDF tests |
| Deal stages | Open, Won, Lost | U-CRM-01/U-CRM-02 | FR-DEAL-008; AT-DEAL-09 |
| Cancel reasons | AcceptedOtherVersion, DiscardedDraft, DealLost | U-CRM-04 | FR-ACC-004; AT-LIFE-05; AT-LOST-01 |
| Expiring-soon window | 3 days | U-CRM-03/U-CRM-05 | FR-EXP-007/008; AT-EXP-07/08 |
| Idempotency key lifetime | 30 days | U-CRM-04 | FR-ACC-008; D-CRM-17; idempotency expiry test |
| Default business time zone | Asia/Dhaka | U-CRM-05 | FR-EXP-009; NFR-12; AT-DASH-02/03 |
| PDF terms text | Empty until supplied (setting) | U-CRM-05 | FR-PDF-002; PDF test |

Additional controlled guard: `Crm:Approval:AllowSelfApprovalForSoleDirector` default `false` (optional audited override only with PO approval; not part of the 9 required settings).

## 8. Acceptance Tests AT-* -> Unit/Named Test
| AT ID | Unit / primary suites | Named test / QA evidence |
|---|---|---|
| AT-DEAL-01 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal01_WhenDealCreatedWithExpected80000_Expect201StageOpenDealNumberGenerated` (asserts: 201; stage Open; deal number generated) |
| AT-DEAL-02 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal02_WhenDealCreated_Expect422NamingCustomerId` (asserts: 422 naming customerId) |
| AT-DEAL-03 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal03_WhenSalespersonBRequestsIt_Expect404` (asserts: 404) |
| AT-DEAL-04 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal04_WhenFilterStageOpen_ExpectOnlyOpenDealsReturned` (asserts: Only Open deals returned) |
| AT-DEAL-05 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal05_WhenFilterByCustomer_ExpectOnlyThatCustomerSDeals` (asserts: Only that customer's deals) |
| AT-DEAL-06 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal06_WhenSearchingWithAnotherOwnerSIDInTheQuery_ExpectOnlyOwnDealsNoOtherRows` (asserts: Only own deals; no other rows) |
| AT-DEAL-07 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal07_WhenMarkLostWithEmptyReason_Expect422LOSTREASONREQUIREDStageUnchanged` (asserts: 422 LOST_REASON_REQUIRED; stage unchanged) |
| AT-DEAL-08 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal08_WhenMarkLostWithReasonPriceTooHigh_ExpectLostLostAtLostByReasonSavedAudited` (asserts: Lost; LostAt, LostBy, reason saved; audited) |
| AT-DEAL-09 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal09_WhenPATCHWithStageWon_Expect409DEALWONBYACCEPTANCEONLYNoChange` (asserts: 409 DEAL_WON_BY_ACCEPTANCE_ONLY; no change) |
| AT-DEAL-10 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal10_WhenDirectorReassignsToAnActiveSalespersonWithReason_ExpectOwnerChangedAuditRow` (asserts: Owner changed; audit row) |
| AT-DEAL-11 | U-CRM-02 + U-CRM-06 UI where applicable | `AtDeal11_WhenReassignToAnInactiveSalesperson_Expect422OWNERINACTIVE` (asserts: 422 OWNER_INACTIVE) |
| AT-QUO-01 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo01_WhenDraftCreated_ExpectStatusDraftApprovalStatusNotRequiredVersion1` (asserts: Status Draft; ApprovalStatus NotRequired; version 1) |
| AT-QUO-02 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo02_WhenLineAddedWithQuantity1_Expect201LineTotalEqualsUnitPrice` (asserts: 201; line total equals unit price) |
| AT-QUO-03 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo03_WhenLineQuantity0_Expect422LINEQUANTITYINVALID` (asserts: 422 LINE_QUANTITY_INVALID) |
| AT-QUO-04 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo04_WhenLineQuantityNegative2_Expect422LINEQUANTITYINVALID` (asserts: 422 LINE_QUANTITY_INVALID) |
| AT-QUO-05 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo05_WhenLineQuantityOnePointFive_Expect422LINEQUANTITYINVALID` (asserts: 422 LINE_QUANTITY_INVALID) |
| AT-QUO-06 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo06_WhenTotalsComputed_ExpectLineTotals60000And3000QuotationTotal63000` (asserts: Line totals 60,000 and 3,000; quotation total 63,000) |
| AT-QUO-07 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo07_WhenQuotationSaved_ExpectServerTotal63000ClientValueIgnored` (asserts: Server total 63,000; client value ignored) |
| AT-QUO-08 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo08_WhenPriceListChangedTo65000_ExpectLineStill60000` (asserts: Line still 60,000) |
| AT-QUO-09 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo09_WhenRefreshPricesPreviewedAndApplied_ExpectLine65000OldAndNewShownBeforeApply` (asserts: Line 65,000; old and new shown before apply) |
| AT-QUO-10 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo10_WhenSalespersonSendsUnitPrice1InTheAPI_ExpectRefusedOrIgnoredSnapshotUnchanged` (asserts: Refused or ignored; snapshot unchanged) |
| AT-QUO-11 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo11_WhenEditLineQuantity_Expect409QUOTATIONNOTEDITABLE` (asserts: 409 QUOTATION_NOT_EDITABLE) |
| AT-QUO-12 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo12_WhenEditViaPATCHOnQuotation_Expect409QUOTATIONNOTEDITABLE` (asserts: 409 QUOTATION_NOT_EDITABLE) |
| AT-QUO-13 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo13_WhenSend_Expect422QUOTATIONNOLINES` (asserts: 422 QUOTATION_NO_LINES) |
| AT-QUO-14 | U-CRM-02 + U-CRM-06 UI where applicable | `AtQuo14_WhenQuotationSaved_ExpectLineStoresPriceListIdAndPriceListVersion3` (asserts: Line stores PriceListId and PriceListVersion 3) |
| AT-LIFE-01 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife01_WhenCreateNewVersion_ExpectNewDraftVersion2WithCopiedLinesVersion1Unchanged` (asserts: New Draft version 2 with copied lines; version 1 unchanged) |
| AT-LIFE-02 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife02_WhenCreateAnotherVersion_ExpectVersion3NumbersNeverReused` (asserts: Version 3; numbers never reused) |
| AT-LIFE-03 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife03_WhenListVersionsForDeal_ExpectBothShownWithStatuses` (asserts: Both shown with statuses) |
| AT-LIFE-04 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife04_WhenAnyGenericStatusUpdateAttempted_ExpectRefusedNoGenericRouteExists` (asserts: Refused; no generic route exists) |
| AT-LIFE-05 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife05_WhenDiscard_ExpectStatusCancelledWithReasonDiscardedDraftRowKept` (asserts: Status Cancelled with reason DiscardedDraft; row kept) |
| AT-LIFE-06 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife06_WhenWithdrawWithoutReason_Expect422` (asserts: 422) |
| AT-LIFE-07 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife07_WhenWithdrawWithReason_ExpectWithdrawnCannotBeAcceptedAfterwards` (asserts: Withdrawn; cannot be accepted afterwards) |
| AT-LIFE-08 | U-CRM-02/U-CRM-03 + U-CRM-06 UI where applicable | `AtLife08_WhenAcceptAttempted_Expect409QUOTATIONNOTACCEPTABLE` (asserts: 409 QUOTATION_NOT_ACCEPTABLE) |
| AT-APP-01 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp01_WhenSend_ExpectSentWithoutApproval` (asserts: Sent without approval) |
| AT-APP-02 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp02_WhenSendWithoutApproval_Expect409APPROVALREQUIRED` (asserts: 409 APPROVAL_REQUIRED) |
| AT-APP-03 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp03_WhenSend_Expect409APPROVALPENDING` (asserts: 409 APPROVAL_PENDING) |
| AT-APP-04 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp04_WhenDirectorApprovesSalespersonSends_ExpectSentApprovalRecordShowsApproverAndTime` (asserts: Sent; approval record shows approver and time) |
| AT-APP-05 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp05_WhenSalespersonLowersALineTotal90000_ExpectApprovalInvalidatedBR11SendRefusedUntilResubmitted` (asserts: Approval invalidated (BR-11); send refused until resubmitted) |
| AT-APP-06 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp06_WhenSalespersonRaisesTotalTo130000_ExpectApprovalInvalidatedSendRefused` (asserts: Approval invalidated; send refused) |
| AT-APP-07 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp07_WhenDirectorRejectsWithComment_ExpectDraftApprovalStatusRejectedSendRefused` (asserts: Draft; ApprovalStatus Rejected; send refused) |
| AT-APP-08 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp08_WhenSalespersonRevisesAndResubmits_ExpectNewApprovalRecordOldRecordKept` (asserts: New approval record; old record kept) |
| AT-APP-09 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp09_WhenDirectorRejectsWithNoComment_Expect422` (asserts: 422) |
| AT-APP-10 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp10_WhenDirectorApprovesOwn_Expect403APPROVERISCREATOR` (asserts: 403 APPROVER_IS_CREATOR) |
| AT-APP-11 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp11_WhenSend_Expect409APPROVALSTALE` (asserts: 409 APPROVAL_STALE) |
| AT-APP-12 | U-CRM-03 + U-CRM-06 UI where applicable | `AtApp12_WhenApproveCalled_Expect403` (asserts: 403) |
| AT-EXP-01 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp01_WhenValidUntilRead_Expect16Dec20261000Dhaka15x24H` (asserts: 16 Dec 2026 10:00 Dhaka (15 × 24 h)) |
| AT-EXP-02 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp02_WhenAcceptOn17Dec_Expect409QUOTATIONEXPIREDDealStaysOpen` (asserts: 409 QUOTATION_EXPIRED; deal stays Open) |
| AT-EXP-03 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp03_WhenAcceptAtTPlus15DaysMinusOneSecond_ExpectAccepted` (asserts: Accepted) |
| AT-EXP-04 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp04_WhenAcceptAtExactlyTPlus15Days_Expect409QUOTATIONEXPIRED` (asserts: 409 QUOTATION_EXPIRED) |
| AT-EXP-05 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp05_WhenAcceptAfterValidUntil_ExpectRefusedBecauseTheCheckIsSynchronous` (asserts: Refused, because the check is synchronous) |
| AT-EXP-06 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp06_WhenSecondRun_ExpectNoChangeNoDuplicateAudit` (asserts: No change; no duplicate audit) |
| AT-EXP-07 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp07_WhenExpiringSoonList_ExpectIncluded` (asserts: Included) |
| AT-EXP-08 | U-CRM-03 + U-CRM-06 UI where applicable | `AtExp08_WhenExpiringSoonListWithDays3_ExpectExcluded` (asserts: Excluded) |
| AT-ACC-01 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc01_WhenAcceptWithEvidence_ExpectVersion2AcceptedDealWonWonQuotationIdVersion2Version1CancelledAcceptedOtherVersion` (asserts: Version 2 Accepted; deal Won; WonQuotationId = version 2; version 1 Cancelled (AcceptedOtherVersion)) |
| AT-ACC-02 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc02_WhenAcceptVersion2_ExpectDraftVersion1AlsoCancelled` (asserts: Draft version 1 also Cancelled) |
| AT-ACC-03 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc03_WhenAccept_Expect422EVIDENCEREQUIRED` (asserts: 422 EVIDENCE_REQUIRED) |
| AT-ACC-04 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc04_WhenAccept_ExpectFullRollbackDealOpenVersion1SentVersion2Sent` (asserts: Full rollback; deal Open; version 1 Sent; version 2 Sent) |
| AT-ACC-05 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc05_WhenTwoAcceptsAtTheSameTime_ExpectExactlyOneSucceedsTheOther409DEALALREADYCLOSED` (asserts: Exactly one succeeds; the other 409 DEAL_ALREADY_CLOSED) |
| AT-ACC-06 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc06_WhenRetrySameRequestWithSameIdempotencyKey_ExpectOriginalSuccessReturnedNoSecondAuditWin` (asserts: Original success returned; no second audit win) |
| AT-ACC-07 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc07_WhenSameKeyUsedForVersion1_Expect409IDEMPOTENCYKEYREUSED` (asserts: 409 IDEMPOTENCY_KEY_REUSED) |
| AT-ACC-08 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc08_WhenAcceptAnotherVersion_Expect409DEALALREADYCLOSED` (asserts: 409 DEAL_ALREADY_CLOSED) |
| AT-ACC-09 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc09_WhenAccept_Expect409DEALALREADYCLOSED` (asserts: 409 DEAL_ALREADY_CLOSED) |
| AT-ACC-10 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc10_WhenBothSubmitted_ExpectOnlyOneCommitsTheOtherRefused` (asserts: Only one commits; the other refused) |
| AT-ACC-11 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc11_WhenAuditRead_ExpectActorTimeEvidenceReferenceChannelPresent` (asserts: Actor, time, evidence reference, channel present) |
| AT-ACC-12 | U-CRM-04 + U-CRM-06 UI where applicable | `AtAcc12_WhenAcceptVersion2_ExpectAcceptedVersion1RemainsExpiredNotCancelled` (asserts: Accepted; version 1 remains Expired (not cancelled)) |
| AT-LOST-01 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost01_WhenMarkLostWithReason_ExpectLostVersion1WithdrawnDealLostVersion2CancelledDealLost` (asserts: Lost; version 1 Withdrawn (DealLost); version 2 Cancelled (DealLost)) |
| AT-LOST-02 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost02_WhenCreateVersion_ExpectRefusedDealNotOpen` (asserts: Refused (deal not Open)) |
| AT-LOST-03 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost03_WhenReopen_Expect409REOPENNOTALLOWED` (asserts: 409 REOPEN_NOT_ALLOWED) |
| AT-LOST-04 | U-CRM-04 + U-CRM-06 UI where applicable | `AtLost04_WhenMarkLost_Expect422` (asserts: 422) |
| AT-SEC-01 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec01_WhenRequestsAQuotationOfB_Expect404` (asserts: 404) |
| AT-SEC-02 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec02_WhenListsQuotationsIncludingBS_ExpectBSNotReturned` (asserts: B's not returned) |
| AT-SEC-03 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec03_WhenDownloadsPDFOfBSQuotation_Expect404` (asserts: 404) |
| AT-SEC-04 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec04_WhenCallsAnyRouteWithoutAToken_Expect401` (asserts: 401) |
| AT-SEC-05 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec05_WhenCallsDirectorDashboard_Expect403` (asserts: 403) |
| AT-SEC-06 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec06_WhenCallsReassign_Expect403` (asserts: 403) |
| AT-SEC-07 | U-CRM-01..07 (cross-cutting) + U-CRM-06 UI where applicable | `AtSec07_WhenSequentialIDProbing_ExpectAlways404ForMissingAndNotOwnedRecordsAlike` (asserts: Always 404 for missing and not-owned records alike) |
| AT-AUD-01 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud01_WhenAuditRead_ExpectRowWithActorUTCTimeBeforeAndAfter` (asserts: Row with actor, UTC time, before and after) |
| AT-AUD-02 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud02_WhenApplicationUserAttemptsUpdateOrDelete_ExpectRefused` (asserts: Refused) |
| AT-AUD-03 | U-CRM-03/U-CRM-04 + U-CRM-06 UI where applicable | `AtAud03_WhenAuditRead_ExpectRowsForAcceptedWonAndEachCancellationSharingOneCorrelationID` (asserts: Rows for accepted, won, and each cancellation, sharing one correlation ID) |
| AT-DASH-01 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash01_WhenDashboardForDecember_Expect74200007Of18` (asserts: 7; ৳4,20,000; 7 of 18) |
| AT-DASH-02 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash02_WhenDecemberDashboard_ExpectCountedInDecember` (asserts: Counted in December) |
| AT-DASH-03 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash03_WhenDecemberDashboard_ExpectCountedAsAcceptedInDecemberNotAsSent` (asserts: Counted as accepted in December, not as sent) |
| AT-DASH-04 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash04_WhenRequest_Expect403` (asserts: 403) |
| AT-DASH-05 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash05_WhenDashboard_ExpectCountByLostReasonCodeShown` (asserts: Count by LostReasonCode shown) |
| AT-DASH-06 | U-CRM-05 + U-CRM-06 UI where applicable | `AtDash06_WhenDashboard_ExpectOutstandingPipelineValueShown` (asserts: Outstanding pipeline value shown) |
| AT-PDF-01 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf01_WhenPDFRequested_ExpectWatermarkedDRAFTCannotBeSent` (asserts: Watermarked DRAFT; cannot be sent) |
| AT-PDF-02 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf02_WhenPDFGenerated_ExpectShowsSnapshotPricesAndTotal` (asserts: Shows snapshot prices and total) |
| AT-PDF-03 | U-CRM-05 + U-CRM-06 UI where applicable | `AtPdf03_WhenPDFHashStored_ExpectHashMatchesLaterRegenerationFromSnapshots` (asserts: Hash matches later regeneration from snapshots) |

## 9. Edge Cases E-01..E-25 -> Unit / Test
| Edge | Case | Decided behaviour | Unit | Named test / QA checkpoint |
|---|---|---|---|---|
| E-01 | Customer reference missing or inactive | Deal create refused, 422 naming customerId. | U-CRM-02 | `Edge01_CustomerReferenceMissingOrInactive_ExpectDealCreateRefused422NamingCustomerId` |
| E-02 | Owner inactive | Cannot create or reassign to them (OWNER_INACTIVE). Existing open deals stay with them until the Director reassigns; the Director dashboard lists them as needing reassignment. | U-CRM-02 | `Edge02_OwnerInactive_ExpectCannotCreateOrReassignToThemOWNERINACTIVEExistingOpenDealsStayWithThem` |
| E-03 | Quotation with no lines | Can be saved as Draft; cannot be sent (QUOTATION_NO_LINES). | U-CRM-02 | `Edge03_QuotationWithNoLines_ExpectCanBeSavedAsDraftCannotBeSentQUOTATIONNOLINES` |
| E-04 | Product removed from the price list after a Draft line was added | Line stays with its snapshot; quotation can still be sent; user is warned (FR-QUO-015). | U-CRM-02 | `Edge04_ProductRemovedFromThePriceListAfterADraftLineWasAdded_ExpectLineStaysWithItsSnapshotQuotationCanStillBeSentUserIsWarnedFRQUO015` |
| E-05 | Price list changed while a Draft is open | Draft keeps its prices. Refresh is explicit (FR-QUO-014). | U-CRM-02 | `Edge05_PriceListChangedWhileADraftIsOpen_ExpectDraftKeepsItsPricesRefreshIsExplicitFRQUO014` |
| E-06 | API attempts to set a unit price | Field ignored or refused with 422; price is never taken from the client. | U-CRM-02 | `Edge06_APIAttemptsToSetAUnitPrice_ExpectFieldIgnoredOrRefusedWith422PriceIsNeverTakenFromTheClient` |
| E-07 | Draft changed after approval | Approval invalidated (BR-11). Must be submitted again. | U-CRM-03 | `Edge07_DraftChangedAfterApproval_ExpectApprovalInvalidatedBR11MustBeSubmittedAgain` |
| E-08 | Director approves a stale version | Refused (APPROVAL_STALE): approval is for the ContentHash, and the content has changed. | U-CRM-03 | `Edge08_DirectorApprovesAStaleVersion_ExpectRefusedAPPROVALSTALEApprovalIsForTheContentHashAndTheContentHasChanged` |
| E-09 | Quotation expires while the acceptance page is open | Acceptance refused at submit time by the synchronous check (FR-EXP-005). | U-CRM-03/U-CRM-04 | `Edge09_QuotationExpiresWhileTheAcceptancePageIsOpen_ExpectAcceptanceRefusedAtSubmitTimeByTheSynchronousCheckFREXP005` |
| E-10 | Two users accept different versions concurrently | Deal lock serialises them. Winner is accepted; the other gets DEAL_ALREADY_CLOSED. | U-CRM-04 | `Edge10_TwoUsersAcceptDifferentVersionsConcurrently_ExpectDealLockSerialisesThemWinnerIsAcceptedTheOtherGetsDEALALREADYCLOSED` |
| E-11 | Deal marked Lost while acceptance is in progress | Same deal lock. First commit wins; the other is refused (FR-ACC-010). | U-CRM-04 | `Edge11_DealMarkedLostWhileAcceptanceIsInProgress_ExpectSameDealLockFirstCommitWinsTheOtherIsRefusedFRACC010` |
| E-12 | Acceptance retried after network timeout | Same Idempotency-Key returns the original success. No second win. | U-CRM-04 | `Edge12_AcceptanceRetriedAfterNetworkTimeout_ExpectSameIdempotencyKeyReturnsTheOriginalSuccessNoSecondWin` |
| E-13 | Expiry job runs twice or late | Idempotent. Acceptance does not depend on it. | U-CRM-03 | `Edge13_ExpiryJobRunsTwiceOrLate_ExpectIdempotentAcceptanceDoesNotDependOnIt` |
| E-14 | Guessed quotation or deal ID | 404, identical to a missing record. | U-CRM-01/U-CRM-02 | `Edge14_GuessedQuotationOrDealID_Expect404IdenticalToAMissingRecord` |
| E-15 | Cross-owner or cross-tenant access | 404. | U-CRM-01..04 | `Edge15_CrossOwnerOrCrossTenantAccess_Expect404` |
| E-16 | Month boundary | Asia/Dhaka month. A quotation accepted at 23:30 UTC on the last day of a month is counted in the Dhaka month, which is the next day. | U-CRM-05 | `Edge16_WhenAccepted2330UtcLastDay_ExpectCountedInNextDhakaMonth` |
| E-17 | Exactly 1,00,000 versus 1,00,001 | 1,00,000: no approval. 1,00,001: approval required. | U-CRM-03 | `Edge17_Exactly100000Versus100001_Expect100000NoApproval100001ApprovalRequired` |
| E-18 | Generic update attempts to set Won | Refused (DEAL_WON_BY_ACCEPTANCE_ONLY). | U-CRM-02 | `Edge18_GenericUpdateAttemptsToSetWon_ExpectRefusedDEALWONBYACCEPTANCEONLY` |
| E-19 | Director approves own quotation | Refused (APPROVER_IS_CREATOR). Another Director approves, if one exists. If none exists, the setting in OQ-07 applies. | U-CRM-03 | `Edge19_WhenDirectorApprovesOwn_ExpectRefusedApproverIsCreatorOrOq07SettingApplies` |
| E-20 | Salesperson's approval was rejected and they do not resubmit | Quotation stays Draft and can be discarded or resubmitted. Nothing is sent. | U-CRM-03 | `Edge20_SalespersonSApprovalWasRejectedAndTheyDoNotResubmit_ExpectQuotationStaysDraftAndCanBeDiscardedOrResubmittedNothingIsSent` |
| E-21 | Lost deal with Sent quotations | Sent quotations withdrawn with reason DealLost (FR-REJ-005). | U-CRM-04 | `Edge21_LostDealWithSentQuotations_ExpectSentQuotationsWithdrawnWithReasonDealLostFRREJ005` |
| E-22 | Reopen requested | Refused (REOPEN_NOT_ALLOWED) in v1. Create a new deal instead. | U-CRM-04 | `Edge22_ReopenRequested_ExpectRefusedREOPENNOTALLOWEDInV1CreateANewDealInstead` |
| E-23 | Quantity given as a decimal | Refused (LINE_QUANTITY_INVALID). Integer only (D-05). | U-CRM-02 | `Edge23_QuantityGivenAsADecimal_ExpectRefusedLINEQUANTITYINVALIDIntegerOnlyD05` |
| E-24 | Setting changed (threshold, validity) | Applies only to quotations created or sent after the change (BR-22). | U-CRM-01/U-CRM-03 | `Edge24_WhenSettingChanged_ExpectAppliesOnlyToNewQuotationsBR22` |
| E-25 | Evidence file missing at acceptance | Refused (EVIDENCE_REQUIRED) unless a reference is typed. | U-CRM-04 | `Edge25_EvidenceFileMissingAtAcceptance_ExpectRefusedEVIDENCEREQUIREDUnlessAReferenceIsTyped` |

## 10. Business Scenarios C.5 -> Tests
| Scenario | Coverage |
|---|---|
| 1 Create deal and quotation (Sofa 60,000 ×1 + Cushion 1,500 ×2 = 63,000) | AT-DEAL-01, AT-QUO-01..07, Playwright scenario 1 |
| 2 Price changes after quotation creation | AT-QUO-08/09/10, AT-PDF-02 |
| 3 Customer requests revision/version | AT-LIFE-01..03, Playwright scenario 3 |
| 4 High-value approval (120,000) | AT-APP-01..12, Playwright scenario 2 |
| 5 Expiry | AT-EXP-01..08, Playwright expiry scenario |
| 6 Acceptance atomic win/cancel | AT-ACC-01..12, Playwright scenario 3 |
| 7 Unauthorized salesperson access | AT-SEC-01..07, AT-DEAL-03 |
| 8 Lost deal | AT-DEAL-07/08, AT-LOST-01..04, Playwright scenario |
| 9 Director monthly view (7 won, 420,000, 7 of 18) | AT-DASH-01..06, live AcmeScenario seed report |

## 11. Units -> Requirements/Stories/Tests
| Unit | FR/BR coverage summary | Acceptance tests | Exit tests |
|---|---|---|---|
| U-CRM-01 Foundation/data/reference/settings | module manifest/roles/RLS/reference CRUD/settings/import baseline | security/module tests | migration fresh+upgrade, RLS/cross-tenant, reference CRUD, architecture |
| U-CRM-02 Deals & Draft quotes | FR-DEAL, FR-QUO, FR-FIND, FR-LIFE-001..005 | AT-DEAL-01..11, AT-QUO-01..14, AT-LIFE-01..05, AT-SEC | unit/real-SQL API + UI basics |
| U-CRM-03 Lifecycle/approval/expiry | FR-LIFE-006..012, FR-APP, FR-EXP, FR-AUD | AT-LIFE-06..08, AT-APP-01..12, AT-EXP-01..08, AT-AUD-01..03 | unit/real-SQL API + Playwright |
| U-CRM-04 Acceptance/Lost/idempotency/concurrency | FR-ACC, FR-REJ, FR-AUD, FR-FIND-004 | AT-ACC-01..12, AT-LOST-01..04 | rollback/race/idempotency real-SQL tests |
| U-CRM-05 Dashboard/PDF/notifications | FR-DASH, FR-PDF, FR-NOT (expiring-soon backend/list/notice owned by U-CRM-03; U-CRM-05 covers dashboard/PDF/notification delivery UI integration) | AT-DASH-01..06, AT-PDF-01..03 | real-SQL dashboard/PDF/outbox tests |
| U-CRM-06 Angular UI/localization | all UI/NFR-13/14/16 | Playwright 9 scenarios + bilingual | Angular tests/lint/build + E2E |
| U-CRM-07 Bulk import/demo data/ops | bulk framework + guarded seed/deploy/docs | demo seed/counts/idempotency tests | clean-clone + test-server live report |

**Verification:** Requirements batch produced for `bmad-review` and mandatory `agy` verification; all trace rows are normative for downstream Story/Design/Units/Build gates.

BMAD agent: Sofia
