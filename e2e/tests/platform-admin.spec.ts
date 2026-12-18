import { test, expect, request } from "@playwright/test";

const ADMIN_EMAIL = "admin@erp.local";
const ADMIN_PASSWORD = "E2eAdmin!2026";
const MFA_CODE = process.env.E2E_FIXED_MFA_CODE ?? "";

async function ensurePlatformAdminMfa(): Promise<void> {
  const api = await request.newContext({ baseURL: "http://localhost:5080" });
  try {
    const login = await api.post("/connect/token", {
      form: {
        grant_type: "password",
        username: ADMIN_EMAIL,
        password: ADMIN_PASSWORD,
      },
    });
    if (!login.ok()) {
      // MFA is already enabled (or the account is already protected).
      return;
    }
    const body = (await login.json()) as {
      access_token?: string;
      user?: { mfaEnabled?: boolean };
    };
    if (body.user?.mfaEnabled) return;
    expect(
      MFA_CODE,
      "E2E_FIXED_MFA_CODE is required to enroll platform admin MFA",
    ).not.toBe("");
    const headers = { Authorization: `Bearer ${body.access_token}` };
    const enroll = await api.post("/connect/mfa/enroll", { headers, data: {} });
    expect(enroll.ok()).toBeTruthy();
    const verify = await api.post("/connect/mfa/verify", {
      headers,
      data: { code: MFA_CODE },
    });
    expect(verify.ok()).toBeTruthy();
  } finally {
    await api.dispose();
  }
}

async function signInPlatformAdmin(
  page: import("@playwright/test").Page,
): Promise<void> {
  await page.goto("/login");
  await page.getByLabel("Email").fill(ADMIN_EMAIL);
  await page.getByLabel("Password").fill(ADMIN_PASSWORD);
  await page.getByRole("button", { name: "Sign in" }).click();
  const mfaInput = page.getByLabel("MFA code or recovery code");
  await Promise.race([
    mfaInput.waitFor({ state: "visible", timeout: 10_000 }),
    page.waitForURL(/\/platform$/, { timeout: 10_000 }),
  ]).catch(() => undefined);
  if (await mfaInput.isVisible().catch(() => false)) {
    await mfaInput.fill(MFA_CODE);
    await page.getByRole("button", { name: "Verify MFA" }).click();
  }
  await expect(page).toHaveURL(/\/platform$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Platform", exact: true }),
  ).toBeVisible();
}

test.beforeAll(async () => {
  await ensurePlatformAdminMfa();
});

