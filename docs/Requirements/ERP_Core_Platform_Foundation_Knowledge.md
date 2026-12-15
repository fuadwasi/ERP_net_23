# ERP Core Platform & Foundation
## Master Knowledge and Requirements Reference

**Document purpose:** Establish the foundational capabilities required by a secure, scalable, multi-tenant Enterprise Resource Planning (ERP) platform before implementing business modules such as HR, CRM, Finance, Sales, Inventory, Procurement and Fleet.

**Context:** Bangladesh-focused, enterprise-grade, bilingual SaaS ERP  
**Recommended platform approach:** Modular architecture with clear service boundaries, centralized identity and authorization, tenant-aware shared services, and configurable business rules.

---

## 1. Executive Summary

An ERP system is more than a collection of business modules. Before an organization can use HR, CRM, Finance, Inventory or Procurement, the platform needs a reliable foundation for identifying users, establishing which company they belong to, determining what they are allowed to do, representing the organization's structure, storing configuration, sending communications, running background tasks and recording important events.

This shared foundation is referred to in this document as the **ERP Core Platform**.

The Core Platform should provide reusable capabilities to every business module. It should not duplicate HR, CRM or Finance business logic. Instead, it should provide common platform services and clear contracts through which business modules operate.

### 1.1 Core principles

1. **Tenant isolation:** One tenant represents one independent customer company under the chosen SaaS model. A tenant must never access another tenant's data without an explicitly authorized and audited cross-tenant process.
2. **Central identity:** A person has a central identity; access to each tenant is controlled through a tenant membership.
3. **Separation of identity and employment:** A user account is not the same thing as an employee record.
4. **Least privilege:** Users receive only the access required for their responsibilities.
5. **Layered authorization:** Access decisions consider tenant, role, permission, organizational scope, record ownership, transaction context and workflow state.
6. **Configurable by design:** Business settings and legal rules should be configurable, validated, versioned and auditable rather than hardcoded.
7. **Historical integrity:** Organizational changes and configuration changes must not silently rewrite historical transactions.
8. **Secure secrets:** Passwords, SMTP credentials, API keys and certificates must be protected in dedicated secret storage.
9. **Auditability:** Important actions and security decisions must be traceable.
10. **Reusable shared services:** Business modules should reuse platform identity, communication, workflow, document, audit and job services.

---

## 2. A Bangladesh-Focused Real-Life Scenario

### 2.1 Example: Bengal Industrial Group

Consider a fictional Bangladesh-based company named **Bengal Industrial Group Ltd.** It operates a head office in Dhaka, a manufacturing facility in Gazipur, a distribution warehouse in Chattogram and several sales offices across the country.

The company subscribes to a cloud ERP platform.

The SaaS provider creates a tenant for Bengal Industrial Group. Its tenant administrator registers company information, configures the company's default language, sets Bangladesh Standard Time, configures its email service and creates the organizational structure.

The HR team invites employees. A factory employee in Gazipur logs in using an employee ID, while a finance manager logs in using an email address. Both use the same identity platform, but their permissions and data scopes differ.

The Gazipur factory manager can see authorized records for the factory. The Dhaka HR director can access employee records across the company. A Chattogram warehouse supervisor can access inventory operations for the warehouse but cannot access employee salary information.

The company uses its own SMTP provider so that ERP notifications are sent from its corporate email domain. When HR invites an employee, the shared communication service sends the invitation using the tenant's approved email configuration.

When an employee transfers from Gazipur to Chattogram, the employee's current organizational assignment changes with an effective date. Previous transactions remain associated with the organizational context applicable when those transactions occurred.

A platform support engineer may be granted temporary, approved access to diagnose an issue. That access is limited by time and purpose, and the actions are recorded.

This example demonstrates why tenant management, identity, organizational hierarchy, permissions, configuration, communications and auditability must be designed as a connected foundation.

### 2.2 Example: One person working with multiple companies

A consultant works with two unrelated companies that both subscribe to the ERP.

The consultant has one central identity, but two separate tenant memberships:

- Tenant A: external consultant, read-only access to selected reports.
- Tenant B: implementation consultant, access to approved configuration screens.

The consultant must explicitly select the active tenant. The application resolves the tenant membership and permissions for that tenant. Data, files, caches, background jobs and audit records remain tenant-scoped.

A membership in one company must not grant access to the other company.

---

## 3. Core Platform Capability Map

The following capability groups should be established as shared platform services or bounded components.

| Capability group | Primary responsibility |
|---|---|
| Tenant Management | Tenant registration, provisioning, lifecycle and isolation |
| Identity & Authentication | Login, MFA, recovery, sessions and federation |
| User & Membership Management | User accounts, invitations, tenant memberships and lifecycle |
| Organization Management | Companies, branches, departments, teams, positions and reporting relationships |
| Authorization & Access Control | Roles, permissions, data scopes, contextual rules and approval authority |
| Configuration Management | Platform, tenant, branch, module and user settings |
| Communication Services | Tenant SMTP, email, SMS, push and in-app notifications |
| Workflow & Approval Engine | Configurable workflows, approval matrices, delegation and escalation |
| Audit & Governance | Security logs, business audit trails, access reviews and retention |
| Document Management | File storage, metadata, versioning, access and retention |
| Number Sequence Service | Tenant-aware document numbering and sequence allocation |
| Scheduled Jobs & Background Processing | Queues, recurring jobs, retries and orchestration |
| API & Integration Management | API clients, OAuth scopes, webhooks, rate limits and integrations |
| Localization | Language, timezone, currency, calendar and regional formats |
| Feature & Entitlement Management | Plan-based features, tenant enablement and controlled rollouts |
| Search | Permission-filtered, tenant-aware search |
| Monitoring & Operations | Health, performance, job failures and service alerts |
| Data Governance | Export, retention, deletion, legal holds and data exit |

---

## 4. Tenant and Company Management

### 4.1 Terminology

