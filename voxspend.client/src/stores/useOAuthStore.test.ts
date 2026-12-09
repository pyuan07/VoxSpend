import { beforeEach, describe, expect, it, vi } from "vitest";

const auth = {
  getGoogleAuthUrl: vi.fn(),
  handleGoogleCallback: vi.fn(),
  linkGoogleAccount: vi.fn(),
  getMicrosoftAuthUrl: vi.fn(),
  handleMicrosoftCallback: vi.fn(),
  linkMicrosoftAccount: vi.fn(),
};
vi.mock("../services/api/authService", () => ({ default: auth }));

const updateTokens = vi.fn();
vi.mock("./useTokenStore", () => ({ useTokenStore: { getState: () => ({ updateTokens }) } }));

const resetState = vi.fn();
vi.mock("./userStore", () => ({ useUserStore: { getState: () => ({ resetState }) } }));

const { useOAuthStore } = await import("./useOAuthStore");
const state = () => useOAuthStore.getState();

const providers = [
  { name: "Google", url: "getGoogleAuthUrl", callback: "handleGoogleCallback", link: "linkGoogleAccount" },
  { name: "Microsoft", url: "getMicrosoftAuthUrl", callback: "handleMicrosoftCallback", link: "linkMicrosoftAccount" },
] as const;

describe.each(providers)("OAuth store: $name", ({ url, callback, link }) => {
  beforeEach(() => {
    Object.values(auth).forEach((fn) => fn.mockReset());
    updateTokens.mockReset();
    resetState.mockReset();
    useOAuthStore.setState({ isLoading: false });
  });

  it("passes the redirect URI and state through for the sign-in URL", async () => {
    auth[url].mockResolvedValue("https://provider.example/auth");
    await expect(state()[url]("https://app.example/login", "g.abc")).resolves.toBe("https://provider.example/auth");
    expect(auth[url]).toHaveBeenCalledWith("https://app.example/login", "g.abc");
  });

  it("signs in from the callback, clearing the previous user's profile first", async () => {
    const user = { id: "u1" };
    auth[callback].mockResolvedValue({ token: "jwt", user });
    await state()[callback]("code", "https://app.example/login");
    expect(resetState).toHaveBeenCalledTimes(1);
    expect(updateTokens).toHaveBeenCalledWith("jwt", user);
    expect(resetState.mock.invocationCallOrder[0]).toBeLessThan(updateTokens.mock.invocationCallOrder[0]);
    expect(state().isLoading).toBe(false);
  });

  it("shows loading while the callback runs", async () => {
    let finish!: (value: unknown) => void;
    auth[callback].mockReturnValue(new Promise((resolve) => (finish = resolve)));
    const pending = state()[callback]("code", "uri");
    expect(state().isLoading).toBe(true);
    finish({ token: "jwt", user: { id: "u1" } });
    await pending;
    expect(state().isLoading).toBe(false);
  });

  it("stops loading and rethrows when the callback fails, without signing in", async () => {
    auth[callback].mockRejectedValue(new Error("refused"));
    await expect(state()[callback]("code", "uri")).rejects.toThrow("refused");
    expect(updateTokens).not.toHaveBeenCalled();
    expect(state().isLoading).toBe(false);
  });

  it("links the account through the auth service", async () => {
    auth[link].mockResolvedValue({ success: true, message: "Linked" });
    await expect(state()[link]("code", "uri")).resolves.toEqual({ success: true, message: "Linked" });
    expect(auth[link]).toHaveBeenCalledWith("code", "uri");
  });
});
