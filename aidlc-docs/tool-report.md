# Tooling and Pre-flight Report

**Date**: 2026-12-15

| Tool | Version / Path | Purpose |
|---|---|---|
| git | 2.56.1.windows.2 | Version control |
| .NET SDK | 10.0.405 (target) and 11.0.101 installed | ASP.NET Core / EF Core / xUnit (target .NET 10 LTS per locked defaults) |
| .NET runtimes | Microsoft.NETCore.App 10.0.15, 10.0.16, 11.0.0, 11.0.1; ASP.NET Core 10.0.15, 10.0.16, 11.0.0, 11.0.1 | Runtime execution |
| Node.js | v26.14.0 | Angular console / Playwright tooling |
| npm | 11.21.3 | Package management |
| Docker | 29.10.1 | SQL Server 2022 development container |
| Python | 3.12.10 | Optional workbook generation |
| uv | 0.13.13 | BMAD setup tooling |
| antigravity-cli (`agy`) | 1.5.31 at `C:\Users\BS01668\AppData\Local\agy\bin\agy.exe` | Independent document verification (AMD-05) |

## `agy` print-mode check

Command:

```powershell
agy -p "Reply with exactly: AGY_OK" --output-format text
```

Output:

```text
AGY_OK
```

Status: PASS. `agy` is available for non-interactive document verification.

## AI-DLC rules check

```powershell
Test-Path ".aidlc\aidlc-rules\aws-aidlc-rules\core-workflow.md"   # True
Get-Content ".aidlc\aidlc-rules\VERSION"                           # 1.0.0
```

Status: PASS (AWS AI-DLC rules v1.0.0 imported unedited).

## BMAD setup check

- Core-tools 7.2.1 and method 7.2.1 installed (`_bmad/scripts`, `_bmad/method/scripts`, `_bmad/config.toml`).
- Config answers: `core.project_name = ERP_net_23`, `core.output_folder = {project-root}/_bmad-output`, `modules.core-tools.design_system = ""`, `modules.method.repo_topology = "monorepo"`.

## Deviations / notes

- Locked defaults propose ASP.NET Core on .NET 10 LTS; .NET 10 SDK 10.0.405 and runtime 10.0.x are installed, so the solution targets `net10.0` (no override required).
- `.NET 11` SDK is also present but is not the target.
- No secrets or credentials are recorded in this report.
