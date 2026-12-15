# ERP_net_23 - ERP Core Platform & Foundation

Bangladesh-focused, bilingual (Bangla `bn-BD` + English `en`), multi-tenant SaaS ERP Core Platform built with ASP.NET Core (.NET 10 LTS), EF Core, SQL Server 2022, Angular and Playwright, using AWS AI-DLC and BMAD delivery governance.

> **Status**: Delivery in progress - official planning and design artifacts are under `aidlc-docs/`; application code is created only after the Application Design and Units Generation gates are approved.

## Repository layout

| Path | Purpose |
|---|---|
| `docs/Requirements/` | Working requirements: foundation knowledge, binding amendments AMD-01 to AMD-05, line-indexed TOC |
| `docs/` | Working delivery plan and runbook (archived before public release; `docs/api/openapi.yaml` retained) |
| `aidlc-docs/` | Official AI-DLC / BMAD artifacts: requirements, design, plans, construction evidence, operations runbooks, `reviews/agy/` |
| `.aidlc/aidlc-rules/` | AWS AI-DLC rules v1.0.0, imported unedited |
| `_bmad/` | BMAD method and core-tools configuration/scripts |
| `.agents/rules/`, `.agents/skills/` | Project rules and skills (Bangladesh compliance/i18n, queued email/caching, architecture/security) |
| `api/` (planned) | ASP.NET Core modular monolith API |
| `web/` (planned) | Angular standalone console |
| `tests/` (planned) | Unit, architecture, API/integration tests |
| `e2e/` (planned) | Playwright UI tests |

## Setup / Run / Test

These commands will be finalised during Construction and verified from a clean clone.

```powershell
# Install dependencies
make install

# Start SQL Server 2022 and run API + console
make run

# Run all test suites
make test

# Run format and lint checks
make lint
```

Manual equivalents:

```powershell
docker compose up -d mssql
dotnet build
dotnet test
cd web; npm ci; npm test -- --watch=false --coverage; npm run lint; npm run format:check
cd ..\e2e; npx playwright test
```

## Configuration and secrets

- Copy `.env.example` to `.env` and replace placeholders. Never commit `.env`, passwords, keys, tokens or real SMTP credentials.
- All outbound email is persisted to the database email queue and dispatched by a scheduled background worker every **60 seconds by default** (configurable via `Communication:EmailQueue:*`). Request paths and modules never open SMTP connections.
- Tenant-safe in-memory caching is configured via `Platform:Cache:*`; jurisdiction/localization defaults are `BD`, `BDT`, `Asia/Dhaka`, `bn-BD` and `en`.

## Document verification and gates

After each BMAD document batch, independent verification is run with antigravity-cli (`agy`) in print mode and evidence is saved under `aidlc-docs/reviews/agy/` with findings tracked in `issue-log.md` (`AGY-xxx`). No AI-DLC gate is approved with an unresolved valid finding (see AMD-05 / pipeline section 3.4).

## Delivery references

- `docs/ERP_Core_Platform_Full_Execution_Pipeline.md` - end-to-end execution runbook
- `docs/ERP_Core_Platform_Work_Plan.md` - delivery work plan
- `AGENTS.md` - repository rules and commands
