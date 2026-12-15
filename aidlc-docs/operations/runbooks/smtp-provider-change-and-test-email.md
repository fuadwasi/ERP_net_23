# Runbook: SMTP/Provider Change and Queued Test Email

1. Store new provider credential as a secret reference (`POST /api/v1/secrets`) — value is encrypted/masked and never returned in list responses.
2. Update tenant provider: `POST /api/v1/email/providers` with host/port/TLS/username/from/reply-to/secretReferenceId/maxPerCycle. Secret value is resolved only by the email adapter at dispatch time.
3. Never place SMTP passwords in provider metadata, config rows, source, logs or tickets.
4. Send queued test email: `POST /api/v1/email/test` (idempotency key recommended). Confirm response status `Queued` and row in `GET /api/v1/email-queue/{messageId}`; confirm nothing was sent inline.
5. Wait for dispatcher cycle (default 60s; configurable `Communication:EmailQueue:DispatchIntervalSeconds`) or trigger via operations procedure; verify status `Sent`, attempt count 1, provider message id, no error code.
6. Rollback: restore previous provider config/secret reference; queued messages retry with backoff, dead-letters visible in queue. Audit actions recorded.

BMAD agent: Winston
