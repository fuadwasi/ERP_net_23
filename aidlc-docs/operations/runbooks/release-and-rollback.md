# Runbook: Release and Rollback

## Release
1. Confirm CI green: build (0 warnings), unit/architecture/API tests, coverage floors, Angular tests/lint/format/build, Playwright E2E, vulnerable package scan, secret scan, migration review.
2. Confirm release gate: `git status` clean, BMAD docs/`agy` evidence closed, legal sign-off prerequisite noted, backups current.
3. Build/tag artifacts: `git tag v1.0.0`; push tag; container images pinned by digest in production.
4. Deploy to staging, run smoke checks (health/ready, login/MFA, localized UI, queued email dispatcher, legal resolve, cache invalidation, import/export, audit verify, module list).
5. Production deploy in maintenance/rolling mode; watch readiness/metrics/logs for 30 minutes; run smoke checks.

## Rollback
- Application: redeploy previous image/tag (e.g. previous `v*`), restart; verify `/health/ready`.
- Database: prefer forward-fix; if destructive issue, restore verified backup per backup runbook and redeploy previous tag; announce data-loss window/RPO per incident process.
- Config/flags: toggle `Platform:Cache:Enabled`, `Communication:EmailQueue:Enabled`, roll back provider secret references; never disable security controls silently.
- Post-rollback: record incident timeline, root cause, follow-up migration/tests, update audit/state.

BMAD agent: Winston
