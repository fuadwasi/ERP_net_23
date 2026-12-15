# Runbook: Tenant Onboarding and Provisioning

**Prerequisites**: platform administrator with MFA; plan and owner email ready; unique tenant code/domain.
1. Create tenant: `POST /api/v1/tenants` `{code, name, legalName}` (platform admin token).
2. Provision tenant: `POST /api/v1/tenants/{id}/provision` `{planCode, ownerEmail, ownerName}`. This creates owner invitation, default BD/BDT/Asia/Dhaka/bn-BD/en settings and subscription metadata.
3. Confirm invitation email is **queued** (not sent inline): `GET /api/v1/email-queue?status=Queued`; dispatcher delivers it every 60s (configurable) or call admin check after interval.
4. Owner accepts invitation (`POST /api/v1/invitations/accept`), signs in, completes mandatory MFA enrollment/verification, selects tenant session.
5. Verify tenant isolation: owner token cannot read another tenant resources (404), audit log has provisioning events, `/health/ready` OK.
6. Optional: add tenant domain `POST /api/v1/tenants/{id}/domains`; grant module entitlements.
**Rollback**: retire tenant (`POST /api/v1/tenants/{id}/retire`) if onboarding abandoned; audit is preserved.

BMAD agent: Winston