| Term | Definition |
|---|---|
| SaaS Platform | The ERP product operated by the service provider |
| Tenant | An independent customer boundary in the SaaS platform |
| Company | The legal or operating company represented by a tenant |
| Branch / Location | A physical or operational location |
| Business Unit | A major operational or commercial division |
| Department | An organizational unit with defined responsibilities |
| User | A person or identity that can authenticate |
| Employee | A workforce record managed by HR |
| Tenant Membership | The relationship that grants a user access to a tenant |
| Subscription | The commercial agreement and plan governing tenant use |

The recommended default is one tenant per independent customer company. The data model should not assume that every customer has only one branch or department.

### 4.2 Tenant lifecycle

A tenant lifecycle should cover:

1. Registration or sales-assisted onboarding.
2. Company identity and legal information submission.
3. Verification and approval, where required.
4. Subscription and plan assignment.
5. Tenant provisioning.
6. Database/schema/storage allocation according to the isolation model.
7. Initial tenant administrator creation.
8. Default configuration initialization.
9. Tenant activation.
10. Usage monitoring and subscription changes.
11. Suspension, if required.
12. Reactivation.
13. Data export and controlled tenant exit.
14. Retention and deletion according to contractual and legal policy.

### 4.3 Tenant management requirements

The platform should support:

- Unique tenant ID, tenant code and tenant status.
- Tenant display name, legal name and registration details.
- Tenant-specific domain or subdomain, where applicable.
- Tenant subscription, plan, entitlements and usage limits.
- Tenant administrator assignment.
- Tenant provisioning status and provisioning history.
- Tenant-specific configuration and branding.
- Tenant-specific email and notification providers.
- Tenant activation, suspension and reactivation.
- Trial, grace-period and subscription-expiry rules.
- Tenant data export and portability.
- Tenant backup and recovery processes.
- Tenant migration between supported isolation models.
- Tenant usage and resource monitoring.
- Controlled support access.
- Tenant audit and administrative history.

### 4.4 Tenant isolation

Tenant identity must be established and validated by trusted server-side logic. A tenant identifier supplied by a browser or mobile application is not, by itself, proof of authorization.

Every relevant layer must preserve tenant context:

- API and application services.
- Database queries and writes.
- Object and document storage.
- Cache keys and cache access.
- Search indexes and search filters.
- Background jobs and message consumers.
- Reports and exports.
- Audit records.
- Webhooks and integrations.

The platform should implement defense in depth. Depending on the chosen hybrid isolation model, some tenants may use shared database infrastructure with tenant partitioning, while others may receive dedicated databases or other isolation arrangements.

### 4.5 Tenant onboarding workflow

```mermaid
flowchart TD
    A[Customer submits registration] --> B[Collect company and contact details]
    B --> C[Verification and approval]
    C -->|Rejected| D[Notify applicant and record reason]
    C -->|Approved| E[Assign subscription and entitlements]
    E --> F[Provision tenant resources]
    F --> G[Initialize tenant configuration]
    G --> H[Create tenant owner/admin invitation]
    H --> I[Admin verifies identity]
    I --> J[Tenant activated]
    J --> K[Company configures organization and users]
    K --> L[Business modules enabled]
```

### 4.6 Bangladesh example

A garment manufacturing company registers for the ERP. It enters its legal company name, registered office, relevant registration information and operating locations. The SaaS provider verifies the required information under its onboarding policy. The platform provisions the tenant and creates the initial tenant owner. The tenant then adds its Dhaka head office and Gazipur factory.

The platform should support configurable legal-document requirements. It should not hardcode one universal document checklist for every type of Bangladesh organization or customer.

---

## 5. Identity, Login and Authentication

### 5.1 Central identity model

The ERP should use a centralized identity system shared by all modules.

Authentication answers: **Who is the person or system?**

Authorization answers: **What may that identity do, in which tenant, and to which data?**

These are separate responsibilities.

### 5.2 Recommended authentication capabilities

| Capability | Requirement |
|---|---|
| Login identifier | Email address or employee ID, according to tenant policy |
| Password authentication | Secure password hashing and verification |
| MFA | Support configurable multi-factor authentication |
| Recovery | Verified email and mobile recovery methods |
| Invitation | Secure invitation and account activation |
| Session management | View, revoke and expire sessions |
| Device management | Device/session visibility and suspicious-device controls |
| Brute-force protection | Rate limits, throttling and risk-based protection |
| SSO | Support OpenID Connect and, where needed, SAML federation |
| API authentication | OAuth 2.0-based authorization for integrations |
| Mobile authentication | Secure token-based authentication |
| Account lifecycle | Activate, suspend, disable and terminate access |
| Password policy | Configurable policy within platform security minimums |
| Security notifications | Notify users of important account and security events |

### 5.3 Bangladesh-specific considerations

- Support Bangla and English user interfaces.
- Support email login and employee ID login.
- Support mobile number verification and recovery.
- Support Bangladesh phone-number normalization and validation.
- Support local time display using Bangladesh Standard Time where configured.
- Do not assume every employee has a corporate email address; account invitation policy should support the tenant's approved identity process.
- Do not use an unverified phone number as sufficient proof for sensitive account recovery.

### 5.4 Central identity and tenant memberships

A person may have one central identity and multiple tenant memberships.

Example:

| Identity | Tenant | Membership | Access |
|---|---|---|---|
| Consultant X | Bengal Industrial Group | External Consultant | Selected reports |
| Consultant X | Delta Trading Ltd. | Implementation Consultant | Approved setup functions |

The user must select or enter the appropriate tenant context. The platform must resolve the membership, role assignments and data scope for that tenant. Tenant data must remain isolated.

### 5.5 Login workflow

```mermaid
sequenceDiagram
    actor User
    participant UI as Web or Mobile App
    participant ID as Identity Service
    participant TEN as Tenant/Membership Service
    participant AUTH as Authorization Service

    User->>UI: Submit login credentials
    UI->>ID: Authenticate
    ID-->>UI: Identity and authentication result
    UI->>TEN: Request available tenant memberships
    TEN-->>UI: Authorized tenant list
    User->>UI: Select tenant
    UI->>TEN: Establish tenant context
    TEN->>AUTH: Resolve roles, permissions and scope
    AUTH-->>UI: Authorized session context
    UI-->>User: Open permitted ERP workspace
```

