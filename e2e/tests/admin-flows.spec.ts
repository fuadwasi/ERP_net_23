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
}

test("tenant administrator signs in and sees tenant-scoped dashboard data", async ({
  page,
}) => {
  await signIn(page);
  await expect(page).toHaveURL(/\/dashboard$/);
  await expect(page.getByRole("heading", { name: "Summary" })).toBeVisible();
  await expect(page.getByText("DEMO", { exact: true })).toBeVisible();
  await expect(page.getByText(/BDT/).first()).toBeVisible();
  await expect(page.getByText("Asia/Dhaka", { exact: true })).toBeVisible();
  await expect(page.getByText("bn-BD,en", { exact: true })).toBeVisible();
  await expect(page.getByRole("heading", { name: "Users" })).toBeVisible();
  await expect(
    page.getByRole("heading", { name: "Legal rule sets" }),
  ).toBeVisible();
  await expect(
    page.getByRole("heading", { name: "bn-BD/en complete" }),
  ).toBeVisible();
  await expect(page.getByText("Yes").first()).toBeVisible();
});

test("language switch persists Bangla and English preferences across reload", async ({
  page,
}) => {
  await signIn(page);
  await expect(page.getByRole("heading", { name: "Summary" })).toBeVisible();
  await page.getByRole("button", { name: "বাংলা" }).click();
  await expect(page.getByRole("heading", { name: "সারসংক্ষেপ" })).toBeVisible();
  await expect(page.getByText("স্বাগতম")).toBeVisible();
  await page.reload();
  await expect(page.getByRole("heading", { name: "সারসংক্ষেপ" })).toBeVisible();
  await page.getByRole("button", { name: "English" }).click();
  await expect(page.getByRole("heading", { name: "Summary" })).toBeVisible();
  await page.reload();
  await expect(page.getByRole("heading", { name: "Summary" })).toBeVisible();
});

test("tenant administrator cannot access platform administration route", async ({
  page,
}) => {
  await signIn(page);
  await expect(page).toHaveURL(/\/dashboard$/);
  await page.goto("/platform");
  await expect(page).toHaveURL(/\/dashboard$/);
  await expect(page.getByText("Platform administrators only")).toHaveCount(0);
});

test("ABP Angular core initializes from ABP compatibility endpoints", async ({
  page,
}) => {
  const abpRequests: string[] = [];
  page.on("response", (response) => {
    if (response.url().includes("/api/abp/application-")) {
      abpRequests.push(`${response.status()} ${response.url()}`);
    }
  });
  await page.goto("/login");
  await expect(page.getByLabel("Email")).toBeVisible();
  await expect
    .poll(() =>
      abpRequests.some((r) => r.includes("application-configuration")),
    )
    .toBeTruthy();
  await expect
    .poll(() => abpRequests.some((r) => r.includes("application-localization")))
    .toBeTruthy();
  expect(abpRequests.every((r) => r.startsWith("200 "))).toBeTruthy();
});

test("invalid credentials show localized sign-in error", async ({ page }) => {
  await signIn(page, DEMO_EMAIL, "WrongPassword!2026");
  await expect(page.getByRole("alert")).toContainText(
    "Authentication is required.",
  );
  await page.getByRole("button", { name: "বাংলা" }).click();
  await expect(page.getByLabel("ইমেইল")).toBeVisible();
  await page.getByLabel("ইমেইল").fill(DEMO_EMAIL);
  await page.getByLabel("পাসওয়ার্ড").fill("WrongPassword!2026");
  await page.getByRole("button", { name: "সাইন ইন" }).click();
  await expect(page.getByRole("alert")).toContainText("প্রমাণীকরণ প্রয়োজন।");
});

test("generated ABP proxies load tenant admin section data with ERP auth", async ({
  page,
}) => {
  await signIn(page);
  await expect(page).toHaveURL(/\/dashboard$/);
  const proxiedResponses: string[] = [];
  page.on("response", (response) => {
    const pathname = new URL(response.url()).pathname;
    if (pathname === "/api/app/users" || pathname === "/api/app/roles") {
      proxiedResponses.push(`${response.status()} ${pathname}`);
    }
  });
  await page.goto("/users");
  await expect(
    page.getByRole("heading", { level: 1, name: "Users & Invitations" }),
  ).toBeVisible();
  await expect
    .poll(() =>
      proxiedResponses.some((r) => r.startsWith("200 /api/app/users")),
    )
    .toBeTruthy();
  await expect
    .poll(() =>
      proxiedResponses.some((r) => r.startsWith("200 /api/app/roles")),
    )
    .toBeTruthy();
  await expect(page.locator("table").first()).toContainText(DEMO_EMAIL);
});
