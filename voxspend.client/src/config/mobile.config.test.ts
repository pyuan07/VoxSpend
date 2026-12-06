import { afterEach, describe, expect, it, vi } from "vitest";
import { DEFAULT_API_BASE_URL, getBackendUrl } from "./mobile.config";

describe("getBackendUrl", () => {
  afterEach(() => vi.unstubAllEnvs());

  it("uses the same-origin /api when VITE_API_BASE_URL is not set", () => {
    vi.stubEnv("VITE_API_BASE_URL", "");
    expect(getBackendUrl()).toBe(DEFAULT_API_BASE_URL);
    expect(DEFAULT_API_BASE_URL).toBe("/api");
  });

  it("uses VITE_API_BASE_URL when it is set", () => {
    vi.stubEnv("VITE_API_BASE_URL", "http://10.0.2.2:5298/api");
    expect(getBackendUrl()).toBe("http://10.0.2.2:5298/api");
  });
});
