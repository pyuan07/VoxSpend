import { beforeEach, describe, expect, it } from "vitest";
import { consumeOAuthState, createOAuthState } from "./oauthState";

const STORAGE_KEY = "voxspend.oauth.state";

describe("oauthState", () => {
  beforeEach(() => {
    sessionStorage.clear();
  });

  it("generates a provider-prefixed 64-hex state and stores it in sessionStorage", () => {
    const googleState = createOAuthState("google");
    expect(googleState).toMatch(/^google\.[0-9a-f]{64}$/);
    expect(sessionStorage.getItem(STORAGE_KEY)).toBe(googleState);

    const microsoftState = createOAuthState("microsoft");
    expect(microsoftState).toMatch(/^microsoft\.[0-9a-f]{64}$/);
    expect(sessionStorage.getItem(STORAGE_KEY)).toBe(microsoftState);
  });

  it("consumes matching state once and clears storage", () => {
    const state = createOAuthState("google");

    expect(consumeOAuthState(state)).toBe("google");
    expect(sessionStorage.getItem(STORAGE_KEY)).toBeNull();
    // Second consumption must fail
    expect(consumeOAuthState(state)).toBeNull();
  });

  it("clears storage and returns null on mismatched or missing returned state", () => {
    createOAuthState("microsoft");
    expect(consumeOAuthState("microsoft.wrongnonce")).toBeNull();
    expect(sessionStorage.getItem(STORAGE_KEY)).toBeNull();

    createOAuthState("google");
    expect(consumeOAuthState(null)).toBeNull();
    expect(sessionStorage.getItem(STORAGE_KEY)).toBeNull();
  });

  it("rejects unknown provider prefixes stored in sessionStorage", () => {
    sessionStorage.setItem(STORAGE_KEY, "github.abcdef");
    expect(consumeOAuthState("github.abcdef")).toBeNull();
  });
});
