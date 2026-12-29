import { expect, test } from "./fixtures";

test("a visitor opens the demo without signing up, reloads, and moves on to a real account", async ({ page }) => {
  await page.goto("/login");
  await page.getByRole("link", { name: /Try the demo/ }).click();

  await expect(page).toHaveURL(/\/dashboard$/);
  await expect(page.getByText("You're in a demo with sample data.")).toBeVisible();

  // The session survives a reload, and the sample records are there
  await page.goto("/transactions");
  await expect(page.getByText("Noodle soup lunch").first()).toBeVisible();

  await page.getByRole("button", { name: "Create a free account" }).click();
  await expect(page).toHaveURL(/\/register$/);
  await expect(page.getByRole("button", { name: "Create Account" })).toBeVisible();
});

test("the demo link opens a new demo for someone whose earlier session has ended", async ({ page, context }) => {
  await page.goto("/demo");
  await expect(page).toHaveURL(/\/dashboard$/);

  await context.clearCookies();
  await page.goto("/demo");
  await expect(page).toHaveURL(/\/dashboard$/);
  await expect(page.getByText("You're in a demo with sample data.")).toBeVisible();
  // The new session's cookie survived the old one's sign-out
  await page.goto("/transactions");
  await expect(page.getByText("Noodle soup lunch").first()).toBeVisible();
});

test("the demo page explains a refusal and lets the visitor try again", async ({ page }) => {
  await page.route("**/api/auth/demo", (route) =>
    route.fulfill({ status: 503, json: { success: false, message: "Too many people are trying the demo right now." } })
  );
  await page.goto("/demo");
  await expect(page.getByRole("alert")).toContainText("Too many people");

  await page.unroute("**/api/auth/demo");
  await page.getByRole("button", { name: "Try again" }).click();
  await expect(page).toHaveURL(/\/dashboard$/);
});