### 5.6 Security requirements

- Never store plaintext passwords.
- Use established, secure password hashing.
- Use short-lived access tokens and appropriately protected refresh-token handling.
- Revoke sessions after account suspension or other required security events.
- Enforce authorization on the server for every protected operation.
- Protect account recovery against enumeration and abuse.
- Record security-relevant login, recovery and session events.
- Apply MFA according to platform policy and risk.
- Protect privileged accounts with stronger controls.
- Avoid placing secrets or sensitive authentication data in logs.

---

## 6. User and Employee Management

### 6.1 User is not the same as employee

The identity system should manage the user account. HR should manage the employment relationship and detailed employee record.

A user may be:

- An employee.
- A tenant owner or administrator.
- An external auditor.
- A consultant.
- A contractor.
- A customer or supplier portal user.
- A SaaS provider support employee.

An employee record may exist without a login account if tenant policy permits it. An external consultant may have a login account without being an employee.

### 6.2 Recommended user lifecycle

```mermaid
stateDiagram-v2
    [*] --> Invited
    Invited --> PendingVerification
    PendingVerification --> Active: Identity verified
    PendingVerification --> InvitationExpired: Invitation expires
    InvitationExpired --> Invited: Resend invitation
    Active --> TemporarilySuspended: Security or administrative action
    TemporarilySuspended --> Active: Reinstated
    Active --> Disabled: Access removed
    Disabled --> Active: Authorized reactivation
    Active --> Terminated: Membership/account termination
    TemporarilySuspended --> Terminated: Termination
    Disabled --> Terminated: Final closure
```

### 6.3 User management features

- Create, invite and activate users.
- Assign and revoke tenant memberships.
- Manage user profile and contact details.
- Associate a user with an employee record.
- Support external and non-employee users.
- Bulk import and controlled bulk updates.
- Detect duplicate identities.
- Manage invitation expiry and resend.
- Suspend, disable and reactivate accounts.
- View active sessions and revoke access.
- Review user role and permission assignments.
- Review last login and account status.
- Maintain account history.
- Support emergency access revocation.
- Support periodic access certification.

### 6.4 Employee integration boundary

The Core Platform should provide stable user, membership and organizational identifiers. HR should own detailed employment information, including recruitment, personal employment documents, salary, attendance, leave and separation.

When HR terminates an employee, an integration event or workflow should trigger the required account and membership actions. The system should preserve records and audit history rather than physically deleting the user's identity.

### 6.5 Employee onboarding workflow

```mermaid
flowchart TD
    A[HR creates employee record] --> B{Login account required?}
    B -->|No| C[Employee record remains without login]
    B -->|Yes| D[Request identity account]
    D --> E[Check existing identity]
    E --> F{Identity exists?}
    F -->|Yes| G[Create tenant membership]
    F -->|No| H[Create invitation]
    H --> I[User verifies identity]
    I --> G
    G --> J[Assign initial role and data scope]
    J --> K[Apply organization assignment]
    K --> L[Account ready]
```

---

## 7. Organization and Employee Reporting Hierarchy

### 7.1 Organizational structure

A flexible organization model should support structures such as:

```text
Tenant / Company
├── Business Units / Divisions
│   ├── Head Office
│   │   ├── Finance Department
│   │   ├── HR Department
│   │   └── IT Department
│   ├── Gazipur Factory
│   │   ├── Production Department
│   │   ├── Quality Department
│   │   └── Maintenance Department
│   └── Chattogram Distribution Centre
│       ├── Warehouse Department
│       └── Logistics Department
└── Sales Regions
    ├── Dhaka Region
    └── Chattogram Region
```

This is illustrative, not a mandatory hierarchy. Departments may operate across multiple locations. A branch may contain multiple departments, and teams may be nested according to tenant configuration.

### 7.2 Required organization capabilities

- Multiple branches, factories, offices, warehouses and project locations.
- Business units, divisions and departments.
- Sections, teams and work units.
- Job positions, grades and designations.
- Department heads and branch managers.
- Primary and secondary reporting managers.
- Matrix reporting and dotted-line relationships.
- Temporary acting positions and delegated authority.
- Employee transfers and organizational restructuring.
- Effective dates and historical organizational versions.
- Multiple organizational assignments where appropriate.
- Organizational hierarchy visualizations.
- Organizational scope for permissions and reporting.

### 7.3 Organization structure versus reporting hierarchy

These are related but distinct:

- **Organization structure** describes units, locations, departments, positions and how they are arranged.
- **Reporting hierarchy** describes who reports to whom and who has managerial or approval authority.
- **Employment assignment** describes where an employee is assigned for a given period.

The model should not assume that a person's reporting manager is always the head of their physical branch or department.

### 7.4 Effective dating and historical integrity

Suppose an employee transfers from the Gazipur factory to the Chattogram distribution centre on 1 July.

The system should preserve:

- Previous branch and department.
- New branch and department.
- Effective start and end dates.
- Who approved the transfer.
- The reason and supporting documentation, where applicable.
- The employee's organizational context for historical transactions.

Old transactions, approvals and reports must not be silently reassigned because the employee's current organization has changed.

### 7.5 Transfer workflow

```mermaid
flowchart TD
    A[Transfer proposed] --> B[Validate employee and target position]
    B --> C[Check approval policy]
    C --> D{Approved?}
    D -->|No| E[Reject and retain existing assignment]
    D -->|Yes| F[Schedule effective date]
    F --> G[Close previous assignment]
    G --> H[Create new assignment]
    H --> I[Recalculate applicable data scope]
    I --> J[Update delegated/approval authority]
    J --> K[Notify relevant parties]
    K --> L[Preserve historical records]
```

### 7.6 Bangladesh example

A production supervisor is transferred from a Gazipur factory to a Narayanganj facility. The transfer becomes effective on a specified date. From that date, the supervisor's operational access follows the new assignment. Earlier production approvals and attendance records remain associated with the original context.

---

## 8. Role, Permission and Access Control

### 8.1 Recommended model

Use a combination of:

