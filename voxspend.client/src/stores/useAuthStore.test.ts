import { beforeEach, describe, expect, it, vi } from "vitest";
import type { User } from "@/types";

const login = vi.fn();
const startDemo = vi.fn();
const register = vi.fn();
const forgotPassword = vi.fn();
const resetPassword = vi.fn();
const logout = vi.fn();
const refreshToken = vi.fn();
vi.mock("../services/api/authService", () => ({
  default: {
    login: (...args: unknown[]) => login(...args),
    startDemo: (...args: unknown[]) => startDemo(...args),
    register: (...args: unknown[]) => register(...args),
    forgotPassword: (...args: unknown[]) => forgotPassword(...args),
    resetPassword: (...args: unknown[]) => resetPassword(...args),
    logout: (...args: unknown[]) => logout(...args),
    refreshToken: (...args: unknown[]) => refreshToken(...args),
  },
}));

const apiClient = { defaults: { headers: { common: {} as Record<string, string> } } };
vi.mock("../services/api/apiClient", () => ({ default: apiClient }));

const resetUserState = vi.fn();
const profileListeners: ((state: { profile: { id: string } | null }) => void)[] = [];
vi.mock("./userStore", () => ({
  useUserStore: {
    getState: () => ({ profile: null, resetState: resetUserState }),
    subscribe: (listener: (typeof profileListeners)[number]) => profileListeners.push(listener),
  },
}));

const setMonitoringUser = vi.fn();
vi.mock("@/lib/monitoring", () => ({ setMonitoringUser: (...args: unknown[]) => setMonitoringUser(...args) }));

const handleGoogleCallback = vi.fn();
const handleMicrosoftCallback = vi.fn();
vi.mock("./useOAuthStore", () => ({
  useOAuthStore: {
    getState: () => ({
      handleGoogleCallback: (...args: unknown[]) => handleGoogleCallback(...args),
      handleMicrosoftCallback: (...args: unknown[]) => handleMicrosoftCallback(...args),
    }),
  },
}));

// A session saved by an earlier page load: the access token is not saved, so loading the store restores it
window.localStorage.setItem("auth-storage", JSON.stringify({ state: { user: { id: "u0" }, isAuthenticated: true }, version: 0 }));
refreshToken.mockResolvedValue({ token: "restored" });
const { useAuthStore } = await import("./useAuthStore");
const { useTokenStore } = await import("./useTokenStore");
// vitest's restoreMocks clears call counts before each test, so note the load-time refresh now
await vi.waitFor(() => expect(useTokenStore.getState().token).toBe("restored"));
const refreshesOnLoad = refreshToken.mock.calls.length;

const state = () => useAuthStore.getState();
const user: User = {
  id: "u1",
  username: "pat",
  email: "pat@example.test",
  isEmailVerified: true,
  defaultCurrency: "USD",
  defaultLanguage: "en",
  createdAt: "2026-01-01T00:00:00Z",
};