test("platform admin console splits content into working sidebar routes with server-side paging", async ({
  page,
}) => {
  const consoleErrors: string[] = [];
  const failedResponses: string[] = [];
  const pagedResponses: Array<{ url: string; body: any }> = [];
  page.on("console", (message) => {
    if (message.type() === "error") {
      const source = message.location().url ?? "";
      if (!source.includes("/connect/token"))
        consoleErrors.push(message.text());
    }
  });
  page.on("pageerror", (error) => consoleErrors.push(String(error)));
  page.on("response", async (response) => {
    const url = new URL(response.url());
    if (response.status() >= 400 && url.pathname !== "/connect/token") {
      failedResponses.push(`${response.status()} ${url.pathname}${url.search}`);
    }
    if (
      url.pathname === "/api/app/platform/tenants" ||
      url.pathname === "/api/app/platform/audit" ||
      url.pathname === "/api/app/modules/" ||
      url.pathname === "/api/app/modules"
    ) {
      if (
        url.searchParams.has("page") &&
        url.searchParams.has("pageSize") &&
        response.ok()
      ) {
        pagedResponses.push({
          url: url.pathname + url.search,
          body: await response.json(),
        });
      }
    }
  });

  await page.setViewportSize({ width: 1440, height: 900 });
  await signInPlatformAdmin(page);

  const sidebar = page.locator("#platform-sidebar");
  await expect(sidebar).toBeVisible();
  const links = sidebar.locator(".erp-nav a");
  await expect(links).toHaveCount(10);
  await expect(
    sidebar.getByRole("link", { name: "Platform Dashboard" }),
  ).toHaveClass(/active/);

  await sidebar.getByRole("link", { name: "Tenants / Onboarding" }).click();
  await expect(page).toHaveURL(/\/platform\/tenants$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Tenants / Onboarding" }),
  ).toBeVisible();
  await expect(
    sidebar.getByRole("link", { name: "Tenants / Onboarding" }),
  ).toHaveClass(/active/);
  await expect(page.locator("table").first()).toContainText("DEMO");
  await expect
    .poll(() =>
      pagedResponses.some(
        (entry) =>
          entry.url.startsWith("/api/app/platform/tenants") &&
          entry.url.includes("page=1") &&
          entry.url.includes("pageSize=20") &&
          Array.isArray(entry.body.items) &&
          typeof entry.body.totalCount === "number",
      ),
    )
    .toBeTruthy();

  await sidebar.getByRole("link", { name: "Platform Audit" }).click();
  await expect(page).toHaveURL(/\/platform\/audit$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Platform Audit" }),
  ).toBeVisible();
  await expect
    .poll(() =>
      pagedResponses.some(
        (entry) =>
          entry.url.startsWith("/api/app/platform/audit") &&
          entry.url.includes("page=1") &&
          entry.url.includes("pageSize=20") &&
          Array.isArray(entry.body.items) &&
          typeof entry.body.totalCount === "number",
      ),
    )
    .toBeTruthy();

  await sidebar.getByRole("link", { name: "Modules", exact: true }).click();
  await expect(page).toHaveURL(/\/platform\/modules$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Modules", exact: true }),
  ).toBeVisible();
  await expect
    .poll(() =>
      pagedResponses.some(
        (entry) =>
          (entry.url.startsWith("/api/app/modules/") ||
            entry.url.startsWith("/api/app/modules?")) &&
          entry.url.includes("page=1") &&
          entry.url.includes("pageSize=20") &&
          Array.isArray(entry.body.items) &&
          typeof entry.body.totalCount === "number",
      ),
    )
    .toBeTruthy();

  await sidebar.getByRole("link", { name: "Plans & Entitlements" }).click();
  await expect(page).toHaveURL(/\/platform\/plans$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Plans & Entitlements" }),
  ).toBeVisible();

  await sidebar.getByRole("link", { name: "Global Config" }).click();
  await expect(page).toHaveURL(/\/platform\/configuration$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Global Config" }),
  ).toBeVisible();

  await sidebar.getByRole("link", { name: "Support Access Grants" }).click();
  await expect(page).toHaveURL(/\/platform\/support$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Support Access Grants" }),
  ).toBeVisible();

  await sidebar
    .getByRole("link", { name: "Infrastructure Monitoring" })
    .click();
  await expect(page).toHaveURL(/\/platform\/monitoring$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Infrastructure Monitoring" }),
  ).toBeVisible();
  await expect(page.locator(".code-block")).toContainText("ready");

  await expect
    .poll(() =>
      page.evaluate(
        () => document.documentElement.scrollWidth <= window.innerWidth + 1,
      ),
    )
    .toBeTruthy();
  expect(failedResponses).toEqual([]);
  expect(consoleErrors).toEqual([]);
});

test("platform admin mobile sidebar opens, navigates and closes without overflow", async ({
  page,
}) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await signInPlatformAdmin(page);
  const sidebar = page.locator("#platform-sidebar");
  const toggle = page.locator(".erp-menu-toggle");
  await expect(toggle).toBeVisible();
  await expect
    .poll(async () => (await sidebar.boundingBox())?.x ?? 0)
    .toBeLessThan(0);
  await toggle.click();
  await expect(toggle).toHaveAttribute("aria-expanded", "true");
  await expect
    .poll(async () => (await sidebar.boundingBox())?.x ?? -1)
    .toBeGreaterThanOrEqual(0);
  await sidebar.getByRole("link", { name: "Tenants / Onboarding" }).click();
  await expect(page).toHaveURL(/\/platform\/tenants$/);
  await expect(toggle).toHaveAttribute("aria-expanded", "false");
  await expect
    .poll(() =>
      page.evaluate(
        () => document.documentElement.scrollWidth <= window.innerWidth + 1,
      ),
    )
    .toBeTruthy();
});
