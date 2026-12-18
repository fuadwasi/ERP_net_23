import { defineConfig, devices } from "@playwright/test";
import * as fs from "node:fs";
import * as path from "node:path";

function loadEnv(): Record<string, string> {
  const result: Record<string, string> = {};
  const envPath = path.resolve(__dirname, "..", ".env");
  if (fs.existsSync(envPath)) {
    for (const line of fs.readFileSync(envPath, "utf8").split(/\r?\n/)) {
      const trimmed = line.trim();
      if (!trimmed || trimmed.startsWith("#") || !trimmed.includes("="))
        continue;
      const index = trimmed.indexOf("=");
      result[trimmed.slice(0, index)] = trimmed.slice(index + 1);
    }
  }
  return result;
}

const fileEnv = loadEnv();
const baseConnection =
  process.env.ERPNET_TEST_CONNECTION ??
  fileEnv.ERPNET_TEST_CONNECTION ??
  "Server=localhost;Database=ErpNet_Test;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False";
const e2eConnection = baseConnection.replace(
  /Database=[^;]+/i,
  "Database=ErpNet_E2E",
);
// Generate a deterministic per-checkout test-only MFA code unless the caller supplied one; it is
// shared with Playwright workers and the local API webServer without committing a literal secret.
function defaultTestMfaCode(): string {
  let hash = 2166136261;
  for (const ch of __dirname) {
    hash ^= ch.charCodeAt(0);
    hash = Math.imul(hash, 16777619);
  }
  return String(100000 + ((hash >>> 0) % 900000));
}
const fixedMfaCode = process.env.E2E_FIXED_MFA_CODE ?? defaultTestMfaCode();
process.env.E2E_FIXED_MFA_CODE = fixedMfaCode;

export default defineConfig({
  testDir: "./tests",
  timeout: 60_000,
  expect: { timeout: 30_000 },
  fullyParallel: false,
  workers: 1,
  reporter: [["list"]],
  use: {
    baseURL: "http://localhost:4200",
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
  webServer: [
    {
      command:
        "dotnet run --project ../src/Erp.Api --no-launch-profile --urls http://localhost:5080",
      url: "http://localhost:5080/health/ready",
      timeout: 180_000,
      reuseExistingServer: !process.env.CI,
      env: {
        ASPNETCORE_ENVIRONMENT: "Development",
        ConnectionStrings__Default: e2eConnection,
        Jwt__SigningKey: "E2E-Signing-Key-At-Least-32-Bytes-Long-2026",
        Seed__AdminEmail: "admin@erp.local",
        Seed__AdminPassword: "E2eAdmin!2026",
        Seed__DemoTenant: "true",
        Seed__DemoEmail: "demo@erp.local",
        Seed__DemoPassword: "E2eDemo!2026",
        Communication__EmailQueue__Enabled: "true",
        Communication__EmailQueue__DispatchIntervalSeconds: "60",
        Security__Testing__FixedMfaCodeEnabled: "true",
        Security__Testing__FixedMfaCode: fixedMfaCode,
        Security__Testing__FixedMfaCodeEmails: "admin@erp.local",
        Storage__LocalPath: path.resolve(__dirname, "..", ".e2e-storage"),
        Crm__DemoData__Enabled: "true",
        Crm__DemoData__ResetEnabled: "false",
        Crm__ExpiryJob__IntervalSeconds: "3600",
      },
    },
    {
      command: "npm --prefix ../web start -- --port 4200",
      url: "http://localhost:4200",
      timeout: 180_000,
      reuseExistingServer: !process.env.CI,
    },
  ],
});
