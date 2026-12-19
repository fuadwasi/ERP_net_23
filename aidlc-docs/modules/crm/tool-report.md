# CRM Module Tool Report

| Tool | Version / result | Path / notes |
|---|---|---|
| git | branch `feature/crm-quotations-module`, HEAD `6c53df6` at Phase 0 start | user author; no AI co-author lines |
| dotnet | SDK 11.0.101; projects target `net10.0`; EF Core CLI 10.0.0 available | `dotnet ef --version` |
| node | v26.14.0 | npm 11.21.3 |
| python | 3.12.10 | optional tooling |
| docker | pre-flight check performed during execution; SQL Server real DB for API tests | compose file `docker-compose.yml` |
| agy | 1.5.31; `agy -p "Reply with exactly: AGY_OK" --output-format text` -> `AGY_OK` | mandatory document verification tool |
| AI-DLC rules | `.aidlc/aidlc-rules/VERSION = 1.0.0` unedited | never edit |
| BMAD scaffold | `_bmad/` present | specialists via skills/prompts; artifacts in `aidlc-docs/modules/crm/` |
| Baseline tests (before CRM) | API 134/134, Unit 25/25, Architecture 26/26, Angular 25/25, Angular build success | recorded from prior verified run; re-checked during construction |

No secrets or credentials are recorded in this file or repository.
