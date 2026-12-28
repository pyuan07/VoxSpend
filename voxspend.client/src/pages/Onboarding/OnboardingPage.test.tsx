import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import "@/lib/i18n";
import OnboardingPage from "./OnboardingPage";
import { AccountType, CurrencyCode } from "@/types";
import type { UserProfile } from "@/services/api/userService";

const navigate = vi.fn();
const fetchProfile = vi.fn();
const updatePreferences = vi.fn();
const completeOnboarding = vi.fn();
const getAccounts = vi.fn();
const updateAccount = vi.fn();
const createAccount = vi.fn();
const extractFromText = vi.fn();
const getAiSettings = vi.fn();

let mockedProfile: UserProfile | null = null;

vi.mock("react-router-dom", async () => {
  const actual = await vi.importActual<typeof import("react-router-dom")>("react-router-dom");
  return {
    ...actual,
    useNavigate: () => navigate,
  };
});

vi.mock("@/stores/userStore", () => ({
  useUserStore: () => ({
    profile: mockedProfile,
    fetchProfile,
    updatePreferences,
    completeOnboarding,
  }),
}));

vi.mock("@/services/api/accountService", () => ({
  default: {
    getAccounts: () => getAccounts(),
    updateAccount: (...args: unknown[]) => updateAccount(...args),
    createAccount: (...args: unknown[]) => createAccount(...args),
  },
}));

vi.mock("@/services/api/voiceService", () => ({
  default: {
    extractFromText: (...args: unknown[]) => extractFromText(...args),
  },
}));

vi.mock("@/services/api/userAiService", () => ({
  default: { getSettings: () => getAiSettings() },
}));

vi.mock("@/components/settings/AiKeySettings", () => ({
  AiKeySettings: () => <div data-testid="ai-key-settings" />,
}));

vi.mock("@/components/ui/language-switcher", () => ({
  LanguageSwitcher: ({ id }: { id?: string }) => <select id={id} aria-label="Language switcher" />,
}));

const defaultProfile: UserProfile = {
  id: "u1",
  username: "pat",
  email: "pat@example.test",
  isEmailVerified: true,
  defaultCurrency: CurrencyCode.USD,
  defaultLanguage: "en-US",
  lastLogin: "2026-01-01T00:00:00Z",
  createdAt: "2026-01-01T00:00:00Z",
};

