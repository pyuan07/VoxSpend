import { randomBytes } from "node:crypto";
import { Page } from "@playwright/test";
import { TestAccount, expect, signIn, test } from "./fixtures";

/** What the AI step returns for one transaction (CreateTransactionRequest plus the AI's certainty). */
interface ExtractedDraft {
  description: string;
  amount: number;
  currency: string;
  type: number; // 0 = expense, 1 = income
  transactionDate: string;
  categoryId: number;
  accountId: number;
  confidence?: number;
  processedText?: string;
}

const EXPENSE = 0;

/** The workers share a user, so every transaction gets a description no other test uses. */
const uniqueDescription = (label: string) => `${label} ${randomBytes(4).toString("hex")}`;

function draft(account: TestAccount, overrides: Partial<ExtractedDraft> & Pick<ExtractedDraft, "description">): ExtractedDraft {
  return {
    amount: 12.5,
    currency: "USD",
    type: EXPENSE,
    transactionDate: new Date().toISOString(),
    categoryId: account.categoryIds.foodAndDining,
    accountId: account.accountId,
    confidence: 0.95,
    ...overrides,
  };
}

/** Replace the paid, non-deterministic AI call with fixed drafts. Everything else hits the real API. */
async function mockExtraction(page: Page, drafts: ExtractedDraft[]) {
  await page.route("**/api/voice/text-to-transaction", (route) =>
    route.fulfill({ json: { success: true, message: null, data: drafts } })
  );
}

const modal = (page: Page) => page.getByRole("dialog");
const draftCards = (page: Page) => page.getByTestId("draft-card");
const saveButton = (page: Page, count: number) =>
  modal(page).getByRole("button", { name: new RegExp(`^Save \\(${count}\\)`) });

async function openAddModal(page: Page, account: TestAccount) {
  await signIn(page, account.user);
  await page.goto("/transactions");
  // Record lives in the bottom bar on phones and in the header on desktops
  // (waits for whichever is shown; isVisible() would not wait for the page to render)
  await page.locator('[data-testid="nav-record"]:visible, [data-testid="header-record"]:visible').first().click();
  await expect(page.getByRole("dialog", { name: "Add New Transaction" })).toBeVisible();
}

async function typeNote(page: Page, note: string) {
  const entry = modal(page).getByRole("textbox", { name: "e.g. Lunch 12.50, Grab 8 yesterday" });
  await entry.fill(note);
  await entry.press("Enter");
}

