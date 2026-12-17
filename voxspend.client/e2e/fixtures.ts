import { randomBytes } from "node:crypto";
import { APIRequestContext, APIResponse, Page, expect, test as base } from "@playwright/test";

export interface TestUser {
  username: string;
  email: string;
  password: string;
}

/** A user registered through the API, plus the ids the mocked AI responses need. */
export interface TestAccount {
  user: TestUser;
  accountId: number;
  categoryIds: { foodAndDining: number; transportation: number };
}

/** A fresh user for every call, so runs never collide and nothing real is used. */
export function newTestUser(): TestUser {
  const id = `${Date.now().toString(36)}${randomBytes(3).toString("hex")}`;
  return {
    username: `e2e${id}`,
    email: `e2e-${id}@example.test`,
    password: `E2e-${randomBytes(12).toString("base64url")}`,
  };
}

async function apiData<T>(response: APIResponse): Promise<T> {
  if (!response.ok()) {
    throw new Error(`${response.url()} returned ${response.status()}: ${await response.text()}`);
  }
  const body = await response.json();
  return body.data as T;
}

async function registerThroughApi(api: APIRequestContext, user: TestUser): Promise<TestAccount> {
  await apiData(
    await api.post("/api/auth/register", {
      data: { ...user, confirmPassword: user.password, defaultCurrency: "USD" },
    })
  );
  const { token } = await apiData<{ token: string }>(
    await api.post("/api/auth/login", { data: { email: user.email, password: user.password } })
  );
  const headers = { Authorization: `Bearer ${token}` };
  // Shared test users skip first-run onboarding (auth.spec.ts covers it), so signing in lands on the dashboard
  await apiData(await api.post("/api/user/onboarding/complete", { headers }));
  const categories = await apiData<{ id: number; name: string }[]>(await api.get("/api/categories", { headers }));
  const accounts = await apiData<{ id: number; isDefault: boolean }[]>(await api.get("/api/accounts", { headers }));

  const categoryId = (name: string) => {
    const category = categories.find((c) => c.name === name);
    if (!category) throw new Error(`Seeded category "${name}" not found`);
    return category.id;
  };
  const account = accounts.find((a) => a.isDefault) ?? accounts[0];
  if (!account) throw new Error("Registration did not create a default account");

  return {
    user,
    accountId: account.id,
    categoryIds: { foodAndDining: categoryId("Food & Dining"), transportation: categoryId("Transportation") },
  };
}

/**
 * `account` is registered once per worker (the API rate-limits registrations), so tests that share it
 * must use their own transaction descriptions.
 */
export const test = base.extend<object, { account: TestAccount }>({
  // A production build falls back to the deployed API unless VITE_API_BASE_URL is set; never let a test reach it.
  // (Fixture callbacks name their second argument `provide`, not Playwright's usual `use`, so the
  // React hooks lint rule does not mistake it for React's `use` hook.)
  page: async ({ page, baseURL }, provide) => {
    if (!baseURL) throw new Error("baseURL is not configured");
    const testOrigin = new URL(baseURL).origin;
    await page.route(
      (url) => url.pathname.startsWith("/api/") && url.origin !== testOrigin,
      (route) => route.abort("blockedbyclient")
    );
    await provide(page);
  },
  account: [
    async ({ playwright }, provide, workerInfo) => {
      const api = await playwright.request.newContext({
        baseURL: workerInfo.project.use.baseURL,
        ignoreHTTPSErrors: true,
      });
      try {
        await provide(await registerThroughApi(api, newTestUser()));
      } finally {
        await api.dispose();
      }
    },
    { scope: "worker" },
  ],
});

export { expect };

export async function submitLogin(page: Page, user: Pick<TestUser, "email" | "password">) {
  await page.goto("/login");
  await page.getByLabel("Email", { exact: true }).fill(user.email);
  await page.getByLabel("Password", { exact: true }).fill(user.password);
  await page.getByRole("button", { name: "Sign In", exact: true }).click();
}

export async function signIn(page: Page, user: Pick<TestUser, "email" | "password">) {
  await submitLogin(page, user);
  await expect(page).toHaveURL(/\/dashboard$/);
}

/** Logout is in the More sheet on phones and in the sidebar's account menu on desktops. */
export async function signOut(page: Page) {
  // Wait for the page to render either the phone menu or the desktop account menu: isVisible() doesn't wait,
  // so checking it straight away could miss the phone menu and then look for the desktop one.
  const menu = page.getByTestId("open-mobile-menu");
  const userMenu = page.getByTestId("open-user-menu");
  // Both are in the DOM at every size (one hidden by CSS), so wait for whichever is visible, not the first match
  await expect(menu.or(userMenu).filter({ visible: true }).first()).toBeVisible();
  // Logout clears the session (the router shows /login at once), then reloads /login once the server call
  // returns. Wait for that reload, or the test's next page.goto is aborted by it (net::ERR_ABORTED).
  const reloaded = page.waitForEvent("load");
  if (await menu.isVisible()) {
    await menu.click();
    await page.getByRole("button", { name: "Logout", exact: true }).click();
  } else {
    await userMenu.click();
    await page.getByRole("menuitem", { name: "Logout", exact: true }).click();
  }
  await reloaded;
  await expect(page).toHaveURL(/\/login$/);
}
