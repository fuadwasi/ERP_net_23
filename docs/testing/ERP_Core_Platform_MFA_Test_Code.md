# MFA Test Code Mode (Testing/Staging Only)

## Purpose

For non-production test environments where an administrator account has MFA enabled but no authenticator is available, the API supports an explicitly configured fixed six-digit MFA test code.

This is **not a production feature**. It is fail-closed and disabled by default.

## Server-side configuration

Configure these values through environment variables or server-side configuration only:

| Key | Required | Description |
|---|---|---|
| `Security:Testing:FixedMfaCodeEnabled` | Yes | Must be exactly `true` to enable the test code path. Any other value leaves the feature disabled. |
| `Security:Testing:FixedMfaCode` | Yes | Six-digit numeric test code. If missing or not six digits, the feature fails closed. Never commit this value to git or put it in tenant configuration. |
| `Security:Testing:FixedMfaCodeEmails` | Yes | Comma- or semicolon-separated allowlist of account emails permitted to use the test code. An empty allowlist disables the bypass. |

Environment variable examples (use a secret value managed server-side):

```bash
Security__Testing__FixedMfaCodeEnabled=true
Security__Testing__FixedMfaCode=<six-digit-test-code>
Security__Testing__FixedMfaCodeEmails=admin@example.test
```

## Behavior and guardrails

- Disabled by default (`FixedMfaCodeEnabled=false` in `appsettings.json`).
- Fails closed if the code is missing/malformed, the allowlist is empty, or the signing-in email is not allowlisted.
- Works only after the password is verified and only for accounts with MFA enabled.
- Normal TOTP codes and one-time recovery codes continue to work.
- Also supports the authenticated `POST /api/v1/auth/mfa/verify` enrollment verification step for allowlisted accounts.
- Uses constant-time comparison for the configured six-digit code.
- Never logs the code. Successful use writes an audit event `auth.mfa.test_code_used` with only the context (`login` or `verify`) recorded.
- Not exposed through tenant configuration APIs, the admin UI, or the database configuration definitions table.
- No default test code is stored in source control.

## Operator notes

- Remove or set `Security__Testing__FixedMfaCodeEnabled=false` after testing, then restart the API service.
- Restrict the allowlist to the minimum required test administrator accounts.
- Rotate/change the test code if it is shared broadly, and never reuse it as a real production secret.
- For production, prefer real TOTP enrollment and recoverable MFA recovery codes instead of this test mode.