- **RBAC:** Role-Based Access Control.
- **Resource/action permissions:** Fine-grained permission definitions.
- **Data scope:** Which records a user may access.
- **ABAC:** Attribute-Based Access Control for contextual decisions.
- **Workflow authority:** Approval limits, delegation and maker-checker controls.

Roles alone are not sufficient for a complex enterprise ERP.

### 8.2 Role examples

| Role | Typical responsibility |
|---|---|
| Tenant Owner | Overall company administration |
| Tenant Administrator | User, configuration and security administration |
| HR Administrator | HR setup and employee administration |
| HR Officer | Authorized HR operations |
| Finance Manager | Finance oversight and approvals |
| Accountant | Authorized accounting operations |
| Branch Manager | Branch-level management |
| Department Manager | Department-level management |
| Employee | Own permitted information and transactions |
| Auditor | Read-only access to authorized audit information |
| External Consultant | Explicitly assigned functions and data |

These are starting templates. Tenants should be able to define their own roles within platform security constraints.

### 8.3 Permission structure

A permission should identify at least:

- Module.
- Resource or feature.
- Action.
- Optional field-level restriction.
- Optional data scope.
- Optional contextual conditions.

Example permission catalogue:

| Module | Resource | Action |
|---|---|---|
| HR | Employee | View |
| HR | Employee | Create |
| HR | Employee | Edit |
| HR | Employee | Delete, if policy permits |
| HR | Salary | View |
| HR | Salary | Edit |
| Finance | Journal Entry | Create |
| Finance | Journal Entry | Approve |
| CRM | Opportunity | Assign |
| Inventory | Stock Adjustment | Approve |

Sensitive permissions should be separately controlled. For example, viewing an employee's basic profile should not automatically grant access to salary details.

### 8.4 Data access scopes

Support scopes such as:

1. Own records.
2. Assigned records.
3. Direct reports.
4. Team.
5. Department.
6. Branch or location.
7. Business unit.
8. All records within the tenant.
9. Explicitly assigned records.

Example:

| User | Role | Data scope |
|---|---|---|
| Dhaka HR Director | HR Director | All tenant branches |
| Gazipur HR Officer | HR Officer | Gazipur factory |
| Chattogram Manager | Branch Manager | Chattogram location |
| Employee A | Employee | Own authorized records |

### 8.5 Attribute-based access examples

- A manager may approve a purchase request only up to a configured amount.
- A user cannot approve their own expense claim.
- An accountant may edit a draft journal but cannot change a posted journal.
- A department manager can access a record only if it belongs to the manager's authorized department.
- A user may view a salary record but may not export it.
- A user may approve a transaction only while the relevant delegated authority is active.

### 8.6 Segregation of duties and approval authority

Support:

- Approval limits by role, position or individual.
- Amount-based approval matrices.
- Multi-level approvals.
- Delegation during absence.
- Temporary authority with effective dates.
- Self-approval restrictions.
- Maker-checker controls.
- Separation of conflicting duties.
- Emergency access with reason and audit.
- Periodic review of privileged permissions.

### 8.7 Authorization decision workflow

```mermaid
flowchart TD
    A[User requests operation] --> B[Authenticate identity]
    B --> C[Resolve active tenant membership]
    C --> D[Load assigned roles and permissions]
    D --> E[Resolve organizational/data scope]
    E --> F[Evaluate contextual rules]
    F --> G[Check workflow state and approval authority]
    G --> H{All checks pass?}
    H -->|Yes| I[Allow operation]
    H -->|No| J[Deny operation]
    I --> K[Record required audit event]
    J --> L[Record security-relevant denial where appropriate]
```

### 8.8 Security rule

The server must enforce authorization for every protected operation. Hiding a menu item or button in the user interface is not an authorization control. APIs, direct resource access, exports, background jobs and reports must apply equivalent authorization and tenant-scope checks.

---

## 9. Configuration Management

### 9.1 Configuration scope levels

The platform should support these logical levels:

| Level | Example |
|---|---|
| Platform | Minimum security policy, global defaults |
| Tenant | Company currency, language, SMTP provider |
| Branch | Branch-specific operational settings |
| Module | HR attendance rules, CRM pipeline configuration |
| User | Personal language, date format, notification preferences |

Not every setting should be overridable at every level. Each configuration item must declare its allowed scope and inheritance behavior.

### 9.2 Configuration resolution

A possible default resolution order is:

```text
Platform default
    ↓
Tenant override
    ↓
Branch override
    ↓
Module-specific override
    ↓
User preference, where permitted
```

A higher-level security or compliance policy may be mandatory and non-overridable. For example, a platform-wide minimum MFA requirement should not be disabled by an ordinary tenant administrator.

### 9.3 Configuration categories

- General company information.
- Language, locale and regional formats.
- Currency and exchange-rate preferences.
- Time zone and date/time formats.
- Financial year and accounting periods.
- Numbering and document sequences.
- Tax and regulatory settings.
- Email and notification providers.
- Authentication and security policies.
- Organization and workflow settings.
- Module-specific settings.
- File and document policies.
- API and integration settings.
- Feature availability and subscription entitlements.
- Data retention and deletion policies.
- Mobile and offline settings.

### 9.4 Configuration metadata

Every important setting should define:

- Unique key.
- Display name and description.
- Data type and allowed values.
- Supported configuration scopes.
- Default value.
- Validation rules.
- Current value.
- Effective date.
- Version and change history.
- Changed-by and changed-at.
- Approval requirement, if applicable.
- Sensitivity classification.
- Rollback or restoration policy.
- Cache invalidation and change propagation behavior.

### 9.5 Configuration change workflow

```mermaid
flowchart TD
    A[Administrator edits setting] --> B[Validate type and allowed scope]
    B --> C{Sensitive or approval required?}
    C -->|Yes| D[Submit for approval]
    D --> E{Approved?}
    E -->|No| F[Reject and retain old value]
    E -->|Yes| G[Create new configuration version]
    C -->|No| G
    G --> H[Apply at effective time]
    H --> I[Invalidate affected caches]
    I --> J[Notify dependent services]
    J --> K[Record audit history]
```

