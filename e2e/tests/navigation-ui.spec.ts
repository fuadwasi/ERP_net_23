import { test, expect } from "@playwright/test";

const DEMO_EMAIL = "demo@erp.local";
const DEMO_PASSWORD = "E2eDemo!2026";

async function signIn(
  page: import("@playwright/test").Page,
  email = DEMO_EMAIL,
  password = DEMO_PASSWORD,
) {
  await page.goto("/login");
  await page.getByLabel("Email").fill(email);
  await page.getByLabel("Password").fill(password);
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page).toHaveURL(/\/dashboard$/);
  await expect(page.getByRole("heading", { name: "Summary" })).toBeVisible();
}

test("platform administrator lands on platform console and tenant routes redirect there", async ({
  page,
}) => {
  await page.goto("/login");
  await page.getByLabel("Email").fill("admin@erp.local");
  await page.getByLabel("Password").fill("E2eAdmin!2026");
  await page.getByRole("button", { name: "Sign in" }).click();
  const mfaInput = page.getByLabel("MFA code or recovery code");
  await Promise.race([
    mfaInput.waitFor({ state: "visible", timeout: 10_000 }),
    page.waitForURL(/\/platform$/, { timeout: 10_000 }),
  ]).catch(() => undefined);
  if (await mfaInput.isVisible().catch(() => false)) {
    await mfaInput.fill(process.env.E2E_FIXED_MFA_CODE ?? "");
    await page.getByRole("button", { name: "Verify MFA" }).click();
  }
  await expect(page).toHaveURL(/\/platform$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Platform", exact: true }),
  ).toBeVisible();
  await page.goto("/users");
  await expect(page).toHaveURL(/\/platform$/);
  await page.goto("/dashboard");
  await expect(page).toHaveURL(/\/platform$/);
});

test("desktop shows a labeled left navigation sidebar with active route state", async ({
  page,
}) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await signIn(page);
  const sidebar = page.locator("#erp-sidebar");
  await expect(sidebar).toBeVisible();
  const links = sidebar.locator(".erp-nav a");
  await expect(links).toHaveCount(30);
  const crmToggle = sidebar.getByRole("button", { name: "CRM", exact: true });
  await expect(crmToggle).toBeVisible();
  await expect(crmToggle).toHaveAttribute("aria-expanded", "true");
  await expect(
    sidebar.getByRole("link", { name: "Reference Overview" }),
  ).toBeVisible();
  await expect(sidebar.getByRole("link", { name: "Customers" })).toBeVisible();
  await expect(sidebar.getByRole("link", { name: "Products" })).toBeVisible();
  await expect(
    sidebar.getByRole("link", { name: "Price Lists" }),
  ).toBeVisible();
  await expect(
    sidebar.getByRole("link", { name: "Salespeople" }),
  ).toBeVisible();
  await expect(
    sidebar.getByRole("link", { name: "Import & Demo Data" }),
  ).toBeVisible();
  await expect(
    sidebar.getByRole("link", { name: "CRM Settings" }),
  ).toBeVisible();
  await crmToggle.click();
  await expect(crmToggle).toHaveAttribute("aria-expanded", "false");
  await expect(sidebar.getByRole("link", { name: "Customers" })).toHaveCount(0);
  await crmToggle.click();
  await expect(crmToggle).toHaveAttribute("aria-expanded", "true");
  await expect(sidebar.getByRole("link", { name: "Customers" })).toBeVisible();
  await expect(sidebar.getByRole("link", { name: "Dashboard" })).toBeVisible();
  await expect(
    sidebar.getByRole("link", { name: "Users & Invitations" }),
  ).toBeVisible();
  await expect(
    sidebar.getByRole("link", { name: "Organization" }),
  ).toBeVisible();
  await expect(
    sidebar
      .locator(".erp-nav")
      .getByRole("link", { name: "Platform", exact: true }),
  ).toHaveCount(0);
  await expect(sidebar.getByRole("link", { name: "Dashboard" })).toHaveClass(
    /active/,
  );
  const overflow = await page.evaluate(
    () => document.documentElement.scrollWidth <= window.innerWidth + 1,
  );
  expect(overflow).toBeTruthy();

  await sidebar.getByRole("link", { name: "Organization" }).click();
  await expect(page).toHaveURL(/\/organization$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Organization" }),
  ).toBeVisible();
  await expect(sidebar.getByRole("link", { name: "Organization" })).toHaveClass(
    /active/,
  );
});

test("mobile navigation drawer opens, navigates and closes without horizontal overflow", async ({
  page,
}) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await signIn(page);
  const sidebar = page.locator("#erp-sidebar");
  const toggle = page.locator(".erp-menu-toggle");
  await expect(toggle).toBeVisible();
  await expect
    .poll(async () => (await sidebar.boundingBox())?.x ?? 0)
    .toBeLessThan(0);

  await toggle.click();
  await expect
    .poll(async () => (await sidebar.boundingBox())?.x ?? -1)
    .toBeGreaterThanOrEqual(0);
  await expect(
    sidebar.getByRole("link", { name: "Users & Invitations" }),
  ).toBeVisible();

  await sidebar.getByRole("link", { name: "Users & Invitations" }).click();
  await expect(page).toHaveURL(/\/users$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Users & Invitations" }),
  ).toBeVisible();
  await expect
    .poll(async () => (await sidebar.boundingBox())?.x ?? 0)
    .toBeLessThan(0);
  const overflow = await page.evaluate(
    () => document.documentElement.scrollWidth <= window.innerWidth + 1,
  );
  expect(overflow).toBeTruthy();
});
