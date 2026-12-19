# CRM `agy` Verification Evidence

Save command, full prompt and raw output for every CRM BMAD batch under this folder as `YYYYMMDD-HHmm-{batch}.md` (UTF-8). Log every finding in `issue-log.md` with `AGY-CRM-xxx` IDs.

Verification command pattern:

```powershell
$prompt = @'
You are an independent document verifier for ERP_net_23 CRM module (crm.quotations). Do not modify any files.
Verify the listed CRM BMAD documents against the CRM spec Revision 0.2, execution plan, full execution pipeline, AGENTS.md/.agents rules, platform amendments AMD-01..05 and existing platform architecture.
Check completeness, traceability, contradictions, placeholders, Given/When/Then criteria, BMAD agent authorship lines, tenant/RLS/auth/status rules, snapshot/immutability/approval hash/expiry/acceptance/Lost/idempotency/concurrency/dashboard/PDF/audit/queued-email/cache/bilingual/BDT-Dhaka/bulk-demo-deploy requirements, and common-mistake safeguards.
Return a findings table (AGY-CRM-xxx, severity Blocking/Major/Minor, file/section, issue, evidence, recommended fix), then PASS/FAIL verdict and any checks not possible.
Documents to verify:
<actual batch paths>
'@
$batch = "requirements"
$out = "aidlc-docs/modules/crm/reviews/agy/$(Get-Date -Format yyyyMMdd-HHmm)-$batch.md"
New-Item -ItemType Directory -Force -Path (Split-Path $out) | Out-Null
$agyArgs = @("-p", $prompt, "--print-timeout", "15m", "--output-format", "text")
$header = @"
# CRM agy verification - $batch

## Command
agy -p "<verification prompt below>" --print-timeout 15m --output-format text

## Prompt
$prompt

## Output
"@
Set-Content -Path $out -Value $header -Encoding UTF8
$result = & agy @agyArgs 2>&1
Add-Content -Path $out -Value ($result | Out-String) -Encoding UTF8
$result
```

Gate rule: no gate with unresolved valid findings; Blocking/Major fixed and re-verified; Minor fixed or PO-accepted with rationale; false positives cited; waivers documented in audit/decision log. `agy` never authors official artifacts.
