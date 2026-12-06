import { defineConfig, devices } from "@playwright/test";

/**
 * End-to-end tests against the real API and Postgres. See docs/TESTING.md ("End-to-end tests") for setup.
 *
 * The client is served by Vite (dev server locally, `vite preview` of the production build in CI),
 * which proxies /api to the API on http://localhost:5298. The API must already be running.
 */
const isCI = Boolean(process.env.CI);
// The dev server uses HTTPS (ASP.NET dev certificate); `vite preview` serves plain HTTP.
const baseURL = process.env.E2E_BASE_URL ?? (isCI ? "http://localhost:5173" : "https://localhost:5173");

export default defineConfig({
  testDir: ".",
  outputDir: "test-results",
  globalSetup: "./global-setup.ts",
  timeout: 30_000,
  expect: { timeout: 10_000 },
  forbidOnly: isCI,
  retries: isCI ? 1 : 0,
  // Each worker registers one test user, and the API rate-limits registrations, so keep this small.
  workers: isCI ? 1 : 2,
  reporter: [["list"], ["html", { outputFolder: "playwright-report", open: "never" }]],
  use: {
    baseURL,
    // The Vite server uses the ASP.NET dev certificate, which CI machines do not trust.
    ignoreHTTPSErrors: true,
    locale: "en-US",
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
    // The production build registers a service worker (PWA); keep it out so page.route sees every request.
    serviceWorkers: "block",
  },
  projects: [
    { name: "desktop-chromium", use: { ...devices["Desktop Chrome"] } },
    // The app also ships as a Capacitor phone app, and the add-transaction modal has a bottom-sheet layout there.
    { name: "mobile-chromium", use: { ...devices["Pixel 7"] } },
  ],
  webServer: {
    command: isCI ? "npm run preview -- --port 5173 --strictPort" : "npm run dev",
    cwd: "..",
    url: baseURL,
    ignoreHTTPSErrors: true,
    reuseExistingServer: !isCI,
    timeout: 120_000,
  },
});