### 9.6 Example

Bengal Industrial Group uses BDT as its base currency and Bangladesh Standard Time for its operations. Its Chattogram branch may use a branch-specific operational calendar. A user may choose English as their personal display language even if the tenant's default language is Bangla.

The platform should distinguish user interface preferences from accounting and legal settings. A user's preferred language must not change the underlying currency or legal reporting rules.

---

## 10. Tenant-Specific SMTP and Communication Services

### 10.1 Shared communication service

Email should be a shared platform service. HR, CRM, Finance, Procurement and other modules should request messages through a common communication interface instead of implementing their own SMTP integrations.

### 10.2 Example SMTP configuration

| Setting | Example |
|---|---|
| SMTP host | smtp.company.com |
| Port | 587 |
| Encryption | STARTTLS |
| Authentication | Username/password or supported OAuth |
| Username | notifications@company.com |
| Password/token | Stored in secret manager |
| From name | Bengal Industrial Group |
| From address | notifications@company.com |
| Reply-to | support@company.com |
| Default language | Tenant-defined |
| Sending limits | Tenant and platform policy |

This is an illustrative configuration, not a recommendation to use one specific provider.

### 10.3 Required capabilities

1. Multiple provider configurations per tenant.
2. Default sender configuration.
3. Separate transactional and bulk/marketing delivery policies.
4. Connection and authentication testing.
5. Test email sending.
6. Sender and domain verification.
7. Reusable templates and tokens.
8. Bangla and English templates.
9. Queue-based delivery.
10. Retry policy and failed-message handling.
11. Delivery attempt and provider response tracking.
12. Bounce and suppression handling.
13. Scheduled delivery.
14. Tenant-specific sending limits.
15. Secret rotation.
16. Optional provider fallback.
17. Communication history and audit trail.

### 10.4 Shared email workflow

```mermaid
sequenceDiagram
    participant HR as HR Module
    participant COM as Communication Service
    participant CFG as Tenant Configuration
    participant SEC as Secret Manager
    participant Q as Message Queue
    participant W as Email Worker
    participant SMTP as Tenant SMTP Provider

    HR->>COM: Request employee invitation
    COM->>CFG: Resolve tenant sender and template
    CFG-->>COM: Approved configuration reference
    COM->>Q: Queue message with tenant context
    Q->>W: Deliver queued message
    W->>SEC: Retrieve authorized SMTP secret
    SEC-->>W: Secret material
    W->>SMTP: Send email
    SMTP-->>W: Provider response
    W->>COM: Record delivery result
```

### 10.5 Security requirements

- Never store SMTP passwords, OAuth refresh tokens, API keys or certificates as ordinary readable configuration values.
- Use a protected secret manager or equivalent secure vault.
- Restrict secret access to authorized services and workloads.
- Never expose secret values in the user interface after saving.
- Mask credentials in logs and diagnostics.
- Support secret rotation and revocation.
- Require encrypted transport where supported.
- Validate sender identities and domain configuration.
- Enforce tenant-specific and platform-wide sending limits.
- Prevent one tenant's worker or configuration from being used to send another tenant's messages.

### 10.6 Beyond email

The communication service should be extensible to:

- SMS.
- Push notifications.
- In-app notifications.
- Approved messaging integrations.
- Webhooks and event notifications.

Each channel should have its own provider configuration, credentials, delivery status and retry policy.

---

## 11. Other Shared ERP Services

### 11.1 Audit management

Record important security and business events, including:

- Login and failed login attempts.
- Account recovery and MFA changes.
- User invitation, activation and suspension.
- Role and permission changes.
- Tenant configuration changes.
- Organizational changes.
- Approval and delegation changes.
- Sensitive data access, where required.
- Data exports and bulk operations.
- Platform support access.
- Administrative actions.

A useful audit record includes actor, tenant, action, resource, timestamp, outcome, correlation ID and relevant change details. Avoid logging passwords, tokens, secrets or unnecessary personal data.

Audit records should be protected from unauthorized modification and retained according to configurable policy.

### 11.2 Workflow and approval engine

Provide reusable workflow capabilities:

- Configurable workflow definitions.
- Conditional routing.
- Multi-level approval.
- Amount-based approval.
- Role-, position- and organization-based routing.
- Delegation.
- Escalation and reminders.
- Rejection and resubmission.
- Timeout and expiry.
- Versioning of workflow definitions.
- Dry-run or simulation where appropriate.
- Audit of every transition.

Business modules should own their business events and data; the shared workflow engine should orchestrate approved process definitions.

### 11.3 Scheduled tasks and background processing

Support:

- Recurring and one-time jobs.
- Tenant-aware job execution.
- Timezone-aware scheduling.
- Retry policies and dead-letter handling.
- Idempotent job execution.
- Concurrency controls.
- Job history and diagnostics.
- Cancellation and rescheduling.
- Platform and tenant job categories.
- Monitoring and alerting.

A scheduled task must carry a validated tenant context when it operates on tenant data. It must not infer tenant identity from an untrusted payload.

### 11.4 Document management

Provide shared file capabilities:

- Secure upload and download.
- Tenant-scoped storage.
- File metadata and categorization.
- Version history.
- Access control.
- Malware scanning and file validation.
- Retention and deletion policies.
- Document links to business records.
- Controlled sharing.
- Audit history.
- Large-file handling.

### 11.5 Number sequence management

Provide configurable numbering for records such as:

- Employee IDs.
- Customer codes.
- Sales quotations.
- Purchase requisitions.
- Purchase orders.
- Invoices.
- Payment vouchers.
- Journal entries.
- Stock transfer documents.

Sequences may need tenant, branch, financial year, module or document-type scope. The service must handle concurrency safely and define whether gaps are permitted. Financial or statutory numbering requirements must be validated against the relevant business and legal rules.

### 11.6 API and integration management

Support:

- API client registration.
- OAuth client credentials and authorization scopes.
- API keys only where appropriate and securely managed.
- Webhooks and event subscriptions.
- Tenant-specific integration configuration.
- Rate limits and quotas.
- Credential rotation.
- Integration health and delivery history.
- Retry and replay controls.
- Tenant approval for third-party access.
- Integration audit trails.

