# ERP Core Platform Foundation Knowledge - Line-Indexed Table of Contents

> Source: docs/Requirements/ERP_Core_Platform_Foundation_Knowledge.md (unchanged; 57 KB, above the 50 KB BMAD sharding threshold)

> Binding addendum: docs/Requirements/ERP_Core_Platform_Requirement_Amendments.md (AMD-01 to AMD-05 / D-27 to D-31). Read the addendum with every section below. Where it adds specificity or differs, the amendment wins.

| Line | Heading |
|---|---|
| 1 | # ERP Core Platform & Foundation |
| 2 | ## Master Knowledge and Requirements Reference |
| 11 | ## 1. Executive Summary |
| 19 | ### 1.1 Core principles |
| 34 | ## 2. A Bangladesh-Focused Real-Life Scenario |
| 36 | ### 2.1 Example: Bengal Industrial Group |
| 56 | ### 2.2 Example: One person working with multiple companies |
| 71 | ## 3. Core Platform Capability Map |
| 98 | ## 4. Tenant and Company Management |
| 100 | ### 4.1 Terminology |
| 117 | ### 4.2 Tenant lifecycle |
| 136 | ### 4.3 Tenant management requirements |
| 157 | ### 4.4 Tenant isolation |
| 175 | ### 4.5 Tenant onboarding workflow |
| 192 | ### 4.6 Bangladesh example |
| 200 | ## 5. Identity, Login and Authentication |
| 202 | ### 5.1 Central identity model |
| 212 | ### 5.2 Recommended authentication capabilities |
| 231 | ### 5.3 Bangladesh-specific considerations |
| 241 | ### 5.4 Central identity and tenant memberships |
| 254 | ### 5.5 Login workflow |
| 276 | ### 5.6 Security requirements |
| 291 | ## 6. User and Employee Management |
| 293 | ### 6.1 User is not the same as employee |
| 309 | ### 6.2 Recommended user lifecycle |
| 327 | ### 6.3 User management features |
| 345 | ### 6.4 Employee integration boundary |
| 351 | ### 6.5 Employee onboarding workflow |
| 371 | ## 7. Organization and Employee Reporting Hierarchy |
| 373 | ### 7.1 Organizational structure |
| 398 | ### 7.2 Required organization capabilities |
| 414 | ### 7.3 Organization structure versus reporting hierarchy |
| 424 | ### 7.4 Effective dating and historical integrity |
| 439 | ### 7.5 Transfer workflow |
| 456 | ### 7.6 Bangladesh example |
| 462 | ## 8. Role, Permission and Access Control |
| 464 | ### 8.1 Recommended model |
| 476 | ### 8.2 Role examples |
| 494 | ### 8.3 Permission structure |
| 522 | ### 8.4 Data access scopes |
| 545 | ### 8.5 Attribute-based access examples |
| 554 | ### 8.6 Segregation of duties and approval authority |
| 569 | ### 8.7 Authorization decision workflow |
| 586 | ### 8.8 Security rule |
| 592 | ## 9. Configuration Management |
| 594 | ### 9.1 Configuration scope levels |
| 608 | ### 9.2 Configuration resolution |
| 626 | ### 9.3 Configuration categories |
| 645 | ### 9.4 Configuration metadata |
| 664 | ### 9.5 Configuration change workflow |
| 681 | ### 9.6 Example |
| 689 | ## 10. Tenant-Specific SMTP and Communication Services |
| 691 | ### 10.1 Shared communication service |
| 695 | ### 10.2 Example SMTP configuration |
| 713 | ### 10.3 Required capabilities |
| 733 | ### 10.4 Shared email workflow |
| 757 | ### 10.5 Security requirements |
| 770 | ### 10.6 Beyond email |
| 784 | ## 11. Other Shared ERP Services |
| 786 | ### 11.1 Audit management |
| 806 | ### 11.2 Workflow and approval engine |
| 825 | ### 11.3 Scheduled tasks and background processing |
| 842 | ### 11.4 Document management |
| 858 | ### 11.5 Number sequence management |
| 874 | ### 11.6 API and integration management |
| 890 | ### 11.7 Localization |
| 905 | ### 11.8 Feature and entitlement management |
| 919 | ### 11.9 Search and reporting |
| 925 | ## 12. Platform Administration and Tenant Administration |
| 929 | ### 12.1 SaaS Platform Administration |
| 947 | ### 12.2 Tenant Administration |
| 969 | ### 12.3 Administrative boundary |
| 985 | ## 13. Suggested Navigation Structure |
| 987 | ### 13.1 Platform Administration |
| 1008 | ### 13.2 Tenant Administration |
| 1054 | ## 14. Recommended Technical Architecture |
| 1056 | ### 14.1 Logical architecture |
| 1113 | ### 14.2 Architecture recommendations |
| 1128 | ### 14.3 Core data entities (conceptual) |
| 1171 | ## 15. Key End-to-End Business Scenarios |
| 1173 | ### Scenario A: New Bangladesh company subscribes to the ERP |
| 1190 | ### Scenario B: Employee joins a manufacturing company |
| 1206 | ### Scenario C: Branch manager approves an expense |
| 1220 | ### Scenario D: Tenant changes SMTP provider |
| 1236 | ### Scenario E: Employee transfers between branches |
| 1252 | ### Scenario F: SaaS support engineer needs temporary access |
| 1268 | ## 16. Non-Functional and Security Requirements |
| 1272 | ### 16.1 Security |
| 1287 | ### 16.2 Availability and resilience |
| 1302 | ### 16.3 Performance and scale |
| 1308 | ### 16.4 Audit and retention |
| 1318 | ### 16.5 Localization and usability |
| 1331 | ## 17. Common Design Mistakes to Avoid |
| 1352 | ## 18. Recommended Delivery Sequence |
| 1373 | ## 19. Recommended Reference Resources |
| 1377 | ### Microsoft architecture and identity |
| 1385 | ### OWASP application security |
| 1392 | ### NIST access control |
| 1400 | ## 20. Final Recommendations |

## Binding Amendment Index

| Amendment | Subject | Locked Decision | Traceability IDs |
|---|---|---|---|
| AMD-01 | Bangladesh jurisdiction and labour-law compliance | D-27 | FR-LGL-xx, NFR-LGL-xx |
| AMD-02 | Multilanguage and localization (bn-BD, en) | D-28 | FR-LOC-xx, NFR-LOC-xx |
| AMD-03 | Database-queued email with configurable scheduled dispatcher (60s default) | D-29 | FR-COM-xx, NFR-COM-xx |
| AMD-04 | Tenant-safe in-memory caching over IMemoryCache | D-30 | FR-CCH-xx, NFR-CCH-xx |
| AMD-05 | Independent agy document verification and gate rule | D-31 | AGY-xxx / aidlc-docs/reviews/agy/ |