test.describe("add-transaction modal", () => {
  test("typing a note creates drafts that are saved to the transaction list", async ({ page, account }) => {
    const lunch = uniqueDescription("Lunch");
    const taxi = uniqueDescription("Taxi");
    await mockExtraction(page, [
      draft(account, { description: lunch, amount: 12.5, processedText: "lunch 12.50" }),
      draft(account, { description: taxi, amount: 8, categoryId: account.categoryIds.transportation }),
    ]);
    await openAddModal(page, account);

    await typeNote(page, "lunch 12.50, taxi 8");

    const dialog = modal(page);
    const descriptions = dialog.getByRole("textbox", { name: "Description" });
    await expect(descriptions).toHaveCount(2);
    await expect(descriptions.nth(0)).toHaveValue(lunch);
    await expect(descriptions.nth(1)).toHaveValue(taxi);

    await saveButton(page, 2).click();

    await expect(dialog).toBeHidden();
    await expect(page.getByText(lunch, { exact: true })).toBeVisible();
    await expect(page.getByText(taxi, { exact: true })).toBeVisible();
  });

  test("a draft's amount and category can be changed before saving", async ({ page, account }) => {
    const description = uniqueDescription("Groceries");
    await mockExtraction(page, [draft(account, { description, amount: 10 })]);
    await openAddModal(page, account);
    await typeNote(page, "groceries 10");

    const card = draftCards(page);
    await card.getByRole("spinbutton", { name: "Amount" }).fill("42.75");
    await card.getByRole("combobox", { name: "Category" }).selectOption({ label: "Transportation" });

    const [created] = await Promise.all([
      page.waitForRequest(
        (request) => request.method() === "POST" && /\/api\/transactions(\/batch)?$/.test(new URL(request.url()).pathname)
      ),
      saveButton(page, 1).click(),
    ]);

    const body = created.postDataJSON();
    const sent = Array.isArray(body) ? body[0] : body;
    expect(sent).toMatchObject({
      description,
      amount: 42.75,
      categoryId: account.categoryIds.transportation,
    });
    await expect(modal(page)).toBeHidden();
    await expect(page.getByText(description, { exact: true })).toBeVisible();
  });

  test("a low-confidence draft is highlighted until it is edited", async ({ page, account }) => {
    const sure = uniqueDescription("Coffee");
    const unsure = uniqueDescription("Something");
    await mockExtraction(page, [
      draft(account, { description: sure, confidence: 0.95 }),
      draft(account, { description: unsure, confidence: 0.4, processedText: "something like 30" }),
    ]);
    await openAddModal(page, account);
    await typeNote(page, "coffee 4, something like 30");

    const dialog = modal(page);
    const cards = draftCards(page);
    const reviewBanner = dialog.getByText("1 highlighted item(s) need a quick check");
    await expect(cards).toHaveCount(2);
    await expect(reviewBanner).toBeVisible();

    const flagged = cards.filter({ hasText: "Please check:" });
    await expect(flagged).toHaveCount(1);
    await expect(flagged.getByRole("textbox", { name: "Description" })).toHaveValue(unsure);

    // Editing the flagged draft means the user has checked it.
    await cards.nth(1).getByRole("spinbutton", { name: "Amount" }).fill("30");
    await expect(cards.filter({ hasText: "Please check:" })).toHaveCount(0);
    await expect(reviewBanner).toBeHidden();
  });

  test("closing with unsaved drafts asks for confirmation", async ({ page, account }) => {
    const description = uniqueDescription("Unsaved");
    await mockExtraction(page, [draft(account, { description })]);
    await openAddModal(page, account);
    await typeNote(page, "unsaved 12.50");

    const cards = draftCards(page);
    await expect(cards).toHaveCount(1);

    // Closing asks first (ConfirmDialog). "Keep editing": the sheet and its draft stay.
    const sheet = page.getByRole("dialog", { name: "Add New Transaction" });
    const confirm = page.getByRole("dialog", { name: "Discard unsaved transactions?" });
    await sheet.getByRole("button", { name: "Close" }).click();
    await expect(confirm).toBeVisible();
    await confirm.getByRole("button", { name: "Keep editing" }).click();
    await expect(confirm).toBeHidden();
    await expect(sheet).toBeVisible();
    await expect(cards).toHaveCount(1);

    // "Discard": the sheet closes and nothing was saved.
    await sheet.getByRole("button", { name: "Close" }).click();
    await confirm.getByRole("button", { name: "Discard" }).click();
    await expect(sheet).toBeHidden();
    await expect(page.getByText(description, { exact: true })).toHaveCount(0);
  });

  test("a saved transaction can be opened, edited and saved again", async ({ page, account }) => {
    const before = uniqueDescription("Dinner");
    const after = uniqueDescription("Dinner with Sam");
    await mockExtraction(page, [draft(account, { description: before })]);
    await openAddModal(page, account);
    await typeNote(page, "dinner 12.50");
    await saveButton(page, 1).click();
    await expect(modal(page)).toBeHidden();

    await page.getByText(before, { exact: true }).click();
    await modal(page).getByRole("button", { name: "Edit" }).click();

    const editor = page.getByRole("dialog", { name: "Edit Transaction" });
    await expect(editor).toBeVisible();
    await editor.getByLabel("Description", { exact: true }).fill(after);
    // The save button is on screen without scrolling the form
    const save = editor.getByRole("button", { name: /^Update/ });
    await expect(save).toBeInViewport({ ratio: 1 });
    await save.click();

    await expect(editor).toBeHidden();
    await expect(page.getByText(after, { exact: true })).toBeVisible();
    await expect(page.getByText(before, { exact: true })).toHaveCount(0);
  });

  test("while recording, the stop button stays fully on screen", async ({ page, account, isMobile }) => {
    if (isMobile) await page.setViewportSize({ width: 360, height: 740 });
    // A silent recording: the test browser has no microphone
    await page.addInitScript(() => {
      navigator.mediaDevices.getUserMedia = async () => new AudioContext().createMediaStreamDestination().stream;
    });
    await openAddModal(page, account);

    // On touch devices the sheet may start recording by itself; otherwise start it here
    const stop = modal(page).getByRole("button", { name: "Stop and add" });
    const start = modal(page).getByRole("button", { name: "Start Voice Input" });
    await expect(stop.or(start)).toBeVisible();
    if (await start.isVisible()) await start.click();

    await expect(stop).toBeInViewport({ ratio: 1 });
    await expect(modal(page).getByRole("button", { name: "Cancel recording" })).toBeInViewport({ ratio: 1 });
  });

  test("on a phone the modal opens as a bottom sheet", async ({ page, account, isMobile }) => {
    test.skip(!isMobile, "Phone layout only");
    await openAddModal(page, account);

    const dialog = modal(page);
    // Measure once the slide-in animation has finished.
    await dialog.evaluate((el) => Promise.all(el.getAnimations().map((a) => a.finished)));
    const box = await dialog.boundingBox();
    if (!box) throw new Error("The dialog has no size");
    const screen = await page.evaluate(() => ({ width: document.documentElement.clientWidth, height: window.innerHeight }));
    // Full width and anchored to the bottom edge of the screen.
    expect(Math.round(box.x)).toBe(0);
    expect(Math.round(box.width)).toBe(screen.width);
    expect(Math.round(box.y + box.height)).toBe(screen.height);
  });
});
