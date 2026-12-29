import { randomBytes } from "node:crypto";
import { expect, signIn, test } from "./fixtures";

const uniqueName = (label: string) => `${label} ${randomBytes(3).toString("hex")}`;

test.describe("core authenticated workflows", () => {
  test.beforeEach(async ({ page, account }) => {
    await signIn(page, account.user);
  });

  test("dashboard displays expense, income, net cards and recent transactions", async ({ page }) => {
    await page.goto("/dashboard");
    // Phones and desktops each have their own summary; the other one is hidden.
    const summary = page.getByTestId("month-summary").filter({ visible: true });
    for (const label of ["Expenses", "Income", "Net"]) {
      await expect(summary.getByText(label, { exact: true })).toBeVisible();
    }
    await expect(page.getByText("Recent transactions", { exact: true })).toBeVisible();
  });

  test("budgets page creates and deletes a monthly budget", async ({ page }) => {
    await page.goto("/budgets");
    await expect(page.getByRole("heading", { level: 1, name: "Budgets" })).toBeVisible();

    await page.getByRole("button", { name: "Add budget" }).first().click();
    const dialog = page.getByRole("dialog");
    await dialog.locator("#budget-category").click();
    await page.getByRole("option", { name: "Food & Dining" }).click();
    await dialog.locator("#budget-amount").fill("250");
    await dialog.getByRole("button", { name: "Save" }).click();

    await expect(page.getByRole("button", { name: "Delete budget for Food & Dining" })).toBeVisible();
    await page.getByRole("button", { name: "Delete budget for Food & Dining" }).click();
    await page.getByRole("dialog").getByRole("button", { name: /^Delete$/i }).click();
    await expect(page.getByRole("button", { name: "Delete budget for Food & Dining" })).toHaveCount(0);
  });

  test("recurring page switches tabs, creates a schedule, and deletes it", async ({ page }) => {
    const ruleName = uniqueName("Gym Membership");
    await page.goto("/recurring");
    await expect(page.getByRole("heading", { level: 1, name: "Recurring" })).toBeVisible();

    await page.getByRole("tab", { name: "Waiting for approval" }).click();
    await expect(page.getByText("Nothing to approve")).toBeVisible();
    await page.getByRole("tab", { name: "Schedules" }).click();

    await page.getByRole("button", { name: "New recurring" }).first().click();
    const dialog = page.getByRole("dialog");
    await dialog.locator("#recurring-name").fill(ruleName);
    await dialog.locator("#recurring-amount").fill("45");
    await dialog.locator("#recurring-category").click();
    const picker = page.getByRole("dialog").last();
    await picker.getByText("Food & Dining", { exact: true }).click();
    // One tap picks the category and closes the picker
    await expect(page.getByRole("dialog")).toHaveCount(1);
    await expect(dialog.locator("#recurring-category")).toContainText("Food & Dining");

    await dialog.getByRole("button", { name: "Save" }).click();
    await expect(page.getByText(ruleName, { exact: true })).toBeVisible();

    // The innermost element holding both the rule's name and a menu button is that rule's card.
    const card = page
      .locator("div")
      .filter({ has: page.getByText(ruleName, { exact: true }) })
      .filter({ has: page.getByRole("button", { name: "More actions" }) })
      .last();
    await card.getByRole("button", { name: "More actions" }).click();
    await page.getByRole("menuitem", { name: "Delete" }).click();
    await page.getByRole("dialog").getByRole("button", { name: /^Delete$/i }).click();
    await expect(page.getByText(ruleName, { exact: true })).toHaveCount(0);
  });

  test("reports page switches period", async ({ page }) => {
    await page.goto("/reports");
    await expect(page.getByRole("heading", { level: 1, name: "Reports" })).toBeVisible();
    // The shared test account may have no transactions in this period yet.
    await expect(
      page
        .getByText("Expenses by category", { exact: true })
        .or(page.getByRole("heading", { name: "No income or expenses in this period" }))
        .first()
    ).toBeVisible();

    await page.locator("#report-period").click();
    await page.getByRole("option", { name: "Last 3 months" }).click();
    await expect(page.locator("#report-period")).toContainText("Last 3 months");
  });

  test("an account card opens its transactions, and the filter can be removed", async ({ page }) => {
    await page.goto("/accounts");
    await page.getByRole("button", { name: /^View transactions: / }).first().click();
    await expect(page).toHaveURL(/\/transactions$/);

    const chip = page.getByRole("button", { name: /^Remove filter: / });
    await expect(chip).toHaveCount(1);
    await chip.click();
    await expect(chip).toHaveCount(0);
  });

  test("assistant page submits a question and renders mocked AI answer", async ({ page }) => {
    await page.route("**/api/assistant/ask", (route) =>
      route.fulfill({
        json: {
          success: true,
          message: null,
          data: {
            answer: "You spent $42.00 on Food & Dining this month.",
          },
        },
      })
    );

    await page.goto("/assistant");
    await page.getByLabel("Ask your data").fill("How much did I spend on food?");
    await page.getByRole("button", { name: "Ask", exact: true }).click();

    await expect(page.getByText("You spent $42.00 on Food & Dining this month.")).toBeVisible();
  });

  test("profile page displays settings tabs and preference controls", async ({ page }) => {
    await page.goto("/profile");
    await expect(page.getByRole("heading", { level: 1 })).toBeVisible();
    await expect(page.getByRole("tab", { name: /Preferences/i })).toBeVisible();
    await expect(page.getByRole("tab", { name: /Security/i })).toBeVisible();
    await expect(page.getByRole("tab", { name: /Data Export/i })).toBeVisible();
  });
});
