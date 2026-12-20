import { test, expect } from "@playwright/test";

const DEMO_EMAIL = "demo@erp.local";
const DEMO_PASSWORD = "E2eDemo!2026";

async function signIn(
  page: import("@playwright/test").Page,
  email = DEMO_EMAIL,
  password = DEMO_PASSWORD,
  expectedUrl = /\/dashboard$/,
) {
  await page.goto("/login");
  await page.getByLabel("Email").fill(email);
  await page.getByLabel("Password").fill(password);
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page).toHaveURL(expectedUrl);
}

test("CRM reference screen loads guarded CRM routes, creates a customer and switches language", async ({
  page,
}) => {
  const suffix = Date.now();
  await signIn(page);
  await page.goto("/crm/reference");
  await expect(page).toHaveURL(/\/crm\/reference$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Reference & Settings" }),
  ).toBeVisible();
  await expect(
    page.getByRole("heading", { level: 2, name: "Reference overview" }),
  ).toBeVisible();
  await page.getByRole("button", { name: "বাংলা" }).click();
  await expect(
    page.getByRole("heading", { level: 1, name: "রেফারেন্স ও সেটিংস" }),
  ).toBeVisible();
  await page.getByRole("button", { name: "English" }).click();
  await expect(
    page.getByRole("heading", { level: 1, name: "Reference & Settings" }),
  ).toBeVisible();
  const sidebar = page.locator("#erp-sidebar");
  await sidebar.getByRole("link", { name: "Customers" }).click();
  await expect(page).toHaveURL(/\/crm\/reference\/customers$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Customers" }),
  ).toBeVisible();
  const code = `E2E-${suffix}`;
  await expect(page.getByRole("dialog")).toHaveCount(0);
  await page.getByRole("button", { name: "Add Customer" }).click();
  const dialog = page.getByRole("dialog", { name: "Add Customer" });
  await expect(dialog).toBeVisible();
  await expect(dialog.getByLabel("Active")).toBeChecked();
  await dialog.getByLabel("Customer Code").fill(code);
  await dialog.getByLabel("Customer Name").fill("E2E CRM Customer");
  await dialog.getByLabel("Contact Name").fill("E2E Contact");
  await dialog.getByRole("button", { name: "Save customer" }).click();
  await expect(page.getByText("Completed successfully")).toBeVisible();
  await expect(page.getByRole("dialog")).toHaveCount(0);
  await expect(
    page.getByRole("cell", { name: code, exact: true }),
  ).toBeVisible();
  let row = page.getByRole("row", { name: new RegExp(code) });
  await row.getByRole("button", { name: /Deactivate/ }).click();
  row = page.getByRole("row", { name: new RegExp(code) });
  await expect(row.getByText("Inactive", { exact: true })).toBeVisible();
  await row.getByRole("button", { name: "Edit" }).click();
  const editDialog = page.getByRole("dialog", { name: "Edit customer" });
  await expect(editDialog).toBeVisible();
  await expect(editDialog.getByLabel("Customer Code")).toHaveValue(code);
  await expect(editDialog.getByLabel("Contact Name")).toHaveValue(
    "E2E Contact",
  );
  await expect(editDialog.getByLabel("Active")).not.toBeChecked();
  await editDialog.getByRole("button", { name: "Cancel" }).click();
  await expect(page.getByRole("dialog")).toHaveCount(0);
  row = page.getByRole("row", { name: new RegExp(code) });
  await row.getByRole("button", { name: /Activate/ }).click();
  row = page.getByRole("row", { name: new RegExp(code) });
  await expect(row.getByText("Active", { exact: true })).toBeVisible();
  await sidebar.getByRole("link", { name: "CRM Settings" }).click();
  await expect(page).toHaveURL(/\/crm\/reference\/settings$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Settings" }),
  ).toBeVisible();
  await expect(page.getByLabel("Approval Threshold (BDT)")).toBeVisible();
});

test("CRM director dashboard route is protected from CRM admin without dashboard permission", async ({
  page,
}) => {
  await signIn(page);
  await page.goto("/crm/dashboard");
  await expect(page).toHaveURL(/\/dashboard$/);
});