### 11.7 Localization

Support:

- Bangla and English UI resources.
- Tenant default language.
- User language preference.
- Bangladesh Standard Time and other supported timezones.
- BDT and additional currencies.
- Configurable date and number formats.
- Gregorian calendar and additional business calendars where required.
- Unicode and Bangla text throughout search, reports, exports and documents.

Localization must not change the stored meaning of dates, amounts or legal values. Store date/time values using consistent timezone-aware practices and render them according to user and tenant settings.

### 11.8 Feature and entitlement management

The platform should distinguish:

- Subscription plan entitlements.
- Tenant-enabled modules.
- Feature flags for controlled releases.
- Temporary trials.
- Custom enterprise entitlements.
- Usage warnings and limits.
- Platform security restrictions.

A feature flag is not a substitute for authorization. Disabling a menu or hiding a feature does not replace server-side access checks.

### 11.9 Search and reporting

Search and reporting services must apply tenant, role and record-level access filters. A user must not discover another tenant's records through global search, autocomplete, report exports or analytics.

---

## 12. Platform Administration and Tenant Administration

These should be separate administrative experiences with separate authorization boundaries.

### 12.1 SaaS Platform Administration

Operated by the ERP provider.

- Platform dashboard.
- Tenant registry and onboarding.
- Tenant provisioning and lifecycle.
- Subscription plans and billing.
- Platform users and administrators.
- Platform roles and permissions.
- Global configuration.
- Feature and entitlement management.
- Infrastructure and service monitoring.
- Platform audit and security logs.
- Controlled customer support access.
- Release and rollout management.
- Platform-wide operational governance.

### 12.2 Tenant Administration

Operated by each subscribing company.

- Company profile and legal information.
- Organization management.
- Branches and locations.
- Departments, teams and positions.
- User management and invitations.
- Tenant memberships.
- Roles and permissions.
- Data access policies.
- Approval authority and delegation.
- Tenant SMTP and communication providers.
- Language and regional settings.
- Module configurations.
- Workflows and business rules.
- API and integration settings.
- Document policies.
- Audit logs and access reviews.
- Data retention and export.

### 12.3 Administrative boundary

A tenant administrator must not automatically receive SaaS platform administrator privileges.

Platform support staff must not have unrestricted access to customer business data simply because they work for the provider. Support access should be:

- Explicitly authorized.
- Purpose-specific.
- Time-limited.
- Least-privileged.
- Tenant-aware.
- Audited.
- Revocable.

---

## 13. Suggested Navigation Structure

### 13.1 Platform Administration

```text
Platform Administration
├── Platform Dashboard
├── Tenant Management
│   ├── Tenant Registry
│   ├── Tenant Onboarding
│   ├── Tenant Provisioning
│   ├── Tenant Lifecycle
│   ├── Subscriptions
│   └── Tenant Usage
├── Platform Users & Administrators
├── Platform Roles & Permissions
├── Global Configuration
├── Feature & Entitlement Management
├── Infrastructure & Service Monitoring
├── Platform Audit Logs
└── Support Access Governance
```

### 13.2 Tenant Administration

```text
Tenant Administration
├── Company Dashboard
├── Company Profile
├── Organization Management
│   ├── Business Units
│   ├── Branches & Locations
│   ├── Departments
│   ├── Sections & Teams
│   ├── Positions & Designations
│   └── Reporting Hierarchy
├── User Management
│   ├── Users
│   ├── Invitations
│   ├── Memberships
│   ├── Account Security
│   └── Active Sessions
├── Roles & Permissions
│   ├── Roles
│   ├── Permission Matrix
│   ├── Data Access Policies
│   ├── Approval Authority
│   └── Delegation
├── Configuration
│   ├── General Settings
│   ├── Regional Settings
│   ├── Numbering & Sequences
│   ├── Module Settings
│   └── Security Policies
├── Communication Settings
│   ├── SMTP Providers
│   ├── Email Templates
│   ├── SMS Providers
│   └── Push Notifications
├── Workflow & Automation
├── Integration & API Management
├── Document Management
├── Scheduled Tasks
├── Audit & Activity Logs
└── Data Retention & Export
```

---

## 14. Recommended Technical Architecture

### 14.1 Logical architecture

```mermaid
flowchart TD
    subgraph Clients
        WEB[Web ERP]
        MOB[Mobile ERP]
        EXT[External APIs and Integrations]
    end

    WEB --> ENTRY
    MOB --> ENTRY
    EXT --> ENTRY

    ENTRY[API Gateway / Application Entry<br/>Authentication · Rate Limiting · Tenant Context]

    ENTRY --> CORE

    subgraph Core[Core Platform Services]
        ID[Identity and Authentication]
        TEN[Tenant and Membership Management]
        ORG[Organization Management]
        IAM[Authorization and Access Control]
        CFG[Configuration Management]
        COM[Communication Services]
        WF[Workflow and Approval]
        AUD[Audit and Governance]
        DOC[Document Management]
        JOB[Scheduled Jobs]
        INT[API and Integration Management]
    end

    CORE --> MODS

    subgraph MODS[ERP Business Modules]
        HR[HR]
        CRM[CRM]
        FIN[Finance]
        SALES[Sales]
        INV[Inventory]
        PROC[Procurement]
        FLEET[Fleet]
    end

    CORE --> INFRA
    MODS --> INFRA

    subgraph INFRA[Shared Infrastructure]
        DB[(SQL Server / Tenant Data Stores)]
        CACHE[(Cache)]
        MQ[Message Broker]
        FILES[(Object and Document Storage)]
        VAULT[Secret Manager]
        OBS[Monitoring and Logging]
    end
```

### 14.2 Architecture recommendations

