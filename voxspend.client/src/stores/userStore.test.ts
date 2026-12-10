import { beforeEach, describe, expect, it, vi } from "vitest";
import type { UserProfile } from "../services/api/userService";

const getUserProfile = vi.fn();
const completeOnboarding = vi.fn();
const updateUserPreferences = vi.fn();
vi.mock("../services/api/userService", () => ({
  default: {
    getUserProfile: (...args: unknown[]) => getUserProfile(...args),
    completeOnboarding: (...args: unknown[]) => completeOnboarding(...args),
    updateUserPreferences: (...args: unknown[]) => updateUserPreferences(...args),
  },
}));

const { useUserStore } = await import("./userStore");

const profile = (overrides: Partial<UserProfile> = {}): UserProfile => ({
  id: "11111111-1111-1111-1111-111111111111",
  email: "user@example.com",
  username: "user",
  isEmailVerified: true,
  defaultCurrency: "MYR",
  defaultLanguage: "en",
  voiceLanguage: "cn",
  onboardingCompleted: false,
  lastLogin: "2026-01-01T00:00:00Z",
  createdAt: "2026-01-01T00:00:00Z",
  ...overrides,
});

const state = () => useUserStore.getState();

describe("user store", () => {
  beforeEach(() => {
    getUserProfile.mockReset();
    completeOnboarding.mockReset();
    updateUserPreferences.mockReset();
    state().resetState();
  });

  it("fetches the profile and marks the session loaded", async () => {
    getUserProfile.mockResolvedValue(profile());
    await state().fetchProfile();
    expect(state().profile?.username).toBe("user");
    expect(state().sessionLoaded).toBe(true);
    expect(state().isLoading).toBe(false);
  });

  it("keeps the error and rethrows when fetching fails", async () => {
    getUserProfile.mockRejectedValue(new Error("offline"));
    await expect(state().fetchProfile()).rejects.toThrow("offline");
    expect(state().error).toBe("offline");
    expect(state().isLoading).toBe(false);
  });

  it("loads the profile once per session", async () => {
    getUserProfile.mockResolvedValue(profile());
    await state().ensureProfile();
    await state().ensureProfile();
    expect(getUserProfile).toHaveBeenCalledTimes(1);
  });

  it("never throws from ensureProfile and doesn't retry in a loop", async () => {
    getUserProfile.mockRejectedValue("network down");
    await expect(state().ensureProfile()).resolves.toBeUndefined();
    expect(state().sessionLoaded).toBe(true);
    expect(state().error).toBe("Failed to fetch user profile");
    await state().ensureProfile();
    expect(getUserProfile).toHaveBeenCalledTimes(1);
  });

  it("marks onboarding complete locally once the server accepts it", async () => {
    useUserStore.setState({ profile: profile() });
    completeOnboarding.mockResolvedValue(undefined);
    await state().completeOnboarding();
    expect(state().profile?.onboardingCompleted).toBe(true);
  });

  it("leaves a missing profile missing when completing onboarding", async () => {
    completeOnboarding.mockResolvedValue(undefined);
    await state().completeOnboarding();
    expect(state().profile).toBeNull();
  });

  it("applies saved preferences; 'auto' clears the voice language", async () => {
    useUserStore.setState({ profile: profile() });
    updateUserPreferences.mockResolvedValue(undefined);
    await state().updatePreferences({ defaultCurrency: "SGD", defaultLanguage: "zh-CN", voiceLanguage: "auto" });
    expect(state().profile).toMatchObject({ defaultCurrency: "SGD", defaultLanguage: "zh-CN", voiceLanguage: null });
  });

  it("keeps the voice language when the request omits it", async () => {
    useUserStore.setState({ profile: profile({ voiceLanguage: "tw" }) });
    updateUserPreferences.mockResolvedValue(undefined);
    await state().updatePreferences({ defaultCurrency: "USD", defaultLanguage: "en" });
    expect(state().profile?.voiceLanguage).toBe("tw");
  });

  it("sets the voice language when one is given", async () => {
    useUserStore.setState({ profile: profile() });
    updateUserPreferences.mockResolvedValue(undefined);
    await state().updatePreferences({ defaultCurrency: "USD", defaultLanguage: "en", voiceLanguage: "en" });
    expect(state().profile?.voiceLanguage).toBe("en");
  });

  it("keeps the old profile and the error when saving preferences fails", async () => {
    useUserStore.setState({ profile: profile() });
    updateUserPreferences.mockRejectedValue(new Error("Invalid currency"));
    await expect(state().updatePreferences({ defaultCurrency: "XXX", defaultLanguage: "en" })).rejects.toThrow();
    expect(state().profile?.defaultCurrency).toBe("MYR");
    expect(state().error).toBe("Invalid currency");
    state().clearError();
    expect(state().error).toBeNull();
  });

  it("uses a generic message for non-Error failures when saving preferences", async () => {
    updateUserPreferences.mockRejectedValue(42);
    await expect(state().updatePreferences({ defaultCurrency: "USD", defaultLanguage: "en" })).rejects.toBe(42);
    expect(state().error).toBe("Failed to update preferences");
  });

  it("resets everything, including the saved onboarding step", () => {
    localStorage.setItem("onboarding-step", "3");
    localStorage.setItem("onboarding-step-v2", "3");
    useUserStore.setState({ profile: profile(), sessionLoaded: true, error: "x" });
    state().resetState();
    expect(state()).toMatchObject({ profile: null, sessionLoaded: false, error: null, isLoading: false });
    expect(localStorage.getItem("onboarding-step")).toBeNull();
    expect(localStorage.getItem("onboarding-step-v2")).toBeNull();
  });

  it("persists only the profile", () => {
    useUserStore.setState({ profile: profile(), sessionLoaded: true, error: "x" });
    const saved = JSON.parse(localStorage.getItem("user-storage") ?? "{}");
    expect(Object.keys(saved.state)).toEqual(["profile"]);
  });
});
