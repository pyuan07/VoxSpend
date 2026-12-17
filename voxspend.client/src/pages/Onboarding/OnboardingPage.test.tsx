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

    // Advance to Account step and validate empty account name
    fireEvent.click(screen.getByRole("button", { name: "Continue" }));
    const accountNext = await screen.findByRole("button", { name: "Continue" });
    fireEvent.click(accountNext);
    expect(await screen.findByRole("alert")).toBeTruthy();

    // Skip setup navigates to /dashboard
    fireEvent.click(screen.getByRole("button", { name: "Skip setup" }));
    await waitFor(() => expect(completeOnboarding).toHaveBeenCalledTimes(1));
    expect(navigate).toHaveBeenCalledWith("/dashboard", { replace: true });
  });
});