- Start with a modular monolith if it is the most practical delivery approach, while maintaining clear module and service boundaries.
- Do not introduce microservices solely for architectural fashion.
- Centralize identity and tenant-context resolution.
- Enforce tenant isolation at every relevant data and service boundary.
- Use stable identifiers and versioned service contracts.
- Use asynchronous events for suitable cross-module processes.
- Use idempotency for retried commands and background jobs.
- Use a secret manager for credentials and integration secrets.
- Centralize audit and operational monitoring.
- Design database migrations and schema changes with controlled release processes.
- Keep platform administration separate from tenant administration.
- Ensure business modules own their domain data while consuming shared platform capabilities.

### 14.3 Core data entities (conceptual)

The following is a starting conceptual entity inventory, not a final physical database schema.

| Entity | Purpose |
|---|---|
| Tenant | Customer isolation boundary |
| TenantSubscription | Plan and subscription relationship |
| TenantDomain | Tenant URL/domain mapping |
| Identity | Central person or system identity |
| UserCredential | Authentication credential metadata |
| UserSession | Active/revocable session |
| TenantMembership | Identity's access relationship to a tenant |
| Invitation | Account or membership invitation |
| OrganizationUnit | Branch, department, business unit, team, etc. |
| Position | Organizational position or job role |
| EmployeeOrganizationAssignment | Effective-dated employee assignment |
| ReportingRelationship | Effective-dated manager/report relationship |
| Role | Named permission bundle |
| Permission | Module/resource/action permission |
| RoleAssignment | Role assignment to a user or membership |
| DataAccessPolicy | Record scope and contextual restrictions |
| Delegation | Temporary transfer of authority |
| ApprovalLimit | Approval threshold and scope |
| ConfigurationDefinition | Metadata describing a setting |
| ConfigurationValue | Scoped configuration value |
| ConfigurationVersion | Configuration history |
| SecretReference | Reference to a protected secret, not the secret itself |
| EmailProviderConfiguration | Tenant email provider metadata |
| NotificationTemplate | Localized communication template |
| NotificationMessage | Queued or processed communication |
| WorkflowDefinition | Versioned workflow configuration |
| WorkflowInstance | Runtime workflow |
| AuditEvent | Security or business audit event |
| ScheduledJob | Job definition and schedule |
| JobExecution | Job attempt and outcome |
| DocumentMetadata | File metadata and ownership |
| NumberSequence | Scoped document-number sequence |
| ApiClient | Registered integration client |
| FeatureEntitlement | Tenant/module/feature availability |

---

## 15. Key End-to-End Business Scenarios

### Scenario A: New Bangladesh company subscribes to the ERP

**Actors:** SaaS sales/onboarding team, platform administrator, customer owner.

1. Customer submits company details.
2. Platform creates a pending tenant application.
3. Required company information and documents are reviewed.
4. Subscription and entitlements are assigned.
5. Tenant infrastructure and initial configuration are provisioned.
6. Tenant owner receives an invitation.
7. Owner verifies identity and activates the account.
8. Owner configures company profile, language, timezone and communication settings.
9. Owner creates branches, departments and initial users.
10. Tenant begins using enabled ERP modules.

**Expected controls:** duplicate tenant checks, approval history, provisioning logs, secure invitation, tenant isolation verification and audit history.

### Scenario B: Employee joins a manufacturing company

**Actors:** HR officer, new employee, identity service, communication service.

1. HR creates an employee record.
2. HR requests a login account.
3. Identity service checks for an existing identity.
4. The platform creates or reuses the appropriate identity.
5. A tenant membership is created.
6. An invitation is sent using the tenant's configured email service.
7. Employee verifies identity and activates the account.
8. Initial roles and organizational scope are applied.
9. Employee can access only permitted ERP functions.

**Expected controls:** invitation expiry, duplicate identity detection, role validation, tenant context and audit history.

### Scenario C: Branch manager approves an expense

**Actors:** Employee, branch manager, workflow engine, Finance module.

1. Employee submits an expense claim.
2. Finance validates required fields and supporting documents.
3. Workflow identifies the employee's applicable organization and approval route.
4. Authorization checks the manager's role, branch scope and approval limit.
5. The manager approves or rejects the claim.
6. The decision and reason are recorded.
7. The workflow proceeds to the next approval or Finance processing.

**Expected controls:** no self-approval, current authority validation, effective-dated organization, approval limit and audit trail.

### Scenario D: Tenant changes SMTP provider

**Actors:** Tenant administrator, configuration service, secret manager, communication service.

1. Tenant administrator enters new provider settings.
2. Platform validates supported fields and scope.
3. Credentials are securely submitted to the secret manager.
4. A secret reference is stored with the provider configuration.
5. The communication service tests the connection.
6. Authorized administrator confirms activation.
7. The new configuration becomes effective.
8. Queued messages use the correct approved configuration according to the defined cutover policy.
9. The change is audited and the old secret is revoked or retained only as policy allows.

**Expected controls:** secret masking, encrypted transport, permission checks, test result, rollback strategy and audit history.

### Scenario E: Employee transfers between branches

**Actors:** HR officer, department manager, workflow engine, authorization service.

1. Transfer is proposed.
2. Target organization and position are validated.
3. Required approvals are obtained.
4. Effective date is recorded.
5. Previous assignment is closed.
6. New assignment is created.
7. Applicable data scope and approval authority are recalculated.
8. Relevant parties are notified.
9. Historical records remain unchanged.

**Expected controls:** effective dating, approval history, no unintended historical reassignment and timely access updates.

### Scenario F: SaaS support engineer needs temporary access

**Actors:** Customer administrator, support engineer, platform access governance.

1. Support request is created with a business reason.
2. Customer or authorized platform approver grants scoped access, according to support policy.
3. Access is limited to a tenant, function and time window.
4. Support engineer performs the approved activity.
5. All relevant access and actions are audited.
6. Access expires or is revoked.
7. Customer can review the access history.

**Expected controls:** least privilege, time limit, reason, approval, audit and revocation.

---

## 16. Non-Functional and Security Requirements

The Core Platform must meet enterprise-level non-functional requirements.

### 16.1 Security

- Strong authentication and MFA options.
- Secure password storage.
- Least-privilege authorization.
- Server-side tenant isolation.
- Protection against cross-tenant access.
- Encryption in transit and at rest where appropriate.
- Secure secret management.
- Session revocation.
- API security and rate limiting.
- Secure file upload and download.
- Security event monitoring.
- Regular vulnerability assessment and security testing.

