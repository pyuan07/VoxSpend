import { expect, newTestUser, signIn, signOut, submitLogin, test } from "./fixtures";

test.describe("authentication", () => {
  test("the terms and privacy pages can be read without an account", async ({ page }) => {
    await page.goto("/register");
    // Opened from the form in a new tab, so what was typed stays
    const popup = page.waitForEvent("popup");
    await page.locator("form").getByRole("link", { name: "Terms of Service" }).click();
    const terms = await popup;
    await expect(terms.getByRole("heading", { level: 1, name: "Terms of Service" })).toBeVisible();

    await terms.getByRole("link", { name: "Privacy Policy" }).click();
    await expect(terms).toHaveURL(/\/privacy$/);
    await expect(terms.getByRole("heading", { name: "What is stored" })).toBeVisible();
  });

  test("a new user registers, is signed in, goes through onboarding and lands on the dashboard", async ({ page }) => {
    const user = newTestUser();

    await page.goto("/register");
    await page.getByLabel("Username", { exact: true }).fill(user.username);
    await page.getByLabel("Email", { exact: true }).fill(user.email);
    await page.getByLabel("Password", { exact: true }).fill(user.password);
    await page.getByLabel("Confirm Password", { exact: true }).fill(user.password);
    await page.getByRole("checkbox", { name: /I agree/ }).check();
    await page.getByRole("button", { name: "Create Account" }).click();

    // Registration signs the user in and starts first-run onboarding.
    await expect(page).toHaveURL(/\/onboarding$/);
    await expect(page.getByRole("heading", { name: "Welcome to VoxSpend" })).toBeVisible();

    // Until onboarding is finished or skipped, other pages send the user back to it.
    await page.goto("/transactions");
    await expect(page).toHaveURL(/\/onboarding$/);

    // Step 1 → 2 saves the currency and goes straight to trying a sentence (optional, so it can be skipped).
    await page.getByRole("button", { name: "Continue" }).click();
    await expect(page.getByRole("heading", { name: "Try your first transaction" })).toBeVisible();
    await page.getByRole("button", { name: "Skip for now" }).click();

    // The account step needs a name.
    await expect(page.getByRole("heading", { name: "Your first account" })).toBeVisible();
    await page.getByLabel("Account name").fill("Wallet");
    await page.getByRole("button", { name: "Continue" }).click();
    await expect(page.getByRole("heading", { name: "How will you speak?" })).toBeVisible();

    await page.getByRole("button", { name: "Skip setup" }).click();
    await expect(page).toHaveURL(/\/dashboard$/);

    // Done for good: a fresh sign-in goes straight to the dashboard.
    await signOut(page);
    await signIn(page, user);
  });

  test("the password can be shown while signing in, and the account menu shows who is signed in", async ({ page, account, isMobile }) => {
    await page.goto("/login");
    const password = page.getByLabel("Password", { exact: true });
    await password.fill(account.user.password);
    await expect(password).toHaveAttribute("type", "password");
    await page.getByRole("button", { name: "Show password" }).click();
    await expect(password).toHaveAttribute("type", "text");

    await signIn(page, account.user);
    // Phones have no account menu; Settings and Logout are in the More sheet
    if (!isMobile) await expect(page.getByTestId("open-user-menu")).toContainText(account.user.email);
  });

  test("a user can log out and log back in", async ({ page, account }) => {
    await signIn(page, account.user);
    await signOut(page);

    // Signed out: protected pages send you back to the login page.
    await page.goto("/transactions");
    await expect(page).toHaveURL(/\/login$/);

    // Signing in again returns to the page that asked for it.
    await submitLogin(page, account.user);
    await expect(page).toHaveURL(/\/transactions$/);
  });

  test("a signed-in user opening the site or the login page goes to the dashboard", async ({ page, account }) => {
    await signIn(page, account.user);

    await page.goto("/");
    await expect(page).toHaveURL(/\/dashboard$/);

    await page.goto("/login");
    await expect(page).toHaveURL(/\/dashboard$/);
  });

  test("reloading the page keeps the user signed in with a single token refresh", async ({ page, account }) => {
    await signIn(page, account.user);

    // The access token lives in memory only, so each reload restores it from the refresh cookie. The server
    // rotates that cookie and treats a second use of the old one as theft (signing out every session), so the
    // reload must send exactly one refresh even though the dashboard fires its API calls at the same time.
    const refreshes: string[] = [];
    page.on("request", (request) => {
      if (request.url().includes("/auth/refresh-token")) refreshes.push(request.url());
    });

    for (let reload = 1; reload <= 2; reload++) {
      await page.reload();
      await expect(page).toHaveURL(/\/dashboard$/);
      await page.waitForLoadState("networkidle");
      expect(refreshes).toHaveLength(reload);
    }
  });

  test("two tabs reloading at the same time both stay signed in", async ({ page, account }) => {
    await signIn(page, account.user);
    const secondTab = await page.context().newPage();
    await secondTab.goto("/dashboard");
    await expect(secondTab).toHaveURL(/\/dashboard$/);

    // Both tabs share the refresh cookie. Without the cross-tab lock they would present the same cookie at once,
    // the server would treat the second use as theft and revoke every session, and a tab would land on /login.
    await Promise.all([page.reload(), secondTab.reload()]);
    for (const tab of [page, secondTab]) {
      await tab.waitForLoadState("networkidle");
      await expect(tab).toHaveURL(/\/dashboard$/);
    }

    // The sessions were not revoked: a later reload still restores the session from the cookie.
    await page.reload();
    await page.waitForLoadState("networkidle");
    await expect(page).toHaveURL(/\/dashboard$/);
  });

  test("a wrong password shows an error and stays on the login page", async ({ page, account }) => {
    await submitLogin(page, {
      email: account.user.email,
      password: `${account.user.password}-wrong`,
    });

    // The login form shows the failure in an alert above the form. Its wording comes from the API, so it is not pinned here.
    const error = page.getByRole("alert").filter({ hasNotText: /^$/ }).first();
    await expect(error).toBeVisible();
    await expect(error).not.toBeEmpty();
    await expect(page).toHaveURL(/\/login$/);
    await expect(page.getByLabel("Password", { exact: true })).toBeVisible();
  });
});