describe("auth store", () => {
  it("restores a saved session's access token from the refresh cookie on page load", async () => {
    expect(useTokenStore.getState().token).toBe("restored");
    expect(refreshesOnLoad).toBe(1);
    await vi.waitFor(() => expect(state().isLoading).toBe(false));
  });

  describe("after load", () => {
    beforeEach(() => {
      for (const mock of [login, register, forgotPassword, resetPassword, logout, refreshToken, resetUserState]) {
        mock.mockReset();
      }
      logout.mockResolvedValue(undefined);
      handleGoogleCallback.mockReset();
      handleMicrosoftCallback.mockReset();
      useTokenStore.getState().clearTokenExpiryTimer();
      useTokenStore.setState({ token: null });
      useAuthStore.setState({ user: null, isAuthenticated: false, isLoading: false });
    });

    it("signs in: keeps the token in memory, marks the user signed in, drops the previous user's profile", async () => {
      login.mockResolvedValue({ token: "t1", user });

      await state().login({ email: "pat@example.test", password: "pw" });

      expect(resetUserState).toHaveBeenCalled();
      expect(useTokenStore.getState().token).toBe("t1");
      expect(state()).toMatchObject({ user, isAuthenticated: true, isLoading: false });
      // The access token is never written to storage
      expect(window.localStorage.getItem("auth-storage")).not.toContain("t1");
    });

    it("starts a demo the same way as a sign-in, and stays signed out if it fails", async () => {
      startDemo.mockRejectedValueOnce(new Error("full")).mockResolvedValueOnce({ token: "d1" });
      const request = { currency: "MYR", language: "en" };

      await expect(state().startDemo(request)).rejects.toThrow("full");
      expect(state()).toMatchObject({ isAuthenticated: false, isLoading: false });

      await state().startDemo(request);
      expect(startDemo).toHaveBeenLastCalledWith(request);
      expect(resetUserState).toHaveBeenCalled();
      expect(useTokenStore.getState().token).toBe("d1");
      expect(state()).toMatchObject({ isAuthenticated: true, isLoading: false });
    });

    it("stays signed out when the sign-in fails", async () => {
      login.mockRejectedValue(new Error("Invalid credentials"));

      await expect(state().login({ email: "pat@example.test", password: "x" })).rejects.toThrow("Invalid credentials");
      expect(state()).toMatchObject({ isAuthenticated: false, isLoading: false });
      expect(useTokenStore.getState().token).toBeNull();
    });

    it.each([
      ["register", () => state().register({ username: "p", email: "e", password: "p", confirmPassword: "p" } as never), register],
      ["forgotPassword", () => state().forgotPassword({ email: "e" } as never), forgotPassword],
      ["resetPassword", () => state().resetPassword({ token: "t", newPassword: "p" } as never), resetPassword],
    ])("%s clears the loading flag whether it succeeds or fails", async (_name, call, service) => {
      service.mockResolvedValueOnce(undefined).mockRejectedValueOnce(new Error("nope"));
      await call();
      expect(state().isLoading).toBe(false);
      await expect(call()).rejects.toThrow("nope");
      expect(state().isLoading).toBe(false);
    });

    it("signs out: clears the token, the header and the profile, and revokes the cookie", () => {
      useTokenStore.setState({ token: "t1" });
      apiClient.defaults.headers.common["Authorization"] = "Bearer t1";
      useAuthStore.setState({ user, isAuthenticated: true });

      state().logout(false);

      expect(logout).toHaveBeenCalled();
      expect(resetUserState).toHaveBeenCalled();
      expect(useTokenStore.getState().token).toBeNull();
      expect(apiClient.defaults.headers.common["Authorization"]).toBeUndefined();
      expect(state()).toMatchObject({ user: null, isAuthenticated: false });
    });

    it.each([
      ["Google", () => state().handleGoogleCallback("code", "/login"), handleGoogleCallback],
      ["Microsoft", () => state().handleMicrosoftCallback("code", "/login"), handleMicrosoftCallback],
    ])("clears the loading flag after a %s sign-in, even when it fails", async (_name, call, handler) => {
      handler.mockRejectedValueOnce(new Error("refused"));
      await expect(call()).rejects.toThrow("refused");
      expect(handler).toHaveBeenCalledWith("code", "/login");
      expect(state().isLoading).toBe(false);

      handler.mockResolvedValueOnce(undefined);
      await call();
      expect(state().isLoading).toBe(false);
    });

    it("signs out with redirect enabled after clearing local session", async () => {
      useAuthStore.setState({ user, isAuthenticated: true });

      await state().logout(true);

      expect(logout).toHaveBeenCalledOnce();
      expect(resetUserState).toHaveBeenCalledOnce();
      expect(state()).toMatchObject({ user: null, isAuthenticated: false });
    });
  });

  it("tags monitoring with the profile's id, and clears it when the profile is reset", () => {
    for (const notify of profileListeners) notify({ profile: { id: "u-1" } });
    expect(setMonitoringUser).toHaveBeenLastCalledWith("u-1");
    for (const notify of profileListeners) notify({ profile: null });
    expect(setMonitoringUser).toHaveBeenLastCalledWith(undefined);
  });
});
