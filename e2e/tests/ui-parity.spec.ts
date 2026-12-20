import { test, expect, Page } from "@playwright/test";

const DEMO_EMAIL = "demo@erp.local";
const DEMO_PASSWORD = "E2eDemo!2026";
const VIEWPORTS = [
  { name: "desktop", width: 1440, height: 900 },
  { name: "tablet", width: 768, height: 1024 },
  { name: "mobile", width: 390, height: 844 },
] as const;
const PAGES = [
  { path: "/dashboard", heading: "Summary" },
  { path: "/users", heading: "Users & Invitations" },
  { path: "/organization", heading: "Organization" },
  { path: "/roles", heading: "Roles & Permissions" },
  { path: "/configuration", heading: "Configuration" },
  { path: "/legal", heading: "Bangladesh Legal Rules" },
  { path: "/crm/reference", heading: "Reference & Settings" },
  { path: "/crm/reference/customers", heading: "Customers" },
  { path: "/crm/reference/products", heading: "Products" },
  { path: "/crm/reference/price-lists", heading: "Price Lists" },
  { path: "/crm/reference/salespeople", heading: "Salespeople" },
  { path: "/crm/reference/import", heading: "Bulk import reference data" },
  { path: "/crm/reference/settings", heading: "Settings" },
] as const;

async function signIn(page: Page) {
  await page.goto("/login");
  await page.getByLabel("Email").fill(DEMO_EMAIL);
  await page.getByLabel("Password").fill(DEMO_PASSWORD);
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page).toHaveURL(/\/dashboard$/);
  await expect(page.getByRole("heading", { name: "Summary" })).toBeVisible();
}

async function assertAccessibleControls(page: Page) {
  const audit = await page.evaluate(() => {
    const visible = (el: Element) => {
      const rect = el.getBoundingClientRect();
      return (
        rect.width > 0 &&
        rect.height > 0 &&
        getComputedStyle(el).visibility !== "hidden"
      );
    };
    const emptyButtons = Array.from(document.querySelectorAll("button")).filter(
      (b) =>
        visible(b) &&
        !(
          (b.textContent || "").trim() ||
          b.getAttribute("aria-label") ||
          b.getAttribute("title")
        ),
    ).length;
    const emptyLinks = Array.from(document.querySelectorAll("a")).filter(
      (a) =>
        visible(a) &&
        !(
          (a.textContent || "").trim() ||
          a.getAttribute("aria-label") ||
          a.getAttribute("title")
        ),
    ).length;
    const unlabeledInputs = Array.from(
      document.querySelectorAll("input,select,textarea"),
    ).filter((el) => {
      const input = el as HTMLInputElement;
      if (input.type === "hidden" || !visible(el)) return false;
      if (
        input.getAttribute("aria-label") ||
        input.getAttribute("aria-labelledby")
      )
        return false;
      if (
        input.id &&
        document.querySelector(`label[for="${CSS.escape(input.id)}"]`)
      )
        return false;
      return !input.closest("label");
    }).length;
    return {
      emptyButtons,
      emptyLinks,
      unlabeledInputs,
      landmarks: {
        header: document.querySelectorAll("header").length,
        nav: document.querySelectorAll("nav").length,
        main: document.querySelectorAll("main").length,
      },
    };
  });
  expect(audit.emptyButtons, "visible buttons without accessible names").toBe(
    0,
  );
  expect(audit.emptyLinks, "visible links without accessible names").toBe(0);
  expect(audit.unlabeledInputs, "visible form controls without labels").toBe(0);
  expect(audit.landmarks.header).toBeGreaterThanOrEqual(1);
  expect(audit.landmarks.nav).toBeGreaterThanOrEqual(1);
  expect(audit.landmarks.main).toBeGreaterThanOrEqual(1);
}

for (const viewport of VIEWPORTS) {
  test(`${viewport.name} layout has no overflow, accessible controls and valid navigation`, async ({
    page,
  }) => {
    await page.setViewportSize({
      width: viewport.width,
      height: viewport.height,
    });
    await signIn(page);
    const sidebar = page.locator("#erp-sidebar");
    const toggle = page.locator(".erp-menu-toggle");
    if (viewport.name === "desktop") {
      await expect(toggle).toBeHidden();
      await expect(sidebar).toBeVisible();
      await expect
        .poll(async () => (await sidebar.boundingBox())?.x ?? -1)
        .toBeGreaterThanOrEqual(0);
    } else {
      await expect(toggle).toBeVisible();
      await expect
        .poll(async () => (await sidebar.boundingBox())?.x ?? 0)
        .toBeLessThan(0);
      await toggle.click();
      await expect(toggle).toHaveAttribute("aria-expanded", "true");
      await expect
        .poll(async () => (await sidebar.boundingBox())?.x ?? -1)
        .toBeGreaterThanOrEqual(0);
      await page.locator(".erp-sidebar-close").click();
      await expect(toggle).toHaveAttribute("aria-expanded", "false");
    }

    for (const target of PAGES) {
      await page.goto(target.path);
      await expect(
        page.getByRole("heading", { level: 1, name: target.heading }),
      ).toBeVisible();
      await expect
        .poll(() =>
          page.evaluate(
            () => document.documentElement.scrollWidth <= window.innerWidth + 1,
          ),
        )
        .toBeTruthy();
      await assertAccessibleControls(page);
    }
  });
}

test("bilingual navigation and headings switch between English and Bangla on desktop and mobile", async ({
  browser,
}) => {
  for (const viewport of [
    { width: 1440, height: 900 },
    { width: 390, height: 844 },
  ]) {
    const ctx = await browser.newContext({ viewport });
    const page = await ctx.newPage();
    await signIn(page);
    const headingBefore = await page.locator("h1").innerText();
    const navBefore = await page
      .locator("#erp-sidebar .erp-nav a")
      .allInnerTexts();
    const languageButton = page.locator(".erp-header-controls button").first();
    await languageButton.click();
    await expect
      .poll(async () => await page.locator("h1").innerText())
      .not.toBe(headingBefore);
    const headingBangla = await page.locator("h1").innerText();
    const navBangla = await page
      .locator("#erp-sidebar .erp-nav a")
      .allInnerTexts();
    expect(navBangla.join("|")).not.toBe(navBefore.join("|"));
    expect(navBangla.every((text) => text.trim().length > 0)).toBeTruthy();
    const rawKeys = await page.evaluate(
      () => (document.body.innerText.match(/\bnav\.[a-zA-Z]+/g) || []).length,
    );
    expect(rawKeys).toBe(0);
    await expect
      .poll(() =>
        page.evaluate(
          () => document.documentElement.scrollWidth <= window.innerWidth + 1,
        ),
      )
      .toBeTruthy();
    await page.locator(".erp-header-controls button").first().click();
    await expect
      .poll(async () => await page.locator("h1").innerText())
      .toBe(headingBefore);
    expect(headingBangla).not.toBe(headingBefore);
    await ctx.close();
  }
});