test("Acme scenario seeded through guarded endpoint shows exact director dashboard, deep link and guarded flows", async ({
  page,
}) => {
  await signIn(page);
  const seedStatus = await page.evaluate(async () => {
    const token = localStorage.getItem("erp.token");
    const response = await fetch("/api/app/crm/admin/demo-data", {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify({ profile: "AcmeScenario", reset: false }),
    });
    return response.status;
  });
  expect(seedStatus).toBe(200);

  await page.evaluate(() => localStorage.clear());
  await signIn(page, "director@demo.crm.local", DEMO_PASSWORD, /\/me$/);
  await expect(
    page
      .locator("#erp-sidebar")
      .getByRole("link", { name: "Director Dashboard" }),
  ).toBeVisible();
  await expect(
    page.locator("#erp-sidebar").getByRole("link", { name: "Quotations" }),
  ).toBeVisible();
  await page.goto("/crm/dashboard");
  await expect(
    page.getByRole("heading", { level: 1, name: "Director Dashboard" }),
  ).toBeVisible();
  await expect(page.getByText("7 of 18")).toBeVisible();
  await expect(page.getByText("BDT 4,20,000").first()).toBeVisible();
  await page.getByRole("button", { name: "Drill Down" }).first().click();
  await expect(
    page.getByRole("heading", { level: 2, name: "Drill-down details" }),
  ).toBeVisible();
  await expect(page.getByText("Metric: Deals Won")).toBeVisible();
  await expect(page.getByText("DEAL-2026-9001").first()).toBeVisible();

  const deepLink = await page.evaluate(async () => {
    const token = localStorage.getItem("erp.token");
    const deals = await fetch(
      "/api/app/crm/deals?search=Scenario%201%20draft&pageSize=200",
      {
        headers: { Authorization: `Bearer ${token}` },
      },
    ).then((r) => r.json());
    const deal = deals.items[0];
    const versions = await fetch(`/api/app/crm/deals/${deal.id}/quotations`, {
      headers: { Authorization: `Bearer ${token}` },
    }).then((r) => r.json());
    return `/crm/deals/${deal.id}/quotations/${versions[0].id}`;
  });
  await page.goto(deepLink);
  await expect(
    page.getByRole("heading", {
      name: /Quotations & Deal Management Version 1/,
    }),
  ).toBeVisible();
  await expect(page.getByText("Sofa 3-Seater").first()).toBeVisible();

  await page.goto("/crm/approvals");
  await expect(
    page.getByRole("heading", { level: 1, name: "Pending Approvals" }),
  ).toBeVisible();
  await expect(page.getByText("DEAL-2026-9026")).toBeVisible();
  await page.goto("/crm/quotations");
  await expect(
    page.getByRole("heading", { level: 1, name: "Quotations" }),
  ).toBeVisible();
  await expect(page.getByText("DEAL-2026-9001").first()).toBeVisible();
  await page.goto("/crm/deals");
  await expect(
    page.getByRole("heading", { level: 1, name: "Deals" }),
  ).toBeVisible();
  await expect(
    page.getByRole("cell", { name: "DEAL-2026-9001" }).first(),
  ).toBeVisible();
  await page.getByRole("link", { name: "View deal" }).first().click();
  await expect(page).toHaveURL(/\/crm\/deals\/[0-9a-f-]+$/);
  await expect(
    page.getByRole("heading", { level: 1, name: /DEAL-2026-\d{4}/ }),
  ).toBeVisible();
  await expect(
    page.getByRole("heading", { level: 2, name: "Quotation versions" }),
  ).toBeVisible();
  await page.getByRole("link", { name: "Open quotation" }).first().click();
  await expect(page).toHaveURL(
    /\/crm\/deals\/[0-9a-f-]+\/quotations\/[0-9a-f-]+$/,
  );
  await expect(page.getByRole("link", { name: "View Audit" })).toBeVisible();
  await page.getByRole("link", { name: "View Audit" }).click();
  await expect(page).toHaveURL(/\/quotations\/[0-9a-f-]+\/audit$/);
  await expect(
    page.getByRole("heading", { level: 1, name: "Audit Trail" }),
  ).toBeVisible();
});
