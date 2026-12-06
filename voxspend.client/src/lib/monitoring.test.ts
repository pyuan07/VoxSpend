import { describe, expect, it } from "vitest";
import { stripUrlSecrets } from "./monitoring";

describe("stripUrlSecrets", () => {
  it("keeps a URL without query or hash", () => {
    expect(stripUrlSecrets("https://app.example/api/transactions")).toBe("https://app.example/api/transactions");
  });

  it("replaces the query string", () => {
    expect(stripUrlSecrets("/reset-password?token=abc123")).toBe("/reset-password?[Filtered]");
  });

  it("replaces the hash and anything after the first ? or #", () => {
    expect(stripUrlSecrets("/login#code=xyz?state=1")).toBe("/login?[Filtered]");
  });

  it("drops a bare trailing ? or #", () => {
    expect(stripUrlSecrets("/dashboard?")).toBe("/dashboard");
    expect(stripUrlSecrets("/dashboard#")).toBe("/dashboard");
  });

  it("stays fast on input built to make a regex backtrack", () => {
    const hostile = "?".repeat(50_000) + "\n";
    const started = performance.now();
    stripUrlSecrets(hostile);
    expect(performance.now() - started).toBeLessThan(100);
  });
});
