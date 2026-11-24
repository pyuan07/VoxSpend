import { expect, newTestUser, signIn, signOut, test } from "./fixtures";

test.describe("authentication", () => {
  test("a new user registers, signs in and lands on the dashboard", async ({ page }) => {
    const user = newTestUser();

    await page.goto("/register");
    await page.getByPlaceholder("Username", { exact: true }).fill(user.username);
    await page.getByPlaceholder("Email", { exact: true }).fill(user.email);
    await page.getByPlaceholder("Password", { exact: true }).fill(user.password);
    await page.getByPlaceholder("Confirm Password", { exact: true }).fill(user.password);
    await page.getByRole("checkbox").check();
    await page.getByRole("button", { name: "Create Account" }).click();

    // Registration sends the user to the login page with their email filled in.
    await expect(page).toHaveURL(/\/login$/);
    await expect(page.getByText("Registration successful!", { exact: false })).toBeVisible();
    await expect(page.getByPlaceholder("Email", { exact: true })).toHaveValue(user.email);

    await page.getByPlaceholder("Password", { exact: true }).fill(user.password);
    await page.getByRole("button", { name: "Sign In", exact: true }).click();
    await expect(page).toHaveURL(/\/dashboard$/);
  });

  test("a user can log out and log back in", async ({ page, account }) => {
    await signIn(page, account.user);
    await signOut(page);

    // Signed out: protected pages send you back to the login page.
    await page.goto("/transactions");
    await expect(page).toHaveURL(/\/login$/);

    await signIn(page, account.user);
  });

  test("a wrong password shows an error and stays on the login page", async ({ page, account }) => {
    await page.goto("/login");
    await page.getByPlaceholder("Email", { exact: true }).fill(account.user.email);
    await page.getByPlaceholder("Password", { exact: true }).fill(`${account.user.password}-wrong`);
    await page.getByRole("button", { name: "Sign In", exact: true }).click();

    // The login form shows the failure as a level-3 heading. Its wording comes from the API, so it is not pinned here.
    const error = page.getByRole("heading", { level: 3 });
    await expect(error).toBeVisible();
    await expect(error).not.toBeEmpty();
    await expect(page).toHaveURL(/\/login$/);
    await expect(page.getByPlaceholder("Password", { exact: true })).toBeVisible();
  });
});