describe("OnboardingPage", () => {
  beforeEach(() => {
    localStorage.clear();
    navigate.mockReset();
    fetchProfile.mockReset().mockResolvedValue(defaultProfile);
    updatePreferences.mockReset().mockResolvedValue(undefined);
    completeOnboarding.mockReset().mockResolvedValue(undefined);
    getAccounts.mockReset().mockResolvedValue([
      {
        id: 1,
        name: "Default Account",
        type: AccountType.Checking,
        balance: 0,
        currency: CurrencyCode.USD,
        icon: "wallet",
        color: "#6366f1",
        isActive: true,
        isDefault: true,
        createdAt: "2026-01-01T00:00:00Z",
        updatedAt: "2026-01-01T00:00:00Z",
      },
    ]);
    updateAccount.mockReset().mockImplementation(async (id: number, fields: Record<string, unknown>) => ({ id, ...fields }));
    createAccount.mockReset();
    extractFromText.mockReset();
    getAiSettings.mockReset().mockResolvedValue({ serverAiAvailable: true });
    mockedProfile = defaultProfile;
    window.scrollTo = vi.fn();
  });

  afterEach(() => {
    cleanup();
  });

  it("shows loading state and requests profile when profile is null", () => {
    mockedProfile = null;
    render(<OnboardingPage />);

    expect(screen.getByText(/Loading…/i)).toBeTruthy();
    expect(fetchProfile).toHaveBeenCalledTimes(1);
  });

  it("advances from Welcome to TryIt step, extracts text, and validates Account step", async () => {
    extractFromText.mockResolvedValueOnce([
      {
        description: "Coffee",
        amount: 4.5,
        currency: CurrencyCode.USD,
        type: 0,
        transactionDate: "2026-03-01",
        categoryId: 1,
        accountId: 1,
      },
    ]);

    render(<OnboardingPage />);

    await waitFor(() => expect(getAccounts).toHaveBeenCalledTimes(1));

    // Step 1: Welcome
    fireEvent.click(screen.getByRole("button", { name: "Continue" }));
    await waitFor(() => expect(updatePreferences).toHaveBeenCalled());

    // Step 2: TryIt
    const input = await screen.findByPlaceholderText(/Lunch 15 dollars/i);
    fireEvent.change(input, { target: { value: "coffee 4.50" } });
    fireEvent.submit(input.closest("form")!);

    await waitFor(() => expect(extractFromText).toHaveBeenCalledWith("coffee 4.50"));
    expect(await screen.findByText("Coffee")).toBeTruthy();

    // Advance to Account step: the name is filled in from the type, and an emptied one is reported at the field
    fireEvent.click(screen.getByRole("button", { name: "Continue" }));
    const nameInput = await screen.findByLabelText<HTMLInputElement>("Account name");
    expect(nameInput.value).toBe("Bank account");
    fireEvent.change(screen.getByLabelText("Type"), { target: { value: String(AccountType.Cash) } });
    expect(nameInput.value).toBe("Cash");

    fireEvent.change(nameInput, { target: { value: " " } });
    fireEvent.click(screen.getByRole("button", { name: "Continue" }));
    await waitFor(() => expect(nameInput.getAttribute("aria-invalid")).toBe("true"));
    expect(screen.getByRole("alert").id).toBe("account-name-error");
    expect(updateAccount).not.toHaveBeenCalled();

    // Skip setup navigates to /dashboard
    fireEvent.click(screen.getByRole("button", { name: "Skip setup" }));
    await waitFor(() => expect(completeOnboarding).toHaveBeenCalledTimes(1));
    expect(navigate).toHaveBeenCalledWith("/dashboard", { replace: true });
  });

  it("ends after the voice step when the built-in AI is available", async () => {
    localStorage.setItem("onboarding-step-v2", "3");
    render(<OnboardingPage />);

    expect(await screen.findByText("Step 4 of 4")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Go to my dashboard" }));

    // The voice language is saved before leaving
    await waitFor(() => expect(navigate).toHaveBeenCalledWith("/dashboard", { replace: true }));
    expect(updatePreferences).toHaveBeenCalledWith(expect.objectContaining({ voiceLanguage: "en" }));
    expect(completeOnboarding).toHaveBeenCalledTimes(1);
  });

  it("asks for an AI key as the last step when there is no built-in AI", async () => {
    getAiSettings.mockResolvedValue({ serverAiAvailable: false });
    localStorage.setItem("onboarding-step-v2", "3");
    render(<OnboardingPage />);

    expect(await screen.findByText("Step 4 of 5")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Continue" }));

    expect(await screen.findByTestId("ai-key-settings")).toBeTruthy();
    expect(completeOnboarding).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole("button", { name: "Go to my dashboard" }));
    await waitFor(() => expect(completeOnboarding).toHaveBeenCalledTimes(1));
  });

  it("waits for the AI check before finishing, and doesn't flash another step on reload", async () => {
    let answer = (_: { serverAiAvailable: boolean }) => {};
    getAiSettings.mockImplementation(() => new Promise((resolve) => (answer = resolve)));
    localStorage.setItem("onboarding-step-v2", "3");
    const { unmount } = render(<OnboardingPage />);

    fireEvent.click(await screen.findByRole("button", { name: "Continue" }));
    await waitFor(() => expect(updatePreferences).toHaveBeenCalled());
    expect(completeOnboarding).not.toHaveBeenCalled();
    answer({ serverAiAvailable: false });
    expect(await screen.findByTestId("ai-key-settings")).toBeTruthy();
    expect(completeOnboarding).not.toHaveBeenCalled();

    // The AI step is stored now: a reload shows it, not the voice step first
    unmount();
    render(<OnboardingPage />);
    expect(screen.getByText(/Loading…/i)).toBeTruthy();
    answer({ serverAiAvailable: false });
    expect(await screen.findByText("Step 5 of 5")).toBeTruthy();
  });
});
