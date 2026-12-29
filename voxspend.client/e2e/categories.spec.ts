import { randomBytes } from "node:crypto";
import { Page } from "@playwright/test";
import { expect, signIn, test } from "./fixtures";

/** The workers share a user, so every category gets a name no other test uses. */
const uniqueName = (label: string) => `${label} ${randomBytes(3).toString("hex")}`;

const dialog = (page: Page) => page.getByRole("dialog");
/** Radix toasts also put their text in a screen-reader announcement for a moment, so take the first match. */
const toast = (page: Page, text: string) => page.getByText(text, { exact: true }).first();
const row = (page: Page, name: string) => page.getByTestId("category-row").filter({ hasText: name });

async function openCategories(page: Page) {
  await page.goto("/categories");
  await expect(page.getByRole("heading", { level: 1, name: "Categories" })).toBeVisible();
  // The built-in list proves the categories have loaded
  await expect(page.getByRole("heading", { name: "Built-in" })).toBeVisible();
}

async function createCategory(page: Page, name: string, description = "") {
  await page.getByRole("button", { name: "Add category" }).first().click();
  await expect(dialog(page).getByRole("heading", { name: "New category" })).toBeVisible();
  await dialog(page).getByLabel("Name").fill(name);
  if (description) await dialog(page).getByLabel("Description (optional)").fill(description);
  await dialog(page).getByRole("button", { name: "Coffee" }).click();
  await dialog(page).getByRole("button", { name: "Add category" }).click();
  await expect(toast(page, `Added “${name}”`)).toBeVisible();
  await expect(row(page, name)).toBeVisible();
}

test.describe("categories", () => {
  test.beforeEach(async ({ page, account }) => {
    await signIn(page, account.user);
  });

  test("built-in categories are listed read-only", async ({ page }) => {
    await openCategories(page);
    const food = row(page, "Food & Dining");
    await expect(food).toBeVisible();
    await expect(food.getByRole("button", { name: /^(Edit|Delete) / })).toHaveCount(0);
  });

  test("creates, edits and deletes an unused category", async ({ page }) => {
    const name = uniqueName("Coffee");
    const renamed = uniqueName("Cafés");
    await openCategories(page);
    await createCategory(page, name, "Cafés and bubble tea");
    await expect(row(page, name)).toContainText("Not used yet");

    // A second category with the same name is refused before it reaches the API
    await page.getByRole("button", { name: "Add category" }).first().click();
    await dialog(page).getByLabel("Name").fill(name.toUpperCase());
    await expect(dialog(page).getByText("You already have a category with this name.")).toBeVisible();
    await dialog(page).getByRole("button", { name: "Cancel" }).click();

    await page.getByRole("button", { name: `Edit ${name}` }).click();
    await expect(dialog(page).getByLabel("Name")).toHaveValue(name);
    await dialog(page).getByLabel("Name").fill(renamed);
    await dialog(page).getByRole("button", { name: "Save" }).click();
    await expect(toast(page, `Saved “${renamed}”`)).toBeVisible();
    await expect(row(page, renamed)).toBeVisible();

    await page.getByRole("button", { name: `Delete ${renamed}` }).click();
    await expect(dialog(page)).toContainText("This can't be undone");
    await dialog(page).getByRole("button", { name: "Delete", exact: true }).click();
    await expect(toast(page, `Deleted “${renamed}”`)).toBeVisible();
    await expect(row(page, renamed)).toHaveCount(0);
  });

  test("deleting a category in use moves its transactions first", async ({ page, account, playwright, baseURL }) => {
    const name = uniqueName("Pets");
    await openCategories(page);
    await createCategory(page, name);

    // Record one transaction in it through the API
    const api = await playwright.request.newContext({ baseURL, ignoreHTTPSErrors: true });
    const login = await api.post("/api/auth/login", { data: { email: account.user.email, password: account.user.password } });
    const headers = { Authorization: `Bearer ${(await login.json()).data.token}` };
    const categories = (await (await api.get("/api/categories", { headers })).json()).data as { id: number; name: string }[];
    const categoryId = categories.find((c) => c.name === name)!.id;
    const created = await api.post("/api/transactions", {
      headers,
      data: {
        description: uniqueName("Dog food"),
        amount: 20,
        currency: "USD",
        type: 0,
        transactionDate: new Date().toISOString(),
        categoryId,
        accountId: account.accountId,
      },
    });
    expect(created.ok()).toBeTruthy();
    await api.dispose();

    await openCategories(page);
    await expect(row(page, name)).toContainText("1 transaction");

    // Tapping it opens its transactions
    await page.getByRole("button", { name: `View transactions: ${name}` }).click();
    await expect(page).toHaveURL(/\/transactions$/);
    await expect(page.getByRole("button", { name: `Remove filter: ${name}` })).toBeVisible();
    await openCategories(page);

    // In use: the type can no longer change
    await page.getByRole("button", { name: `Edit ${name}` }).click();
    await expect(dialog(page).getByRole("button", { name: "Income" })).toBeDisabled();
    await dialog(page).getByRole("button", { name: "Cancel" }).click();

    await page.getByRole("button", { name: `Delete ${name}` }).click();
    await expect(dialog(page)).toContainText("1 transaction");
    const moveTo = dialog(page).getByLabel("Move them to");
    await expect(moveTo.locator("option:checked")).toHaveText("Other Expenses (Built-in)");
    await moveTo.selectOption({ label: "Food & Dining (Built-in)" });
    await dialog(page).getByRole("button", { name: "Move and delete" }).click();

    await expect(toast(page, `Deleted “${name}” and moved its records to “Food & Dining”`)).toBeVisible();
    await expect(row(page, name)).toHaveCount(0);
  });
});
