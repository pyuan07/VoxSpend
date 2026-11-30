import { defineConfig } from "vitest/config";
import { fileURLToPath, URL } from "node:url";

// Unit tests only. Kept apart from vite.config.ts, which loads the PWA plugin and dev HTTPS certificates.
export default defineConfig({
  resolve: {
    alias: { "@": fileURLToPath(new URL("./src", import.meta.url)) },
  },
  test: {
    environment: "jsdom",
    include: ["src/**/*.test.ts"],
    restoreMocks: true,
    coverage: {
      provider: "v8",
      reporter: ["text-summary", "lcov"],
      reportsDirectory: "coverage",
      // Logic only: UI components (.tsx) are exercised by the Playwright e2e suite instead.
      include: ["src/**/*.ts"],
      exclude: ["src/**/*.test.ts", "src/**/*.d.ts"],
    },
  },
});