### 16.2 Availability and resilience

The platform should support high availability, backup, disaster recovery and controlled restoration.

The wider ERP baseline discussed for this project includes:

- Target availability: 99.9%.
- Recovery Point Objective (RPO): 1 hour.
- Recovery Time Objective (RTO): 4 hours.
- Configurable backup retention.
- Bangladesh-based hosting preference.
- High-availability disaster recovery.

These are platform targets to validate through architecture, infrastructure design and operational testing.

### 16.3 Performance and scale

The initial platform baseline includes approximately 2,000 simultaneous active users, with growth expected as more tenants are onboarded.

A previously discussed normal application response target is 95% of requests within 2 seconds. This target should be refined by operation type; large reports, bulk imports and complex exports need separate performance objectives.

### 16.4 Audit and retention

- Comprehensive audit logging.
- Configurable retention policies.
- Controlled deletion and data exit.
- Legal hold support where required.
- Tenant-aware export.
- Immutable or tamper-resistant handling for critical audit evidence.
- Access review and privileged-user monitoring.

### 16.5 Localization and usability

- Bangla and English.
- Tenant default language.
- User display-language preference.
- Bangladesh timezone support.
- Responsive web and mobile experience.
- Accessible and consistent navigation.
- Clear error messages and validation.
- Consistent localization across notifications, reports and exports.

---

## 17. Common Design Mistakes to Avoid

| Mistake | Risk |
|---|---|
| Treating user and employee as the same entity | Prevents external auditors, consultants and other non-employees from being modelled correctly |
| Trusting tenant ID supplied by the browser | Can enable cross-tenant access |
| Giving tenant administrators platform privileges | Breaks the platform/tenant security boundary |
| Using only roles for authorization | Cannot express record-level or contextual rules adequately |
| Hardcoding company settings | Makes the ERP difficult to configure and maintain |
| Storing SMTP passwords in ordinary configuration tables | Exposes sensitive credentials |
| Implementing separate login systems in each module | Creates inconsistent identity and security controls |
| Overwriting historical organization assignments | Can distort historical approvals and reporting |
| Relying on hidden menus for security | Direct API or resource access may remain exposed |
| Ignoring tenant context in background jobs | Can cause cross-tenant data leakage |
| Changing settings without version history | Makes investigations and rollback difficult |
| Giving support staff permanent unrestricted access | Creates unnecessary customer-data exposure |
| Treating feature flags as permissions | Can expose functionality to unauthorized users |
| Allowing ungoverned role creation | Can create excessive or conflicting privileges |

---

## 18. Recommended Delivery Sequence

The Core Platform should be delivered in a dependency-aware sequence.

| Phase | Scope | Why it comes here |
|---|---|---|
| 1 | Tenant model, tenant context and isolation | Every tenant-aware service depends on this |
| 2 | Identity, authentication and memberships | Establishes secure user access |
| 3 | User lifecycle and organization structure | Provides users and organizational context |
| 4 | Roles, permissions and data scopes | Controls access to all modules |
| 5 | Configuration and secret management | Enables tenant-specific operation safely |
| 6 | Email, notifications and templates | Supports invitations and operational communication |
| 7 | Audit and governance | Makes platform actions traceable |
| 8 | Workflow, approval and delegation | Enables common business processes |
| 9 | Documents, numbering and scheduled jobs | Provides shared operational capabilities |
| 10 | API, integrations, localization and feature entitlements | Completes the extensible platform foundation |

Some infrastructure and security work must begin in Phase 1 rather than waiting until later. This sequence describes capability delivery and dependency order, not permission to postpone foundational security.

---

## 19. Recommended Reference Resources

The following established resources are useful for detailed design and validation:

### Microsoft architecture and identity

- [Microsoft Learn — SaaS and multitenant architecture](https://learn.microsoft.com/azure/architecture/guide/multitenant/overview)
- [Microsoft Learn — Identity considerations for multitenant solutions](https://learn.microsoft.com/azure/architecture/guide/multitenant/considerations/identity)
- [Microsoft Learn — Tenancy models](https://learn.microsoft.com/azure/architecture/guide/multitenant/considerations/tenancy-models)
- [Microsoft Learn — Azure App Configuration](https://learn.microsoft.com/azure/azure-app-configuration/overview)
- [Microsoft Learn — Azure Key Vault](https://learn.microsoft.com/azure/key-vault/general/overview)

### OWASP application security

- [OWASP Cheat Sheet Series — Multi-Tenant Security](https://cheatsheetseries.owasp.org/cheatsheets/Multi_Tenant_Security_Cheat_Sheet.html)
- [OWASP — Authorization Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html)
- [OWASP — Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)
- [OWASP — Secrets Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)

### NIST access control

- [NIST — Role-Based Access Control (RBAC)](https://csrc.nist.gov/projects/role-based-access-control)

These resources provide architectural and security guidance. They do not replace Bangladesh-specific legal review, contractual requirements or security testing of the implemented platform.

---

## 20. Final Recommendations

The ERP should be built on a dedicated **Core Platform & Administration** foundation.

The most important decisions to settle before detailed module development are:

1. Tenant boundary and hybrid data-isolation strategy.
2. Central identity and tenant-membership model.
3. User-versus-employee separation.
4. Organizational hierarchy and effective-dated assignments.
5. RBAC combined with data scope and contextual authorization.
6. Platform, tenant, branch, module and user configuration model.
7. Secure tenant-specific SMTP and communication services.
8. Shared workflow, audit, document and background-job services.
9. Platform administration versus tenant administration boundaries.
10. Tenant-aware security, monitoring, retention and data exit.

**Recommended architectural decision:** use a central user identity with tenant-specific memberships, not a completely separate identity for every company. Combine this with strict tenant isolation, granular authorization and auditable administrative access.

This foundation should be established before CRM, HR, Finance or other business modules are finalized. It will give every module a consistent, secure and reusable platform on which to operate.

---

*End of document.*
