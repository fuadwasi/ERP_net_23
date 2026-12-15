# Runbook: Incident Response

1. **Detect/triage**: use health/readiness, metrics, logs, user reports; assign severity (SEV1 outage/data exposure -> SEV2 degraded -> SEV3 minor) and incident commander; open timeline.
2. **Contain**: for suspected credential/secret exposure rotate affected secret via `POST /api/v1/secrets`/provider update and revoke sessions (`DELETE /api/v1/auth/sessions/{id}` or disable user/role); for suspected tenant isolation issue disable cache and inspect audit; for compromised tenant suspend tenant; disable affected API client (`rotate` or disable).
3. **Preserve evidence**: do not delete audit records; export audit/queue/import logs (respecting PII); verify hash chain `GET /api/v1/audit/verify`.
4. **Eradicate/recover**: rollback release (see release runbook) or forward-fix migration; restore DB from backup if corruption; verify health/readiness and smoke tests.
5. **Notify**: follow legal/regulatory/tenant notification requirements (Bangladesh applicable law and contracts); involve data protection/legal; no speculation to tenants until verified.
6. **Post-incident**: blameless postmortem within 5 business days, root cause, action items with owners/dates, security review/ADR updates, runbook/test additions, update risk register.

BMAD agent: Winston
